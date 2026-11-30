// Unity MCP execute_code method body. Places a wire mesh fence on the terrace west of the foothill cableway station.
// Re-running replaces 02 道路与围栏/铁丝网围栏 with the same layout, regrounded on the current terrain.
var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art Resources/ThirdPartyPacks/Industrial_Harbour/HDRP/Art/Prefabs/SM_Fence_Mesh_2m.prefab");
const float PanelLength = 3.64f; // pivot at one end post, panel runs along local +Z

// The line the user drew in the Scene view, projected onto the terrain and smoothed:
// from the slope behind the station (south) to the foot of the ridge (north).
var route = new[] {
    new Vector2(-2432.1f, -1983.4f), new Vector2(-2436.2f, -1979.2f), new Vector2(-2438.1f, -1973.6f), new Vector2(-2439.4f, -1967.8f),
    new Vector2(-2440.6f, -1962.0f), new Vector2(-2441.8f, -1956.2f), new Vector2(-2443.7f, -1950.6f), new Vector2(-2445.9f, -1945.0f),
    new Vector2(-2448.2f, -1939.5f), new Vector2(-2450.6f, -1934.1f), new Vector2(-2452.4f, -1928.4f), new Vector2(-2453.3f, -1922.6f),
    new Vector2(-2453.8f, -1916.7f), new Vector2(-2454.7f, -1910.8f), new Vector2(-2456.2f, -1905.0f), new Vector2(-2458.3f, -1899.5f),
    new Vector2(-2460.4f, -1893.9f), new Vector2(-2462.7f, -1888.4f), new Vector2(-2464.6f, -1882.8f), new Vector2(-2465.4f, -1876.9f),
    new Vector2(-2466.5f, -1871.1f), new Vector2(-2468.0f, -1865.3f) };

float Ground(Vector2 p)
{
    foreach (var t in Terrain.activeTerrains)
    {
        Vector3 o = t.transform.position, s = t.terrainData.size;
        if (p.x >= o.x && p.x <= o.x + s.x && p.y >= o.z && p.y <= o.z + s.z) return t.SampleHeight(new Vector3(p.x, 0, p.y)) + o.y;
    }
    throw new System.Exception("No terrain under " + p);
}

// Resample the route densely, then step along it so each panel spans exactly one panel length.
var dense = new System.Collections.Generic.List<Vector2>();
for (int i = 0; i < route.Length - 1; i++)
    for (float d = 0, len = Vector2.Distance(route[i], route[i + 1]); d < len; d += 0.05f)
        dense.Add(Vector2.Lerp(route[i], route[i + 1], d / len));
dense.Add(route[route.Length - 1]);

var ends = new System.Collections.Generic.List<Vector2> { dense[0] };
int j = 0;
for (int guard = 0; guard < 1000; guard++)
{
    Vector2 p = ends[ends.Count - 1];
    while (j < dense.Count && Vector2.Distance(p, dense[j]) < PanelLength) j++;
    if (j >= dense.Count)
    {
        // Last panel points at the route end and runs a little past it.
        Vector2 dir = (dense[dense.Count - 1] - p).normalized;
        if (Vector2.Distance(p, dense[dense.Count - 1]) > 0.5f) ends.Add(p + dir * PanelLength);
        break;
    }
    Vector2 a = dense[j - 1], b = dense[j];
    float lo = 0, hi = 1;
    for (int k = 0; k < 20; k++) { float m = (lo + hi) / 2; if (Vector2.Distance(p, Vector2.Lerp(a, b, m)) < PanelLength) lo = m; else hi = m; }
    ends.Add(Vector2.Lerp(a, b, hi));
}
// One more panel straight on, so the north end runs into the foot of the rock face instead of stopping short of it.
ends.Add(ends[ends.Count - 1] + (ends[ends.Count - 1] - ends[ends.Count - 2]).normalized * PanelLength);

var group = GameObject.Find("In-Scene Objects/工厂建筑群/02 道路与围栏").transform;
var old = group.Find("铁丝网围栏");
if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
var root = new GameObject("铁丝网围栏");
Undo.RegisterCreatedObjectUndo(root, "Place station fence");
root.transform.SetParent(group, true);

var report = new System.Text.StringBuilder();
for (int i = 0; i < ends.Count - 1; i++)
{
    Vector2 a = ends[i], b = ends[i + 1];
    // Panels stay upright and step down slopes: the base sits at the lowest ground under the panel, so nothing shows beneath it.
    float baseY = float.MaxValue;
    for (int k = 0; k <= 8; k++) baseY = Mathf.Min(baseY, Ground(Vector2.Lerp(a, b, k / 8f)));
    baseY -= 0.05f;
    var panel = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
    panel.name = "SM_Fence_Mesh_2m_" + (i + 1).ToString("00");
    panel.transform.SetPositionAndRotation(new Vector3(a.x, baseY, a.y), Quaternion.LookRotation(new Vector3(b.x - a.x, 0, b.y - a.y)));
    foreach (var t in panel.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, (StaticEditorFlags)int.MaxValue);
    float buried = 0;
    for (int k = 0; k <= 8; k++) buried = Mathf.Max(buried, Ground(Vector2.Lerp(a, b, k / 8f)) - baseY);
    report.AppendLine(panel.name + " start " + a.ToString("F1") + " base " + baseY.ToString("F2") + " max buried " + buried.ToString("F2"));
}
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
return ends.Count - 1 + " panels\n" + report;
