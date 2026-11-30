// Renders the preview shots in ./Previews from a temporary camera (HideAndDontSave, the scene stays clean).
// Each shot: name, camera position and look-at target in guardhouse local space (metres, floor = 0, +z is the
// service window wall, +x the observation window wall), vertical FOV 80 like Main Camera, eye height 1.68.
var gh = GameObject.Find("Guard Post/Guardhouse_Rebuilt").transform;
var main = Camera.main;
var probe = GameObject.Find("Guard Post/Window Glass/Guardhouse Reflection Probe").GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData>();
probe.enabled = false; probe.enabled = true;
var shots = new (string name, Vector3 pos, Vector3 look)[] {
  ("inside-corner", new Vector3(-1.6f, 1.68f, -1.2f), new Vector3(2.4f, 1.3f, 1.6f)),
  ("inside-service-window", new Vector3(1.2f, 1.68f, 0.2f), new Vector3(1.2f, 1.8f, 2.4f)),
  ("inside-observation-window", new Vector3(0.6f, 1.68f, 0f), new Vector3(2.8f, 1.9f, 0f)),
  ("outside-service-window", new Vector3(1.2f, 1.68f, 6.0f), new Vector3(1.2f, 1.7f, 2.4f)),
  ("outside-observation-window", new Vector3(6.5f, 1.68f, 0f), new Vector3(2.8f, 1.8f, 0f)),
  ("outside-corner-angled", new Vector3(6.0f, 1.68f, 6.0f), new Vector3(2.4f, 1.6f, 1.8f)),
};
var go = new GameObject("Guardhouse Preview Camera") { hideFlags = HideFlags.HideAndDontSave };
var cam = go.AddComponent<Camera>();
var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
hd.volumeLayerMask = main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>().volumeLayerMask;
hd.antialiasing = UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
cam.nearClipPlane = 0.05f; cam.farClipPlane = 3000; cam.fieldOfView = 80;
int w = 1600, h = 900;
var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
cam.targetTexture = rt;
var files = new System.Collections.Generic.List<string>();
System.IO.Directory.CreateDirectory("ArtSource/Guardhouse/WindowGlass/Previews");
try {
  foreach (var s in shots) {
    cam.transform.position = gh.TransformPoint(s.pos);
    cam.transform.rotation = Quaternion.LookRotation(gh.TransformPoint(s.look) - cam.transform.position, Vector3.up);
    for (int i = 0; i < 8; i++) cam.Render();
    var prev = RenderTexture.active; RenderTexture.active = rt;
    var img = new Texture2D(w, h, TextureFormat.RGB24, false);
    img.ReadPixels(new Rect(0, 0, w, h), 0, 0); img.Apply();
    var file = "ArtSource/Guardhouse/WindowGlass/Previews/" + s.name + ".png";
    System.IO.File.WriteAllBytes(file, ImageConversion.EncodeToPNG(img));
    files.Add(file);
    UnityEngine.Object.DestroyImmediate(img); RenderTexture.active = prev;
  }
} finally {
  cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
}
return files;
