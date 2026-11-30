// Unity MCP execute_code body. Sets the FBX import (no materials, no animation), then rebuilds
// In-Scene Objects/山顶矿洞/MineHeadframe at the portal's layout frame on the foundation top and assigns the existing concrete,
// rusty steel materials by submesh, hides the collision mesh behind a MeshCollider and moves the cart under
// the tower. Does not save the scene.
const string Model = "Assets/Art Resources/Environment/MineHeadframe/Models/MineHeadframe.fbx";
if (EditorApplication.isPlaying) throw new System.Exception("Exit Play Mode first");
AssetDatabase.Refresh();
AssetDatabase.ImportAsset(Model, ImportAssetOptions.ForceUpdate);
var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
importer.materialImportMode = ModelImporterMaterialImportMode.None;
importer.importAnimation = false;
importer.importCameras = false;
importer.importLights = false;
importer.SaveAndReimport();

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var world = System.Linq.Enumerable.Single(scene.GetRootGameObjects(), g => g.name == "In-Scene Objects").transform;
var station = world.Find("索道群/站房/CablewaySummitStation");
var foundation = station.Find("StationFoundation").GetComponent<MeshFilter>();
float top = foundation.transform.TransformPoint(new Vector3(0, foundation.sharedMesh.bounds.max.y, 0)).y;

Material M(string path) { var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) throw new System.Exception("Missing " + path); return m; }
// The station shell's steel with the seamless maps from make_seamless_steel.py
Material HeadframeSteel()
{
    const string Folder = "Assets/Art Resources/Environment/MineHeadframe/";
    const string Path = Folder + "MineHeadframe_Steel.mat";
    Texture2D Map(string name, TextureImporterType type, bool srgb)
    {
        string file = Folder + "Textures/MineHeadframe_Steel_" + name + ".png";
        AssetDatabase.ImportAsset(file);
        var t = (TextureImporter)AssetImporter.GetAtPath(file);
        t.textureType = type;
        t.sRGBTexture = srgb;
        t.wrapMode = TextureWrapMode.Repeat;
        t.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
    }
    var material = AssetDatabase.LoadAssetAtPath<Material>(Path);
    if (material == null)
    {
        material = new Material(M("Assets/Art Resources/Environment/Cableway/CablewayStationShell/Materials/Station_Steel.mat"));
        AssetDatabase.CreateAsset(material, Path);
    }
    material.SetTexture("_BaseColorMap", Map("BaseColor", TextureImporterType.Default, true));
    material.SetTexture("_NormalMap", Map("Normal", TextureImporterType.NormalMap, false));
    material.SetTexture("_MaskMap", Map("HDRP_Mask", TextureImporterType.Default, false));
    EditorUtility.SetDirty(material);
    AssetDatabase.SaveAssets();
    return material;
}
var concrete = M("Assets/Art Resources/Environment/Cableway/CablewaySummitStation/SummitFoundation_Concrete.mat");
var steel = HeadframeSteel();

Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Place mine headframe");
var group = world.Find("山顶矿洞");
var old = group.Find("MineHeadframe");
if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model), group);
Undo.RegisterCreatedObjectUndo(instance, "Place mine headframe");
instance.name = "MineHeadframe";
// The model is built in the portal's layout frame; put it where layout.json's placement puts that frame.
var place = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText("ArtSource/MinePortal/layout.json"))["placement"];
var turn = station.rotation * Quaternion.Euler(0, (float)place["turn_deg"], 0);
var frameOrigin = station.position + (float)place["offset_uv"][0] * station.right + (float)place["offset_uv"][1] * station.forward;
instance.transform.SetPositionAndRotation(new Vector3(frameOrigin.x, top, frameOrigin.z), turn);
var flags = GameObjectUtility.GetStaticEditorFlags(group.Find("MinePortal").gameObject);
var body = instance.transform.Find("MineHeadframe").GetComponent<MeshRenderer>();
body.sharedMaterials = new[] { concrete, steel };
PrefabUtility.RecordPrefabInstancePropertyModifications(body);   // otherwise the next FBX import drops the materials
var collision = instance.transform.Find("MineHeadframe_Collision");
collision.GetComponent<MeshRenderer>().enabled = false;
var wall = collision.gameObject.AddComponent<MeshCollider>();
wall.sharedMesh = collision.GetComponent<MeshFilter>().sharedMesh;
PrefabUtility.RecordPrefabInstancePropertyModifications(collision.GetComponent<MeshRenderer>());
foreach (var t in instance.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
collision.gameObject.layer = 2;   // Ignore Raycast: the player still collides, the level 4 echoes look past the gangway walls

// The tower stands over the cart, so the cart moves up the track from where the portal's FBX leaves it. Yard falls 1%.
var cart = group.Find("MinePortal/MineCart");
cart.localPosition = new Vector3(0f, -0.02f, 2.05f);
PrefabUtility.RecordPrefabInstancePropertyModifications(cart);
return body.bounds.ToString();
