// Render the menu photo through the newspaper print shader one stage at a time, for the portfolio.
// Run through Unity MCP execute_code in Play Mode while the newspaper menu is up (do not press Continue or Start New Game).
// Edit Mode does not reproduce the clear 1980 air of the menu: OpeningSkyMotion.Prepare outside Play Mode leaves the valley in haze.
// Each stage turns on one more part of the runtime material, in the order of the Figma cards; stage 3 is the photo on the menu.
// Paper and wear share a stage: the paper texture alone barely changes this dark frame, and the grain and fibers only show through _InkWear.
// The halftone dots are too small to show at menu size, so no stage shows them. Every stage is saved to Frames/ at 1920 x 1080 and at 3840 x 2160, the second one for close-ups. Nothing in the scene is changed.
if (!UnityEditor.EditorApplication.isPlaying)
    throw new System.InvalidOperationException("Enter Play Mode and stay on the newspaper menu before rendering the print stages.");

const string folder = @"D:\Development\Game Dev\Project\Grad App Project\Coal Echoes\ArtSource\Portfolio\NewspaperPrint\Frames\";
System.IO.Directory.CreateDirectory(folder);
var newspaper = UnityEngine.Object.FindAnyObjectByType<NewspaperMenuUI>(FindObjectsInactive.Include);
var fields = new SerializedObject(newspaper);
T Field<T>(string name) where T : UnityEngine.Object => (T)fields.FindProperty(name).objectReferenceValue;
var photo = Field<UnityEngine.UI.RawImage>("photo").rectTransform;
var paper = Field<RectTransform>("paper").rect.size;
var runtime = Field<Material>("printMaterial");

var sourceCamera = GameObject.Find("Gameplay Root/MainMenuCamera").GetComponent<Camera>();
var cameraObject = UnityEngine.Object.Instantiate(sourceCamera.gameObject);
cameraObject.hideFlags = HideFlags.HideAndDontSave;
foreach (var listener in cameraObject.GetComponents<AudioListener>()) UnityEngine.Object.DestroyImmediate(listener);
var camera = cameraObject.GetComponent<Camera>();
camera.enabled = false;
// Without temporal history a single frame would ghost, so the copy skips TAA.
cameraObject.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>().antialiasing =
    UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.None;

var material = new Material(runtime);
var sourceRT = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
var previousActive = RenderTexture.active;
bool previousSRGB = GL.sRGBWrite;
var saved = new System.Collections.Generic.List<string>();

void Save(RenderTexture target, string name)
{
    var capture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
    RenderTexture.active = target;
    capture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
    capture.Apply();
    System.IO.File.WriteAllBytes(folder + name + ".png", capture.EncodeToPNG());
    UnityEngine.Object.DestroyImmediate(capture);
    saved.Add(name);
}

void Print(string name)
{
    foreach (int scale in new[] { 1, 2 })
    {
        var output = new RenderTexture(1920 * scale, 1080 * scale, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        GL.sRGBWrite = true;
        Graphics.Blit(sourceRT, output, material);
        Save(output, name + (scale == 1 ? "" : "@2x"));
        output.Release();
        UnityEngine.Object.DestroyImmediate(output);
    }
}

try
{
    camera.targetTexture = sourceRT;
    camera.aspect = 1920f / 1080f;
    // A few frames let exposure and volumetric fog settle.
    for (int i = 0; i < 6; i++) camera.Render();
    Save(sourceRT, "1_camera");
    var upscaled = new RenderTexture(3840, 2160, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
    GL.sRGBWrite = true;
    Graphics.Blit(sourceRT, upscaled);
    Save(upscaled, "1_camera@2x");
    upscaled.Release();
    UnityEngine.Object.DestroyImmediate(upscaled);

    // Same photo rect and on-screen size as the menu before the zoom (see BakeMenuPhoto.cs).
    var position = photo.anchoredPosition;
    var size = photo.sizeDelta;
    material.SetFloat("_EffectStrength", 1);
    material.SetFloat("_DisplayScale", size.x / paper.x);
    material.SetVector("_PrintRect", new Vector4(position.x / paper.x,
        (paper.y + position.y - size.y) / paper.y, size.x / paper.x, size.y / paper.y));

    // The halftone dots keep their runtime values; at menu size they are hidden.
    material.SetFloat("_DotStrength", runtime.GetFloat("_DotStrength"));
    material.SetFloat("_DotRoughness", runtime.GetFloat("_DotRoughness"));

    // 2: ink tone only. Soften, gray, contrast; no paper texture, no wear.
    material.SetFloat("_PaperAmount", 0);
    material.SetFloat("_InkWear", 0);
    material.SetFloat("_InkDensity", 1);
    Print("2_ink_tone");

    // 3: newsprint under light, uneven ink. Every value is now the runtime one, so this is the menu photo.
    material.SetFloat("_PaperAmount", runtime.GetFloat("_PaperAmount"));
    material.SetFloat("_InkWear", runtime.GetFloat("_InkWear"));
    material.SetFloat("_InkDensity", runtime.GetFloat("_InkDensity"));
    Print("3_paper_and_worn_ink");
}
finally
{
    GL.sRGBWrite = previousSRGB;
    RenderTexture.active = previousActive;
    camera.targetTexture = null;
    UnityEngine.Object.DestroyImmediate(cameraObject);
    UnityEngine.Object.DestroyImmediate(material);
    sourceRT.Release();
    UnityEngine.Object.DestroyImmediate(sourceRT);
}
return saved;
