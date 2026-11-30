// Checks whether the two roller frames and the two return terminals stand inside other scene models.
// Run through Unity MCP execute_code in edit mode. Temporary MeshColliders go on every rendered mesh around the two
// stations except the buckets and the ropes and are removed at the end; the scene is not saved.
// The surface of each frame part and terminal is sampled every 3 cm; a sample within 4 mm of another object's
// surface counts as an overlap. Buckets are left out here, bucket_sweep.cs carries one round the whole route.
// Each line reads: station | part | other object | sample count | where, in the roller frame's local space
// (x across the lines, y up from the base, z out towards the line).
// Writes static_overlap.json next to this file.
var outPath = System.IO.Path.GetFullPath("ArtSource/Cableway/HangerClearance/static_overlap.json");
const float spacing = 0.03f, radius = 0.004f;

var cw = UnityEngine.Object.FindFirstObjectByType<CablewayMovementManager>();
var bucketSet = new System.Collections.Generic.HashSet<Transform>(cw.Buckets);
var temp = new System.Collections.Generic.List<MeshCollider>();
var owner = new System.Collections.Generic.Dictionary<Collider, Transform>();
var hits = new System.Collections.Generic.SortedDictionary<string, (int count, Vector3 min, Vector3 max)>();
var sb = new System.Text.StringBuilder();
int samples = 0;
try
{
    var stations = new[] { GameObject.Find("CablewayFoothillStation").transform, GameObject.Find("CablewaySummitStation").transform };
    var zones = new System.Collections.Generic.List<Bounds>();
    foreach (var st in stations)
        foreach (var name in new[] { "CablewayStationRollerFrame", "CablewayReturnTerminal" })
            foreach (var r in st.Find(name).GetComponentsInChildren<MeshRenderer>()) { var b = r.bounds; b.Expand(0.2f); zones.Add(b); }
    foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
    {
        if (mf.sharedMesh == null || mf.sharedMesh.name.StartsWith("Cable_")) continue;
        var r = mf.GetComponent<MeshRenderer>(); if (r == null || !r.enabled) continue;
        bool isBucket = false; for (var tr = mf.transform; tr != null; tr = tr.parent) if (bucketSet.Contains(tr)) { isBucket = true; break; }
        if (isBucket) continue;
        bool close = false; foreach (var z in zones) if (z.Intersects(r.bounds)) { close = true; break; }
        if (!close) continue;
        var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; temp.Add(mc);
    }
    Physics.SyncTransforms();
    var buffer = new Collider[32];
    foreach (var st in stations)
    {
        var frame = st.Find("CablewayStationRollerFrame");
        foreach (var name in new[] { "CablewayStationRollerFrame", "CablewayReturnTerminal" })
        {
            var subject = st.Find(name);
            foreach (var mf in subject.GetComponentsInChildren<MeshFilter>())
            {
                var mv = mf.sharedMesh.vertices; var mt = mf.sharedMesh.triangles; var m = mf.transform.localToWorldMatrix;
                var seen = new System.Collections.Generic.HashSet<Vector3Int>();
                for (int t = 0; t < mt.Length; t += 3)
                {
                    Vector3 a = m.MultiplyPoint3x4(mv[mt[t]]), b = m.MultiplyPoint3x4(mv[mt[t + 1]]), c = m.MultiplyPoint3x4(mv[mt[t + 2]]);
                    int div = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max((b - a).magnitude, (c - a).magnitude, (c - b).magnitude) / spacing));
                    for (int i = 0; i <= div; i++) for (int j = 0; j <= div - i; j++)
                    {
                        var p = a + (b - a) * ((float)i / div) + (c - a) * ((float)j / div);
                        if (!seen.Add(Vector3Int.RoundToInt(p * 100f))) continue;
                        samples++;
                        int found = Physics.OverlapSphereNonAlloc(p, radius, buffer, ~0, QueryTriggerInteraction.Ignore);
                        for (int k = 0; k < found; k++)
                        {
                            var other = buffer[k].transform;
                            if (other.IsChildOf(subject)) continue;
                            // The box colliders on "... Station Colliders" stand in for the frame itself.
                            if (buffer[k] is BoxCollider && other.name.EndsWith("Station Colliders")) continue;
                            string otherName = other.parent != null ? other.parent.name + "/" + other.name : other.name;
                            string key = st.name + " | " + (subject == mf.transform ? name : name + "/" + mf.name) + " | " + otherName;
                            var local = frame.InverseTransformPoint(p);
                            hits[key] = hits.TryGetValue(key, out var e) ? (e.count + 1, Vector3.Min(e.min, local), Vector3.Max(e.max, local)) : (1, local, local);
                        }
                    }
                }
            }
        }
    }
}
finally
{
    foreach (var mc in temp) if (mc != null) UnityEngine.Object.DestroyImmediate(mc);
}
sb.AppendLine("{");
sb.AppendLine($"  \"samples\": {samples}, \"meshColliders\": {temp.Count},");
sb.AppendLine("  \"overlaps\": [");
var lines = new System.Collections.Generic.List<string>();
foreach (var kv in hits) lines.Add($"    \"{kv.Key} | {kv.Value.count} | x {kv.Value.min.x:F2}..{kv.Value.max.x:F2} y {kv.Value.min.y:F2}..{kv.Value.max.y:F2} z {kv.Value.min.z:F2}..{kv.Value.max.z:F2}\"");
sb.AppendLine(string.Join(",\n", lines));
sb.AppendLine("  ]");
sb.AppendLine("}");
System.IO.File.WriteAllText(outPath, sb.ToString());
return sb.ToString();
