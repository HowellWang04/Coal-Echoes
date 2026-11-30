// Sets up the level 4 echo of the workers' dormitory, photographed from the summit lookout with a long lens.
// Run through Unity MCP execute_code; does not save the scene. Adds the stand point
// In-Scene Objects/山顶栈道/Ridge Dormitory View at the middle of the lookout floor, facing the dormitory,
// puts an EchoTrigger on WorkersDormitory, and drops the Ignore Raycast layer from the detector's occlusion
// mask so the invisible sand dune Blockers in front of the dormitory do not hide it.
// Checked from the lookout (eye 1.7 m above the floor at y -204.4, 16:9 frame): the dormitory's box reaches
// a short side of 0.19 at 210mm and 0.25 at 275mm, so 0.2 needs about 220mm and up. The station foundation hides
// it from the middle and west of the floor; it clears near the east railing around (-2698.7, -973.1).
// Focus at f/5.6 and 275mm counts from about 170 m on; the default 10 m blurs it.
var dorm = GameObject.Find("WorkersDormitory");
var rs = dorm.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
var parent = GameObject.Find("In-Scene Objects").transform.Find("山顶栈道");
var sp = new GameObject("Ridge Dormitory View");
Undo.RegisterCreatedObjectUndo(sp, "Ridge Dormitory View");
sp.transform.SetParent(parent, false);
var pos = new Vector3(-2700.43f, -204.4f + 1.7f, -972.49f);
sp.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(b.center - pos));
var echo = Undo.AddComponent<EchoTrigger>(dorm);
var so = new SerializedObject(echo);
so.FindProperty("echoId").stringValue = "ridge_dormitory";
so.FindProperty("maxDistanceOverride").floatValue = 950f;
so.FindProperty("minScreenSizeOverride").floatValue = 0.2f;
so.FindProperty("requireFocus").boolValue = true;
so.FindProperty("standPoint").objectReferenceValue = sp.transform;
so.FindProperty("standRadius").floatValue = 3.2f;
so.FindProperty("standAngle").floatValue = 2f;
so.FindProperty("scrapbookContent").stringValue = "Room 207, from the ridge they never reached.\nNot one window lit.";
so.ApplyModifiedProperties();
var det = UnityEngine.Object.FindFirstObjectByType<EchoTargetDetector>(FindObjectsInactive.Include);
var dso = new SerializedObject(det);
dso.FindProperty("occlusionMask").intValue = ~(1 << 2);
dso.ApplyModifiedProperties();
return "stand " + sp.transform.position;
