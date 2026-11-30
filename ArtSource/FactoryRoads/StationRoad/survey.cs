// Writes the inputs for route.py: survey.json (terrain heights on a 0.5 m grid around the coal yard and the foothill
// station, plus mesh corner points of the station, coal piles, C_10, C_9, tower 01 and the plastic fence), blocked.json
// (1 where a collider stands 0.3-2.1 m above the ground) and lanes.json (both main road lanes every metre).
// Run in the editor (Unity MCP execute_code) before grading; rerunning after grade.cs surveys the graded ground.
var dir="ArtSource/FactoryRoads/StationRoad/";
var inv=System.Globalization.CultureInfo.InvariantCulture;
var t=Terrain.activeTerrains.First(x=>x.name=="Main Terrain"&&x.transform.parent.name=="Tile 0,-2");
var tp=t.GetPosition();
float x0=-2440,x1=-2385,z0=-1995,z1=-1900,st=0.5f;
int nx=(int)((x1-x0)/st)+1,nz=(int)((z1-z0)/st)+1;
var h=new System.Collections.Generic.List<string>();var blocked=new System.Collections.Generic.List<string>();
for(int j=0;j<nz;j++)for(int i=0;i<nx;i++){
    var w=new Vector3(x0+i*st,0,z0+j*st);float y=t.SampleHeight(w)+tp.y;h.Add(y.ToString("F3",inv));
    var cols=Physics.OverlapBox(new Vector3(w.x,y+1.2f,w.z),new Vector3(0.25f,0.9f,0.25f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
    blocked.Add(cols.Any(c=>!(c is TerrainCollider))?"1":"0");}
// corner points of every mesh bound, for drawing footprints and keeping the grading off the station
var objects=new System.Collections.Generic.List<string>();
System.Action<string,GameObject> add=(n,g)=>{var pts=new System.Collections.Generic.List<string>();
    foreach(var mf in g.GetComponentsInChildren<MeshFilter>()){if(mf.sharedMesh==null)continue;var b=mf.sharedMesh.bounds;
        foreach(var sx in new[]{-1,1})foreach(var sy in new[]{-1,1})foreach(var sz in new[]{-1,1}){
            var p=mf.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3(sx,sy,sz)));pts.Add(string.Format(inv,"[{0:F2},{1:F2}]",p.x,p.z));}}
    objects.Add("\""+n+"\":["+string.Join(",",pts)+"]");};
foreach(var n in new[]{"CablewayStationShell_LineA","CablewayStationShell_LineB","CablewayStationRollerFrame_LineA","CablewayStationRollerFrame_LineB","CablewayReturnTerminal"})
    add(n,GameObject.Find("In-Scene Objects/索道群/站房/CablewayFoothillStation/"+n));
foreach(Transform c in GameObject.Find("In-Scene Objects/工厂建筑群/05 堆放物与杂物/煤堆").transform){var lg=c.GetComponent<LODGroup>();add(c.name,lg!=null?lg.GetLODs()[0].renderers[0].gameObject:c.gameObject);}
add("C_10",GameObject.Find("SM_ConcreteHouse_Pack_2_C_10"));add("C_9",GameObject.Find("SM_ConcreteHouse_Pack_2_C_9"));
add("Tower01",GameObject.Find("In-Scene Objects/索道群/塔架/CablewayTower_01"));add("fence42",GameObject.Find("SM_PlasticFences42"));
System.IO.File.WriteAllText(dir+"survey.json",string.Format(inv,"{{\"x0\":{0},\"z0\":{1},\"step\":{2},\"nx\":{3},\"nz\":{4},\"h\":[{5}],\"objects\":{{{6}}}}}",x0,z0,st,nx,nz,string.Join(",",h),string.Join(",",objects)));
System.IO.File.WriteAllText(dir+"blocked.json","["+string.Join(",",blocked)+"]");
var objs=GameObject.Find("In-Scene Objects").transform;var lanes=new System.Collections.Generic.List<string>();
foreach(var n in new[]{"工厂道路向内","工厂道路向外"}){
    var c=objs.Find(n).GetComponent<UnityEngine.Splines.SplineContainer>();float L=c.CalculateLength();var pts=new System.Collections.Generic.List<string>();
    for(float d=0;d<=L;d+=1f){Vector3 p=c.EvaluatePosition(d/L);pts.Add(string.Format(inv,"[{0:F2},{1:F2}]",p.x,p.z));}
    lanes.Add("\""+n+"\":["+string.Join(",",pts)+"]");}
System.IO.File.WriteAllText(dir+"lanes.json","{"+string.Join(",",lanes)+"}",new System.Text.UTF8Encoding(false));
return new{nx,nz,objects=objects.Count};
