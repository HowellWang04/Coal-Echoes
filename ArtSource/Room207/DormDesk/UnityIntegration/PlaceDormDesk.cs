// Method body executed through Unity MCP execute_code. Replaces the folding table copied from 卧室/room and the
// ProBuilder drawer box in 207 with the dorm desk: Furniture/Table under the window, its left drawer pulled out
// toward the room, and Map Spot inside the drawer. Does not save the scene.
// Hierarchy: Table (BoxCollider over the carcass) > Model, Table Drawer > Model, Map Spot.
const string Folder = "Assets/Art Resources/Environment/Room207/DormDesk";
const float PullOut = 0.22f, BackGap = 0.01f;
var room = GameObject.Find("In-Scene Objects/室内空间/207").transform;
var furniture = room.Find("Furniture");
foreach (var n in new[]{"Table", "Table Drawer"}) { var old = furniture.Find(n); if (old) Undo.DestroyObjectImmediate(old.gameObject); }

GameObject Empty(string name, Transform parent) {
  var g = new GameObject(name); Undo.RegisterCreatedObjectUndo(g, "Place 207 desk");
  g.transform.SetParent(parent, false); return g;
}
GameObject Model(string piece, Transform parent) {
  var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Models/" + piece + ".fbx"));
  Undo.RegisterCreatedObjectUndo(g, "Place 207 desk");
  g.name = "Model"; g.transform.SetParent(parent, false);
  foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/" + piece + "_PaintedWood.mat");
  return g;
}
Bounds LocalBounds(GameObject g, Transform space) {
  var b = new Bounds(); bool first = true;
  foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) foreach (var v in mf.sharedMesh.vertices) {
    var p = space.InverseTransformPoint(mf.transform.TransformPoint(v));
    if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p); }
  return b;
}

var table = Empty("Table", furniture);
var desk = Model("DormDesk", table.transform);
// Blender modelled the front at -Y; find where it landed so the drawers face into the room (-z in 207).
var db = LocalBounds(desk, table.transform);
bool frontAtMinZ = -db.min.z > db.max.z;          // pulls stick out past the top on the front side only
table.transform.localRotation = frontAtMinZ ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
db = LocalBounds(desk, table.transform);
float back = frontAtMinZ ? db.max.z : -db.min.z;
table.transform.localPosition = new Vector3(0, 0, 3.0f - BackGap - back);
var col = Undo.AddComponent<BoxCollider>(table);
col.center = new Vector3(0, 0.39f, (frontAtMinZ ? 1 : -1) * (back - 0.275f));
col.size = new Vector3(1.10f, 0.78f, 0.55f);

var drawerRoot = Empty("Table Drawer", table.transform);
var drawer = Model("DormDeskDrawer", drawerRoot.transform);
var front = frontAtMinZ ? Vector3.back : Vector3.forward;   // in Table space
drawerRoot.transform.localPosition = front * PullOut;
// Map Spot: on the drawer floor (Blender z 0.645), in the part that sticks out of the desk; the map is 0.18 m
// across the drawer and 0.125 m deep, so its centre sits 0.125 m behind the front board's outer face.
var dr = LocalBounds(drawer, drawerRoot.transform);
float frontFace = frontAtMinZ ? dr.min.z + 0.027f : dr.max.z - 0.027f;   // the pulls stand 27 mm proud of the board
var spot = Empty("Map Spot", drawerRoot.transform);
spot.transform.localPosition = new Vector3(dr.center.x, 0.646f, frontFace - front.z * 0.125f);
spot.transform.localRotation = frontAtMinZ ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
return "front at " + (frontAtMinZ ? "-z" : "+z") + ", table local z " + table.transform.localPosition.z.ToString("F3")
  + ", drawer bounds " + dr.min.ToString("F3") + " .. " + dr.max.ToString("F3")
  + ", map spot 207-local " + room.InverseTransformPoint(spot.transform.position).ToString("F3");
