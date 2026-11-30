// Grades the two ramps up the cut bank at the coal yard edge from grading.json (route.py): adds the planned height
// change to the MapMagic height source (main and draft) and to every Main and Draft terrain it touches, refreshes the
// height and splat edge caches and the natural terrain textures, rebuilds the road splines and the factory heat haze.
// Run through Unity MCP execute_code after apply.cs. Set apply=false for a dry run that only reports the changes.
// Same procedure as ../smooth-gate-road-crest.cs; nothing else stands on the graded ground, so no object is moved.
const bool apply=false;
var dir="ArtSource/FactoryRoads/StationRoad/";
var mm=UnityEngine.Object.FindFirstObjectByType<MapMagic.Core.MapMagicObject>();
if(UnityEditor.EditorApplication.isPlaying||mm.IsGenerating())throw new System.Exception("Editor must be idle");
var src=mm.graph.generators.OfType<TerrainHeightSource>().Single();
var g=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(dir+"grading.json"));
float gx0=(float)g["x0"],gz0=(float)g["z0"],gs=(float)g["step"];int gnx=(int)g["nx"],gnz=(int)g["nz"];
var grid=g["delta"].Select(v=>(float)v).ToArray();
System.Func<float,float,float> change=(x,z)=>{
    float fx=(x-gx0)/gs,fz=(z-gz0)/gs;if(fx<0||fz<0||fx>gnx-1||fz>gnz-1)return 0;
    int i=UnityEngine.Mathf.Min((int)fx,gnx-2),j=UnityEngine.Mathf.Min((int)fz,gnz-2);float u=fx-i,v=fz-j;
    return UnityEngine.Mathf.Lerp(UnityEngine.Mathf.Lerp(grid[j*gnx+i],grid[j*gnx+i+1],u),UnityEngine.Mathf.Lerp(grid[(j+1)*gnx+i],grid[(j+1)*gnx+i+1],u),v);
};
float minX=gx0,maxX=gx0+gs*(gnx-1),minZ=gz0,maxZ=gz0+gs*(gnz-1);
var region=UnityEngine.Rect.MinMaxRect(minX,minZ,maxX,maxZ);
var report=new System.Collections.Generic.List<object>();
if(apply){UnityEditor.Undo.IncrementCurrentGroup();UnityEditor.Undo.SetCurrentGroupName("Grade cableway station road");}
foreach(var item in new[]{(asset:src.main,name:"main"),(asset:src.draft,name:"draft")}){
    int n=item.asset.matrix.rect.size.x;float ox=mm.transform.position.x+src.offset.x,oz=mm.transform.position.z+src.offset.y;
    int x0=UnityEngine.Mathf.Clamp(UnityEngine.Mathf.FloorToInt((minX-ox)/src.size.x*(n-1)),0,n-1),x1=UnityEngine.Mathf.Clamp(UnityEngine.Mathf.CeilToInt((maxX-ox)/src.size.x*(n-1)),0,n-1);
    int z0=UnityEngine.Mathf.Clamp(UnityEngine.Mathf.FloorToInt((minZ-oz)/src.size.y*(n-1)),0,n-1),z1=UnityEngine.Mathf.Clamp(UnityEngine.Mathf.CeilToInt((maxZ-oz)/src.size.y*(n-1)),0,n-1);
    if(apply)UnityEditor.Undo.RegisterCompleteObjectUndo(item.asset,"Grade cableway station road height source");
    int changed=0;float fill=0,cut=0;
    for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){
        float d=change(ox+x*src.size.x/(n-1),oz+z*src.size.y/(n-1));if(UnityEngine.Mathf.Abs(d)<.0001f)continue;
        changed++;fill=UnityEngine.Mathf.Max(fill,d);cut=UnityEngine.Mathf.Min(cut,d);
        if(apply)item.asset.matrix.arr[z*n+x]+=d/1100;
    }
    if(apply)UnityEditor.EditorUtility.SetDirty(item.asset);
    report.Add(new{source=item.name,changed,maxFill=fill,maxCut=cut});
}
// anything whose pivot sits on the graded ground (roads and terrains excluded) is listed for review
var onGround=UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None)
    .Where(r=>r.GetComponentInParent<FactoryDirtRoadSpline>()==null&&r.GetComponentInParent<UnityEngine.Terrain>()==null)
    .Select(r=>r.transform).Where(t=>region.Contains(new UnityEngine.Vector2(t.position.x,t.position.z))&&UnityEngine.Mathf.Abs(change(t.position.x,t.position.z))>=.005f)
    .Select(t=>new{path=UnityEditor.Search.SearchUtils.GetHierarchyPath(t.gameObject,false),delta=change(t.position.x,t.position.z)}).ToList();
report.Add(new{objectsOnGradedGround=onGround});
if(apply){
    bool auto=UnityEditor.EditorPrefs.GetBool("ProjectCoal.AutoAlignTerrainTextures",true);UnityEditor.EditorPrefs.SetBool("ProjectCoal.AutoAlignTerrainTextures",false);
    try{
        foreach(var terrain in mm.GetComponentsInChildren<UnityEngine.Terrain>(true)){
            var td=terrain.terrainData;var pos=terrain.transform.position;var size=td.size;int n=td.heightmapResolution;
            if(!new UnityEngine.Rect(pos.x,pos.z,size.x,size.z).Overlaps(region))continue;
            int x0=UnityEngine.Mathf.Clamp(UnityEngine.Mathf.FloorToInt((minX-pos.x)/size.x*(n-1)),0,n-1),x1=UnityEngine.Mathf.Clamp(UnityEngine.Mathf.CeilToInt((maxX-pos.x)/size.x*(n-1)),0,n-1);
            int z0=UnityEngine.Mathf.Clamp(UnityEngine.Mathf.FloorToInt((minZ-pos.z)/size.z*(n-1)),0,n-1),z1=UnityEngine.Mathf.Clamp(UnityEngine.Mathf.CeilToInt((maxZ-pos.z)/size.z*(n-1)),0,n-1);
            var heights=td.GetHeights(x0,z0,x1-x0+1,z1-z0+1);int changed=0;
            for(int z=0;z<heights.GetLength(0);z++)for(int x=0;x<heights.GetLength(1);x++){
                float d=change(pos.x+(x+x0)*size.x/(n-1),pos.z+(z+z0)*size.z/(n-1));
                if(UnityEngine.Mathf.Abs(d)<.0001f)continue;heights[z,x]+=d/size.y;changed++;
            }
            if(changed==0)continue;
            UnityEditor.Undo.RegisterCompleteObjectUndo(td,"Grade cableway station road");td.SetHeights(x0,z0,heights);terrain.Flush();UnityEditor.EditorUtility.SetDirty(td);
            var tile=terrain.GetComponentInParent<MapMagic.Terrains.TerrainTile>();var detail=tile.main!=null&&tile.main.terrain==terrain?tile.main:tile.draft;
            detail.edges.heightEdges.ReadFloats2D(td.GetHeights(0,0,n,n));detail.data?.Clear(inSubs:true);UnityEditor.EditorUtility.SetDirty(tile);
            MapMagicTerrainTextureSync.RefreshTerrain(terrain,region,true);
            var alpha=td.GetAlphamaps(0,0,td.alphamapResolution,td.alphamapResolution);if(detail.edges.splatEdges!=null)for(int l=0;l<detail.edges.splatEdges.Length;l++)detail.edges.splatEdges[l].ReadFloats3D(alpha,l);
            report.Add(new{terrain=terrain.name,tile=tile.name,changed});
        }
    }finally{UnityEditor.EditorPrefs.SetBool("ProjectCoal.AutoAlignTerrainTextures",auto);}
    foreach(var road in UnityEngine.Object.FindObjectsByType<FactoryDirtRoadSpline>(UnityEngine.FindObjectsSortMode.None))road.Rebuild();
    var storm=mm.gameObject.scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<UnityEngine.Transform>(true)).Single(t=>t.name=="Factory Sandstorm");
    var disabled=new System.Collections.Generic.List<UnityEngine.GameObject>();for(var t=storm;t!=null;t=t.parent)if(!t.gameObject.activeSelf)disabled.Add(t.gameObject);
    var selected=UnityEditor.Selection.activeObject;try{foreach(var o in disabled)o.SetActive(true);FactoryHeatHazeSetup.Refresh();}finally{foreach(var o in disabled)o.SetActive(false);UnityEditor.Selection.activeObject=selected;}
    UnityEditor.AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(mm.gameObject.scene);
}
return Newtonsoft.Json.JsonConvert.SerializeObject(new{applied=apply,report},Newtonsoft.Json.Formatting.Indented);
