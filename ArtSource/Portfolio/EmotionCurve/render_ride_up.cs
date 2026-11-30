// One-off Unity MCP execute_code script, run in Play Mode only after Continue: renders the daytime ride shot from the rider's eye.
// It moves the buckets the same way as ../NightRide/render_night_ride.cs; leaving Play Mode undoes it.
if (!UnityEditor.EditorApplication.isPlaying) return "not playing";
var outDir = @"D:\Development\Game Dev\Project\Grad App Project\Coal Echoes\ArtSource\Portfolio\EmotionCurve\Renders";
var mm = UnityEngine.Object.FindFirstObjectByType<CablewayMovementManager>();
mm.StopMovement(); mm.PrepareMovement();
var ride = UnityEngine.Object.FindFirstObjectByType<CablewayRideManager>();
var rso = new UnityEditor.SerializedObject(ride);
var stop = (Transform)rso.FindProperty("stopPoint").objectReferenceValue;
var standOffset = rso.FindProperty("standOffset").vector3Value;
Transform bucket = null;
foreach (var b in mm.Buckets) if (b.name == "CoalBucket (1)" && b.parent != null && b.parent.name == "CablewayTower_02") bucket = b;
float D = mm.DistanceUntil(bucket, stop.position);
Camera main = null;
foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (c.name == "Main Camera") main = c;
var camLocal = main.transform.localPosition;
var go = new GameObject("PortfolioShotCamera");
var cam = go.AddComponent<Camera>(); cam.CopyFrom(main);
var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(); main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>().CopyTo(hd);
cam.cullingMask &= ~(1 << LayerMask.NameToLayer("CameraModel"));
var rt = new RenderTexture(1572, 876, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create();
cam.targetTexture = rt; cam.enabled = true;
var shots = new (float k, float yaw, float pitch, string name)[] { (620, 25, -2, "4.3_Curve_Ride_Up") };
int idx = -1, wait = 0;
UnityEditor.EditorApplication.CallbackFunction step = null;
step = () => {
  if (!UnityEditor.EditorApplication.isPlaying) { UnityEditor.EditorApplication.update -= step; return; }
  if (idx >= 0 && --wait > 0) return;
  if (idx >= 0) {
    RenderTexture.active = rt; var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = null;
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, shots[idx].name + ".png"), tex.EncodeToPNG());
    UnityEngine.Object.DestroyImmediate(tex);
  }
  idx++;
  if (idx >= shots.Length) { UnityEditor.EditorApplication.update -= step; UnityEngine.Object.Destroy(go); rt.Release(); return; }
  var s = shots[idx];
  mm.SampleMovement(D - s.k);
  float heading = bucket.eulerAngles.y + s.yaw;
  var stand = bucket.TransformPoint(standOffset);
  go.transform.SetPositionAndRotation(stand + Quaternion.Euler(0, heading, 0) * camLocal, Quaternion.Euler(s.pitch, heading, 0));
  wait = 90;
};
UnityEditor.EditorApplication.update += step;
return "started";
