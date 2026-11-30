// Unity MCP execute_code body. Sets the FBX import (no materials, no animation), then rebuilds
// In-Scene Objects/山顶矿洞/MinePortal at the layout origin, turned as layout.json's placement, and assigns the
// existing concrete, plank, rusty steel and black materials by submesh. No colliders: the yard is out of reach.
// Does not save the scene.
const string Model = "Assets/Art Resources/Environment/MinePortal/Models/MinePortal.fbx";
if (EditorApplication.isPlaying) throw new System.Exception("Exit Play Mode first");
AssetDatabase.ImportAsset(Model, ImportAssetOptions.ForceUpdate);
var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
importer.materialImportMode = ModelImporterMaterialImportMode.None;
importer.importAnimation = false;
importer.importCameras = false;
importer.importLights = false;
importer.SaveAndReimport();

var L = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText("ArtSource/MinePortal/layout.json"));
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var world = scene.GetRootGameObjects().Single(g => g.name == "In-Scene Objects").transform;
var station = world.Find("索道群/站房/CablewaySummitStation");
var foundation = station.Find("StationFoundation").GetComponent<MeshFilter>();
float top = foundation.transform.TransformPoint(new Vector3(0, foundation.sharedMesh.bounds.max.y, 0)).y;
// The layout frame on the station (see layout.json placement).
var place = L["placement"];
var turn = station.rotation * Quaternion.Euler(0, (float)place["turn_deg"], 0);
var frameOrigin = station.position + (float)place["offset_uv"][0] * station.right + (float)place["offset_uv"][1] * station.forward;
var origin = frameOrigin + (float)L["origin_uv"][0] * (turn * Vector3.right) + (float)L["origin_uv"][1] * (turn * Vector3.forward);
origin.y = top + (float)L["floor"];

Material M(string path) => AssetDatabase.LoadAssetAtPath<Material>(path) ?? throw new System.Exception("Missing " + path);
var concrete = M("Assets/Art Resources/Environment/Cableway/CablewaySummitStation/SummitFoundation_Concrete.mat");
var wood = M("Assets/Art Resources/Environment/SummitBoardwalk/Materials/SummitBoardwalk_WeatheredWood.mat");
var steel = M("Assets/Art Resources/Environment/Cableway/CablewayDriveMotor/Materials/Motor_RustySteel.mat");
var black = M("Assets/Art Resources/Environment/FactoryRoadTunnel/TunnelBlack.mat");

Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Place summit mine portal");
var group = world.Find("山顶矿洞");
if (group == null)
{
    group = new GameObject("山顶矿洞").transform;
    Undo.RegisterCreatedObjectUndo(group.gameObject, "Place summit mine portal");
    group.SetParent(world, false);
}
var old = group.Find("MinePortal");
if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model), group);
Undo.RegisterCreatedObjectUndo(instance, "Place summit mine portal");
instance.name = "MinePortal";
instance.transform.SetPositionAndRotation(origin, turn);
var flags = StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic;
foreach (var r in instance.GetComponentsInChildren<MeshRenderer>())
{
    r.sharedMaterials = r.name == "MineCart" ? new[] { steel } : new[] { concrete, wood, steel, black };
    GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags);
    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
}
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
return new
{
    position = origin.ToString("F2"),
    yaw = station.eulerAngles.y,
    renderers = instance.GetComponentsInChildren<MeshRenderer>().Select(r => r.name + ":" + r.GetComponent<MeshFilter>().sharedMesh.subMeshCount + " submeshes").ToArray()
};
