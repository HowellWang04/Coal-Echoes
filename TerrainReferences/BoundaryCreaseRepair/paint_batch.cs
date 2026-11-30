string dir="TerrainReferences/BoundaryCreaseRepair";var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main Game Scene.unity");var mm=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MapMagic.Core.MapMagicObject>(true)).Single();if(mm.IsGenerating()||EditorApplication.isPlaying)throw new System.Exception("Editor unavailable");if(!System.IO.File.Exists(dir+"/application.json"))throw new System.Exception("Heights not applied");
var terrains=mm.GetComponentsInChildren<Terrain>(true);var edits=Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText(dir+"/prepared.json")).Where(r=>(int)r["changed"]>0).Skip(BATCH_START).Take(6);var reports=new System.Collections.Generic.List<object>();
System.Func<System.Array,byte[]> bytes=a=>{var b=new byte[a.Length*4];System.Buffer.BlockCopy(a,0,b,0,b.Length);return b;};
foreach(var item in edits){string name=(string)item["name"];var terrain=terrains.Single(t=>t.terrainData.name==name);var td=terrain.terrainData;int a=td.alphamapResolution;
 // Heights were written with auto-align off, so the live alphamap is still the pre-repair one.
 var old=td.GetAlphamaps(0,0,a,a);if(!System.IO.File.Exists(dir+"/Before/"+name+".alpha.f32"))System.IO.File.WriteAllBytes(dir+"/Before/"+name+".alpha.f32",bytes(old));
 var mask=System.IO.File.ReadAllBytes(dir+"/Prepared/"+name+".paint.u8");int x0=a,z0=a,x1=0,z1=0;for(int z=0;z<a;z++)for(int x=0;x<a;x++)if(mask[z*a+x]!=0){x0=Mathf.Min(x0,x);z0=Mathf.Min(z0,z);x1=Mathf.Max(x1,x+1);z1=Mathf.Max(z1,z+1);}
 var pos=terrain.transform.position;var region=Rect.MinMaxRect(pos.x+x0*td.size.x/a,pos.z+z0*td.size.z/a,pos.x+x1*td.size.x/a,pos.z+z1*td.size.z/a);
 int painted=MapMagicTerrainTextureSync.RefreshTerrain(terrain,region,false);
 var alpha=td.GetAlphamaps(0,0,a,a);for(int z=0;z<a;z++)for(int x=0;x<a;x++)if(mask[z*a+x]==0)for(int l=0;l<td.alphamapLayers;l++)alpha[z,x,l]=old[z,x,l];
 td.SetAlphamaps(0,0,alpha);terrain.Flush();EditorUtility.SetDirty(td);
 var tile=terrain.GetComponentInParent<MapMagic.Terrains.TerrainTile>();var detail=tile.main!=null&&tile.main.terrain==terrain?tile.main:tile.draft;var actual=td.GetAlphamaps(0,0,a,a);if(detail.edges.splatEdges!=null)for(int l=0;l<detail.edges.splatEdges.Length;l++)detail.edges.splatEdges[l].ReadFloats3D(actual,l);EditorUtility.SetDirty(tile);
 reports.Add(new{name,painted});}
System.IO.File.WriteAllText(dir+"/paint_BATCH_START.json",Newtonsoft.Json.JsonConvert.SerializeObject(reports,Newtonsoft.Json.Formatting.Indented));return new{batch=BATCH_START,terrains=reports.Count};
