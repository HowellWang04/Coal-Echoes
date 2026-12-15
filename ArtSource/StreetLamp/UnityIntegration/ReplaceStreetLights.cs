// Method body executed through Unity MCP execute_code. Swaps every Industrial Harbour SM_StreetLight under
// 07 标识与路灯/路灯 for StreetLamp.prefab at the same position and heading (the old double arms ran along local Z,
// the new lamp hangs towards local +Z and its crossarm runs along Z, so the line wires run along X, the road), then strings the line
// wires between consecutive poles along the main road into one mesh, StreetLamp_Lines.asset, on the 电线 object.
// Re-running only rebuilds the wires. Does not save the scene.
const string Folder = "Assets/Art Resources/Environment/StreetLamp";
if (EditorApplication.isPlaying) return "Exit Play Mode first.";
var log = new System.Collections.Generic.List<string>();
Transform group = GameObject.Find("In-Scene Objects/工厂建筑群/07 标识与路灯/路灯").transform;
var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/StreetLamp.prefab");

// The poles stand between the two lanes. These three are turned round so every lamp on the main road hangs over
// the outbound lane (工厂道路向外), and number 21 hangs away from the wall it stands against.
var turnRound = new[] { "StreetLamp3", "StreetLamp13", "StreetLamp21" };
foreach (Transform old in group.Cast<Transform>().ToList())
{
    if (!old.name.StartsWith("SM_StreetLight")) continue;
    var lamp = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
    lamp.name = "StreetLamp" + old.name.Substring("SM_StreetLight".Length);
    lamp.transform.SetPositionAndRotation(old.position, old.rotation);
    if (turnRound.Contains(lamp.name)) lamp.transform.rotation = Quaternion.Euler(0, 180, 0) * old.rotation;
    lamp.transform.SetSiblingIndex(old.GetSiblingIndex());
    Undo.RegisterCreatedObjectUndo(lamp, "Replace street lights");
    Undo.DestroyObjectImmediate(old.gameObject);
    log.Add("replaced " + lamp.name + " at " + lamp.transform.position.ToString("F2"));
}

// Line wires: four conductors over the insulator tops, sagging about 1.3 percent of the span.
string[] chain = { "StreetLamp3", "StreetLamp6", "StreetLamp9", "StreetLamp11", "StreetLamp13", "StreetLamp15", "StreetLamp16" };
Vector3[] neck = { new Vector3(-.1468f, 8.1465f, -.66f), new Vector3(-.1468f, 8.1465f, -.24f), new Vector3(-.1468f, 8.1465f, .24f), new Vector3(-.1468f, 8.1465f, .66f) };  // insulator tops, verification.json
const float Radius = .0055f; const int Sides = 6;
var holder = group.Find("电线");
if (holder == null)
{
    holder = new GameObject("电线").transform;
    holder.SetParent(group, false);
    Undo.RegisterCreatedObjectUndo(holder.gameObject, "Street lamp wires");
}
holder.position = group.Find(chain[0]).position; holder.rotation = Quaternion.identity;
var verts = new System.Collections.Generic.List<Vector3>(); var tris = new System.Collections.Generic.List<int>();
var uvs = new System.Collections.Generic.List<Vector2>();
var rng = new System.Random(7);
for (int s = 0; s + 1 < chain.Length; s++)
{
    Transform a = group.Find(chain[s]), b = group.Find(chain[s + 1]);
    Vector3 dir = b.position - a.position; dir.y = 0; dir.Normalize();
    Vector3 side = Vector3.Cross(Vector3.up, dir);
    var pa = neck.Select(n => a.TransformPoint(n)).OrderBy(p => Vector3.Dot(p, side)).ToArray();
    var pb = neck.Select(n => b.TransformPoint(n)).OrderBy(p => Vector3.Dot(p, side)).ToArray();
    for (int w = 0; w < 4; w++)
    {
        Vector3 p0 = pa[w], p1 = pb[w];
        float length = Vector3.Distance(p0, p1);
        float sag = length * (.012f + .003f * (float)rng.NextDouble());
        if (Physics.Linecast(p0 + (p1 - p0).normalized * .3f, p1 - (p1 - p0).normalized * .3f, out RaycastHit hit))
            log.Add("span " + chain[s] + "-" + chain[s + 1] + " wire " + w + " hits " + hit.collider.name);
        int segments = Mathf.CeilToInt(length / .6f);
        int start = verts.Count;
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            Vector3 c = Vector3.Lerp(p0, p1, t) + Vector3.down * 4 * sag * t * (1 - t);
            Vector3 tangent = (p1 - p0) + Vector3.down * 4 * sag * (1 - 2 * t);
            Vector3 n = Vector3.Cross(tangent, side).normalized, bn = Vector3.Cross(tangent.normalized, n);
            for (int k = 0; k < Sides; k++)
            {
                float ang = Mathf.PI * 2 * k / Sides;
                verts.Add(holder.InverseTransformPoint(c + (n * Mathf.Cos(ang) + bn * Mathf.Sin(ang)) * Radius));
                uvs.Add(new Vector2(k / (float)Sides, t * length));
            }
        }
        for (int i = 0; i < segments; i++)
            for (int k = 0; k < Sides; k++)
            {
                int q = start + i * Sides, k1 = (k + 1) % Sides;
                tris.AddRange(new[] { q + k, q + Sides + k, q + Sides + k1, q + k, q + Sides + k1, q + k1 });
            }
    }
    log.Add("span " + chain[s] + "-" + chain[s + 1] + " " + Vector3.Distance(a.position, b.position).ToString("F1") + " m");
}
string meshPath = Folder + "/Models/StreetLamp_Lines.asset";
var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
if (mesh == null) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, meshPath); }
mesh.Clear(); mesh.name = "StreetLamp_Lines";
mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
EditorUtility.SetDirty(mesh); AssetDatabase.SaveAssets();
var mf = holder.GetComponent<MeshFilter>();
if (mf == null) mf = Undo.AddComponent<MeshFilter>(holder.gameObject);
var mr = holder.GetComponent<MeshRenderer>();
if (mr == null) mr = Undo.AddComponent<MeshRenderer>(holder.gameObject);
mf.sharedMesh = mesh;
mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/StreetLamp_Wire.mat");
GameObjectUtility.SetStaticEditorFlags(holder.gameObject, (StaticEditorFlags)~0);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(group.gameObject.scene);
log.Add("wire triangles " + tris.Count / 3);
return string.Join("\n", log);
