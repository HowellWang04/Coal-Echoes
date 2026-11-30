// Method body executed through Unity MCP execute_code. Sets up the flagpole textures and HDRP/Lit materials, remaps
// the FBX materials (the sand uses SandDune.mat), and saves Flagpole.prefab with colliders. Follows
// ArtSource/Room207/DormDesk/UnityIntegration/ImportDormDesk.cs. No scene change; PlaceFlagpole.cs places it.
const string Folder = "Assets/Art Resources/Environment/Flagpole";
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
var baked = new System.Collections.Generic.Dictionary<string, Material>();
foreach (var pair in new[]{new[]{"Flagpole_Concrete", "Plinth"}, new[]{"Flagpole_PaintedSteel", "Pole"}})
{
    var m = lit(pair[0]);
    System.Func<string, Texture2D> tex = n => AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/Flagpole_" + pair[1] + "_" + n + ".png");
    // Tints picked against the yard ground in the scene; untinted, both read too light and too clean there.
    m.SetColor("_BaseColor", pair[1] == "Plinth" ? new Color(.8f, .78f, .75f) : new Color(.85f, .82f, .78f));
    m.SetTexture("_BaseColorMap", tex("BaseColor"));
    m.SetTexture("_NormalMap", tex("Normal")); m.SetFloat("_NormalScale", 1f);
    m.SetTexture("_MaskMap", tex("HDRP_Mask"));
    m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1);
    m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1);
    baked[pair[0]] = m;
}
var rope = lit("Flagpole_Rope");
rope.SetColor("_BaseColor", new Color(.2f, .18f, .15f).gamma);   // same linear colour as the Blender rope
rope.SetFloat("_Metallic", 0); rope.SetFloat("_Smoothness", .08f);
baked["Flagpole_Rope"] = rope;
baked["SandDune"] = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art Resources/Environment/SandDune/Materials/SandDune.mat");
foreach (var m in baked.Values)
{
    UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(m);
    EditorUtility.SetDirty(m);
}
AssetDatabase.SaveAssets();

string modelPath = Folder + "/Models/Flagpole.fbx";
var modelImporter = (ModelImporter)AssetImporter.GetAtPath(modelPath);
modelImporter.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
modelImporter.materialLocation = ModelImporterMaterialLocation.InPrefab;
foreach (var pair in baked)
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

// Prefab: the model plus colliders. Two boxes for the step and the upper tier, a capsule round the pole that also
// covers the cleats, and a mesh collider on the sand so the player walks over the drift instead of through it.
var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
var step = inst.AddComponent<BoxCollider>(); step.center = new Vector3(0, .055f, 0); step.size = new Vector3(2.3f, .25f, 2.3f);
var tier = inst.AddComponent<BoxCollider>(); tier.center = new Vector3(0, .37f, 0); tier.size = new Vector3(1.4f, .42f, 1.4f);
var pole = inst.AddComponent<CapsuleCollider>(); pole.direction = 1; pole.radius = .1f; pole.center = new Vector3(0, 5.3f, 0); pole.height = 9.45f;
var sand = inst.transform.Find("Flagpole_Sand");
sand.gameObject.AddComponent<MeshCollider>().sharedMesh = sand.GetComponent<MeshFilter>().sharedMesh;
PrefabUtility.SaveAsPrefabAsset(inst, Folder + "/Flagpole.prefab");
UnityEngine.Object.DestroyImmediate(inst);
AssetDatabase.SaveAssets();
return string.Join("\n", result);
