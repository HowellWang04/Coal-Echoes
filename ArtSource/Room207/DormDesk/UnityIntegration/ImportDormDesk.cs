// Method body executed through Unity MCP execute_code. Sets up the dorm desk textures and HDRP/Lit materials,
// following ArtSource/Props/GuardhouseFurniture/UnityIntegration/ImportFurniture.cs. No prefab and no scene change;
// the desk is placed in 207 by PlaceDormDesk.cs.
const string Folder = "Assets/Art Resources/Environment/Room207/DormDesk";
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
    importer.wrapMode = TextureWrapMode.Clamp;
    importer.SaveAndReimport();
}
var result = new System.Collections.Generic.List<string>();
foreach (var piece in new[]{"DormDesk", "DormDeskDrawer"})
{
    string modelPath = Folder + "/Models/" + piece + ".fbx";
    var modelImporter = (ModelImporter)AssetImporter.GetAtPath(modelPath);
    modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
    modelImporter.SaveAndReimport();
    string matPath = Folder + "/Materials/" + piece + "_PaintedWood.mat";
    var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
    if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, matPath); }
    System.Func<string, Texture2D> tex = n => AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/" + piece + "_" + n + ".png");
    m.SetColor("_BaseColor", Color.white);
    m.SetTexture("_BaseColorMap", tex("BaseColor"));
    m.SetTexture("_NormalMap", tex("Normal")); m.SetFloat("_NormalScale", 1f);
    m.SetTexture("_MaskMap", tex("HDRP_Mask"));
    m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1);
    m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
    UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(m);
    EditorUtility.SetDirty(m);
    var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
    var mf = model.GetComponentInChildren<MeshFilter>();
    result.Add(piece + " root rot " + model.transform.localEulerAngles + " child " + mf.name + " rot " + mf.transform.localEulerAngles + " mesh bounds " + mf.sharedMesh.bounds.min.ToString("F3") + " .. " + mf.sharedMesh.bounds.max.ToString("F3"));
}
AssetDatabase.SaveAssets();
return string.Join("\n", result);
