// Moves the existing summit station (shells, roller frames, return terminal) to the site in site_plan.json and
// rebuilds StationFoundation.asset in place for the new ground: same 15 x 15.5 m level top, skirt following the
// terrain and sunk 0.4 m, as in ../place_station.cs. The terrain is left untouched. Does not save the scene.
// Run through Unity MCP execute_code after backup.cs and plan_site.cs.
var dir = "ArtSource/Cableway/SummitStation/MoveToTower09/";
var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main Game Scene.unity");
if (!scene.isLoaded || EditorApplication.isPlaying) throw new System.Exception("Main scene must be in edit mode.");
if (!System.IO.File.Exists(dir + "Before/Main Game Scene.live.unity")) throw new System.Exception("Backup is required.");
var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
if (!all.Any(t => t.name == "CablewayTower_09")) throw new System.Exception("Tower 09 already replaced.");
var plan = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(dir + "site_plan.json"));
Vector3 V(Newtonsoft.Json.Linq.JToken p) => new Vector3((float)p[0], (float)p[1], (float)p[2]);
var root = all.Single(t => t.name == "CablewaySummitStation");
var terrains = Terrain.activeTerrains.Where(t => AssetDatabase.GetAssetPath(t.terrainData).EndsWith("_Main.asset")).ToArray();
float Ground(Vector3 p) { var t = terrains.First(t => p.x >= t.transform.position.x && p.x <= t.transform.position.x + t.terrainData.size.x && p.z >= t.transform.position.z && p.z <= t.transform.position.z + t.terrainData.size.z); return t.SampleHeight(p) + t.transform.position.y; }
Undo.IncrementCurrentGroup();
Undo.SetCurrentGroupName("Move summit cableway station to Tower 09");
Undo.RecordObject(root, "Move summit cableway station to Tower 09");
root.position = V(plan["origin"]);
root.rotation = Quaternion.Euler(0, (float)plan["yaw"], 0);
var pad = root.Find("StationFoundation");
var mesh = pad.GetComponent<MeshFilter>().sharedMesh;
float x0 = -8f, x1 = 7f, z0 = -3.5f, z1 = 12f, top = -.03f;
var perimeter = new List<Vector3>();
for (int i = 0; i < 15; i++) perimeter.Add(new Vector3(x0 + i, top, z0));
for (int i = 0; i < 16; i++) perimeter.Add(new Vector3(x1, top, Mathf.Lerp(z0, z1, i / 16f)));
for (int i = 0; i < 15; i++) perimeter.Add(new Vector3(x1 - i, top, z1));
for (int i = 0; i < 16; i++) perimeter.Add(new Vector3(x0, top, Mathf.Lerp(z1, z0, i / 16f)));
var vertices = new List<Vector3>();
var uv = new List<Vector2>();
var triangles = new List<int>();
void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud) {
    int k = vertices.Count; vertices.AddRange(new[] { a, b, c, d }); uv.AddRange(new[] { ua, ub, uc, ud });
    triangles.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
}
Quad(new Vector3(x0, top, z0), new Vector3(x0, top, z1), new Vector3(x1, top, z1), new Vector3(x1, top, z0), new Vector2(0, 0), new Vector2(0, (z1 - z0) / 3), new Vector2((x1 - x0) / 3, (z1 - z0) / 3), new Vector2((x1 - x0) / 3, 0));
float distance = 0, maxSkirt = 0;
for (int i = 0; i < perimeter.Count; i++) {
    var a = perimeter[i]; var b = perimeter[(i + 1) % perimeter.Count];
    var lowA = a; var lowB = b;
    lowA.y = Ground(root.TransformPoint(a)) - root.position.y - .4f;
    lowB.y = Ground(root.TransformPoint(b)) - root.position.y - .4f;
    if (lowA.y >= top) throw new System.Exception("Ground rises above the foundation top at " + a);
    maxSkirt = Mathf.Max(maxSkirt, top - lowA.y);
    float next = distance + Vector3.Distance(a, b);
    Quad(a, b, lowB, lowA, new Vector2(distance / 3, 0), new Vector2(next / 3, 0), new Vector2(next / 3, (top - lowB.y) / 3), new Vector2(distance / 3, (top - lowA.y) / 3));
    distance = next;
}
Undo.RegisterCompleteObjectUndo(mesh, "Rebuild summit station foundation");
mesh.Clear(); mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
EditorUtility.SetDirty(mesh); AssetDatabase.SaveAssetIfDirty(mesh);
var collider = pad.GetComponent<MeshCollider>();
Undo.RecordObject(collider, "Refresh summit station foundation collider");
collider.sharedMesh = null; collider.sharedMesh = mesh;
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
return new { root = AnimationUtility.CalculateTransformPath(root, null), position = root.position, yaw = root.eulerAngles.y, foundation = AssetDatabase.GetAssetPath(mesh), vertices = mesh.vertexCount, maxSkirt };
