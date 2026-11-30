// Builds the shell of In-Scene Objects/室内空间/207 with ProBuilder: floor, ceiling, four walls with a window and a door
// opening, green dado, window sill, window frame and glass, door frame and leaf. Re-running rebuilds these objects.
// 207 local space: metres, floor top at y = 0, interior x -2..2, z -3..3, +z toward the window wall, door wall at z = -3.
// Every piece keeps its object origin at the 207 origin, so the object-space triplanar wall materials stay continuous
// and the height-based weathering in the guardhouse wall texture lines up with the floor.
var room = GameObject.Find("In-Scene Objects/室内空间/207").transform;
const float W = 2f, D = 3f, H = 2.9f, T = 0.24f;               // half width, half depth, clear height, wall thickness
const float WinHalf = 0.59f, Sill = 0.85f, WinTop = 2.39f;    // window opening, same size as the dormitory's
const float DoorHalf = 0.45f, DoorTop = 2.05f, DadoTop = 1.2f;
var folder = "Assets/Art Resources/Environment/Room207";
if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Art Resources/Environment", "Room207");

Material MakeMat(string name, System.Func<Material> create, System.Action<Material> setup) {
  var path = folder + "/" + name + ".mat";
  var m = AssetDatabase.LoadAssetAtPath<Material>(path);
  if (m == null) { m = create(); m.name = name; AssetDatabase.CreateAsset(m, path); }
  setup(m); EditorUtility.SetDirty(m); return m;
}
Material GlbMat(string glb, string name) {
  foreach (var o in AssetDatabase.LoadAllAssetsAtPath(glb)) if (o is Material m && m.name == name) return m;
  throw new System.Exception("missing " + name);
}
var ghWall = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art Resources/Environment/Gate Area/Guardhouse_Rebuilt/PolyHaven/GH_Wall_ConcreteWall007.mat");
var floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art Resources/Environment/Gate Area/Guardhouse_Rebuilt/PolyHaven/GH_Concrete_FloorWorn001.mat");
// The guardhouse scan averages a dark beige; a tint above 1 lifts it to an aged whitewash, slightly cooled.
var lime = MakeMat("Room207_WallLime", () => new Material(ghWall), m => {
  m.SetColor("_BaseColor", new Color(1.47f, 1.47f, 1.62f)); m.SetFloat("_NormalScale", 1.0f);
});
var dado = MakeMat("Room207_DadoPaint", () => new Material(ghWall), m => {
  m.SetColor("_BaseColor", new Color(0.46f, 0.64f, 0.53f)); m.SetFloat("_NormalScale", 0.5f);
  m.SetFloat("_SmoothnessRemapMin", 0.25f); m.SetFloat("_SmoothnessRemapMax", 0.62f);
});
var glass = MakeMat("Room207_WindowGlass", () => new Material(Shader.Find("HDRP/Lit")), m => {
  m.SetFloat("_SurfaceType", 1); m.SetFloat("_BlendMode", 0);
  // Dark and thin: a lighter glass catches the sunlight spot outside and veils the view.
  m.SetColor("_BaseColor", new Color(0.04f, 0.045f, 0.04f, 0.18f));
  m.SetFloat("_Smoothness", 0.7f); m.SetFloat("_Metallic", 0);
  m.SetFloat("_DoubleSidedEnable", 1);
  UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(m);
});
var dormGlb = "Assets/Art Resources/Environment/WorkersDormitory/WorkersDormitory.glb";
var ghGlb = "Assets/Art Resources/Environment/Gate Area/Guardhouse_Rebuilt/Guardhouse_Rebuilt.glb";
var frameMat = GlbMat(dormGlb, "Dorm_FrameGreen");
var doorMat = GlbMat(ghGlb, "GH_BlueGrey_PaintedWood");
var lockMat = GlbMat(ghGlb, "GH_TarnishedLock");
AssetDatabase.SaveAssets();

foreach (var n in new[]{"Room Shell", "Window", "Door"}) { var old = room.Find(n); if (old) Undo.DestroyObjectImmediate(old.gameObject); }
Transform Group(string name, Transform parent) {
  var g = new GameObject(name); Undo.RegisterCreatedObjectUndo(g, "Build 207 shell");
  g.transform.SetParent(parent, false); return g.transform;
}
// Box from min to max corner in 207 local space; the object sits at its parent's origin.
UnityEngine.ProBuilder.ProBuilderMesh Box(string name, Transform parent, Vector3 min, Vector3 max, Material mat, bool stretchUV = false) {
  var pb = UnityEngine.ProBuilder.ShapeGenerator.GenerateCube(UnityEngine.ProBuilder.PivotLocation.Center, max - min);
  var c = (min + max) * 0.5f;
  var pos = new System.Collections.Generic.List<Vector3>(pb.positions);
  for (int i = 0; i < pos.Count; i++) pos[i] += c;
  pb.positions = pos;
  if (stretchUV) foreach (var f in pb.faces) { var u = f.uv; u.fill = UnityEngine.ProBuilder.AutoUnwrapSettings.Fill.Stretch; f.uv = u; }
  pb.SetMaterial(pb.faces, mat);
  pb.ToMesh(); pb.Refresh();
  pb.gameObject.name = name;
  Undo.RegisterCreatedObjectUndo(pb.gameObject, "Build 207 shell");
  pb.transform.SetParent(parent, false);
  return pb;
}
// Several boxes merged into one ProBuilder mesh.
GameObject Merge(string name, Transform parent, Material mat, bool collider, params (Vector3 min, Vector3 max)[] boxes) {
  var parts = new System.Collections.Generic.List<UnityEngine.ProBuilder.ProBuilderMesh>();
  foreach (var b in boxes) parts.Add(Box(name, parent, b.min, b.max, mat));
  if (parts.Count > 1) {
    UnityEngine.ProBuilder.MeshOperations.CombineMeshes.Combine(parts, parts[0]);
    for (int i = 1; i < parts.Count; i++) Undo.DestroyObjectImmediate(parts[i].gameObject);
    parts[0].ToMesh(); parts[0].Refresh();
  }
  if (collider) parts[0].gameObject.AddComponent<MeshCollider>();
  return parts[0].gameObject;
}
(Vector3, Vector3) B(float x0, float y0, float z0, float x1, float y1, float z1) => (new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));

var shell = Group("Room Shell", room);
Merge("Floor", shell, floorMat, true, B(-W - T, -0.2f, -D - T, W + T, 0, D + T));
Merge("Ceiling", shell, lime, true, B(-W - T, H, -D - T, W + T, H + 0.2f, D + T));
Merge("Wall Left", shell, lime, true, B(-W - T, 0, -D - T, -W, H, D + T));
Merge("Wall Right", shell, lime, true, B(W, 0, -D - T, W + T, H, D + T));
Merge("Wall Window", shell, lime, true,
  B(-W, 0, D, -WinHalf, H, D + T), B(WinHalf, 0, D, W, H, D + T),
  B(-WinHalf, 0, D, WinHalf, Sill, D + T), B(-WinHalf, WinTop, D, WinHalf, H, D + T));
Merge("Wall Door", shell, lime, true,
  B(-W, 0, -D - T, -DoorHalf, H, -D), B(DoorHalf, 0, -D - T, W, H, -D), B(-DoorHalf, DoorTop, -D - T, DoorHalf, H, -D));
const float P = 0.012f;                                          // dado paint layer, proud of the plaster
Merge("Dado", shell, dado, false,
  B(-W, 0, -D, -W + P, DadoTop, D), B(W - P, 0, -D, W, DadoTop, D),
  B(-W, 0, D - P, -WinHalf, DadoTop, D), B(WinHalf, 0, D - P, W, DadoTop, D), B(-WinHalf, 0, D - P, WinHalf, Sill, D),
  B(-W, 0, -D, -DoorHalf - 0.07f, DadoTop, -D + P), B(DoorHalf + 0.07f, 0, -D, W, DadoTop, -D + P));

// Window: sill board inside, frame and four panes near the outer face, laid out like the dormitory's windows.
var window = Group("Window", room);
Merge("Window Sill", window, floorMat, true, B(-WinHalf - 0.06f, Sill - 0.04f, D - 0.05f, WinHalf + 0.06f, Sill, D + 0.12f));
const float FZ0 = D + 0.10f, FZ1 = D + 0.205f, Beam = 0.065f;
float wy0 = Sill, wy1 = WinTop, split = (wy0 + wy1) * 0.5f + (wy1 - wy0) * 0.18f;
Merge("Window Frame", window, frameMat, false,
  B(-WinHalf, wy0, FZ0, -WinHalf + Beam, wy1, FZ1), B(WinHalf - Beam, wy0, FZ0, WinHalf, wy1, FZ1),
  B(-WinHalf, wy0, FZ0, WinHalf, wy0 + Beam, FZ1), B(-WinHalf, wy1 - Beam, FZ0, WinHalf, wy1, FZ1),
  B(-0.02f, wy0, FZ0 + 0.005f, 0.02f, wy1, FZ1 - 0.005f),
  B(-WinHalf, split - 0.0175f, FZ0 + 0.008f, WinHalf, split + 0.0175f, FZ1 - 0.008f));
var gz0 = (FZ0 + FZ1) * 0.5f - 0.006f; var gz1 = gz0 + 0.012f;
var panes = Merge("Window Glass", window, glass, false,
  B(-WinHalf + Beam, wy0 + Beam, gz0, -0.02f, split - 0.0175f, gz1), B(0.02f, wy0 + Beam, gz0, WinHalf - Beam, split - 0.0175f, gz1),
  B(-WinHalf + Beam, split + 0.0175f, gz0, -0.02f, wy1 - Beam, gz1), B(0.02f, split + 0.0175f, gz0, WinHalf - Beam, wy1 - Beam, gz1));
panes.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

// Door: painted wood casing on the room side and a closed leaf; the leaf's BoxCollider is for the later F interaction.
var door = Group("Door", room);
const float CW = 0.07f, CD = 0.03f;
Merge("Door Casing", door, doorMat, false,
  B(-DoorHalf - CW, 0, -D + 0.0f, -DoorHalf, DoorTop + CW, -D + CD), B(DoorHalf, 0, -D, DoorHalf + CW, DoorTop + CW, -D + CD),
  B(-DoorHalf, DoorTop, -D, DoorHalf, DoorTop + CW, -D + CD));
// The leaf fills the opening, sides tucked 5 mm into the wall, so no sliver of the void outside shows round it.
var leaf = Box("Door Leaf", door, new Vector3(-DoorHalf - 0.005f, 0, -D - 0.10f), new Vector3(DoorHalf + 0.005f, DoorTop + 0.005f, -D - 0.06f), doorMat, true);
var leafCol = leaf.gameObject.AddComponent<BoxCollider>();
leafCol.center = new Vector3(0, DoorTop * 0.5f, -D - 0.06f); leafCol.size = new Vector3(DoorHalf * 2, DoorTop, 0.12f);
Merge("Door Handle", door, lockMat, false,
  B(DoorHalf - 0.13f, 0.98f, -D - 0.06f, DoorHalf - 0.10f, 1.02f, -D - 0.0f), B(DoorHalf - 0.24f, 0.98f, -D - 0.03f, DoorHalf - 0.10f, 1.02f, -D - 0.0f));

var report = new System.Text.StringBuilder();
foreach (var r in room.GetComponentsInChildren<MeshRenderer>()) if (!r.transform.IsChildOf(room.Find("Furniture"))) report.AppendLine(r.name + " verts=" + r.GetComponent<MeshFilter>().sharedMesh.vertexCount + " mat=" + r.sharedMaterial.name);
return report.ToString();
