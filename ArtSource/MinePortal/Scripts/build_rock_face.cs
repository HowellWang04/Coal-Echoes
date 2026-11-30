// Unity MCP execute_code body. The cut between the foundation and the portal headwall is steeper than the terrain's
// top-down layer projection can cover, so the rock smears vertically. Rebuilds a thin shell over the steep heightmap
// cells (mesh asset, triplanar CliffDark material, In-Scene Objects/山顶矿洞/MinePortal_RockFace).
// Rerun after sculpt_terrain.cs. Does not save the scene.
const string Folder = "Assets/Art Resources/Environment/MinePortal/RockFace";
const string MeshPath = Folder + "/MinePortal_RockFace.asset";
const string MaterialPath = Folder + "/MinePortal_RockFace.mat";
var windowMin = new Vector2(-2689f, -1011f);
var windowMax = new Vector2(-2674f, -1003f);
const float SteepAngle = 60f;
const int GrowCells = 2;
const float Lift = 0.12f;
const float CreaseAngle = 35f;
const float Brightness = 1.25f;
if (EditorApplication.isPlaying) throw new System.Exception("Exit Play Mode first");

RaycastHit hit;
if (!Physics.Raycast(new Vector3(-2688f, -100f, -1007.5f), Vector3.down, out hit, 500f)) throw new System.Exception("No terrain below the cut");
var terrain = hit.collider.GetComponent<Terrain>();
var data = terrain.terrainData;
int res = data.heightmapResolution;
var origin = terrain.transform.position;
float stepX = data.size.x / (res - 1), stepZ = data.size.z / (res - 1);
int x0 = Mathf.FloorToInt((windowMin.x - origin.x) / stepX), x1 = Mathf.CeilToInt((windowMax.x - origin.x) / stepX);
int z0 = Mathf.FloorToInt((windowMin.y - origin.z) / stepZ), z1 = Mathf.CeilToInt((windowMax.y - origin.z) / stepZ);
int w = x1 - x0 + 1, h = z1 - z0 + 1;

// Heightmap vertices steeper than SteepAngle, grown so the shell ends on gentler rock
var mask = new bool[w, h];
for (int z = 0; z < h; z++)
    for (int x = 0; x < w; x++)
        if (data.GetSteepness((x + x0) / (res - 1f), (z + z0) / (res - 1f)) >= SteepAngle)
            for (int dz = -GrowCells; dz <= GrowCells; dz++)
                for (int dx = -GrowCells; dx <= GrowCells; dx++)
                    if (x + dx >= 0 && x + dx < w && z + dz >= 0 && z + dz < h) mask[x + dx, z + dz] = true;

var pivot = new Vector3((windowMin.x + windowMax.x) / 2f, hit.point.y, (windowMin.y + windowMax.y) / 2f);
var index = new System.Collections.Generic.Dictionary<int, int>();
var vertices = new System.Collections.Generic.List<Vector3>();
var uvs = new System.Collections.Generic.List<Vector2>();
var triangles = new System.Collections.Generic.List<int>();
int Vertex(int x, int z)
{
    int key = z * w + x, id;
    if (index.TryGetValue(key, out id)) return id;
    float nx = (x + x0) / (res - 1f), nz = (z + z0) / (res - 1f);
    var p = new Vector3(origin.x + (x + x0) * stepX, origin.y + data.GetHeight(x + x0, z + z0), origin.z + (z + z0) * stepZ);
    p += data.GetInterpolatedNormal(nx, nz) * Lift;
    id = vertices.Count;
    index[key] = id;
    vertices.Add(p - pivot);
    uvs.Add(new Vector2(p.x, p.z) / 20f);
    return id;
}
for (int z = 0; z < h - 1; z++)
    for (int x = 0; x < w - 1; x++)
    {
        if (!(mask[x, z] && mask[x + 1, z] && mask[x, z + 1] && mask[x + 1, z + 1])) continue;
        int a = Vertex(x, z), b = Vertex(x + 1, z), c = Vertex(x, z + 1), d = Vertex(x + 1, z + 1);
        triangles.AddRange(new[] { a, c, d, a, d, b });
    }

// Triplanar picks its projection from the vertex normal. Smoothing across the 1 m heightmap steps tips the steep faces
// toward +Y and brings the stretch back, so every triangle gets its own corners and only averages with neighbours
// within CreaseAngle.
var faceNormals = new Vector3[triangles.Count / 3];
var cornersAt = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<int>>();
for (int i = 0; i < triangles.Count; i += 3)
{
    faceNormals[i / 3] = Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]], vertices[triangles[i + 2]] - vertices[triangles[i]]).normalized;
    for (int c = 0; c < 3; c++)
    {
        System.Collections.Generic.List<int> faces;
        if (!cornersAt.TryGetValue(triangles[i + c], out faces)) cornersAt[triangles[i + c]] = faces = new System.Collections.Generic.List<int>();
        faces.Add(i / 3);
    }
}
var splitVertices = new System.Collections.Generic.List<Vector3>();
var splitUvs = new System.Collections.Generic.List<Vector2>();
var splitNormals = new System.Collections.Generic.List<Vector3>();
var splitTriangles = new System.Collections.Generic.List<int>();
for (int i = 0; i < triangles.Count; i++)
{
    var sum = Vector3.zero;
    foreach (int face in cornersAt[triangles[i]])
        if (Vector3.Angle(faceNormals[face], faceNormals[i / 3]) <= CreaseAngle) sum += faceNormals[face];
    splitTriangles.Add(splitVertices.Count);
    splitVertices.Add(vertices[triangles[i]]);
    splitUvs.Add(uvs[triangles[i]]);
    splitNormals.Add(sum.normalized);
}

var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
bool newMesh = mesh == null;
if (newMesh) mesh = new Mesh { name = "MinePortal_RockFace" };
mesh.Clear();
mesh.SetVertices(splitVertices);
mesh.SetUVs(0, splitUvs);
mesh.SetTriangles(splitTriangles, 0);
mesh.SetNormals(splitNormals);
mesh.RecalculateTangents();
mesh.RecalculateBounds();

if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Art Resources/Environment/MinePortal", "RockFace");
if (newMesh) AssetDatabase.CreateAsset(mesh, MeshPath);

var layer = data.terrainLayers[1];
var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
if (material == null)
{
    material = new Material(Shader.Find("HDRP/Lit"));
    AssetDatabase.CreateAsset(material, MaterialPath);
}
material.SetTexture("_BaseColorMap", layer.diffuseTexture);
material.SetTexture("_NormalMap", layer.normalMapTexture);
material.SetColor("_BaseColor", (Color)layer.diffuseRemapMax * Brightness);
material.SetFloat("_Smoothness", 0f);
material.SetFloat("_Metallic", 0f);
material.SetFloat("_UVBase", 5f); // Triplanar
material.SetFloat("_TexWorldScale", 1f / layer.tileSize.x);
UnityEditor.Rendering.HighDefinition.HDShaderUtils.ResetMaterialKeywords(material);
EditorUtility.SetDirty(material);
EditorUtility.SetDirty(mesh);
AssetDatabase.SaveAssets();

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var group = System.Linq.Enumerable.Single(scene.GetRootGameObjects(), g => g.name == "In-Scene Objects").transform.Find("山顶矿洞");
var shell = group.Find("MinePortal_RockFace");
if (shell == null)
{
    shell = new GameObject("MinePortal_RockFace", typeof(MeshFilter), typeof(MeshRenderer)).transform;
    Undo.RegisterCreatedObjectUndo(shell.gameObject, "Build rock face");
    shell.SetParent(group, false);
}
shell.position = pivot;
shell.rotation = Quaternion.identity;
shell.GetComponent<MeshFilter>().sharedMesh = mesh;
var renderer = shell.GetComponent<MeshRenderer>();
renderer.sharedMaterial = material;
renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
GameObjectUtility.SetStaticEditorFlags(shell.gameObject, GameObjectUtility.GetStaticEditorFlags(group.Find("MinePortal").gameObject));
EditorUtility.SetDirty(shell.gameObject);
return splitVertices.Count + " vertices, " + splitTriangles.Count / 3 + " triangles";
