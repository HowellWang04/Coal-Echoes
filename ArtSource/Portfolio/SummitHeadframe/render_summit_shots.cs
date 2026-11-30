// One-off Unity MCP execute_code script, run in Play Mode only: renders the portfolio shots of the summit with the headframe.
// Sets day or night, recaptures the guardhouse window probe, shoots each pose with a copy of Main Camera, and leaves nothing behind after Play Mode.
if (!UnityEditor.EditorApplication.isPlaying) return "not playing, nothing done";
// The main menu keeps the opening's clear air until Continue; shooting before that loses the haze.
foreach (var v in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
  if (v.name == "Opening Sky Volume" && v.isActiveAndEnabled) return "still on the main menu: run MainMenuUIManager.ContinueGame() first";
var outDir = @"D:\Development\Game Dev\Project\Grad App Project\Coal Echoes\ArtSource\Portfolio\SummitHeadframe\Renders";
var night = false;   // true for the night shot; one Play Mode call per lighting state
var moon = UnityEngine.Object.FindFirstObjectByType<MoonlightController>();
moon.SetNight(night);
foreach (var p in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.HDProbe>(FindObjectsSortMode.None))
  if (p.name == "Guardhouse Reflection Probe") { p.enabled = false; p.enabled = true; }
Camera main = null;
foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (c.name == "Main Camera") main = c;
var go = new GameObject("PortfolioShotCamera");
var cam = go.AddComponent<Camera>(); cam.CopyFrom(main);
var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(); main.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>().CopyTo(hd);
cam.enabled = true;
var shots = new (string name, int w, int h, float fov, Vector3 pos, Vector3 at)[] {
// day
("6.10_Build_Summit_Headframe", 1827, 1225, 70f, new Vector3(-2698f, -194.2f, -961f), new Vector3(-2690f, -212f, -1000f)),
("6.12_Build_Station_Deck", 2916, 1691, 80f, new Vector3(-2688.71f, -212.1f, -1021.67f), new Vector3(-2685.90f, -211.2f, -1001.56f)),
// night
// ("6.26_Night_Summit_Ridge", 3290, 1519, 60f, new Vector3(-2722f, -190.5f, -973.5f), new Vector3(-2673f, -200.1f, -989f)),
};
RenderTexture rt = null;
int idx = -1, readyFrame = 0;
UnityEditor.EditorApplication.CallbackFunction step = null;
step = () => {
  if (!UnityEditor.EditorApplication.isPlaying) { UnityEditor.EditorApplication.update -= step; return; }
  if (idx >= 0 && Time.frameCount < readyFrame) return;   // editor updates tick faster than frames
  if (idx >= 0) {
    RenderTexture.active = rt; var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = null;
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, shots[idx].name + ".png"), tex.EncodeToPNG());
    UnityEngine.Object.DestroyImmediate(tex);
    cam.targetTexture = null; rt.Release();
  }
  idx++;
  if (idx >= shots.Length) { UnityEditor.EditorApplication.update -= step; UnityEngine.Object.Destroy(go); return; }
  var s = shots[idx];
  rt = new RenderTexture(s.w, s.h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create();
  cam.targetTexture = rt; cam.fieldOfView = s.fov;
  go.transform.position = s.pos; go.transform.LookAt(s.at);
  readyFrame = Time.frameCount + 120;
};
UnityEditor.EditorApplication.update += step;
return "started " + shots.Length;
