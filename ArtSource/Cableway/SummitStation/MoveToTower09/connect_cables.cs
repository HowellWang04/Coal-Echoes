// Rebuilds both cable meshes after Tower 08 into the moved summit station, removes Towers 09 and 10 and rehomes
// the buckets that were on the removed spans. Same rope rules as ../connect_cables.cs: parabolic last span with
// 2.2% sag, three station rollers, rope tangent to the return wheel, Cable_0 carries the outer semicircle.
// Buckets: Tower 08's bucket 8 m after Tower 08 and CoalBucket_Approach 8 m before the station on the loaded line;
// the buckets of Towers 09 and 10 become two copies of CoalBucket_Approach at one and two thirds of the return line.
// Does not save the scene. Run through Unity MCP execute_code after move_station.cs.
var dir = "ArtSource/Cableway/SummitStation/MoveToTower09/";
var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main Game Scene.unity");
if (!scene.isLoaded || EditorApplication.isPlaying) throw new System.Exception("Main scene must be in edit mode.");
var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
var station = all.Single(t => t.name == "CablewaySummitStation");
var terminal = station.Find("CablewayReturnTerminal");
var previous = all.Single(t => t.name == "CablewayTower_08");
var removed = new[] { all.Single(t => t.name == "CablewayTower_09"), all.Single(t => t.name == "CablewayTower_10") };
var manager = all.Select(t => t.GetComponent<CablewayMovementManager>()).Single(m => m != null);
var cableFilters = all.Select(t => t.GetComponent<MeshFilter>()).Where(m => m != null && m.sharedMesh != null && AssetDatabase.GetAssetPath(m.sharedMesh).Contains("/Cable_")).OrderBy(m => AssetDatabase.GetAssetPath(m.sharedMesh)).ToArray();
if (cableFilters.Length != 2) throw new System.Exception("Expected two cable meshes.");
var terrains = Terrain.activeTerrains.Where(t => AssetDatabase.GetAssetPath(t.terrainData).EndsWith("_Main.asset")).ToArray();
float Ground(Vector3 p) { var t = terrains.First(t => p.x >= t.transform.position.x && p.x <= t.transform.position.x + t.terrainData.size.x && p.z >= t.transform.position.z && p.z <= t.transform.position.z + t.terrainData.size.z); return t.SampleHeight(p) + t.transform.position.y; }
float[] V(Vector3 p) => new[] { p.x, p.y, p.z };
var newPaths = new List<Vector3[]>();
var keepRings = new List<int>();
var spanStarts = new List<Vector3>();
var spanEnds = new List<Vector3>();
var sags = new List<float>();
var clearances = new List<float>();
for (int line = 0; line < 2; line++) {
    var mf = cableFilters[line]; var vertices = mf.sharedMesh.vertices;
    var centers = new List<Vector3>();
    for (int k = 0; k < vertices.Length; k += 8) { var p = Vector3.zero; for (int j = 0; j < 8; j++) p += mf.transform.TransformPoint(vertices[k + j]); centers.Add(p / 8); }
    var support = previous.TransformPoint(new Vector3(line == 0 ? 2f : -2f, 15.02f, 0));
    int last = Enumerable.Range(0, centers.Count).OrderBy(k => (centers[k] - support).sqrMagnitude).First();
    if (Vector3.Distance(centers[last], support) > .03f) throw new System.Exception("Tower 08 rope anchor mismatch.");
    keepRings.Add(last + 1);
    var points = centers.Take(last + 1).ToList();
    var start = points.Last(); var end = terminal.TransformPoint(new Vector3(line == 0 ? -2f : 2f, 4.85f, -1.2f));
    float sag = Mathf.Clamp(Vector3.ProjectOnPlane(end - start, Vector3.up).magnitude * .022f, .3f, 3.5f);
    spanStarts.Add(start); spanEnds.Add(end); sags.Add(sag);
    int steps = Mathf.CeilToInt(Vector3.Distance(start, end) / .5f);
    float clearance = float.PositiveInfinity;
    for (int k = 1; k <= steps; k++) {
        float u = k / (float)steps; var p = Vector3.Lerp(start, end, u) - Vector3.up * (4 * sag * u * (1 - u));
        clearance = Mathf.Min(clearance, p.y - Ground(p)); points.Add(p);
    }
    clearances.Add(clearance);
    // Three station rollers followed by the straight rope tangent to the return wheel.
    for (int k = 1; k <= 46; k++) points.Add(terminal.TransformPoint(new Vector3(line == 0 ? -2f : 2f, 4.85f, Mathf.Lerp(-1.2f, 8f, k / 46f))));
    // One mesh carries the full outer semicircle; both lines meet at the other tangent.
    if (line == 0) for (int k = 1; k <= 48; k++) {
        float angle = Mathf.PI * k / 48; points.Add(terminal.TransformPoint(new Vector3(-2 * Mathf.Cos(angle), 4.85f, 8 + 2 * Mathf.Sin(angle))));
    }
    newPaths.Add(points.ToArray());
}
if (clearances.Min() < 3.0f) throw new System.Exception("Insufficient last-span rope clearance " + clearances.Min());
Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Connect cables to the moved summit station and remove Towers 09 and 10");
var meshReport = new List<object>();
for (int line = 0; line < 2; line++) {
    var mf = cableFilters[line]; var mesh = mf.sharedMesh; var points = newPaths[line]; int keep = keepRings[line] * 8;
    var oldVertices = mesh.vertices; var vertices = oldVertices.Take(keep).ToList(); var normals = mesh.normals.Take(keep).ToList();
    var triangles = mesh.triangles.Take((keepRings[line] - 1) * 8 * 6).ToList();
    for (int k = keepRings[line]; k < points.Length; k++) {
        var tangent = (points[Mathf.Min(k + 1, points.Length - 1)] - points[k - 1]).normalized;
        var side = Vector3.Cross(tangent, Vector3.up).normalized; var up = Vector3.Cross(side, tangent).normalized;
        for (int j = 0; j < 8; j++) {
            float angle = j * Mathf.PI / 4; var normal = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
            vertices.Add(mf.transform.InverseTransformPoint(points[k] + normal * .02f)); normals.Add(mf.transform.InverseTransformDirection(normal));
        }
        for (int j = 0; j < 8; j++) { int a = (k - 1) * 8 + j, b = k * 8 + j, c = (k - 1) * 8 + (j + 1) % 8, d = k * 8 + (j + 1) % 8; triangles.AddRange(new[] { a, b, c, c, b, d }); }
    }
    Undo.RegisterCompleteObjectUndo(mesh, "Connect moved summit station cable");
    mesh.Clear(); mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
    EditorUtility.SetDirty(mesh); AssetDatabase.SaveAssetIfDirty(mesh);
    if (!mesh.vertices.Take(keep).SequenceEqual(oldVertices.Take(keep))) throw new System.Exception("Existing cable prefix changed.");
    meshReport.Add(new { asset = AssetDatabase.GetAssetPath(mesh), preservedRings = keepRings[line], rings = points.Length, unchangedPrefix = true, ropeGroundClearance = clearances[line], first = V(points.First()), last = V(points.Last()) });
}
Vector3 OnSpan(int line, float u) => Vector3.Lerp(spanStarts[line], spanEnds[line], u) - Vector3.up * (4 * sags[line] * u * (1 - u));
Quaternion Facing(int line) => Quaternion.LookRotation(Vector3.ProjectOnPlane(line == 0 ? spanEnds[0] - spanStarts[0] : spanStarts[1] - spanEnds[1], Vector3.up));
float u8 = 8f / Vector3.Distance(spanStarts[0], spanEnds[0]);
var bucket08 = previous.Find("CoalBucket");
var approach = station.Find("CoalBucket_Approach");
Undo.RecordObject(bucket08, "Align bucket to the new last span");
bucket08.SetPositionAndRotation(OnSpan(0, u8), Facing(0));
PrefabUtility.RecordPrefabInstancePropertyModifications(bucket08);
Undo.RecordObject(approach, "Align approach bucket to the moved station");
approach.SetPositionAndRotation(OnSpan(0, 1f - u8), Facing(0));
var rehomed = new List<Transform>();
for (int i = 0; i < removed.Length; i++) {
    var copy = UnityEngine.Object.Instantiate(approach.gameObject, station).transform;
    copy.name = $"CoalBucket_Approach ({i + 1})";
    copy.SetPositionAndRotation(OnSpan(1, (i + 1) / 3f), Facing(1));
    Undo.RegisterCreatedObjectUndo(copy.gameObject, "Rehome bucket of a removed tower");
    rehomed.Add(copy);
}
var serialized = new SerializedObject(manager);
var bindings = serialized.FindProperty("buckets");
var replaced = new List<object>();
for (int i = 0; i < removed.Length; i++) {
    var oldBucket = removed[i].Find("CoalBucket");
    for (int k = 0; k < bindings.arraySize; k++) if (bindings.GetArrayElementAtIndex(k).objectReferenceValue == oldBucket) {
        bindings.GetArrayElementAtIndex(k).objectReferenceValue = rehomed[i];
        replaced.Add(new { index = k, from = AnimationUtility.CalculateTransformPath(oldBucket, null), to = rehomed[i].name });
    }
}
if (replaced.Count != removed.Length) throw new System.Exception("Expected each removed tower bucket to be bound once.");
serialized.ApplyModifiedProperties();
foreach (var tower in removed) Undo.DestroyObjectImmediate(tower.gameObject);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
var report = new {
    removedTowers = new[] { "CablewayTower_09", "CablewayTower_10" },
    remainingTowers = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Count(t => System.Text.RegularExpressions.Regex.IsMatch(t.name, @"^CablewayTower_\d+$")),
    minimumLastSpanRopeGroundClearance = clearances.Min(), minimumLastSpanBucketGroundClearance = clearances.Min() - 2.617f,
    summitJoinDistance = Vector3.Distance(newPaths[0].Last(), newPaths[1].Last()), meshes = meshReport,
    buckets = new[] { bucket08, approach }.Concat(rehomed).Select(b => new { path = AnimationUtility.CalculateTransformPath(b, null), position = V(b.position) }).ToArray(),
    replacedBindings = replaced
};
System.IO.File.WriteAllText(dir + "cable_connection.json", Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented));
System.IO.File.WriteAllText(dir + "cable_paths.json", Newtonsoft.Json.JsonConvert.SerializeObject(newPaths.Select(p => p.Select(V).ToArray()).ToArray()));
return Newtonsoft.Json.JsonConvert.SerializeObject(report);
