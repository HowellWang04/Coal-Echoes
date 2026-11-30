// Imports the three textures from make_door_textures.py, builds the material Dorm_MainDoor_OldPaint and puts it on the
// painted parts of the two main entrance leaves in the scene, in place of the flat Dorm_FrameGreen. Safe to re-run.
// The material is HDRP/Lit with object-space triplanar mapping, copied from the guardhouse wall material so the mapping
// keywords come with it: the leaves' own UVs are a box projection and cannot carry a picture of the whole door.
var folder = "Assets/Art Resources/Environment/WorkersDormitory/MainDoor";
const float DoorW = 2.84f, DoorH = 2.55f, DoorBottom = 0.48f;      // must match make_door_textures.py and the leaf meshes
AssetDatabase.Refresh();
var normalImporter = (TextureImporter)AssetImporter.GetAtPath(folder + "/Dorm_MainDoor_Normal.png");
if (normalImporter.textureType != TextureImporterType.NormalMap) { normalImporter.textureType = TextureImporterType.NormalMap; normalImporter.SaveAndReimport(); }
var maskImporter = (TextureImporter)AssetImporter.GetAtPath(folder + "/Dorm_MainDoor_HDRP_Mask.png");
if (maskImporter.sRGBTexture) { maskImporter.sRGBTexture = false; maskImporter.SaveAndReimport(); }

var path = folder + "/Dorm_MainDoor_OldPaint.mat";
var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
if (mat == null) {
  mat = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Art Resources/Environment/Gate Area/Guardhouse_Rebuilt/PolyHaven/GH_Wall_ConcreteWall007.mat"));
  mat.name = "Dorm_MainDoor_OldPaint";
  AssetDatabase.CreateAsset(mat, path);
}
mat.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/Dorm_MainDoor_BaseColor.png"));
mat.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/Dorm_MainDoor_Normal.png"));
mat.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/Dorm_MainDoor_HDRP_Mask.png"));
// u runs across both leaves with the meeting edge (object x = 0) in the middle, v from the bottom edge to the top.
mat.SetTextureScale("_BaseColorMap", new Vector2(1f / DoorW, 1f / DoorH));
mat.SetTextureOffset("_BaseColorMap", new Vector2(0.5f, -DoorBottom / DoorH));
mat.SetColor("_BaseColor", Color.white);
mat.SetFloat("_NormalScale", 0.6f);
mat.SetFloat("_Metallic", 1f);                                    // the mask's red channel decides, bare steel only
mat.SetFloat("_SmoothnessRemapMin", 0f); mat.SetFloat("_SmoothnessRemapMax", 1f);
mat.SetFloat("_AORemapMin", 0f); mat.SetFloat("_AORemapMax", 1f);
mat.SetFloat("_DoubleSidedEnable", 1f);
UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(mat);
EditorUtility.SetDirty(mat);
AssetDatabase.SaveAssets();

var dorm = GameObject.Find("In-Scene Objects/工厂建筑群/01 建筑与构筑物/大型厂房/WorkersDormitory").transform;
var report = new System.Text.StringBuilder();
foreach (var hinge in new[]{ "MainDoorLeft_Hinge.001", "MainDoorRight_Hinge.001" }) {
  var renderer = dorm.Find(hinge).GetChild(0).GetComponent<MeshRenderer>();
  var mats = renderer.sharedMaterials;
  for (int i = 0; i < mats.Length; i++) if (mats[i].name == "Dorm_FrameGreen" || mats[i] == mat) mats[i] = mat;
  Undo.RecordObject(renderer, "Weathered main door");
  renderer.sharedMaterials = mats;
  PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
  report.AppendLine(renderer.name + ": " + string.Join(" | ", System.Linq.Enumerable.Select(mats, m => m.name)));
}
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(dorm.gameObject.scene);
report.AppendLine("uvBase=" + mat.GetFloat("_UVBase") + " objectSpace=" + mat.GetFloat("_ObjectSpaceUVMapping") + " keywords=" + string.Join(",", mat.shaderKeywords));
return report.ToString();
