// Method body executed through Unity MCP execute_code. Imports the Oil Can textures and icon,
// creates HDRP/Lit materials, saves the prefab and the backpack item without touching any scene.
const string Folder = "Assets/Art Resources/Props/OilCan";
if (EditorApplication.isPlaying) return "Exit Play Mode first.";
AssetDatabase.Refresh();
foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[]{Folder + "/Textures"}))
{
    string path = AssetDatabase.GUIDToAssetPath(guid);
    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
    string name = System.IO.Path.GetFileNameWithoutExtension(path);
    importer.textureType = name.EndsWith("_Normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
    importer.sRGBTexture = name.Contains("BaseColor");
    importer.alphaSource = TextureImporterAlphaSource.FromInput;
    importer.maxTextureSize = name.StartsWith("Paint") ? 1024 : 512;
    importer.wrapMode = TextureWrapMode.Repeat;
    importer.SaveAndReimport();
}
// Same settings as the Bolt Cutter's backpack icon.
var icon = (TextureImporter)AssetImporter.GetAtPath(Folder + "/Icons/OilCan_Icon.png");
icon.textureType = TextureImporterType.Sprite;
icon.spriteImportMode = SpriteImportMode.Single;   // new PNGs come in as Multiple, which leaves no Sprite at the path
icon.alphaIsTransparency = true;
icon.mipmapEnabled = false;
icon.maxTextureSize = 512;
icon.SaveAndReimport();

System.Func<string, Texture2D> tex = n => AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/" + n + ".png");
System.Func<string, string, float, float, Material> make = (name, prefix, smooth, metal) =>
{
    string path = Folder + "/Materials/" + name + ".mat";
    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, path); }
    m.SetColor("_BaseColor", Color.white);
    m.SetTexture("_BaseColorMap", tex(prefix + "_BaseColor"));
    m.SetFloat("_Smoothness", smooth);
    m.SetFloat("_Metallic", metal);
    m.SetTexture("_NormalMap", tex(prefix + "_Normal")); m.SetFloat("_NormalScale", .5f);
    m.SetTexture("_MaskMap", tex(prefix + "_HDRP_Mask"));
    m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1);
    m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
    UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(m);
    EditorUtility.SetDirty(m);
    return m;
};
var mats = new System.Collections.Generic.Dictionary<string, Material>();
mats["OilCan_RedPaint"] = make("OilCan_RedPaint", "Paint", .45f, 0f);
mats["OilCan_Brass"] = make("OilCan_Brass", "Brass", .55f, .9f);

var source = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Models/OilCan.fbx");
var root = new GameObject("OilCan");
var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
model.name = "Model";
model.transform.SetParent(root.transform, false);
var renderers = model.GetComponentsInChildren<MeshRenderer>();
foreach (var r in renderers)
    r.sharedMaterials = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(r.sharedMaterials, m => mats[m.name]));
var b = renderers[0].bounds;
foreach (var r in renderers) b.Encapsulate(r.bounds);
// Pivot at the centre of the can's base, not of the bounds, so the spout does not pull it off centre.
model.transform.position -= new Vector3(0f, b.min.y, 0f);
// A true-size oiler is lost beside the two-metre motor, so the model is scaled up about its base.
const float Scale = 1.5f;
model.transform.localPosition *= Scale;
model.transform.localScale = Vector3.one * Scale;
bool saved;
var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/OilCan.prefab", out saved);
UnityEngine.Object.DestroyImmediate(root);

const string itemPath = Folder + "/OilCan_BackpackItem.asset";
var item = AssetDatabase.LoadAssetAtPath<BackpackItemDefinition>(itemPath);
if (item == null) { item = ScriptableObject.CreateInstance<BackpackItemDefinition>(); AssetDatabase.CreateAsset(item, itemPath); }
var so = new SerializedObject(item);
so.FindProperty("itemId").stringValue = "oil_can";
so.FindProperty("displayName").stringValue = "Oil Can";
so.FindProperty("usage").stringValue = "A dented can of machine oil left by the motor. Some is still inside.";
so.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + "/Icons/OilCan_Icon.png");
so.FindProperty("inspectPrefab").objectReferenceValue = prefab;
so.FindProperty("inspectDistance").floatValue = .4f * Scale;
so.FindProperty("inspectMinDistance").floatValue = .22f * Scale;
so.FindProperty("inspectMaxDistance").floatValue = .8f * Scale;
so.FindProperty("inspectScale").floatValue = 1f;
so.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(item);
AssetDatabase.SaveAssets();
return new { saved, size = b.size.ToString("F3"), center = b.center.ToString("F3"), icon = so.FindProperty("icon").objectReferenceValue != null };
