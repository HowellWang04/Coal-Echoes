// Photographs the view from a rear second-floor window of WorkersDormitory for the backdrop outside 207's window.
// Window: dormitory local x = -6 on the rear wall (local z = -4.8), camera 0.45 m outside the wall at eye height
// (second floor top 3.52 + 1.68). The shot turns 25 degrees toward the cableway and tilts up 5 degrees, so that from
// the middle of 207 the window frames the cable climbing to Tower 3 on the ridge; Tower 2 shows near the window.
// The image centre maps to 207's window normal; build-backdrop.cs places the plane with the same angles.
var dorm = GameObject.Find("In-Scene Objects/工厂建筑群/01 建筑与构筑物/大型厂房/WorkersDormitory").transform;
const float WindowX = -6f, Turn = 25f, LookUp = 5f, HFov = 110f;
const int W = 4096, H = 3072;
var main = Camera.main;
var go = new GameObject("207 View Camera") { hideFlags = HideFlags.HideAndDontSave };
var cam = go.AddComponent<Camera>();
var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
hd.volumeLayerMask = main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>().volumeLayerMask;
hd.antialiasing = UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
cam.nearClipPlane = 0.05f; cam.farClipPlane = 3000;
cam.fieldOfView = 2 * Mathf.Atan(Mathf.Tan(HFov * 0.5f * Mathf.Deg2Rad) * H / W) * Mathf.Rad2Deg;
var yaw = Quaternion.Euler(0, dorm.eulerAngles.y, 0);
cam.transform.position = dorm.position + yaw * new Vector3(WindowX, 3.52f + 1.68f, -5.25f);
cam.transform.rotation = yaw * Quaternion.Euler(-LookUp, 180 + Turn, 0);
var info = "camera " + cam.transform.position.ToString("F2") + " vfov " + cam.fieldOfView.ToString("F2");
var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
cam.targetTexture = rt;
var path = "Assets/Art Resources/Environment/Room207/Room207_WindowView.png";
try {
  for (int i = 0; i < 6; i++) cam.Render();
  var prev = RenderTexture.active; RenderTexture.active = rt;
  var img = new Texture2D(W, H, TextureFormat.RGB24, false);
  img.ReadPixels(new Rect(0, 0, W, H), 0, 0); img.Apply();
  System.IO.File.WriteAllBytes(path, ImageConversion.EncodeToPNG(img));
  UnityEngine.Object.DestroyImmediate(img); RenderTexture.active = prev;
} finally {
  cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
}
AssetDatabase.ImportAsset(path);
var ti = (TextureImporter)AssetImporter.GetAtPath(path);
ti.maxTextureSize = 4096; ti.npotScale = TextureImporterNPOTScale.None; ti.textureCompression = TextureImporterCompression.CompressedHQ;
ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.sRGBTexture = true;
ti.SaveAndReimport();
return info;
