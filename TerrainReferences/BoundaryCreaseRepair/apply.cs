string dir="TerrainReferences/BoundaryCreaseRepair";
var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main Game Scene.unity");
var mm=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MapMagic.Core.MapMagicObject>(true)).Single();
if(mm.IsGenerating()||EditorApplication.isPlaying||EditorApplication.isCompiling)throw new System.Exception("Editor unavailable");
if(System.IO.File.Exists(dir+"/application.json"))throw new System.Exception("Already applied");
var terrains=mm.GetComponentsInChildren<Terrain>(true);
var before=Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(dir+"/before.json"));
System.Func<System.Array,byte[]> bytes=a=>{var b=new byte[a.Length*4];System.Buffer.BlockCopy(a,0,b,0,b.Length);return b;};
System.Func<byte[],string> hash=b=>System.BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(b)).Replace("-", "").ToLowerInvariant();
// The change is additive, so the live baseline must be exactly what was backed up.
foreach(var t in terrains){var td=t.terrainData;var row=before["terrains"].Single(r=>(string)r["name"]==td.name);if(hash(bytes(td.GetHeights(0,0,td.heightmapResolution,td.heightmapResolution)))!=(string)row["heightHash"])throw new System.Exception("Baseline changed "+td.name);}
var source=mm.graph.generators.OfType<TerrainHeightSource>().Single();
foreach(var pair in new[]{(asset:source.main,lod:"main"),(asset:source.draft,lod:"draft")})
 if(hash(bytes(pair.asset.matrix.arr))!=(string)before["source"][pair.lod]["hash"])throw new System.Exception("Source baseline changed "+pair.lod);
if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,dir+"/Backup/Main Game Scene.pre-apply.live.unity",true))throw new System.Exception("Scene backup failed");
System.Func<string,float[]> load=path=>{var b=System.IO.File.ReadAllBytes(path);var f=new float[b.Length/4];System.Buffer.BlockCopy(b,0,f,0,b.Length);return f;};
var edits=Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText(dir+"/prepared.json")).Where(r=>(int)r["changed"]>0).ToArray();
Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Smooth solve-boundary creases");
foreach(var asset in new[]{source.main,source.draft})Undo.RegisterCompleteObjectUndo(asset,"Smooth solve-boundary creases");
bool auto=EditorPrefs.GetBool("ProjectCoal.AutoAlignTerrainTextures",true);EditorPrefs.SetBool("ProjectCoal.AutoAlignTerrainTextures",false);
int clamped=0;
try{
 foreach(var pair in new[]{(asset:source.main,lod:"main"),(asset:source.draft,lod:"draft")}){
  var d=load(dir+"/Prepared/"+pair.lod+"_delta.f32");var arr=pair.asset.matrix.arr;if(d.Length!=arr.Length)throw new System.Exception("Matrix size changed");
  for(int i=0;i<arr.Length;i++)arr[i]+=d[i];
  EditorUtility.SetDirty(pair.asset);
 }
 foreach(var row in edits){
  var t=terrains.Single(x=>x.terrainData.name==(string)row["name"]);var td=t.terrainData;int n=td.heightmapResolution;
  Undo.RegisterCompleteObjectUndo(td,"Smooth solve-boundary creases");
  var h=td.GetHeights(0,0,n,n);var d=load(dir+"/Prepared/"+td.name+".delta.f32");if(d.Length!=n*n)throw new System.Exception("Terrain size changed "+td.name);
  for(int z=0;z<n;z++)for(int x=0;x<n;x++){float dv=d[z*n+x];if(dv==0f)continue;float v=h[z,x]+dv;if(v<0f||v>1f){clamped++;v=Mathf.Clamp01(v);}h[z,x]=v;}
  td.SetHeights(0,0,h);t.Flush();EditorUtility.SetDirty(td);
  var tile=t.GetComponentInParent<MapMagic.Terrains.TerrainTile>();var detail=tile.main!=null&&tile.main.terrain==t?tile.main:tile.draft;
  detail.edges.heightEdges.ReadFloats2D(td.GetHeights(0,0,n,n));detail.data?.Clear(inSubs:true);EditorUtility.SetDirty(tile);
 }
 UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
}finally{EditorPrefs.SetBool("ProjectCoal.AutoAlignTerrainTextures",auto);}
var report=new{terrainCount=edits.Length,clamped,graphNodes=mm.graph.generators.Length,locks=mm.locks.Length,generating=mm.IsGenerating()};
System.IO.File.WriteAllText(dir+"/application.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
