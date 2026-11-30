// One-off Unity MCP execute_code script: grabs the whole Unity main window into a PNG without reading the screen,
// so other windows covering Unity do not show up. Each GUIView is drawn into a RenderTexture with the internal GrabPixels,
// flipped (it comes back upside down) and placed at its spot in the main window.
var outPath = @"D:\Development\Game Dev\Project\Grad App Project\Coal Echoes\ArtSource\Portfolio\GameScreenshots\Renders\10.3_Unity_Editor_Capture_Hub.png";
var guiView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIView");
var grab = guiView.GetMethod("GrabPixels", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
var main = EditorGUIUtility.GetMainWindowPosition();
float s = EditorGUIUtility.pixelsPerPoint;
int W = Mathf.RoundToInt(main.width * s), H = Mathf.RoundToInt(main.height * s);
var outTex = new Texture2D(W, H, TextureFormat.RGB24, false);
foreach (var v in Resources.FindObjectsOfTypeAll(guiView)) {
  var sp = (Rect)guiView.GetProperty("screenPosition").GetValue(v);
  if (sp.y < main.y - 1 || sp.yMax > main.yMax + 1) continue; // floating windows
  int w = Mathf.RoundToInt(sp.width * s), h = Mathf.RoundToInt(sp.height * s);
  var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); // sRGB here washes the colors out
  rt.Create();
  grab.Invoke(v, new object[] { rt, new Rect(0, 0, w, h) });
  var prev = RenderTexture.active; RenderTexture.active = rt;
  var t = new Texture2D(w, h, TextureFormat.RGB24, false, true);
  t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
  RenderTexture.active = prev;
  var px = t.GetPixels32(); var region = new Color[px.Length];
  for (int y = 0; y < h; y++)
    for (int x = 0; x < w; x++) { var c = px[y * w + x]; region[(h - 1 - y) * w + x] = new Color(c.r / 255f, c.g / 255f, c.b / 255f); }
  int ox = Mathf.Clamp(Mathf.RoundToInt((sp.x - main.x) * s), 0, W - w);
  int oy = Mathf.Clamp(H - Mathf.RoundToInt((sp.y - main.y) * s) - h, 0, H - h);
  outTex.SetPixels(ox, oy, w, h, region);
  UnityEngine.Object.DestroyImmediate(t); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
}
outTex.Apply();
System.IO.File.WriteAllBytes(outPath, outTex.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(outTex);
return W + "x" + H;
