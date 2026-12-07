// One-off Unity MCP execute_code script, run in edit mode: renders the gate shots with the wall posters from a temporary copy of Main Camera.
// The handheld camera model is left out and the temporary camera is destroyed at the end, so the scene stays clean.
var outDir = @"D:\Development\Game Dev\Project\Grad App Project\Coal Echoes\ArtSource\Portfolio\GateCover\Renders";
var src = GameObject.Find("Player/Main Camera").GetComponent<Camera>();
var go = new GameObject("TempCoverCamera"); go.hideFlags = HideFlags.DontSave;
var cam = go.AddComponent<Camera>();
EditorUtility.CopySerialized(src, cam);
var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
EditorUtility.CopySerialized(src.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(), hd);
cam.cullingMask &= ~(1 << LayerMask.NameToLayer("CameraModel"));
cam.enabled = false;
var shots = new (string name, int w, int h, float fov, Vector3 pos, Vector3 at)[] {
("image131_gate_wide", 3840, 1828, 60f, new Vector3(-2214.88f, -429.3f, -1726.70f), new Vector3(-2229.69f, -427.8f, -1724.36f)),
("image200_motorcycle", 2828, 1386, 60f, new Vector3(-2217.73f, -429.7f, -1727.07f), new Vector3(-2232.71f, -430.1f, -1726.29f)),
("6.21_Build_Wall_Posters", 2980, 1440, 80f, new Vector3(-2221.83f, -429.2f, -1732.78f), new Vector3(-2229.01f, -428.4f, -1729.63f)),
("image144_explore", 1549, 866, 62f, new Vector3(-2262f, -429.2f, -1757f), new Vector3(-2320f, -426f, -1830f)),
("4.1_Curve_Gate", 1552, 817, 62f, new Vector3(-2222.6f, -429.1f, -1723.6f), new Vector3(-2230.5f, -428.5f, -1730.2f)),
};
foreach (var s in shots) {
  go.transform.position = s.pos; go.transform.LookAt(s.at); cam.fieldOfView = s.fov;
  var rt = new RenderTexture(s.w, s.h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
  cam.targetTexture = rt; cam.aspect = (float)s.w / s.h;
  for (int i = 0; i < 24; i++) cam.Render();
  RenderTexture.active = rt;
  var tex = new Texture2D(s.w, s.h, TextureFormat.RGB24, false);
  tex.ReadPixels(new Rect(0, 0, s.w, s.h), 0, 0); tex.Apply();
  System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, s.name + ".png"), tex.EncodeToPNG());
  RenderTexture.active = null; cam.targetTexture = null;
  UnityEngine.Object.DestroyImmediate(tex); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
}
UnityEngine.Object.DestroyImmediate(go);
return "written " + shots.Length;
