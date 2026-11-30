// First step of 207: creates In-Scene Objects/室内空间/207 under the dormitory, 90 m below ground, and copies the
// bunk beds and lockers from 室内空间/卧室/room back to real size. The originals are not touched.
// 207 shares the dormitory's yaw turned 180 degrees, so its +z (toward the window) is the dormitory's rear,
// where the real second-floor window looks out on the cableway. Run once; the desk comes from
// ../DormDesk/UnityIntegration/PlaceDormDesk.cs, the rest from build-shell.cs, build-props.cs and build-lighting.cs.
var parent = GameObject.Find("In-Scene Objects/室内空间").transform;
if (parent.Find("207") != null) return "207 already exists";
var dorm = GameObject.Find("In-Scene Objects/工厂建筑群/01 建筑与构筑物/大型厂房/WorkersDormitory").transform;
var root = new GameObject("207");
Undo.RegisterCreatedObjectUndo(root, "Create 207");
root.transform.SetParent(parent, false);
root.transform.position = new Vector3(dorm.position.x, -520f, dorm.position.z);
root.transform.rotation = Quaternion.Euler(0, dorm.eulerAngles.y + 180f, 0);
var furniture = new GameObject("Furniture"); Undo.RegisterCreatedObjectUndo(furniture, "Create 207");
furniture.transform.SetParent(root.transform, false);
var room = GameObject.Find("In-Scene Objects/室内空间/卧室/room").transform;
// Duplicating through the pasteboard keeps the model prefab links and the extra parts added to the beds.
GameObject Dup(string srcName, string newName) {
  Selection.activeGameObject = room.Find(srcName).gameObject;
  Unsupported.DuplicateGameObjectsUsingPasteboard();
  var copy = Selection.activeGameObject;
  Undo.SetTransformParent(copy.transform, furniture.transform, "Parent " + newName);
  copy.name = newName;
  return copy;
}
void Place(GameObject g, Vector3 lp, float yaw, Vector3 ls, float pitch = 0) {
  g.transform.localPosition = lp; g.transform.localRotation = Quaternion.Euler(pitch, yaw, 0); g.transform.localScale = ls;
}
// Beds: SM_Bed_01a was scaled 2.51 in 卧室; at 1 the bunk is 1.06 x 2.10 m, upper deck about 1.9 m high.
Place(Dup("bed", "Bunk Bed Left"), new Vector3(-1.43f, 0, 1.9f), 0, Vector3.one);
Place(Dup("bed (1)", "Bunk Bed Right"), new Vector3(1.43f, 0, 1.9f), 180, Vector3.one);
// Lockers: the FBX imports at scale 100 and stands 2.05 m; 87.8 brings it to 1.8 m. locer02 has four doors.
float ls = 100f * 1.8f / 2.05f;
Place(Dup("locer02", "Locker Left"), new Vector3(-1.75f, 0, -2.2f), 90, Vector3.one * ls, 270);
Place(Dup("locer03 (1)", "Locker Right"), new Vector3(1.75f, 0, -2.2f), -90, Vector3.one * ls, 270);
Selection.activeGameObject = root;
return "207 at " + root.transform.position.ToString("F2");
