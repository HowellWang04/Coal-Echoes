// Lowers the foothill station's rope by Drop so a bucket's rim passes the LineA platform at about waist height.
// Sinks both roller frames and the return terminal, moves the station part of both cable meshes down with them and
// rebuilds the span out to Tower 01 with the rule of ../SummitStation/connect_cables.cs (parabola, sag 2.2% of the
// horizontal run). Every ring keeps its index and its horizontal position, so triangles are untouched; rings from
// Tower 01's sheave on are left exactly as they were. Buckets hanging on the rebuilt stretch move down with the rope.
// Set apply=false for a dry run that only reports. Does not save the scene. Run through Unity MCP execute_code, then movement.cs.
const bool apply = true;
const float Drop = 1.5f;
const float BucketBottom = 2.62f;   // rope to the bottom of a bucket
var dir = "ArtSource/Cableway/FoothillLowering/";
var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main Game Scene.unity");
if (!scene.isLoaded || EditorApplication.isPlaying) throw new System.Exception("Main scene must be in edit mode.");
var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
var station = all.Single(t => t.name == "CablewayFoothillStation");
var sunk = new[] { "CablewayStationRollerFrame_LineA", "CablewayStationRollerFrame_LineB", "CablewayReturnTerminal" }.Select(n => station.Find(n)).ToArray();
var tower = all.Single(t => t.name == "CablewayTower_01");
var manager = all.Select(t => t.GetComponent<CablewayMovementManager>()).Single(m => m != null);
var cableFilters = all.Select(t => t.GetComponent<MeshFilter>()).Where(m => m != null && m.sharedMesh != null && AssetDatabase.GetAssetPath(m.sharedMesh).Contains("/Cable_")).OrderBy(m => AssetDatabase.GetAssetPath(m.sharedMesh)).ToArray();
if (cableFilters.Length != 2) throw new System.Exception("Expected two cable meshes.");
var terrains = Terrain.activeTerrains.Where(t => AssetDatabase.GetAssetPath(t.terrainData).EndsWith("_Main.asset")).ToArray();
float Ground(Vector3 p) { var t = terrains.First(t => p.x >= t.transform.position.x && p.x <= t.transform.position.x + t.terrainData.size.x && p.z >= t.transform.position.z && p.z <= t.transform.position.z + t.terrainData.size.z); return t.SampleHeight(p) + t.transform.position.y; }
float[] V(Vector3 p) => new[] { p.x, p.y, p.z };

var oldPaths = new List<Vector3[]>(); var newPaths = new List<Vector3[]>(); var rebuilt = new List<int>(); var mouths = new List<int>();
var lineReport = new List<object>();
float minBottom = float.PositiveInfinity;
for (int line = 0; line < 2; line++) {
    var mf = cableFilters[line]; var vertices = mf.sharedMesh.vertices;
    var centers = new List<Vector3>();
    for (int k = 0; k < vertices.Length; k += 8) { var p = Vector3.zero; for (int j = 0; j < 8; j++) p += mf.transform.TransformPoint(vertices[k + j]); centers.Add(p / 8); }
    if (Vector3.Distance(centers[0], station.position) > 30f) throw new System.Exception("Cable does not start at the foothill station.");
    var support = tower.TransformPoint(new Vector3(line == 0 ? 2f : -2f, 8.02f, 0));
    int top = Enumerable.Range(0, 200).OrderBy(k => (centers[k] - support).sqrMagnitude).First();
    if (Vector3.Distance(centers[top], support) > .03f) throw new System.Exception("Tower 01 rope anchor mismatch.");
    // The station part is level at the station's rope height; the span starts at its last ring, the station mouth.
    int mouth = Enumerable.Range(0, top).TakeWhile(k => Mathf.Abs(centers[k].y - centers[0].y) < .002f).Last();
    var points = centers.ToArray();
    for (int k = 0; k <= mouth; k++) points[k] = centers[k] + Vector3.down * Drop;
    var start = points[mouth]; var end = centers[top];
    float sag = Mathf.Clamp(Vector3.ProjectOnPlane(end - start, Vector3.up).magnitude * .022f, .3f, 3.5f);
    int steps = top - mouth;
    for (int k = 1; k < steps; k++) { float u = k / (float)steps; points[mouth + k] = Vector3.Lerp(start, end, u) - Vector3.up * (4 * sag * u * (1 - u)); }
    // Bucket bottom over the ground under its 1.5 x 1.1 m footprint, along the whole rebuilt stretch.
    float lineMin = float.PositiveInfinity;
    for (int k = 0; k < top; k++) {
        var a = points[k]; var b = points[k + 1]; int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / .25f));
        var along = Vector3.ProjectOnPlane(b - a, Vector3.up).normalized; var side = Vector3.Cross(Vector3.up, along);
        for (int s = 0; s <= n; s++) {
            var p = Vector3.Lerp(a, b, s / (float)n); float ground = float.NegativeInfinity;
            foreach (var dx in new[] { -.75f, 0f, .75f }) foreach (var dz in new[] { -.55f, 0f, .55f }) ground = Mathf.Max(ground, Ground(p + along * dx + side * dz));
            lineMin = Mathf.Min(lineMin, p.y - BucketBottom - ground);
        }
    }
    minBottom = Mathf.Min(minBottom, lineMin);
    oldPaths.Add(centers.ToArray()); newPaths.Add(points); rebuilt.Add(top); mouths.Add(mouth);
    lineReport.Add(new { asset = AssetDatabase.GetAssetPath(mf.sharedMesh), rings = centers.Count, stationRings = mouth + 1, spanRings = steps, tower01Ring = top, sag, oldMouth = V(centers[mouth]), newMouth = V(points[mouth]), lowestNewSpanY = Enumerable.Range(mouth, steps + 1).Min(k => points[k].y), minBucketGroundClearance = lineMin });
}
if (minBottom < .15f) throw new System.Exception("Buckets would scrape the ground: " + minBottom);

// Buckets on the rebuilt stretch: same segment and fraction along it, so only their height changes.
var moved = new List<(Transform bucket, Vector3 to)>();
foreach (var bucket in manager.Buckets) {
    for (int line = 0; line < 2; line++) {
        var o = oldPaths[line]; var n = newPaths[line]; int best = -1; float bestT = 0, bestD = float.PositiveInfinity;
        for (int k = 0; k < rebuilt[line]; k++) { var d = o[k + 1] - o[k]; float t = Mathf.Clamp01(Vector3.Dot(bucket.position - o[k], d) / d.sqrMagnitude); float dist = Vector3.Distance(bucket.position, o[k] + d * t); if (dist < bestD) { bestD = dist; best = k; bestT = t; } }
        if (bestD > .5f) continue;
        var shift = Vector3.Lerp(n[best] - o[best], n[best + 1] - o[best + 1], bestT);
        moved.Add((bucket, bucket.position + shift));
    }
}

if (apply) {
    Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Lower the foothill station rope");
    foreach (var t in sunk) { Undo.RecordObject(t, "Sink station equipment"); t.position += Vector3.down * Drop; PrefabUtility.RecordPrefabInstancePropertyModifications(t); }
    for (int line = 0; line < 2; line++) {
        var mf = cableFilters[line]; var mesh = mf.sharedMesh; var points = newPaths[line];
        var vertices = mesh.vertices; var normals = mesh.normals; var triangles = mesh.triangles;
        for (int k = 0; k < rebuilt[line]; k++) {
            var tangent = (points[Mathf.Min(k + 1, points.Length - 1)] - points[Mathf.Max(k - 1, 0)]).normalized;
            var sideAxis = Vector3.Cross(tangent, Vector3.up).normalized; var up = Vector3.Cross(sideAxis, tangent).normalized;
            for (int j = 0; j < 8; j++) {
                if (k <= mouths[line]) {   // station rings only translate vertices[k * 8 + j] += mf.transform.InverseTransformVector(Vector3.down * Drop); continue; }
                float angle = j * Mathf.PI / 4; var normal = sideAxis * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                vertices[k * 8 + j] = mf.transform.InverseTransformPoint(points[k] + normal * .02f); normals[k * 8 + j] = mf.transform.InverseTransformDirection(normal);
            }
        }
        Undo.RegisterCompleteObjectUndo(mesh, "Lower foothill cable");
        mesh.vertices = vertices; mesh.normals = normals; mesh.triangles = triangles; mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh); AssetDatabase.SaveAssetIfDirty(mesh);
    }
    foreach (var (bucket, to) in moved) { Undo.RecordObject(bucket, "Lower bucket with the rope"); bucket.position = to; PrefabUtility.RecordPrefabInstancePropertyModifications(bucket); }
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
}
var report = new {
    applied = apply, drop = Drop, minimumBucketGroundClearance = minBottom, lines = lineReport,
    sunk = sunk.Select(t => new { name = t.name, position = V(t.position) }).ToArray(),
    buckets = moved.Select(m => new { path = AnimationUtility.CalculateTransformPath(m.bucket, null), position = V(m.to) }).ToArray()
};
System.IO.File.WriteAllText(dir + "lower_station.json", Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented));
System.IO.File.WriteAllText(dir + "cable_paths.json", Newtonsoft.Json.JsonConvert.SerializeObject(newPaths.Select((p, i) => p.Take(rebuilt[i] + 1).Select(V).ToArray()).ToArray()));
return Newtonsoft.Json.JsonConvert.SerializeObject(report);
