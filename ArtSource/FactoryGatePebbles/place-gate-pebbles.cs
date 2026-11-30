// Unity MCP execute_code method body. Scatters RockyDesert pebbles and small stones on the ground outside the factory gate.
// Re-running replaces the children of 工厂大门/门口碎石 with the same deterministic layout. Run after the gate grass scripts,
// because stones gather around the grass clumps.
var rng = new System.Random(20261106);
float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

string folder = "Assets/Art Resources/ThirdPartyPacks/RockyDesert/Prefabs/";
var pebble = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Pebbles/Pebble_Desert_02.prefab");
var rocks = new[] { "Rock_Desert_01", "Rock_Desert_02", "Rock_Desert_03", "Rock_Desert_04" }
    .Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Rocks/" + n + ".prefab")).ToArray();
// The rocks never cull in the pack. Every piece culls once it is about 2 px tall at 1080p.
const float CullHeight = 0.0025f;

// Same wall frame as the gate grass: a runs along the wall, s is the outward distance.
var gate = new Vector2(-2232.48f, -1727.19f);
var along = new Vector2(0.68f, -0.733f).normalized;
var outward = new Vector2(along.y * -1f, along.x);
if (Vector2.Dot(outward, new Vector2(-2218.8f, -1721.3f) - gate) < 0) outward = -outward;
Vector2 Frame(float a, float s) => gate + along * a + outward * s;

System.Collections.Generic.List<Vector2> Sample(string name)
{
    var sc = GameObject.Find(name).GetComponent<UnityEngine.Splines.SplineContainer>();
    float len = sc.CalculateLength();
    var pts = new System.Collections.Generic.List<Vector2>();
    for (float d = 0; d <= len; d += 1f) { Vector3 p = sc.EvaluatePosition(d / len); pts.Add(new Vector2(p.x, p.z)); }
    return pts;
}
var laneA = Sample("厂门连接路向内");
var laneB = Sample("厂门连接路向外");
var midline = laneA.Select(p => (p + laneB.OrderBy(q => (q - p).sqrMagnitude).First()) * 0.5f).ToList();
float Dist(System.Collections.Generic.List<Vector2> pts, Vector2 p) => Mathf.Sqrt(pts.Min(q => (q - p).sqrMagnitude));

var root = GameObject.Find("工厂大门").transform;
var grass = new[] { "门口干草", "门口补草" }.SelectMany(n => root.Find(n).Cast<Transform>())
    .Select(t => new Vector2(t.position.x, t.position.z)).ToList();
var guard = GameObject.Find("Guard Post").transform;
var guardBounds = new Bounds(guard.position, Vector3.zero);
foreach (var r in guard.GetComponentsInChildren<Renderer>()) guardBounds.Encapsulate(r.bounds);

var bike = GameObject.Find("摩托车").GetComponentInChildren<Renderer>().bounds.center;
var start = GameObject.Find("Player").transform.position;
var keepClear = new[]
{
    (new Vector2(bike.x, bike.z), 1.7f),       // motorcycle, read from the scene because it has been moved before
    (new Vector2(start.x, start.z), 0.8f),     // player start
};

// How likely a stone is at p, 0 where nothing goes.
float Density(Vector2 p)
{
    float a = Vector2.Dot(p - gate, along), s = Vector2.Dot(p - gate, outward);
    if (s < 0.25f || s > 26f || Mathf.Abs(a) > 34f) return 0;      // outside the gate only
    if (Mathf.Abs(a) < 3.6f && s < 0.9f) return 0;                  // gate threshold
    var g3 = new Vector3(p.x, guardBounds.center.y, p.y);
    if (guardBounds.Contains(g3)) return 0;
    foreach (var (c, r) in keepClear) if ((p - c).magnitude < r) return 0;
    float d = 0.35f + 0.9f * Mathf.PerlinNoise(p.x * 0.18f + 31.7f, p.y * 0.18f + 12.3f);   // patches
    if (s < 2.2f) d *= 1.8f;                                         // debris along the wall footing
    float road = Dist(midline, p);
    if (road > 1.6f && road < 4.6f) d *= 0.35f;                      // wheel tracks stay clearer
    else if (road > 4.6f && road < 7f) d *= 1.5f;                    // pushed out to the road shoulder
    float g = grass.Min(q => (q - p).sqrMagnitude);
    if (g < 1.2f * 1.2f) d *= 1.7f;                                  // caught around the grass clumps
    return d;
}

var parent = root.Find("门口碎石");
if (parent != null) Undo.DestroyObjectImmediate(parent.gameObject);
parent = new GameObject("门口碎石").transform;
parent.SetParent(root, false);
Undo.RegisterCreatedObjectUndo(parent.gameObject, "Place gate pebbles");

var colliders = Terrain.activeTerrains.Select(t => t.GetComponent<TerrainCollider>()).ToArray();
var placed = new System.Collections.Generic.List<(Vector2 p, float r)>();
int pebbles = 0, stones = 0, large = 0;

void Place(Vector2 p, GameObject prefab, float worldSize, float sink, bool tumble, float[] lods)
{
    float radius = worldSize * 0.5f;
    if (placed.Any(q => (q.p - p).magnitude < q.r + radius)) return;
    RaycastHit hit = default; bool grounded = false;
    var ray = new Ray(new Vector3(p.x, 0, p.y), Vector3.down);
    foreach (var c in colliders) if (c.Raycast(ray, out hit, 2000f)) { grounded = true; break; }
    if (!grounded) return;
    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
    var lod = go.GetComponent<LODGroup>();
    float scale = worldSize / lod.size;
    var rot = tumble ? UnityEngine.Random.rotationUniform
        : Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(Rand(-12f, 12f), Rand(0f, 360f), Rand(-12f, 12f));
    go.transform.SetPositionAndRotation(hit.point, rot);
    go.transform.localScale = new Vector3(scale * Rand(0.85f, 1.15f), scale * Rand(0.6f, 1f), scale * Rand(0.85f, 1.15f));
    // Seat the piece on the ground, partly buried.
    var b = go.GetComponentInChildren<Renderer>().bounds;
    foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
    go.transform.position += Vector3.up * (hit.point.y - b.min.y - sink * b.size.y);
    foreach (var mc in go.GetComponentsInChildren<MeshCollider>()) UnityEngine.Object.DestroyImmediate(mc);   // ankle-high stones should not trip the player
    var levels = lod.GetLODs();
    for (int i = 0; i < levels.Length; i++) levels[i].screenRelativeTransitionHeight = lods[i];
    lod.SetLODs(levels);
    placed.Add((p, radius));
}

UnityEngine.Random.InitState(20261106);
var pebbleLods = new[] { 0.06f, 0.03f, 0.01f, CullHeight };
var rockLods = new[] { 0.46f, 0.25f, 0.13f, CullHeight };
for (float a = -34f; a <= 34f; a += 0.45f)
    for (float s = 0.25f; s <= 26f; s += 0.45f)
    {
        var p = Frame(a + Rand(-0.22f, 0.22f), s + Rand(-0.22f, 0.22f));
        float d = Density(p);
        if (d <= 0) continue;
        double roll = rng.NextDouble();
        if (roll < 0.17 * d) { Place(p, pebble, Rand(0.06f, 0.16f), Rand(0.15f, 0.35f), true, pebbleLods); pebbles++; }
        else if (roll < 0.215 * d) { Place(p, rocks[rng.Next(rocks.Length)], Rand(0.14f, 0.3f), Rand(0.3f, 0.5f), false, rockLods); stones++; }
        else if (roll < 0.219 * d && Dist(midline, p) > 4.6f) { Place(p, rocks[rng.Next(rocks.Length)], Rand(0.35f, 0.6f), Rand(0.4f, 0.55f), false, rockLods); large++; }
    }
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
return $"pebbles {pebbles} stones {stones} large {large} placed {parent.childCount}";
