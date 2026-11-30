// Carries the bucket mesh once round the whole route and reports everything its surface runs into or passes close to.
// Run through Unity MCP execute_code in edit mode. Temporary MeshColliders go on every rendered mesh near the route
// except the buckets and the ropes and are removed at the end; the scene is not saved.
// The bucket surface is sampled every 4 cm and moved in 4 cm steps with the yaw CablewayMovementManager gives it.
// "cuts" are surfaces crossed by a sample point (4 mm tolerance), "near" are surfaces within 3 cm that are not cut.
// Each line reads: object | bucket part | uphill or downhill half of the loop | route distance | sample count |
// where on the bucket, in bucket space (+x outer side, y up from the rope centre, +z direction of travel).
// Writes bucket_sweep.json next to this file.
var outPath = System.IO.Path.GetFullPath("ArtSource/Cableway/HangerClearance/bucket_sweep.json");
const float step = 0.04f, spacing = 0.04f, cutRadius = 0.004f, nearRadius = 0.03f, cell = 0.3f;

var cw = UnityEngine.Object.FindFirstObjectByType<CablewayMovementManager>();
var so = new UnityEditor.SerializedObject(cw); var rp = so.FindProperty("routePoints");
int n = rp.arraySize;
var w = new Vector3[n]; for (int i = 0; i < n; i++) w[i] = cw.transform.TransformPoint(rp.GetArrayElementAtIndex(i).vector3Value);
var cum = new float[n + 1]; for (int i = 0; i < n; i++) cum[i + 1] = cum[i] + Vector3.Distance(w[i], w[(i + 1) % n]);
float L = cum[n];
System.Func<float, Vector3> At = d => { d = Mathf.Repeat(d, L); int idx = System.Array.BinarySearch(cum, d); if (idx < 0) idx = ~idx - 1; if (idx >= n) idx = n - 1; float t = (d - cum[idx]) / (cum[idx + 1] - cum[idx]); return Vector3.Lerp(w[idx], w[(idx + 1) % n], t); };
System.Func<float, Quaternion> Rot = d => { var dir = At(d + 0.25f) - At(d - 0.25f); dir.y = 0; return Quaternion.LookRotation(dir, Vector3.up); };

// Bucket surface samples in bucket space, grouped into cells so that most of them can be skipped per step.
var bucketSet = new System.Collections.Generic.HashSet<Transform>(cw.Buckets);
var mesh = cw.Buckets[0].GetComponent<MeshFilter>().sharedMesh;
var mv = mesh.vertices; var mt = mesh.triangles;
var seen = new System.Collections.Generic.HashSet<Vector3Int>();
var cells = new System.Collections.Generic.Dictionary<Vector3Int, System.Collections.Generic.List<Vector3>>();
for (int t = 0; t < mt.Length; t += 3)
{
    Vector3 a = mv[mt[t]], b = mv[mt[t + 1]], c = mv[mt[t + 2]];
    int div = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max((b - a).magnitude, (c - a).magnitude, (c - b).magnitude) / spacing));
    for (int i = 0; i <= div; i++) for (int j = 0; j <= div - i; j++)
    {
        var p = a + (b - a) * ((float)i / div) + (c - a) * ((float)j / div);
        if (!seen.Add(Vector3Int.RoundToInt(p * 100f))) continue;
        var key = Vector3Int.FloorToInt(p / cell);
        if (!cells.TryGetValue(key, out var list)) cells[key] = list = new System.Collections.Generic.List<Vector3>();
        list.Add(p);
    }
}
// Bucket space: +x is the outer side, y is up from the rope centre, +z is the direction of travel.
System.Func<Vector3, string> Part = p =>
    p.y >= -0.10f ? "grip" :
    p.y < -1.60f ? "trough" :
    p.y < -1.40f ? "yoke" :
    p.x >= 0.15f ? (p.y > -0.48f && p.y < -0.29f && p.x < 0.355f ? "carriage wheels" : "hanger outer leg") : "hanger return and struts";

// Everything rendered within reach of the route gets a temporary MeshCollider.
var corridor = new System.Collections.Generic.List<Bounds>();
for (int i = 0; i < n; i += 20)
{
    var bb = new Bounds(w[i], Vector3.zero);
    for (int k = 1; k <= 20; k++) bb.Encapsulate(w[(i + k) % n]);
    bb.min -= new Vector3(1.2f, 2.9f, 1.2f); bb.max += new Vector3(1.2f, 0.4f, 1.2f);
    corridor.Add(bb);
}
var temp = new System.Collections.Generic.List<MeshCollider>();
var names = new System.Collections.Generic.Dictionary<Collider, string>();
System.Func<Collider, string> Name = c =>
{
    if (names.TryGetValue(c, out var s)) return s;
    var tr = c.transform; s = tr.name;
    for (int k = 0; k < 2 && tr.parent != null; k++) { tr = tr.parent; s = tr.name + "/" + s; }
    return names[c] = s;
};
var sb = new System.Text.StringBuilder();
var cuts = new System.Collections.Generic.SortedDictionary<string, (float from, float to, int count, Vector3 min, Vector3 max)>();
var nears = new System.Collections.Generic.SortedDictionary<string, (float from, float to, int count, Vector3 min, Vector3 max)>();
int fineSteps = 0, samples = 0;
try
{
    foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
    {
        if (mf.sharedMesh == null || mf.sharedMesh.name.StartsWith("Cable_")) continue;
        var r = mf.GetComponent<MeshRenderer>(); if (r == null || !r.enabled) continue;
        bool isBucket = false; for (var tr = mf.transform; tr != null; tr = tr.parent) if (bucketSet.Contains(tr)) { isBucket = true; break; }
        if (isBucket) continue;
        bool close = false; foreach (var bb in corridor) if (bb.Intersects(r.bounds)) { close = true; break; }
        if (!close) continue;
        var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; temp.Add(mc);
    }
    Physics.SyncTransforms();
    foreach (var list in cells.Values) samples += list.Count;

    var buffer = new Collider[32];
    var prevPos = At(-step); var prevRot = Rot(-step);
    for (float d = 0f; d < L; d += step)
    {
        var pos = At(d); var rot = Rot(d);
        if (Physics.CheckBox(pos + rot * new Vector3(0f, -1.236f, 0f), new Vector3(0.69f, 1.48f, 0.94f), rot, ~0, QueryTriggerInteraction.Ignore))
        {
            fineSteps++;
            foreach (var kv in cells)
            {
                var centre = ((Vector3)kv.Key + Vector3.one * 0.5f) * cell;
                if (!Physics.CheckBox(pos + rot * centre, Vector3.one * (cell * 0.5f + nearRadius + step), rot, ~0, QueryTriggerInteraction.Ignore)) continue;
                foreach (var p in kv.Value)
                {
                    var p1 = pos + rot * p;
                    int found = Physics.OverlapSphereNonAlloc(p1, nearRadius, buffer, ~0, QueryTriggerInteraction.Ignore);
                    if (found == 0) continue;
                    var p0 = prevPos + prevRot * p; var move = p1 - p0;
                    var cutNow = new System.Collections.Generic.HashSet<Collider>(Physics.OverlapSphere(p1, cutRadius, ~0, QueryTriggerInteraction.Ignore));
                    foreach (var h in Physics.SphereCastAll(p0, cutRadius, move.normalized, move.magnitude, ~0, QueryTriggerInteraction.Ignore)) cutNow.Add(h.collider);
                    string where = " | " + Part(p) + (d < L * 0.5f ? " | up" : " | down");
                    for (int k = 0; k < found; k++)
                    {
                        var target = cutNow.Contains(buffer[k]) ? cuts : nears;
                        string key = Name(buffer[k]) + where;
                        target[key] = target.TryGetValue(key, out var e) ? (e.from, d, e.count + 1, Vector3.Min(e.min, p), Vector3.Max(e.max, p)) : (d, d, 1, p, p);
                    }
                    foreach (var c in cutNow)
                    {
                        string key = Name(c) + where;
                        if (!cuts.ContainsKey(key)) cuts[key] = (d, d, 1, p, p);
                    }
                }
            }
        }
        prevPos = pos; prevRot = rot;
    }
}
finally
{
    foreach (var mc in temp) if (mc != null) UnityEngine.Object.DestroyImmediate(mc);
}
sb.AppendLine("{");
sb.AppendLine($"  \"routeLength\": {L:F1}, \"bucketSamples\": {samples}, \"meshColliders\": {temp.Count}, \"stepsNearSomething\": {fineSteps},");
sb.AppendLine("  \"cuts\": [");
var lines = new System.Collections.Generic.List<string>();
foreach (var kv in cuts) lines.Add($"    \"{kv.Key} | {kv.Value.from:F1}-{kv.Value.to:F1} m | {kv.Value.count} | x {kv.Value.min.x:F2}..{kv.Value.max.x:F2} y {kv.Value.min.y:F2}..{kv.Value.max.y:F2} z {kv.Value.min.z:F2}..{kv.Value.max.z:F2}\"");
sb.AppendLine(string.Join(",\n", lines));
sb.AppendLine("  ],");
sb.AppendLine("  \"near\": [");
lines.Clear();
foreach (var kv in nears) if (!cuts.ContainsKey(kv.Key)) lines.Add($"    \"{kv.Key} | {kv.Value.from:F1}-{kv.Value.to:F1} m | {kv.Value.count} | x {kv.Value.min.x:F2}..{kv.Value.max.x:F2} y {kv.Value.min.y:F2}..{kv.Value.max.y:F2} z {kv.Value.min.z:F2}..{kv.Value.max.z:F2}\"");
sb.AppendLine(string.Join(",\n", lines));
sb.AppendLine("  ]");
sb.AppendLine("}");
System.IO.File.WriteAllText(outPath, sb.ToString());
return sb.ToString();
