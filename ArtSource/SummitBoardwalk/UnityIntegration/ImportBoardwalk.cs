// Method body executed through Unity MCP execute_code. Sets up the Weathered Planks textures and the HDRP/Lit wood
// material, following ArtSource/Room207/DormDesk/UnityIntegration/ImportDormDesk.cs. The boards' UVs run past 0..1,
// so the textures repeat. No scene change; PlaceBoardwalk.cs puts the model in the scene.
const string Folder = "Assets/Art Resources/Environment/SummitBoardwalk";
if (EditorApplication.isPlaying) return "Exit Play Mode first.";
AssetDatabase.Refresh();
foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[]{Folder + "/Textures"}))
{
    string path = AssetDatabase.GUIDToAssetPath(guid);
    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
    string name = System.IO.Path.GetFileNameWithoutExtension(path);
    importer.textureType = name.EndsWith("_Normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
    importer.sRGBTexture = name.EndsWith("_BaseColor");
    importer.alphaSource = TextureImporterAlphaSource.FromInput;
    importer.maxTextureSize = 2048;
    importer.wrapMode = TextureWrapMode.Repeat;
    importer.SaveAndReimport();
}
string modelPath = Folder + "/Models/SummitBoardwalk.fbx";
var modelImporter = (ModelImporter)AssetImporter.GetAtPath(modelPath);
modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
modelImporter.isReadable = false;
modelImporter.SaveAndReimport();
string matPath = Folder + "/Materials/SummitBoardwalk_WeatheredWood.mat";
var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, matPath); }
System.Func<string, Texture2D> tex = n => AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/WeatheredPlanks_" + n);
m.SetColor("_BaseColor", Color.white);
m.SetTexture("_BaseColorMap", tex("BaseColor.jpg"));
m.SetTexture("_NormalMap", tex("Normal.jpg")); m.SetFloat("_NormalScale", 1f);
m.SetTexture("_MaskMap", tex("HDRP_Mask.png"));
m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1);
m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(m);
EditorUtility.SetDirty(m);
AssetDatabase.SaveAssets();
var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
var lines = new System.Collections.Generic.List<string>{"root rot " + model.transform.localEulerAngles + " scale " + model.transform.localScale};
foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
    lines.Add(mf.name + " rot " + mf.transform.localEulerAngles + " scale " + mf.transform.localScale + " bounds " + mf.sharedMesh.bounds.min.ToString("F3") + " .. " + mf.sharedMesh.bounds.max.ToString("F3") + " submeshes " + mf.sharedMesh.subMeshCount);
return string.Join("\n", lines);
