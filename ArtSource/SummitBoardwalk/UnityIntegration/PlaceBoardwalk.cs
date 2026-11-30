// Method body executed through Unity MCP execute_code. Puts the boardwalk model behind the summit station at the origin
// recorded in Survey/site.json: In-Scene Objects/山顶栈道/SummitBoardwalk, a model prefab instance. The visible mesh gets
// the weathered wood and the station foundation concrete; the collision mesh keeps only a MeshCollider (renderer off).
// Rebuilds SummitBoardwalk if it exists. Does not save the scene.
const string Folder = "Assets/Art Resources/Environment/SummitBoardwalk";
if (EditorApplication.isPlaying) return "Exit Play Mode first.";
var site = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../ArtSource/SummitBoardwalk/Survey/site.json")));
var inv = System.Globalization.CultureInfo.InvariantCulture;
var o = System.Text.RegularExpressions.Regex.Match(site, "\"origin\": \\[([^\\]]+)\\]").Groups[1].Value.Split(',');
float rotY = float.Parse(System.Text.RegularExpressions.Regex.Match(site, "\"rotation_y\": ([-0-9.]+)").Groups[1].Value, inv);
var origin = new Vector3(float.Parse(o[0], inv), float.Parse(o[1], inv), float.Parse(o[2], inv));

var objects = GameObject.Find("In-Scene Objects").transform;
var group = objects.Find("山顶栈道");
if (group == null)
{
    group = new GameObject("山顶栈道").transform;
    Undo.RegisterCreatedObjectUndo(group.gameObject, "Create 山顶栈道");
    group.SetParent(objects, false);
}
var old = group.Find("SummitBoardwalk");
if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

var model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Models/SummitBoardwalk.fbx");
var go = (GameObject)PrefabUtility.InstantiatePrefab(model, group);
Undo.RegisterCreatedObjectUndo(go, "Place SummitBoardwalk");
go.name = "SummitBoardwalk";
go.transform.SetPositionAndRotation(origin, Quaternion.Euler(0, rotY, 0));
var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;

var visual = go.transform.Find("SummitBoardwalk").GetComponent<MeshRenderer>();
visual.sharedMaterials = new[]
{
    AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/SummitBoardwalk_WeatheredWood.mat"),
    AssetDatabase.LoadAssetAtPath<Material>("Assets/Art Resources/Environment/Cableway/CablewaySummitStation/SummitFoundation_Concrete.mat"),
};
GameObjectUtility.SetStaticEditorFlags(visual.gameObject, flags);

var collision = go.transform.Find("SummitBoardwalk_Collision");
collision.GetComponent<MeshRenderer>().enabled = false;
var mc = collision.gameObject.AddComponent<MeshCollider>();
mc.sharedMesh = collision.GetComponent<MeshFilter>().sharedMesh;
GameObjectUtility.SetStaticEditorFlags(collision.gameObject, StaticEditorFlags.BatchingStatic);

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
return $"placed at {origin.ToString("F3")} rotY {rotY:F2}; visual bounds {visual.bounds.min.ToString("F1")} .. {visual.bounds.max.ToString("F1")}";
