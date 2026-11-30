// Adds the new pieces of 207 under Furniture: coal stove, stove pipe out through the wall above the window,
// colliders on the copied beds and lockers, and 207 Spawn. The desk, its drawer and Map Spot are placed by
// ../DormDesk/UnityIntegration/PlaceDormDesk.cs. Same 207 local space as build-shell.cs.
// Re-running rebuilds the stove, pipe and spawn.
var room = GameObject.Find("In-Scene Objects/室内空间/207").transform;
var furniture = room.Find("Furniture");
Material GlbMat(string glb, string name) {
  foreach (var o in AssetDatabase.LoadAllAssetsAtPath(glb)) if (o is Material m && m.name == name) return m;
  throw new System.Exception("missing " + name);
}
var iron = GlbMat("Assets/Art Resources/Environment/Gate Area/Guardhouse_Rebuilt/Guardhouse_Rebuilt.glb", "GH_OxidizedIron");

foreach (var n in new[]{"Stove", "Stove Pipe"}) { var old = furniture.Find(n); if (old) Undo.DestroyObjectImmediate(old.gameObject); }
{ var old = room.Find("207 Spawn"); if (old) Undo.DestroyObjectImmediate(old.gameObject); }

// ProBuilder part whose vertices are moved by m, so every part keeps its origin at the 207 origin.
UnityEngine.ProBuilder.ProBuilderMesh Part(UnityEngine.ProBuilder.ProBuilderMesh pb, Matrix4x4 m, Material mat, Transform parent, string name) {
  var pos = new System.Collections.Generic.List<Vector3>(pb.positions);
  for (int i = 0; i < pos.Count; i++) pos[i] = m.MultiplyPoint3x4(pos[i]);
  pb.positions = pos;
  pb.SetMaterial(pb.faces, mat); pb.ToMesh(); pb.Refresh();
  pb.gameObject.name = name;
  pb.transform.position = Vector3.zero;   // GenerateCylinder lifts its transform by half the height
  Undo.RegisterCreatedObjectUndo(pb.gameObject, "Build 207 props");
  pb.transform.SetParent(parent, false);
  return pb;
}
UnityEngine.ProBuilder.ProBuilderMesh Box(Vector3 min, Vector3 max) => Part(
  UnityEngine.ProBuilder.ShapeGenerator.GenerateCube(UnityEngine.ProBuilder.PivotLocation.Center, max - min),
  Matrix4x4.Translate((min + max) * 0.5f), null, null, "part");
// Cylinder along +y (up), +z (toward the window) or +x, from a to a + axis * length.
UnityEngine.ProBuilder.ProBuilderMesh Cyl(Vector3 a, Vector3 axis, float length, float radius, int sides = 20) {
  var pb = UnityEngine.ProBuilder.ShapeGenerator.GenerateCylinder(UnityEngine.ProBuilder.PivotLocation.Center, sides, radius, length, 0, 1);
  var rot = Quaternion.FromToRotation(Vector3.up, axis);
  return Part(pb, Matrix4x4.TRS(a + axis * (length * 0.5f), rot, Vector3.one), null, null, "part");
}
GameObject Merge(string name, Transform parent, Material mat, params UnityEngine.ProBuilder.ProBuilderMesh[] parts) {
  foreach (var p in parts) { p.SetMaterial(p.faces, mat); p.transform.SetParent(parent, false); }
  if (parts.Length > 1) {
    UnityEngine.ProBuilder.MeshOperations.CombineMeshes.Combine(parts, parts[0]);
    for (int i = 1; i < parts.Length; i++) Undo.DestroyObjectImmediate(parts[i].gameObject);
  }
  parts[0].ToMesh(); parts[0].Refresh(); parts[0].gameObject.name = name;
  return parts[0].gameObject;
}

// Stove in the middle of the room, a little to the right so its pipe does not split the view from the door;
// ash door facing the door so it reads from the entrance.
var sc = new Vector3(0.55f, 0, -0.25f);
var legs = new System.Collections.Generic.List<UnityEngine.ProBuilder.ProBuilderMesh>();
for (int i = 0; i < 3; i++) { var a = (90 + i * 120) * Mathf.Deg2Rad; var p = sc + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.15f; legs.Add(Box(p + new Vector3(-0.02f, 0, -0.02f), p + new Vector3(0.02f, 0.11f, 0.02f))); }
var stoveParts = new System.Collections.Generic.List<UnityEngine.ProBuilder.ProBuilderMesh>(legs) {
  Cyl(sc + Vector3.up * 0.10f, Vector3.up, 0.56f, 0.19f),
  Cyl(sc + Vector3.up * 0.66f, Vector3.up, 0.04f, 0.24f),
  Cyl(sc + Vector3.up * 0.70f, Vector3.up, 0.015f, 0.12f),
  Cyl(sc + Vector3.up * 0.10f, Vector3.up, 0.03f, 0.205f),
  Box(sc + new Vector3(-0.08f, 0.16f, -0.205f), sc + new Vector3(0.08f, 0.27f, -0.18f)),
  Box(sc + new Vector3(-0.02f, 0.205f, -0.225f), sc + new Vector3(0.02f, 0.225f, -0.205f)),
};
var stove = Merge("Stove", furniture, iron, stoveParts.ToArray());
var stoveCol = stove.AddComponent<CapsuleCollider>(); stoveCol.center = sc + Vector3.up * 0.36f; stoveCol.radius = 0.24f; stoveCol.height = 0.72f;

// Pipe: up from the back of the top plate, elbow, then straight to the window wall and into it above the window.
const float PR = 0.06f, PipeY = 2.62f;
var px = sc.x; var pz = sc.z + 0.12f;
Merge("Stove Pipe", furniture, iron,
  Cyl(new Vector3(px, 0.70f, pz), Vector3.up, PipeY + PR - 0.70f, PR, 16),
  Cyl(new Vector3(px, 0.70f, pz), Vector3.up, 0.05f, PR + 0.012f, 16),
  Cyl(new Vector3(px, PipeY, pz - PR), Vector3.forward, 3.0f + 0.08f - (pz - PR), PR, 16),
  Cyl(new Vector3(px, PipeY - PR - 0.04f, pz), Vector3.up, 0.04f, PR + 0.012f, 16),
  Cyl(new Vector3(px, PipeY, pz + PR + 0.0f), Vector3.forward, 0.04f, PR + 0.012f, 16),
  Cyl(new Vector3(px, PipeY, 2.97f), Vector3.forward, 0.03f, PR + 0.035f, 16));

// Simple colliders so the player walks around the furniture instead of into it.
void BoxCol(string name, float pad = 0) {
  var t = furniture.Find(name); var col = t.GetComponent<BoxCollider>();
  if (col == null) col = Undo.AddComponent<BoxCollider>(t.gameObject);
  var b = new Bounds(); bool first = true;
  foreach (var r in t.GetComponentsInChildren<Renderer>()) foreach (var v in r.GetComponent<MeshFilter>().sharedMesh.vertices) {
    var l = t.InverseTransformPoint(r.transform.TransformPoint(v)); if (first) { b = new Bounds(l, Vector3.zero); first = false; } else b.Encapsulate(l); }
  col.center = b.center; col.size = b.size + Vector3.one * pad;
}
foreach (var n in new[]{"Bunk Bed Left", "Bunk Bed Right", "Locker Left", "Locker Right"}) BoxCol(n);

var spawn = new GameObject("207 Spawn"); Undo.RegisterCreatedObjectUndo(spawn, "Build 207 props");
spawn.transform.SetParent(room, false);
spawn.transform.localPosition = new Vector3(0, 0, -2.35f);
spawn.transform.localRotation = Quaternion.identity;
return "spawn world=" + spawn.transform.position.ToString("F3") + " yaw=" + spawn.transform.eulerAngles.y.ToString("F1");
