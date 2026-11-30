// Unity MCP execute_code method body. Plants needlegrass tussocks on the open ground outside the factory gate.
// Re-running replaces the children of 工厂大门/门口芨芨草 with the same deterministic layout. Run after the gate grass scripts.
var rng = new System.Random(20261107);
float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);
float Gauss() => (float)(System.Math.Sqrt(-2 * System.Math.Log(1 - rng.NextDouble())) * System.Math.Cos(2 * System.Math.PI * rng.NextDouble()));

string dir = "Assets/Art Resources/Environment/NeedleGrass/";
var prefabs = new[] { 1, 2, 3 }.Select(i => AssetDatabase.LoadAssetAtPath<GameObject>(dir + $"NeedleGrass_{i:00}.prefab")).ToArray();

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
guardBounds.Expand(new Vector3(2.4f, 0, 2.4f));

var bikeBounds = GameObject.Find("摩托车").GetComponentInChildren<Renderer>().bounds;   // read from the scene, it has been moved before
var start = GameObject.Find("Player").transform.position;
var keepClear = new System.Collections.Generic.List<(Vector2, float)>
{
    (new Vector2(bikeBounds.center.x, bikeBounds.center.z), 2.6f),   // motorcycle
    (new Vector2(start.x, start.z), 2.2f),                            // player start
    (new Vector2(-2217.42f, -1727.29f), 3f),                          // portfolio cover camera
};
// From the cover camera (../Portfolio/GateCover/render_gate_cover.cs) no tussock may cover the motorcycle.
var coverPos = new Vector3(-2217.4230f, -430.2911f, -1727.2940f);
var coverRot = Quaternion.Euler(-13f, 260.7396f, 0f);
var coverProj = Matrix4x4.Perspective(41.16f, 3300f / 900f, 0.05f, 500f) * Matrix4x4.TRS(coverPos, coverRot, new Vector3(1, 1, -1)).inverse;
Rect ScreenRect(Bounds b)
{
    var min = new Vector2(float.MaxValue, float.MaxValue); var max = -min;
    for (int i = 0; i < 8; i++)
    {
        var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
        var h = coverProj * new Vector4(c.x, c.y, c.z, 1);
        if (h.w <= 0) return Rect.zero;                              // behind the camera
        var v = new Vector2(h.x / h.w, h.y / h.w);
        min = Vector2.Min(min, v); max = Vector2.Max(max, v);
    }
    return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
}
var bikeRect = ScreenRect(bikeBounds);
float coverRange = Vector3.Distance(coverPos, bikeBounds.center);
foreach (var n in new[] { "CoalQualityTechnician_Poster_Decal", "CoalWashWorker_Poster_Decal" })
{
    var t = GameObject.Find(n).transform.position;
    keepClear.Add((new Vector2(t.x, t.z), 3.2f));                   // keep the posters in view
}

bool Allowed(Vector2 p)
{
    float a = Vector2.Dot(p - gate, along), s = Vector2.Dot(p - gate, outward);
    if (s < 0.8f || s > 28f || Mathf.Abs(a) > 36f) return false;
    if (Mathf.Abs(a) < 6f && s < 9f) return false;                  // gate opening and the approach to it
    if (guardBounds.Contains(new Vector3(p.x, guardBounds.center.y, p.y))) return false;
    foreach (var (c, r) in keepClear) if ((p - c).magnitude < r) return false;
    if (Dist(midline, p) < 6.2f) return false;                      // off the road and its shoulder
    if (grass.Any(q => (q - p).sqrMagnitude < 0.8f * 0.8f)) return false;
    var ground = new Vector3(p.x, bikeBounds.min.y, p.y);
    if (Vector3.Distance(coverPos, ground) < coverRange + 1f
        && ScreenRect(new Bounds(ground + Vector3.up * 0.9f, new Vector3(2.2f, 1.8f, 2.2f))).Overlaps(bikeRect)) return false;
    return true;
}

// Clumps grow in loose patches; a few stand alone along the wall.
var seeds = new System.Collections.Generic.List<(Vector2 p, int n)>();
for (int i = 0; i < 90; i++) seeds.Add((Frame(Rand(-36f, 36f), Rand(5f, 28f)), rng.Next(1, 4)));
for (int i = 0; i < 34; i++) seeds.Add((Frame((rng.NextDouble() < 0.5 ? -1 : 1) * Rand(7f, 34f), Rand(0.9f, 2.6f)), rng.Next(1, 3)));
// Along the road shoulders, where the player looks down the road.
for (int i = 1; i < midline.Count - 1; i += 2)
{
    var m = midline[i];
    float s = Vector2.Dot(m - gate, outward);
    if (s < 9f || s > 28f || rng.NextDouble() > 0.6) continue;
    var tangent = (midline[i + 1] - midline[i - 1]).normalized;
    seeds.Add((m + new Vector2(-tangent.y, tangent.x) * (rng.NextDouble() < 0.5 ? -1 : 1) * Rand(6.6f, 9.5f), rng.Next(1, 3)));
}

var parent = root.Find("门口芨芨草");
if (parent != null) Undo.DestroyObjectImmediate(parent.gameObject);
parent = new GameObject("门口芨芨草").transform;
parent.SetParent(root, false);
Undo.RegisterCreatedObjectUndo(parent.gameObject, "Place gate needlegrass");

var colliders = Terrain.activeTerrains.Select(t => t.GetComponent<TerrainCollider>()).ToArray();
var placed = new System.Collections.Generic.List<Vector2>();
foreach (var seed in seeds)
    for (int k = 0; k < seed.n; k++)
    {
        var p = seed.p + (k == 0 ? Vector2.zero : new Vector2(Gauss(), Gauss()) * 0.9f);
        if (!Allowed(p) || placed.Any(q => (q - p).sqrMagnitude < 1.1f * 1.1f)) continue;
        RaycastHit hit = default; bool grounded = false;
        var ray = new Ray(new Vector3(p.x, 0, p.y), Vector3.down);
        foreach (var c in colliders) if (c.Raycast(ray, out hit, 2000f)) { grounded = true; break; }
        if (!grounded) continue;
        float scale = Rand(0.8f, 1.2f);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[rng.Next(prefabs.Length)], parent);
        var up = Vector3.Slerp(Vector3.up, hit.normal, 0.5f);
        go.transform.SetPositionAndRotation(hit.point,
            Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(Rand(-4f, 4f), Rand(0f, 360f), Rand(-4f, 4f)));
        go.transform.localScale = new Vector3(scale, scale * Rand(0.9f, 1.1f), scale);
        placed.Add(p);
    }
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
return "tussocks " + placed.Count;
