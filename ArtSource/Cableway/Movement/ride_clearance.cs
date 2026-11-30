// Checks where the rider's camera would cut into geometry, for a few stand points in the bucket.
// Run through Unity MCP execute_code. Temporary MeshColliders go on every cableway mesh except the buckets and the
// ropes and are removed at the end; the scene is not saved.
// The camera sits 1.7 m above the feet and 0.247 m ahead of them in the facing direction, so turning round sweeps a
// ring; a sphere of 0.1 m covers the near plane (0.05 m, vertical FOV 80, 16:9).
// Part 1 sweeps the uphill half of the route. Part 2 turns the camera round inside one bucket against its own mesh.
// Writes ride_clearance.json next to this file.
var outPath = System.IO.Path.GetFullPath("ArtSource/Cableway/Movement/ride_clearance.json");
// The stand point the ride uses now, read from CablewayRideManager. It sits on the bucket's +x side, away from the
// downhill line; to compare candidates, list them here instead.
var stands = new[] { new SerializedObject(UnityEngine.Object.FindFirstObjectByType<CablewayRideManager>()).FindProperty("standOffset").vector3Value };
const float eyeHeight = 1.7f, camAhead = 0.247f, nearRadius = 0.1f;

var cw = UnityEngine.Object.FindFirstObjectByType<CablewayMovementManager>();
var so = new SerializedObject(cw); var rp = so.FindProperty("routePoints");
int n = rp.arraySize;
var w = new Vector3[n]; for (int i = 0; i < n; i++) w[i] = cw.transform.TransformPoint(rp.GetArrayElementAtIndex(i).vector3Value);
var cum = new float[n + 1]; for (int i = 0; i < n; i++) cum[i + 1] = cum[i] + Vector3.Distance(w[i], w[(i + 1) % n]);
float L = cum[n];
System.Func<float, Vector3> At = d => { d = Mathf.Repeat(d, L); int idx = System.Array.BinarySearch(cum, d); if (idx < 0) idx = ~idx - 1; if (idx >= n) idx = n - 1; float t = (d - cum[idx]) / (cum[idx + 1] - cum[idx]); return Vector3.Lerp(w[idx], w[(idx + 1) % n], t); };

var root = GameObject.Find("索道群").transform;
var buckets = new System.Collections.Generic.HashSet<Transform>(cw.Buckets);
var temp = new System.Collections.Generic.List<MeshCollider>();
var sb = new System.Text.StringBuilder();
sb.AppendLine("{");
try
{
    foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
    {
        bool isBucket = false; for (var t = mf.transform; t != null; t = t.parent) if (buckets.Contains(t)) { isBucket = true; break; }
        if (isBucket || mf.sharedMesh == null || mf.sharedMesh.name.StartsWith("Cable")) continue;
        var r = mf.GetComponent<Renderer>(); if (r == null || !r.enabled) continue;
        var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; temp.Add(mc);
    }
    Physics.SyncTransforms();
    var tempSet = new System.Collections.Generic.HashSet<Collider>(temp);
    sb.AppendLine($"  \"routeLength\": {L:F1}, \"meshColliders\": {temp.Count},");
    sb.AppendLine("  \"route\": [");
    for (int s = 0; s < stands.Length; s++)
    {
        var hits = new System.Collections.Generic.Dictionary<string, (float from, float to)>();
        for (float d = 0f; d < L * 0.5f; d += 0.1f)
        {
            var pos = At(d); var dir = At(d + 0.25f) - At(d - 0.25f); dir.y = 0; var rot = Quaternion.LookRotation(dir, Vector3.up);
            var eye = pos + rot * (stands[s] + Vector3.up * eyeHeight);
            var coarse = Physics.OverlapBox(eye, new Vector3(camAhead + nearRadius, nearRadius, camAhead + nearRadius), rot, ~0, QueryTriggerInteraction.Ignore);
            bool any = false; foreach (var c in coarse) if (tempSet.Contains(c)) { any = true; break; }
            if (!any) continue;
            for (int yaw = 0; yaw < 360; yaw += 10)
            {
                var cam = eye + rot * Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, camAhead);
                foreach (var c in Physics.OverlapSphere(cam, nearRadius, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!tempSet.Contains(c)) continue;
                    // Both stations have a roller frame of the same name, so the station goes into the key.
                    string key = c.transform.parent.parent.name + "/" + c.transform.parent.name + "/" + c.name;
                    hits[key] = hits.TryGetValue(key, out var h) ? (h.from, d) : (d, d);
                }
            }
        }
        var parts = new System.Collections.Generic.List<string>();
        foreach (var h in hits) parts.Add($"\"{h.Key} {h.Value.from:F1}-{h.Value.to:F1}\"");
        sb.AppendLine($"    {{ \"stand\": \"{stands[s].x:F2},{stands[s].y:F2},{stands[s].z:F2}\", \"hits\": [{string.Join(", ", parts)}] }}{(s < stands.Length - 1 ? "," : "")}");
    }
    sb.AppendLine("  ],");

    // Part 2: the bucket's own mesh, one bucket where it stands.
    var bucket = GameObject.Find("CoalBucket (1)").transform;
    var bmf = bucket.GetComponentInChildren<MeshFilter>();
    var bmc = bmf.gameObject.AddComponent<MeshCollider>(); bmc.sharedMesh = bmf.sharedMesh; temp.Add(bmc);
    Physics.SyncTransforms();
    sb.AppendLine("  \"self\": [");
    for (int s = 0; s < stands.Length; s++)
    {
        // ClosestPoint does not work on a concave MeshCollider, so the clearance is the largest sphere that stays clear.
        var blocked = new System.Collections.Generic.List<int>();
        float closest = 0.3f;
        for (int yaw = 0; yaw < 360; yaw += 5)
        {
            var cam = bucket.TransformPoint(stands[s] + Vector3.up * eyeHeight + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, camAhead));
            for (float radius = 0.01f; radius <= closest; radius += 0.01f)
                if (System.Array.IndexOf(Physics.OverlapSphere(cam, radius, ~0, QueryTriggerInteraction.Ignore), bmc) >= 0) { closest = radius; break; }
            if (System.Array.IndexOf(Physics.OverlapSphere(cam, nearRadius, ~0, QueryTriggerInteraction.Ignore), bmc) >= 0) blocked.Add(yaw);
        }
        sb.AppendLine($"    {{ \"stand\": \"{stands[s].x:F2},{stands[s].y:F2},{stands[s].z:F2}\", \"closest\": {closest:F3}, \"blockedYaws\": [{string.Join(",", blocked)}] }}{(s < stands.Length - 1 ? "," : "")}");
    }
    sb.AppendLine("  ]");
}
finally
{
    foreach (var mc in temp) if (mc != null) UnityEngine.Object.DestroyImmediate(mc);
}
sb.AppendLine("}");
System.IO.File.WriteAllText(outPath, sb.ToString());
return sb.ToString();
