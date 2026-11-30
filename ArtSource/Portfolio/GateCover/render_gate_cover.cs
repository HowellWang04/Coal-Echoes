// One-off Unity MCP execute_code script, run in edit mode: renders the first page cover, a low camera looking along the wall past the posters and the gate to the motorcycle, with a temporary copy of Main Camera.
// The handheld camera model is left out and the temporary camera is destroyed at the end, so the scene stays clean.
var outPath = @"D:\Development\Game Dev\Project\Grad App Project\Coal Echoes\ArtSource\Portfolio\GateCover\Renders\1.1_Cover_Gate_Posters.png";
var src = GameObject.Find("Player/Main Camera").GetComponent<Camera>();
var go = new GameObject("TempCoverCamera"); go.hideFlags = HideFlags.DontSave;
var cam = go.AddComponent<Camera>();
EditorUtility.CopySerialized(src, cam);
var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
EditorUtility.CopySerialized(src.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(), hd);
go.transform.position = new Vector3(-2217.4230f, -430.2911f, -1727.2940f);   // about 0.6 m above the ground
go.transform.rotation = Quaternion.Euler(-13f, 260.7396f, 0f);                // 13 degrees up keeps the sky, the bushes and the whole motorcycle
cam.fieldOfView = 41.16f;
cam.cullingMask &= ~(1 << LayerMask.NameToLayer("CameraModel"));
cam.enabled = false;
int w = 3300, h = 900;                                                         // the 2200 x 600 cover frame at 1.5x
var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
cam.targetTexture = rt; cam.aspect = (float)w / h;
for (int i = 0; i < 24; i++) cam.Render();
RenderTexture.active = rt;
var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
System.IO.File.WriteAllBytes(outPath, tex.EncodeToPNG());
RenderTexture.active = null; cam.targetTexture = null;
UnityEngine.Object.DestroyImmediate(tex); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go);
return "written";
