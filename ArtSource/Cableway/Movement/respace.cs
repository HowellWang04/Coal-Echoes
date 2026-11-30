// Spaces the buckets evenly round the whole loop, about Spacing metres apart, so a player who misses one at the
// foothill platform waits well under half a minute for the next. The bucket at the foothill station's LineA entrance
// (塔架/CablewayTower_02/CoalBucket (1)) is the anchor and does not move; the other buckets keep their parents and
// take the slots nearest to where they hang, and the rest are copies of the anchor under 索道群/吊斗.
// Each bucket stands on the route facing along it, the way CablewayMovementManager.SampleMovement places it.
// Set apply=false for a dry run. Does not save the scene. Run through Unity MCP execute_code.
const bool apply = true;
const float Spacing = 60f;
var dir = "ArtSource/Cableway/Movement/";
var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main Game Scene.unity");
if (!scene.isLoaded || EditorApplication.isPlaying || AnimationMode.InAnimationMode()) throw new System.Exception("Loaded Main scene in edit mode required.");
var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
var parent = all.Single(t => t.name == "索道群");
var manager = parent.GetComponentInChildren<CablewayMovementManager>(true);
var anchor = all.Single(t => t.name == "CoalBucket (1)" && t.parent.name == "CablewayTower_02");
var serialized = new SerializedObject(manager);
var route = serialized.FindProperty("routePoints");
var points = Enumerable.Range(0, route.arraySize).Select(i => manager.transform.TransformPoint(route.GetArrayElementAtIndex(i).vector3Value)).ToArray();
int n = points.Length;
var cumulative = new float[n + 1];
for (int i = 0; i < n; i++) cumulative[i + 1] = cumulative[i] + Vector3.Distance(points[i], points[(i + 1) % n]);
float length = cumulative[n];
Vector3 At(float d) {
    d = Mathf.Repeat(d, length);
    int i = System.Array.BinarySearch(cumulative, d); if (i < 0) i = ~i - 1; i = Mathf.Clamp(i, 0, n - 1);
    return Vector3.Lerp(points[i], points[(i + 1) % n], (d - cumulative[i]) / (cumulative[i + 1] - cumulative[i]));
}
float DistanceOf(Vector3 p) {
    float best = float.PositiveInfinity, d = 0;
    for (int i = 0; i < n; i++) { var seg = points[(i + 1) % n] - points[i]; float t = Mathf.Clamp01(Vector3.Dot(p - points[i], seg) / seg.sqrMagnitude); float s = (p - (points[i] + seg * t)).sqrMagnitude; if (s < best) { best = s; d = cumulative[i] + t * (cumulative[i + 1] - cumulative[i]); } }
    return d;
}
Quaternion Facing(float d) { var dir_ = At(d + .25f) - At(d - .25f); dir_.y = 0; return Quaternion.LookRotation(dir_, Vector3.up); }

int count = Mathf.RoundToInt(length / Spacing);
float step = length / count;
float d0 = DistanceOf(anchor.position);
var slots = Enumerable.Range(0, count).Select(k => Mathf.Repeat(d0 + k * step, length)).ToArray();
// Existing buckets take the free slot nearest along the loop to where they hang now, closest pairs first.
float LoopGap(float a, float b) { float g = Mathf.Abs(a - b); return Mathf.Min(g, length - g); }
var existing = manager.Buckets.Where(b => b != anchor).ToList();
var taken = new Transform[count]; taken[0] = anchor;
var dist = existing.ToDictionary(b => b, b => DistanceOf(b.position));
var pairs = existing.SelectMany(b => Enumerable.Range(1, count - 1).Select(k => (b, k, gap: LoopGap(dist[b], slots[k])))).OrderBy(p => p.gap).ToList();
var placed = new HashSet<Transform>();
foreach (var (b, k, gap) in pairs) { if (placed.Contains(b) || taken[k] != null) continue; taken[k] = b; placed.Add(b); }
var report = new List<object>();
if (apply) { Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Space cableway buckets evenly"); }
Transform group = parent.Find("吊斗");
if (apply && group == null) { group = new GameObject("吊斗").transform; group.SetParent(parent, false); Undo.RegisterCreatedObjectUndo(group.gameObject, "Create bucket group"); }
int added = 0;
for (int k = 1; k < count; k++) {
    var pos = At(slots[k]); var rot = Facing(slots[k]);
    var b = taken[k];
    string what = b != null ? "moved" : "added";
    if (apply) {
        if (b == null) {
            b = UnityEngine.Object.Instantiate(anchor.gameObject, group).transform;
            b.name = $"CoalBucket_{++added:00}";
            Undo.RegisterCreatedObjectUndo(b.gameObject, "Add bucket");
            taken[k] = b;
        } else Undo.RecordObject(b, "Respace bucket");
        b.SetPositionAndRotation(pos, rot);
        if (PrefabUtility.IsPartOfPrefabInstance(b)) PrefabUtility.RecordPrefabInstancePropertyModifications(b);
    }
    report.Add(new { slot = k, distance = slots[k], what, path = b != null ? AnimationUtility.CalculateTransformPath(b, null) : null, position = new[] { pos.x, pos.y, pos.z } });
}
if (apply) {
    var bindings = serialized.FindProperty("buckets");
    bindings.arraySize = count;
    for (int k = 0; k < count; k++) bindings.GetArrayElementAtIndex(k).objectReferenceValue = taken[k];
    serialized.ApplyModifiedProperties();
    if (!manager.PrepareMovement()) throw new System.Exception("Route preparation failed.");
    EditorUtility.SetDirty(manager); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
}
var result = new { applied = apply, routeLength = length, buckets = count, spacing = step, secondsApart = step / manager.Speed, anchor = AnimationUtility.CalculateTransformPath(anchor, null), anchorDistance = d0, slots = report };
System.IO.File.WriteAllText(dir + "respace.json", Newtonsoft.Json.JsonConvert.SerializeObject(result, Newtonsoft.Json.Formatting.Indented));
return Newtonsoft.Json.JsonConvert.SerializeObject(new { result.applied, result.routeLength, result.buckets, result.spacing, result.secondsApart, result.anchorDistance, moved = report.Count(r => r.ToString().Contains("moved")) });
