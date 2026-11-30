// One-off Unity MCP execute_code script, run in edit mode: renders the three "Scene rendered with shaders and environment treatment"
// shots of the 09 Terrain Pipeline board from a temporary copy of Main Camera. Edit mode and Play Mode (after Continue) give the same
// picture from these heights. The handheld camera model is left out and the temporary camera is destroyed at the end.
var outDir = @"D:\Development\Game Dev\Project\Grad App Project\Coal Echoes\ArtSource\Portfolio\TerrainFigures\Renders\";
var src = GameObject.Find("Player/Main Camera").GetComponent<Camera>();
var go = new GameObject("TempValleyCamera"); go.hideFlags = HideFlags.DontSave;
var cam = go.AddComponent<Camera>();
EditorUtility.CopySerialized(src, cam);
var hd = go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
EditorUtility.CopySerialized(src.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(), hd);
cam.cullingMask &= ~(1 << LayerMask.NameToLayer("CameraModel"));
cam.enabled = false;
cam.farClipPlane = 6000;                                                       // the player camera stops short of the far ridges
var shots = new (string name, int w, int h, float fov, Vector3 pos, Vector3 at)[] {
    // over the ridge east of the plant, the plant's dust below and the cableway mountains behind
    ("9.4_Rendered_Valley_1", 3620, 1810, 60f, new Vector3(-2050f, -300f, -1850f), new Vector3(-2500f, -330f, -1600f)),
    // about 30 m above the far side of the highway, looking across it at the fork where the access road
    // winds up to the factory gate. Higher up the valley's fog layer washes the road out.
    ("9.5_Rendered_Valley_2", 3640, 1750, 55f, new Vector3(-1908f, -452f, -1428f), new Vector3(-2030f, -474f, -1540f)),
    // over the middle of the highway, the road and the ridge on the left
    ("9.6_Rendered_Valley_3", 3640, 1750, 55f, new Vector3(-1920f, -450f, -1470f), new Vector3(-1700f, -480f, -1790f)),
};
foreach (var s in shots)
{
    go.transform.position = s.pos; go.transform.LookAt(s.at); cam.fieldOfView = s.fov;
    var rt = new RenderTexture(s.w, s.h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
    cam.targetTexture = rt; cam.aspect = (float)s.w / s.h;
    for (int i = 0; i < 24; i++) cam.Render();
    RenderTexture.active = rt;
    var tex = new Texture2D(s.w, s.h, TextureFormat.RGB24, false);
    tex.ReadPixels(new Rect(0, 0, s.w, s.h), 0, 0); tex.Apply();
    System.IO.File.WriteAllBytes(outDir + s.name + ".png", tex.EncodeToPNG());
    RenderTexture.active = null; cam.targetTexture = null;
    UnityEngine.Object.DestroyImmediate(tex); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
}
UnityEngine.Object.DestroyImmediate(go);
return "written " + shots.Length;
