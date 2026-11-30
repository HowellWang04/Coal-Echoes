// Builds what the Room 207 door opens onto, and hangs the door so it can swing: a short stretch of corridor outside
// the door wall (floor, ceiling, the wall across the way with its dado and a closed door facing 207, both ends and the
// near side closed), the room's reflection probe widened to cover it, and a hinge under Door that carries the leaf
// and the handle, with a SwingDoor that the leaf's ItemUsePoint opens. Re-running rebuilds the corridor, the probe's
// proxy and the hinge; run it again after build-shell.cs, which rebuilds Door without the hinge, and after
// build-lighting.cs, which rebuilds the probe at its room size.
// 207 local space as in build-shell.cs: door wall z -3..-3.24, the corridor runs along x beyond it.
var room = GameObject.Find("In-Scene Objects/室内空间/207").transform;
const float H = 2.9f, T = 0.24f, P = 0.012f;
const float Z0 = -3.24f, Z1 = -5.04f, Len = 5f;                // near face, far face, half length
const float DoorHalf = 0.45f, DoorTop = 2.05f, DadoTop = 1.2f, CW = 0.07f;
const float OpenAngle = 95f;                                    // positive swings the free edge out into the corridor

var folder = "Assets/Art Resources/Environment/Room207";
var lime = AssetDatabase.LoadAssetAtPath<Material>(folder + "/Room207_WallLime.mat");
var dado = AssetDatabase.LoadAssetAtPath<Material>(folder + "/Room207_DadoPaint.mat");
var floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art Resources/Environment/Gate Area/Guardhouse_Rebuilt/PolyHaven/GH_Concrete_FloorWorn001.mat");
Material doorMat = null;
foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Art Resources/Environment/Gate Area/Guardhouse_Rebuilt/Guardhouse_Rebuilt.glb"))
  if (o is Material m && m.name == "GH_BlueGrey_PaintedWood") doorMat = m;

UnityEngine.ProBuilder.ProBuilderMesh Box(string name, Transform parent, Vector3 min, Vector3 max, Material mat) {
  var pb = UnityEngine.ProBuilder.ShapeGenerator.GenerateCube(UnityEngine.ProBuilder.PivotLocation.Center, max - min);
  var c = (min + max) * 0.5f;
  var pos = new System.Collections.Generic.List<Vector3>(pb.positions);
  for (int i = 0; i < pos.Count; i++) pos[i] += c;
  pb.positions = pos;
  pb.SetMaterial(pb.faces, mat);
  pb.ToMesh(); pb.Refresh();
  pb.gameObject.name = name;
  Undo.RegisterCreatedObjectUndo(pb.gameObject, "Build 207 corridor");
  pb.transform.SetParent(parent, false);
  return pb;
}
GameObject Merge(string name, Transform parent, Material mat, params (Vector3 min, Vector3 max)[] boxes) {
  var parts = new System.Collections.Generic.List<UnityEngine.ProBuilder.ProBuilderMesh>();
  foreach (var b in boxes) parts.Add(Box(name, parent, b.min, b.max, mat));
  if (parts.Count > 1) {
    UnityEngine.ProBuilder.MeshOperations.CombineMeshes.Combine(parts, parts[0]);
    for (int i = 1; i < parts.Count; i++) Undo.DestroyObjectImmediate(parts[i].gameObject);
    parts[0].ToMesh(); parts[0].Refresh();
  }
  return parts[0].gameObject;
}
(Vector3, Vector3) B(float x0, float y0, float z0, float x1, float y1, float z1) => (new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));

// Corridor. Nobody walks here, so nothing has a collider.
var oldCorridor = room.Find("Corridor"); if (oldCorridor) Undo.DestroyObjectImmediate(oldCorridor.gameObject);
var corridorGo = new GameObject("Corridor"); Undo.RegisterCreatedObjectUndo(corridorGo, "Build 207 corridor");
var corridor = corridorGo.transform; corridor.SetParent(room, false);
Merge("Corridor Floor", corridor, floorMat, B(-Len - T, -0.2f, Z1 - T, Len + T, 0, Z0));
Merge("Corridor Ceiling", corridor, lime, B(-Len - T, H, Z1 - T, Len + T, H + 0.2f, Z0));
Merge("Corridor Walls", corridor, lime,
  B(-Len, 0, Z1 - T, -DoorHalf, H, Z1), B(DoorHalf, 0, Z1 - T, Len, H, Z1), B(-DoorHalf, DoorTop, Z1 - T, DoorHalf, H, Z1),
  B(-Len - T, 0, Z1 - T, -Len, H, Z0), B(Len, 0, Z1 - T, Len + T, H, Z0),
  B(-Len, 0, Z0, -2.24f, H, Z0 + T), B(2.24f, 0, Z0, Len, H, Z0 + T));
Merge("Corridor Dado", corridor, dado,
  B(-Len, 0, Z1, -DoorHalf - CW, DadoTop, Z1 + P), B(DoorHalf + CW, 0, Z1, Len, DadoTop, Z1 + P));
Merge("Facing Door Casing", corridor, doorMat,
  B(-DoorHalf - CW, 0, Z1, -DoorHalf, DoorTop + CW, Z1 + 0.03f), B(DoorHalf, 0, Z1, DoorHalf + CW, DoorTop + CW, Z1 + 0.03f),
  B(-DoorHalf, DoorTop, Z1, DoorHalf, DoorTop + CW, Z1 + 0.03f));
Merge("Facing Door Leaf", corridor, doorMat, B(-DoorHalf - 0.005f, 0, Z1 - 0.10f, DoorHalf + 0.005f, DoorTop + 0.005f, Z1 - 0.06f));

// The room's reflection probe has to reach the corridor, or everything past the door wall falls back to the sky's
// reflection and goes pale orange. Its influence box grows to take the corridor in; reflections are still projected
// onto the room's own box, kept on a proxy volume, so nothing changes inside the room.
var probeT = room.Find("Lighting/Room Reflection Probe");
var probe = probeT.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData>();
var oldProxy = probeT.Find("Room Reflection Proxy");
var roomBox = oldProxy ? oldProxy.GetComponent<UnityEngine.Rendering.HighDefinition.ReflectionProxyVolumeComponent>().proxyVolume.boxSize : probe.influenceVolume.boxSize;
if (oldProxy) Undo.DestroyObjectImmediate(oldProxy.gameObject);
var proxyGo = new GameObject("Room Reflection Proxy"); Undo.RegisterCreatedObjectUndo(proxyGo, "Build 207 corridor");
proxyGo.transform.SetParent(probeT, false);
var proxy = proxyGo.AddComponent<UnityEngine.Rendering.HighDefinition.ReflectionProxyVolumeComponent>();
var proxySo = new SerializedObject(proxy);
proxySo.FindProperty("m_ProxyVolume.m_Shape").enumValueIndex = 0;
proxySo.FindProperty("m_ProxyVolume.m_BoxSize").vector3Value = roomBox;
proxySo.ApplyModifiedPropertiesWithoutUndo();
Undo.RecordObject(probe, "Build 207 corridor");
probe.proxyVolume = proxy;
var probeSo = new SerializedObject(probe);
var reach = new Vector3((Len + T) * 2f + 0.72f, roomBox.y, (-Z1 + T) * 2f + 0.64f);   // the box is centred on the probe
probeSo.FindProperty("m_ProbeSettings.proxySettings.useInfluenceVolumeAsProxyVolume").boolValue = false;
probeSo.FindProperty("m_ProbeSettings.influence.m_BoxSize").vector3Value = reach;
probeSo.ApplyModifiedPropertiesWithoutUndo();
probeT.GetComponent<ReflectionProbe>().size = reach;
probe.enabled = false; probe.enabled = true;

// Hinge on the edge away from the handle, at the leaf's corridor face, so the leaf clears the jamb as it swings out.
var door = room.Find("Door");
var leaf = door.Find("Door Leaf") ?? door.Find("Door Hinge/Door Leaf");
var handle = door.Find("Door Handle") ?? door.Find("Door Hinge/Door Handle");
Undo.SetTransformParent(leaf, door, "Build 207 corridor"); Undo.SetTransformParent(handle, door, "Build 207 corridor");
var oldHinge = door.Find("Door Hinge"); if (oldHinge) Undo.DestroyObjectImmediate(oldHinge.gameObject);
var hingeGo = new GameObject("Door Hinge"); Undo.RegisterCreatedObjectUndo(hingeGo, "Build 207 corridor");
var hinge = hingeGo.transform; hinge.SetParent(door, false);
hinge.localPosition = new Vector3(-DoorHalf - 0.005f, 0, -3.10f);
Undo.SetTransformParent(leaf, hinge, "Build 207 corridor"); Undo.SetTransformParent(handle, hinge, "Build 207 corridor");

var swing = hingeGo.AddComponent<SwingDoor>();
var so = new SerializedObject(swing);
so.FindProperty("hinge").objectReferenceValue = hinge;
so.FindProperty("openAngle").floatValue = OpenAngle;
so.FindProperty("duration").floatValue = 1.4f;
so.FindProperty("delay").floatValue = 0.15f;
so.ApplyModifiedPropertiesWithoutUndo();

// The leaf's use point opens it; the old hinge's listener went with the old hinge.
var usePoint = leaf.GetComponent<ItemUsePoint>();
var onUsed = (UnityEngine.Events.UnityEvent)typeof(ItemUsePoint).GetField("onUsed", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).GetValue(usePoint);
for (int i = onUsed.GetPersistentEventCount() - 1; i >= 0; i--)
  if (onUsed.GetPersistentTarget(i) == null || onUsed.GetPersistentMethodName(i) == "Open") UnityEditor.Events.UnityEventTools.RemovePersistentListener(onUsed, i);
UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(onUsed, swing.Open);
EditorUtility.SetDirty(usePoint);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(room.gameObject.scene);

var report = new System.Text.StringBuilder();
foreach (var r in corridor.GetComponentsInChildren<MeshRenderer>()) report.AppendLine(r.name + " verts=" + r.GetComponent<MeshFilter>().sharedMesh.vertexCount + " mat=" + r.sharedMaterial.name);
report.AppendLine("hinge local=" + hinge.localPosition.ToString("F3") + " leaf local=" + leaf.localPosition.ToString("F3") + " listeners=" + onUsed.GetPersistentEventCount());
return report.ToString();
