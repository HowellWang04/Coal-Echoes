// Method body executed through Unity MCP execute_code. Imports the drive motor textures,
// creates HDRP/Lit materials and saves the prefab without touching any scene.
const string Folder = "Assets/Art Resources/Environment/Cableway/CablewayDriveMotor";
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
    importer.maxTextureSize = name.StartsWith("Paint") ? 2048 : 1024;
    importer.wrapMode = TextureWrapMode.Repeat;
    importer.SaveAndReimport();
}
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
mats["Motor_GreyGreenPaint"] = make("Motor_GreyGreenPaint", "Paint", .3f, 0f);
mats["Motor_RustySteel"] = make("Motor_RustySteel", "Steel", .3f, .6f);
mats["Motor_SafetyYellow"] = make("Motor_SafetyYellow", "Yellow", .35f, 0f);
mats["Motor_Rubber"] = make("Motor_Rubber", "Rubber", .15f, 0f);

var source = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Models/DriveMotor.fbx");
var root = new GameObject("CablewayDriveMotor");
var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
model.name = "Model";
model.transform.SetParent(root.transform, false);
var renderers = model.GetComponentsInChildren<MeshRenderer>();
var used = new System.Collections.Generic.List<string>();
foreach (var r in renderers)
{
    r.sharedMaterials = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(r.sharedMaterials, m => mats[m.name]));
    used.Add(r.name + ":" + string.Join(",", System.Linq.Enumerable.Select(r.sharedMaterials, m => m.name)));
}
var b = renderers[0].bounds;
foreach (var r in renderers) b.Encapsulate(r.bounds);
// Pivot at the centre of the skid's underside so the drive stands on whatever it is placed on.
model.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
var rotor = model.transform.Find("Rotor");
var rotorMesh = rotor.GetComponent<MeshFilter>().sharedMesh.bounds;
// The ItemUsePoint prompt sits just above the gearbox's filler cap (Blender x .50, y -.09, top z .735).
var anchor = new GameObject("OilFillerAnchor").transform;
anchor.SetParent(root.transform, false);
bool saved;
var result = new {
    size = b.size.ToString("F3"),
    renderers = used,
    rotorLocalPos = rotor.localPosition.ToString("F3"),
    rotorLocalRot = rotor.localEulerAngles.ToString("F2"),
    rotorMeshSize = rotorMesh.size.ToString("F3"),
    modelChildren = string.Join(",", System.Linq.Enumerable.Select(System.Linq.Enumerable.Cast<Transform>(model.transform), t => t.name + t.localEulerAngles.ToString("F1")))
};
// The filler is the topmost point of the gearbox; find it from the mesh rather than trusting the axis mapping.
var gear = model.transform.Find("Gearbox").GetComponent<MeshFilter>();
Vector3 top = Vector3.negativeInfinity;
foreach (var v in gear.sharedMesh.vertices) { var w = gear.transform.TransformPoint(v); if (w.y > top.y) top = w; }
anchor.position = top + Vector3.up * .08f;
PrefabUtility.SaveAsPrefabAsset(root, Folder + "/CablewayDriveMotor.prefab", out saved);
UnityEngine.Object.DestroyImmediate(root);
AssetDatabase.SaveAssets();
return new { saved, result, anchor = top.ToString("F3") };
