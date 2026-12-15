// Method body executed through Unity MCP execute_code. Sets up the street lamp textures and HDRP/Lit materials, remaps
// the FBX materials and saves StreetLamp.prefab with colliders and static flags. Follows
// ArtSource/Flagpole/UnityIntegration/ImportFlagpole.cs. No scene change; ReplaceStreetLights.cs swaps the old lamps.
const string Folder = "Assets/Art Resources/Environment/StreetLamp";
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

System.Func<string, Material> lit = matName =>
{
    string matPath = Folder + "/Materials/" + matName + ".mat";
    var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
    if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, matPath); }
    m.SetFloat("_SupportDecals", 1f);
    return m;
};
var mats = new System.Collections.Generic.Dictionary<string, Material>();
foreach (var part in new[]{"Wood", "Metal"})
{
    var m = lit("StreetLamp_" + part);
    System.Func<string, Texture2D> tex = n => AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/StreetLamp_" + part + "_" + n + ".png");
    m.SetColor("_BaseColor", Color.white);
    m.SetTexture("_BaseColorMap", tex("BaseColor"));
    m.SetTexture("_NormalMap", tex("Normal")); m.SetFloat("_NormalScale", 1f);
    m.SetTexture("_MaskMap", tex("HDRP_Mask"));
    m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1);
    m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
    mats["StreetLamp_" + part] = m;
}
var glass = lit("StreetLamp_Glass");          // milk-glass bulb, unlit: the factory has no power
glass.SetColor("_BaseColor", new Color(.55f, .53f, .47f).gamma);
glass.SetFloat("_Metallic", 0); glass.SetFloat("_Smoothness", .7f);
mats["StreetLamp_Glass"] = glass;
var wire = lit("StreetLamp_Wire");            // tarred cloth-covered wire, also used by the line spans
wire.SetColor("_BaseColor", new Color(.03f, .028f, .026f).gamma);
wire.SetFloat("_Metallic", 0); wire.SetFloat("_Smoothness", .4f);
mats["StreetLamp_Wire"] = wire;
foreach (var m in mats.Values)
{
    UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(m);
    EditorUtility.SetDirty(m);
}
AssetDatabase.SaveAssets();

string modelPath = Folder + "/Models/StreetLamp.fbx";
var modelImporter = (ModelImporter)AssetImporter.GetAtPath(modelPath);
modelImporter.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
modelImporter.materialLocation = ModelImporterMaterialLocation.InPrefab;
foreach (var pair in mats)
    modelImporter.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
modelImporter.SaveAndReimport();

var result = new System.Collections.Generic.List<string>();
var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
result.Add("root rot " + model.transform.localEulerAngles + " scale " + model.transform.localScale);
foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
{
    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
    result.Add(r.name + " rot " + r.transform.localEulerAngles + " scale " + r.transform.localScale + " bounds " + mesh.bounds.min.ToString("F3") + " .. " + mesh.bounds.max.ToString("F3") + " mat " + r.sharedMaterial.name);
}

// Prefab: the model plus a capsule round the pole and a box round the concrete stub at its foot (Unity -X side).
var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
var pole = inst.AddComponent<CapsuleCollider>(); pole.direction = 1; pole.radius = .15f; pole.center = new Vector3(0, 4.2f, 0); pole.height = 8.4f;
var stub = inst.AddComponent<BoxCollider>(); stub.center = new Vector3(-.222f, .95f, 0); stub.size = new Vector3(.18f, 1.9f, .18f);
foreach (var t in inst.GetComponentsInChildren<Transform>(true))
    GameObjectUtility.SetStaticEditorFlags(t.gameObject, (StaticEditorFlags)~0);
PrefabUtility.SaveAsPrefabAsset(inst, Folder + "/StreetLamp.prefab");
UnityEngine.Object.DestroyImmediate(inst);
AssetDatabase.SaveAssets();
return string.Join("\n", result);
