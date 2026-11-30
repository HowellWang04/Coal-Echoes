// Chooses the summit station site near Tower 09. Tower 09 stands on a ~35 degree side slope, so the station is
// shifted to the right (looking uphill) onto the ridge crest, as the user asked. Searches lateral offsets s and
// along-line offsets a around Tower 09 for the smallest ground range under the foundation, then records the
// chosen frame and the last-span clearance. Read-only. Run through Unity MCP execute_code.
const float chosenS = 15f, chosenA = -2f;
var dir = "ArtSource/Cableway/SummitStation/MoveToTower09/";
var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main Game Scene.unity");
if (!scene.isLoaded || EditorApplication.isPlaying) throw new System.Exception("Main scene must be loaded in edit mode.");
var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
var t9 = all.Single(t => t.name == "CablewayTower_09");
var t8 = all.Single(t => t.name == "CablewayTower_08");
var t7 = all.Single(t => t.name == "CablewayTower_07");
var station = all.Single(t => t.name == "CablewaySummitStation");
var terrains = Terrain.activeTerrains.Where(t => AssetDatabase.GetAssetPath(t.terrainData).EndsWith("_Main.asset")).ToArray();
float Ground(Vector3 p) { var t = terrains.First(t => p.x >= t.transform.position.x && p.x <= t.transform.position.x + t.terrainData.size.x && p.z >= t.transform.position.z && p.z <= t.transform.position.z + t.terrainData.size.z); return t.SampleHeight(p) + t.transform.position.y; }
float[] V(Vector3 p) => new[] { p.x, p.y, p.z };
var f = Vector3.ProjectOnPlane(t9.position - t8.position, Vector3.up).normalized;
var r = Vector3.Cross(Vector3.up, f);
// Foundation footprint in the station frame, same as the first summit placement.
float x0 = -8f, x1 = 7f, z0 = -3.5f, z1 = 12f;
(Vector3 origin, Quaternion rotation, float gmin, float gmax) Frame(float s, float a, float step) {
    var c = t9.position + r * s + f * a;
    var fw = Vector3.ProjectOnPlane(c - t8.position, Vector3.up).normalized;
    var rt = Vector3.Cross(Vector3.up, fw);
    var o = c - fw * 4;
    float mn = float.MaxValue, mx = float.MinValue;
    for (float x = x0; x <= x1; x += step) for (float z = z0; z <= z1; z += step) { var g = Ground(o + rt * x + fw * z); mn = Mathf.Min(mn, g); mx = Mathf.Max(mx, g); }
    return (o, Quaternion.LookRotation(fw), mn, mx);
}
var search = new List<(float s, float a, float range)>();
for (float s = 0; s <= 36; s += 1) for (float a = -12; a <= 12; a += 2) { var fr = Frame(s, a, 1f); search.Add((s, a, fr.gmax - fr.gmin)); }
var chosen = Frame(chosenS, chosenA, .5f);
var origin = chosen.origin; origin.y = chosen.gmax + .15f;
var rotation = chosen.rotation;
float minClearance = float.PositiveInfinity;
var spans = new List<object>();
for (int line = 0; line < 2; line++) {
    var start = t8.TransformPoint(new Vector3(line == 0 ? 2f : -2f, 15.02f, 0));
    var end = origin + rotation * new Vector3(line == 0 ? -2f : 2f, 4.85f, -1.2f);
    float sag = Mathf.Clamp(Vector3.ProjectOnPlane(end - start, Vector3.up).magnitude * .022f, .3f, 3.5f);
    float clearance = float.PositiveInfinity;
    for (int k = 0; k <= 500; k++) { float u = k / 500f; var p = Vector3.Lerp(start, end, u) - Vector3.up * (4 * sag * u * (1 - u)); clearance = Mathf.Min(clearance, p.y - Ground(p)); }
    minClearance = Mathf.Min(minClearance, clearance);
    spans.Add(new { line, start = V(start), end = V(end), sag, ropeGroundClearance = clearance, bucketGroundClearance = clearance - 2.617f });
}
var in78 = Vector3.ProjectOnPlane(t8.position - t7.position, Vector3.up).normalized;
var report = new {
    tower09 = V(t9.position), lineForward = V(f), lineRight = V(r), chosenS, chosenA,
    origin = V(origin), yaw = rotation.eulerAngles.y, groundMin = chosen.gmin, groundMax = chosen.gmax,
    maxFoundationSkirt = origin.y - .03f - chosen.gmin + .4f,
    tower08DeflectionOld = Vector3.SignedAngle(in78, f, Vector3.up), tower08DeflectionNew = Vector3.SignedAngle(in78, rotation * Vector3.forward, Vector3.up), tower08Yaw = t8.eulerAngles.y,
    oldStation = new { position = V(station.position), yaw = station.eulerAngles.y },
    spans, search = search.OrderBy(o => o.range).Take(20).Select(o => new { o.s, o.a, o.range }).ToArray()
};
System.IO.File.WriteAllText(dir + "site_plan.json", Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented));
if (minClearance < 3f) throw new System.Exception("Insufficient last-span rope clearance " + minClearance);
return Newtonsoft.Json.JsonConvert.SerializeObject(new { report.origin, report.yaw, report.groundMin, report.groundMax, report.maxFoundationSkirt, report.tower08DeflectionOld, report.tower08DeflectionNew, spans });
