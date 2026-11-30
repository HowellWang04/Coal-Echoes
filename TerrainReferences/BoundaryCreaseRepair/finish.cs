string dir="TerrainReferences/BoundaryCreaseRepair";
var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main Game Scene.unity");
var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
var mm=all.Select(t=>t.GetComponent<MapMagic.Core.MapMagicObject>()).First(m=>m!=null);
if(mm.IsGenerating()||EditorApplication.isPlaying||EditorApplication.isCompiling)throw new System.Exception("Editor unavailable");
var before=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(dir+"/before.json"));
var terrains=mm.GetComponentsInChildren<Terrain>(true);
System.Func<MapMagic.Terrains.Edges,MapMagic.Terrains.Edges,bool> same=(a,b)=>a.arr_x.SequenceEqual(b.arr_x)&&a.arr_X.SequenceEqual(b.arr_X)&&a.arr_z.SequenceEqual(b.arr_z)&&a.arr_Z.SequenceEqual(b.arr_Z);
foreach(var t in terrains){
    var d=t.terrainData;var tile=t.GetComponentInParent<MapMagic.Terrains.TerrainTile>();var detail=tile.main!=null&&tile.main.terrain==t?tile.main:tile.draft;
    var h=new MapMagic.Terrains.Edges(0,0);h.ReadFloats2D(d.GetHeights(0,0,d.heightmapResolution,d.heightmapResolution));
    if(!same(h,detail.edges.heightEdges))throw new System.Exception("Height cache mismatch "+d.name);
    var a=d.GetAlphamaps(0,0,d.alphamapResolution,d.alphamapResolution);
    for(int l=0;l<detail.edges.splatEdges.Length;l++){var e=new MapMagic.Terrains.Edges(0,0);e.ReadFloats3D(a,l);if(!same(e,detail.edges.splatEdges[l]))throw new System.Exception("Material cache mismatch "+d.name);}
}
var node=mm.graph.generators.OfType<TerrainHeightSource>().Single();
System.Func<string,float[]> load=path=>{var b=System.IO.File.ReadAllBytes(path);var f=new float[b.Length/4];System.Buffer.BlockCopy(b,0,f,0,b.Length);return f;};
foreach(var pair in new[]{(asset:node.main,lod:"main"),(asset:node.draft,lod:"draft")}){
    var b0=load(dir+"/Before/"+pair.lod+"_height.f32");var d=load(dir+"/Prepared/"+pair.lod+"_delta.f32");var arr=pair.asset.matrix.arr;
    for(int i=0;i<arr.Length;i++)if(arr[i]!=(float)(b0[i]+d[i]))throw new System.Exception("Source matrix mismatch "+pair.lod);
}
if(mm.graph.generators.Length!=7||mm.graph.links.Count(p=>ReferenceEquals(p.Value,node))!=2)throw new System.Exception("Unexpected graph");
var sandstorm=all.Single(t=>t.name=="Factory Sandstorm").gameObject;var heat=all.Single(t=>t.name=="Factory Heat Haze").gameObject;
bool sandActive=sandstorm.activeSelf,heatActive=heat.activeSelf;
try{sandstorm.SetActive(true);FactoryHeatHazeSetup.Refresh();}
finally{sandstorm.SetActive(sandActive);heat.SetActive(heatActive);}
AssetDatabase.SaveAssets();
// Save the scene only if nobody else had unsaved work in it when this round started.
bool wasDirty=(bool)before["sceneWasDirty"];bool saved=false;
if(!wasDirty){saved=UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);if(!saved)throw new System.Exception("Scene save failed");}
var report=new{saved,sceneWasDirtyBefore=wasDirty,scene.isDirty,heightAndMaterialCachesChecked=terrains.Length,sandActive,heatActive,sourceMatricesMatch=true,graphNodes=mm.graph.generators.Length,infiniteGeneration=mm.tiles.generateInfinite,heightRange=mm.globals.height};
System.IO.File.WriteAllText(dir+"/persistence.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
