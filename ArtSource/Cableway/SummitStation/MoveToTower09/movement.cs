// Regenerates CablewayMovementManager.routePoints from the rebuilt cable meshes, the same way ../../Movement/setup.cs
// extracted them: centre of every 8-vertex ring, duplicates dropped. Cable_1 forward then Cable_0 reversed, so travel
// goes up the right-hand line looking uphill from the foothill station (setup.cs joined them the other way round).
// Bucket bindings, speed and automatic start are left as they are. Does not save the scene.
// Run through Unity MCP execute_code after connect_cables.cs.
var dir = "ArtSource/Cableway/SummitStation/MoveToTower09/";
var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main Game Scene.unity");
if (!scene.isLoaded || EditorApplication.isPlaying || AnimationMode.InAnimationMode()) throw new System.Exception("Loaded Main scene in edit mode required.");
var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
var parent = all.Single(t => t.name == "索道群");
var manager = parent.GetComponentInChildren<CablewayMovementManager>(true);
var cables = new List<Vector3[]>();
foreach (string name in new[] { "Cable_0.asset", "Cable_1.asset" }) {
    var mf = parent.GetComponentsInChildren<MeshFilter>(true).Single(m => AssetDatabase.GetAssetPath(m.sharedMesh).EndsWith("/" + name));
    var vertices = mf.sharedMesh.vertices;
    if (vertices.Length % 8 != 0) throw new System.Exception("Expected eight vertices per rope cross-section.");
    var centers = new List<Vector3>();
    for (int k = 0; k < vertices.Length; k += 8) { var p = Vector3.zero; for (int j = 0; j < 8; j++) p += mf.transform.TransformPoint(vertices[k + j]); centers.Add(p / 8); }
    cables.Add(centers.ToArray());
}
if (Vector3.Distance(cables[0].First(), cables[1].First()) > .002f || Vector3.Distance(cables[0].Last(), cables[1].Last()) > .002f) throw new System.Exception("Rope routes are not closed at both stations.");
var points = new List<Vector3>();
foreach (var p in cables[1].Concat(cables[0].Reverse()))
    if (points.Count == 0 || Vector3.Distance(points.Last(), p) > .001f) points.Add(p);
if (Vector3.Distance(points.First(), points.Last()) < .001f) points.RemoveAt(points.Count - 1);
var serialized = new SerializedObject(manager);
var route = serialized.FindProperty("routePoints");
int oldCount = route.arraySize;
float oldLength = manager.PrepareMovement() ? manager.RouteLength : 0f;
route.arraySize = points.Count;
for (int i = 0; i < points.Count; i++) route.GetArrayElementAtIndex(i).vector3Value = manager.transform.InverseTransformPoint(points[i]);
serialized.ApplyModifiedProperties();
if (!manager.PrepareMovement()) throw new System.Exception("Route preparation failed.");
float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
// How far each bucket's authored pivot sits from the route it will be projected onto.
float Offset(Vector3 p) {
    float min = float.PositiveInfinity;
    for (int i = 0; i < points.Count; i++) { var a = points[i]; var d = points[(i + 1) % points.Count] - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude); min = Mathf.Min(min, Vector3.Distance(p, a + d * t)); }
    return min;
}
var buckets = manager.Buckets.Select(b => new { path = AnimationUtility.CalculateTransformPath(b, null), position = V(b.position), routeOffset = Offset(b.position) }).ToArray();
EditorUtility.SetDirty(manager); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
var report = new { hierarchy = AnimationUtility.CalculateTransformPath(manager.transform, null), oldRoutePoints = oldCount, routePoints = points.Count, oldRouteLength = oldLength, routeLength = manager.RouteLength, bucketCount = buckets.Length, automaticStart = serialized.FindProperty("startAutomatically").boolValue, speed = manager.Speed, buckets };
System.IO.File.WriteAllText(dir + "movement.json", Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented));
return Newtonsoft.Json.JsonConvert.SerializeObject(report);
