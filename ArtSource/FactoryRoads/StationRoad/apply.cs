// Adds the two paths to the foothill cableway station under 工厂支路 from route.json (route.py). Run in the editor
// (Unity MCP execute_code); rerunning replaces both paths, does not save the scene.
var dir="ArtSource/FactoryRoads/StationRoad/";
var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main Game Scene.unity");
if(EditorApplication.isPlaying||!scene.isLoaded) throw new System.Exception("Main Game Scene not loaded in edit mode");
var route=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(dir+"route.json"));
var objects=GameObject.Find("In-Scene Objects").transform;
var parent=objects.Find("工厂支路");
var laneIn=objects.Find("工厂道路向内").gameObject;
var sample=parent.Find("支路 至料仓").GetComponent<MeshRenderer>();
var pathMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art Resources/Environment/FactoryRoads/DirtPath05/DirtPathSpline.mat");

Undo.IncrementCurrentGroup(); int group=Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Cableway station road");
System.Func<string,Newtonsoft.Json.Linq.JToken,float,AnimationCurve,FactoryDirtRoadSpline> build=(name,knots,width,taper)=>{
    var old=parent.Find(name); if(old!=null) Undo.DestroyObjectImmediate(old.gameObject);
    var go=new GameObject(name); Undo.RegisterCreatedObjectUndo(go,"Cableway station road");
    go.transform.SetParent(parent,false); go.layer=laneIn.layer;
    var c=go.AddComponent<UnityEngine.Splines.SplineContainer>(); var s=c.Spline; s.Clear();
    foreach(var k in knots){
        var p=go.transform.InverseTransformPoint(new Vector3((float)k["p"][0],(float)k["p"][1],(float)k["p"][2]));
        var ti=go.transform.InverseTransformDirection(new Vector3((float)k["tin"][0],(float)k["tin"][1],(float)k["tin"][2]));
        var to=go.transform.InverseTransformDirection(new Vector3((float)k["tout"][0],(float)k["tout"][1],(float)k["tout"][2]));
        s.Add(new UnityEngine.Splines.BezierKnot(p,ti,to,Quaternion.identity),UnityEngine.Splines.TangentMode.Broken); }
    var road=go.AddComponent<FactoryDirtRoadSpline>(); road.width=width; road.textureLength=width*4f; road.textureOffset=0f; road.endFade=4f;
    if(taper!=null) road.widthMultiplier=taper;
    var mr=go.GetComponent<MeshRenderer>(); mr.sharedMaterial=pathMat; mr.shadowCastingMode=sample.shadowCastingMode; mr.receiveShadows=sample.receiveShadows;
    GameObjectUtility.SetStaticEditorFlags(go,GameObjectUtility.GetStaticEditorFlags(laneIn));
    road.Rebuild(); return road; };

// trunk: 5.5 m like the other branches across the yard, narrowing to the footpath width before coal pile B
float tw=(float)route["trunkWidth"], pw=(float)route["pathWidth"];
float t0=(float)route["trunkTaper"][0], t1=(float)route["trunkTaper"][1];
var taper=new AnimationCurve(new Keyframe(0,1),new Keyframe(t0,1),new Keyframe(t1,pw/tw),new Keyframe(1,pw/tw));
for(int i=0;i<taper.length;i++){ AnimationUtility.SetKeyLeftTangentMode(taper,i,AnimationUtility.TangentMode.ClampedAuto); AnimationUtility.SetKeyRightTangentMode(taper,i,AnimationUtility.TangentMode.ClampedAuto); }
var trunk=build("支路 至索道站 LineB",route["trunk"],tw,taper);
var branch=build("支路 至索道站 LineA",route["branch"],pw,null);

Undo.CollapseUndoOperations(group);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
return new{trunkLength=trunk.GetComponent<UnityEngine.Splines.SplineContainer>().CalculateLength(),branchLength=branch.GetComponent<UnityEngine.Splines.SplineContainer>().CalculateLength(),undoGroup=group,saved=false};
