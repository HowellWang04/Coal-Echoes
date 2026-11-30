// One-off Unity MCP execute_code script, run in Play Mode only: renders the five night ride shots in Renders/.
// Switches to the moonlit night, recaptures the guardhouse window probe (its day capture glows white at night),
// stops the cableway and moves every bucket so the ride bucket sits k metres before the summit stop point,
// then shoots from the rider's eye with a copy of Main Camera. Leaving Play Mode undoes all of it.
if (!UnityEditor.EditorApplication.isPlaying) return "not playing, nothing done";
var outDir = @"D:\Development\Game Dev\Project\Grad App Project\Coal Echoes\ArtSource\Portfolio\NightRide\Renders";
var moon = UnityEngine.Object.FindFirstObjectByType<MoonlightController>();
moon.SetNight(true);
foreach (var p in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.HDProbe>(FindObjectsSortMode.None))
  if (p.name == "Guardhouse Reflection Probe") { p.enabled = false; p.enabled = true; }
var mm = UnityEngine.Object.FindFirstObjectByType<CablewayMovementManager>();
mm.StopMovement(); mm.PrepareMovement();
var ride = UnityEngine.Object.FindFirstObjectByType<CablewayRideManager>();
var rso = new UnityEditor.SerializedObject(ride);
var stop = (Transform)rso.FindProperty("stopPoint").objectReferenceValue;
var standOffset = rso.FindProperty("standOffset").vector3Value;
Transform bucket = null;   // the bucket the player boards at the lower station
foreach (var b in mm.Buckets) if (b.name == "CoalBucket (1)" && b.parent != null && b.parent.name == "CablewayTower_02") bucket = b;
float D = mm.DistanceUntil(bucket, stop.position);
Camera main = null;
foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (c.name == "Main Camera") main = c;
var camLocal = main.transform.localPosition;
var go = new GameObject("PortfolioShotCamera");
var cam = go.AddComponent<Camera>(); cam.CopyFrom(main);
var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(); main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>().CopyTo(hd);
var rt = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create();
cam.targetTexture = rt; cam.enabled = true;
// k = metres before the stop point, yaw relative to the bucket's heading (180 looks back down the line), pitch down
var shots = new (float k, float yaw, float pitch, string name)[] {
  (850, 180, 10, "1_leaving_the_plant"), (500, 150, 6, "2_tower_and_moon"), (250, 135, 0, "6.25_Night_Moon_over_Ridges"), (250, 160, 15, "4_near_the_top"), (40, 0, 0, "5_summit_station") };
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
  wait = 90;   // frames for TAA, volumetric fog and the sky to settle
};
UnityEditor.EditorApplication.update += step;
return "started";
