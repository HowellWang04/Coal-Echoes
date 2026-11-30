// Static check against Before/baseline.json: only the summit station, Tower 08's bucket and the two rehomed buckets
// moved, Towers 09 and 10 are gone, terrain assets are byte-identical, the ropes meet the station rollers and close
// at both stations, and every bound bucket sits on the movement route. Read-only apart from verification.json.
// Run through Unity MCP execute_code.
var dir = "ArtSource/Cableway/SummitStation/MoveToTower09/";
var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main Game Scene.unity");
var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
var station = all.Single(t => t.name == "CablewaySummitStation");
var terminal = station.Find("CablewayReturnTerminal");
var baseline = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(dir + "Before/baseline.json"));
Vector3 V(Newtonsoft.Json.Linq.JToken p) => new Vector3((float)p[0], (float)p[1], (float)p[2]);
string Path(Transform t) => AnimationUtility.CalculateTransformPath(t, null);
// Objects created since the last save have a null id until the scene is saved; they count as added.
var nullId = new GlobalObjectId().ToString();
var lookup = all.Select(t => (id: GlobalObjectId.GetGlobalObjectIdSlow(t).ToString(), t)).Where(x => x.id != nullId).ToDictionary(x => x.id, x => x.t);
var stationPath = Path(station);
var expectedMoves = new[] { stationPath, "In-Scene Objects/索道群/塔架/CablewayTower_08/CoalBucket" };
var unexpected = new List<string>(); var removed = 0; var moved = 0;
foreach (var row in baseline["transforms"]) {
    var path = (string)row["path"];
    if (path.StartsWith("In-Scene Objects/索道群/塔架/CablewayTower_09") || path.StartsWith("In-Scene Objects/索道群/塔架/CablewayTower_10")) {
        if (lookup.ContainsKey((string)row["id"])) unexpected.Add("Not removed " + path); else removed++;
        continue;
    }
    if (!lookup.TryGetValue((string)row["id"], out var t)) { unexpected.Add("Missing " + path); continue; }
    bool changed = Vector3.Distance(t.position, V(row["pos"])) > .0001f || Quaternion.Angle(t.rotation, Quaternion.Euler(V(row["rot"]))) > .05f || Vector3.Distance(t.lossyScale, V(row["scale"])) > .0001f || t.gameObject.activeSelf != (bool)row["active"] || Path(t) != path;
    if (!changed) continue;
    if (expectedMoves.Any(p => path == p || path.StartsWith(p + "/"))) moved++; else unexpected.Add("Changed " + path);
}
var baselineIds = new HashSet<string>(baseline["transforms"].Select(r => (string)r["id"]));
var added = all.Where(t => { var id = GlobalObjectId.GetGlobalObjectIdSlow(t).ToString(); return id == nullId || !baselineIds.Contains(id); }).Select(Path).ToArray();
string Hash(string p) => System.BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(System.IO.File.ReadAllBytes(p))).Replace("-", "");
var terrainChanges = baseline["terrains"].Where(r => Hash((string)r["path"]) != (string)r["hash"]).Select(r => (string)r["path"]).ToArray();
var badAssets = new List<string>();
foreach (var r in station.GetComponentsInChildren<Renderer>(true)) {
    if (r.sharedMaterials.Any(m => m == null || m.shader == null || !m.shader.name.StartsWith("HDRP/"))) badAssets.Add(Path(r.transform));
    var mf = r.GetComponent<MeshFilter>(); if (mf != null && (mf.sharedMesh == null || mf.sharedMesh.vertexCount == 0)) badAssets.Add(Path(r.transform));
}
var lines = new List<Vector3[]>(); var cableRows = new List<object>();
foreach (var name in new[] { "Cable_0.asset", "Cable_1.asset" }) {
    var mf = all.Select(t => t.GetComponent<MeshFilter>()).Single(m => m != null && m.sharedMesh != null && AssetDatabase.GetAssetPath(m.sharedMesh).EndsWith("/" + name));
    var vertices = mf.sharedMesh.vertices.Select(v => mf.transform.TransformPoint(v)).ToArray();
    var centers = new List<Vector3>(); for (int k = 0; k < vertices.Length; k += 8) { var p = Vector3.zero; for (int j = 0; j < 8; j++) p += vertices[k + j]; centers.Add(p / 8); }
    lines.Add(centers.ToArray());
    int line = lines.Count - 1;
    var rollerErrors = new[] { -1.2f, 0f, 1.2f }.Select(z => centers.Min(p => Vector3.Distance(p, terminal.TransformPoint(new Vector3(line == 0 ? -2 : 2, 4.85f, z))))).ToArray();
    cableRows.Add(new { asset = AssetDatabase.GetAssetPath(mf.sharedMesh), vertexCount = vertices.Length, rollerErrors });
}
var manager = all.Select(t => t.GetComponent<CablewayMovementManager>()).Single(m => m != null);
var route = new SerializedObject(manager).FindProperty("routePoints");
var routePoints = Enumerable.Range(0, route.arraySize).Select(i => manager.transform.TransformPoint(route.GetArrayElementAtIndex(i).vector3Value)).ToArray();
float RouteOffset(Vector3 p) {
    float min = float.PositiveInfinity;
    for (int i = 0; i < routePoints.Length; i++) { var a = routePoints[i]; var d = routePoints[(i + 1) % routePoints.Length] - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude); min = Mathf.Min(min, Vector3.Distance(p, a + d * t)); }
    return min;
}
var buckets = all.Select(t => t.GetComponent<MeshFilter>()).Where(m => m != null && m.sharedMesh != null && AssetDatabase.GetAssetPath(m.sharedMesh).EndsWith("/CablewayCoalBucket.fbx")).Select(m => m.transform).ToArray();
var bucketRows = manager.Buckets.Select(b => new { path = b == null ? "null" : Path(b), routeOffset = b == null ? -1 : RouteOffset(b.position) }).ToArray();
var missingScripts = station.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
var result = new {
    station = stationPath, stationPosition = new[] { station.position.x, station.position.y, station.position.z }, stationYaw = station.eulerAngles.y,
    removedTransforms = removed, movedTransforms = moved, added, unexpectedSceneChanges = unexpected,
    towers = all.Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.name, @"^CablewayTower_\d+$")).Select(t => t.name).OrderBy(n => n).ToArray(),
    bucketMeshesInScene = buckets.Length, boundBuckets = bucketRows, missingScripts,
    terrainAssetsChecked = baseline["terrains"].Count(), terrainChanges, badAssets, cables = cableRows,
    summitJoinDistance = Vector3.Distance(lines[0].Last(), lines[1].Last()), foothillJoinDistance = Vector3.Distance(lines[0].First(), lines[1].First()),
    routePoints = routePoints.Length, sceneSaved = !scene.isDirty, playModeRun = false
};
System.IO.File.WriteAllText(dir + "verification.json", Newtonsoft.Json.JsonConvert.SerializeObject(result, Newtonsoft.Json.Formatting.Indented));
return Newtonsoft.Json.JsonConvert.SerializeObject(result);
