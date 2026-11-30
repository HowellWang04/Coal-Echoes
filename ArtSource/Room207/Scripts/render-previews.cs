// Renders the preview shots in ../Previews from a temporary camera (HideAndDontSave, the scene stays clean).
// Each shot: name, camera position and look-at target in 207 local space (metres, floor = 0, +z toward the window),
// vertical FOV 80 like Main Camera, eye height 1.68; top-ortho looks straight down from just under the ceiling.
var room = GameObject.Find("In-Scene Objects/室内空间/207").transform;
var main = Camera.main;
// The realtime reflection probe only renders when enabled; refresh it so it matches the current room.
var probe = room.Find("Lighting/Room Reflection Probe").GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData>();
probe.enabled = false; probe.enabled = true;
var shots = new (string name, Vector3 pos, Vector3 look, bool ortho)[] {
  ("eye-from-door", new Vector3(0, 1.68f, -2.35f), new Vector3(0, 1.4f, 3f), false),           // from 207 Spawn
  ("eye-near-window", new Vector3(0.15f, 1.68f, 1.2f), new Vector3(0, 1.5f, 3.2f), false),
  ("eye-drawer", new Vector3(-0.1f, 1.68f, 1.45f), new Vector3(-0.25f, 0.62f, 2.35f), false),
  ("eye-to-door", new Vector3(-0.3f, 1.68f, 0.8f), new Vector3(0, 1.1f, -3f), false),
  ("eye-stove", new Vector3(-0.9f, 1.68f, -1.6f), new Vector3(0.55f, 0.6f, -0.25f), false),
  ("top-ortho", new Vector3(0, 2.85f, 0), new Vector3(0, 0, 0.0001f), true),
};
var go = new GameObject("207 Preview Camera") { hideFlags = HideFlags.HideAndDontSave };
var cam = go.AddComponent<Camera>();
var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
hd.volumeLayerMask = main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>().volumeLayerMask;
hd.antialiasing = UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
cam.nearClipPlane = 0.05f; cam.farClipPlane = 3000;
int w = 1600, h = 900;
var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
cam.targetTexture = rt;
var files = new System.Collections.Generic.List<string>();
try {
  foreach (var s in shots) {
    cam.orthographic = s.ortho; cam.orthographicSize = 3.3f; cam.fieldOfView = 80;
    cam.transform.position = room.TransformPoint(s.pos);
    cam.transform.rotation = Quaternion.LookRotation(room.TransformPoint(s.look) - cam.transform.position, s.ortho ? room.right : Vector3.up);
    // HDRP needs a few frames for exposure history and temporal effects to settle.
    for (int i = 0; i < 8; i++) cam.Render();
    var prev = RenderTexture.active; RenderTexture.active = rt;
    var img = new Texture2D(w, h, TextureFormat.RGB24, false);
    img.ReadPixels(new Rect(0, 0, w, h), 0, 0); img.Apply();
    var file = "ArtSource/Room207/Previews/" + s.name + ".png";
    System.IO.File.WriteAllBytes(file, ImageConversion.EncodeToPNG(img));
    files.Add(file);
    UnityEngine.Object.DestroyImmediate(img); RenderTexture.active = prev;
  }
} finally {
  cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
}
return files;
