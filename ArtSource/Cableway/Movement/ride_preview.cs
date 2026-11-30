// Renders what the rider sees from the stand point in a bucket at the boarding stretch, plus the bucket seen from
// where the player stands to board. Run through Unity MCP execute_code. CoalBucket_01 is moved to the boarding stretch
// for the shots and put back afterwards; the scene is not saved. Writes Previews/ride-*.png.
string outDir = System.IO.Path.GetFullPath("ArtSource/Cableway/Movement/Previews");
var cw = UnityEngine.Object.FindFirstObjectByType<CablewayMovementManager>();
var so = new SerializedObject(cw); var rp = so.FindProperty("routePoints");
var shell = GameObject.Find("CablewayStationShell_LineA").transform;
Vector3 W(int i) => cw.transform.TransformPoint(rp.GetArrayElementAtIndex(i).vector3Value);
// Pivot at LineA shell z 6.2, between route points 28 and 29, just past the roller frame.
var a = W(28); var b = W(29);
float za = shell.InverseTransformPoint(a).z, zb = shell.InverseTransformPoint(b).z;
var pos = Vector3.Lerp(a, b, (6.2f - za) / (zb - za));
var dir = b - a; dir.y = 0; var rot = Quaternion.LookRotation(dir, Vector3.up);
var bucket = GameObject.Find("CoalBucket_01").transform;
var oldPos = bucket.position; var oldRot = bucket.rotation;
bucket.SetPositionAndRotation(pos, rot);
var ride = UnityEngine.Object.FindFirstObjectByType<CablewayRideManager>();
var stand = new SerializedObject(ride).FindProperty("standOffset").vector3Value;
var feet = bucket.TransformPoint(stand);
var main = Camera.main;
var go = new GameObject("RidePreviewCam"); go.hideFlags = HideFlags.DontSave;
var cam = go.AddComponent<Camera>();
cam.CopyFrom(main);
var srcHd = main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
var hd = go.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>() ?? go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
if (srcHd != null) srcHd.CopyTo(hd);
cam.fieldOfView = 80f; cam.nearClipPlane = 0.05f;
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
var views = new (string name, float yawOff, float pitch)[] { ("ride-forward", 0, 0), ("ride-left", -90, 0), ("ride-right", 90, 0), ("ride-back", 180, 0), ("ride-down", 0, 60), ("ride-up-pipe", 60, -35) };
float baseYaw = rot.eulerAngles.y;
foreach (var v in views)
{
    var yawRot = Quaternion.Euler(0, baseYaw + v.yawOff, 0);
    // The camera sits 1.7 m above the feet and 0.247 m ahead in the facing direction, like the player's Main Camera.
    go.transform.SetPositionAndRotation(feet + Vector3.up * 1.7f + yawRot * new Vector3(0, 0, 0.247f), yawRot * Quaternion.Euler(v.pitch, 0, 0));
    Shoot(v.name);
}
// Standing on the sand by the boarding point, looking at the passing bucket.
var platformFeet = shell.TransformPoint(new Vector3(1.2f, 0f, 6.0f));
foreach (var t in Terrain.activeTerrains) { var tp = t.transform.position; var sz = t.terrainData.size; if (platformFeet.x >= tp.x && platformFeet.x <= tp.x + sz.x && platformFeet.z >= tp.z && platformFeet.z <= tp.z + sz.z) platformFeet.y = t.SampleHeight(platformFeet) + tp.y; }
var lookDir = (bucket.position + Vector3.down * 1.7f) - (platformFeet + Vector3.up * 1.7f);
go.transform.SetPositionAndRotation(platformFeet + Vector3.up * 1.7f - lookDir.normalized * 0.3f, Quaternion.LookRotation(lookDir));
Shoot("ride-boarding-from-platform");
RenderTexture.active = null; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
UnityEngine.Object.DestroyImmediate(go);
bucket.SetPositionAndRotation(oldPos, oldRot);
return "rim above the sand where the player stands " + ((pos.y - 1.70f) - platformFeet.y).ToString("F2");
