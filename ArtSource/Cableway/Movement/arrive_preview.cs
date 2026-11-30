// Renders the arrival at the summit at night: the view from the stand point when the black screen lifts, arrivalSeconds
// short of Ride Stop Point, the view when the bucket has stopped there, the same view turned to the platform, the view
// from Summit Platform Spawn, and an overview of the stopped bucket from the middle of the station. Run through Unity
// MCP execute_code. CoalBucket_01 is moved along the route and the night is switched on for the shots, both put back
// afterwards; the scene is not saved. Writes Previews/arrive-*.png.
string outDir = System.IO.Path.GetFullPath("ArtSource/Cableway/Movement/Previews");
var sum = GameObject.Find("CablewaySummitStation").transform;
var rf = sum.Find("CablewayStationRollerFrame");
var stop = sum.Find("Ride Stop Point");
var spawn = sum.Find("Summit Platform Spawn");
var dirW = sum.TransformDirection(Vector3.forward); dirW.y = 0;
var rot = Quaternion.LookRotation(dirW, Vector3.up);
var bucket = GameObject.Find("CoalBucket_01").transform;
var oldPos = bucket.position; var oldRot = bucket.rotation;
bucket.SetPositionAndRotation(stop.position, rot);
var ride = UnityEngine.Object.FindFirstObjectByType<CablewayRideManager>();
var rideSo = new SerializedObject(ride);
var stand = rideSo.FindProperty("standOffset").vector3Value;
var feet = bucket.TransformPoint(stand);
// The route as CablewayMovementManager samples it, to put the bucket where the black screen leaves it.
var cw = UnityEngine.Object.FindFirstObjectByType<CablewayMovementManager>();
var rp = new SerializedObject(cw).FindProperty("routePoints"); int n = rp.arraySize;
var w = new Vector3[n]; for (int i = 0; i < n; i++) w[i] = cw.transform.TransformPoint(rp.GetArrayElementAtIndex(i).vector3Value);
var cum = new float[n + 1]; for (int i = 0; i < n; i++) cum[i + 1] = cum[i] + Vector3.Distance(w[i], w[(i + 1) % n]);
System.Func<float, Vector3> At = d => { d = Mathf.Repeat(d, cum[n]); int idx = System.Array.BinarySearch(cum, d); if (idx < 0) idx = ~idx - 1; if (idx >= n) idx = n - 1; float t = (d - cum[idx]) / (cum[idx + 1] - cum[idx]); return Vector3.Lerp(w[idx], w[(idx + 1) % n], t); };
int nearest = 0; for (int i = 1; i < n; i++) if ((w[i] - stop.position).sqrMagnitude < (w[nearest] - stop.position).sqrMagnitude) nearest = i;
float startD = cum[nearest] - cw.Speed * rideSo.FindProperty("arrivalSeconds").floatValue;
var startDir = At(startD + 0.25f) - At(startD - 0.25f); startDir.y = 0;
var startRot = Quaternion.LookRotation(startDir, Vector3.up);
var startFeet = At(startD) + startRot * stand;
var main = Camera.main;
var go = new GameObject("RidePreviewCam"); go.hideFlags = HideFlags.DontSave;
var cam = go.AddComponent<Camera>(); cam.CopyFrom(main);
var srcHd = main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var hd = go.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
if (srcHd != null) srcHd.CopyTo(hd);
cam.fieldOfView = 80f; cam.nearClipPlane = 0.05f;
var moon = UnityEngine.Object.FindFirstObjectByType<MoonlightController>();
moon.SetNight(true);
var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt;
void Shoot(string name)
{
    cam.Render(); cam.Render();
    RenderTexture.active = rt;
    var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
    UnityEngine.Object.DestroyImmediate(tex);
}
// The camera sits 1.7 m above the feet and 0.247 m ahead in the facing direction, like the player's Main Camera.
void Eye(Vector3 f, float yaw)
{
    var yr = Quaternion.Euler(0, yaw, 0);
    go.transform.SetPositionAndRotation(f + Vector3.up * 1.7f + yr * new Vector3(0, 0, 0.247f), yr);
}
bucket.SetPositionAndRotation(At(startD), startRot);
Eye(startFeet, startRot.eulerAngles.y); Shoot("arrive-start-forward");
bucket.SetPositionAndRotation(stop.position, rot);
Eye(feet, rot.eulerAngles.y); Shoot("arrive-stop-forward");
Eye(feet, spawn.eulerAngles.y); Shoot("arrive-stop-turned");
Eye(spawn.position, spawn.eulerAngles.y); Shoot("arrive-land");
// From between the two lines, behind the roller frame, looking across at the stopped bucket and the LineA shed.
go.transform.position = rf.TransformPoint(new Vector3(1.2f, 2.4f, -1.2f));
go.transform.LookAt(stop.position + Vector3.down * 1.5f);
cam.fieldOfView = 60f; Shoot("arrive-stop-overview");
RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
UnityEngine.Object.DestroyImmediate(go);
moon.SetNight(false);
bucket.SetPositionAndRotation(oldPos, oldRot);
return "done";
