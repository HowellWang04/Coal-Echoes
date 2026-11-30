// Backs up the scene (disk and live), both cable meshes and the station foundation mesh, and records every scene
// transform, the bucket bindings and the terrain asset hashes as a baseline for verify.cs. Run through Unity MCP execute_code.
var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Scenes/Main Game Scene.unity");
if (!scene.isLoaded || EditorApplication.isPlaying) throw new System.Exception("Main scene must be in edit mode.");
var dir = "ArtSource/Cableway/SummitStation/MoveToTower09/Before";
System.IO.Directory.CreateDirectory(dir);
if (System.IO.File.Exists(dir + "/Main Game Scene.live.unity")) throw new System.Exception("Backup already exists.");
System.IO.File.Copy(scene.path, dir + "/Main Game Scene.disk.unity");
if (!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, dir + "/Main Game Scene.live.unity", true)) throw new System.Exception("Live scene backup failed.");
foreach (var name in new[] { "Cable_0.asset", "Cable_1.asset" }) System.IO.File.Copy("Assets/TerrainData/SheepRangeDEM/" + name, dir + "/" + name);
System.IO.File.Copy("Assets/Art Resources/Environment/Cableway/CablewaySummitStation/StationFoundation.asset", dir + "/StationFoundation.asset");
var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
float[] V(Vector3 p) => new[] { p.x, p.y, p.z };
var transforms = all.Select(t => new { id = GlobalObjectId.GetGlobalObjectIdSlow(t).ToString(), path = AnimationUtility.CalculateTransformPath(t, null), pos = V(t.position), rot = V(t.eulerAngles), scale = V(t.lossyScale), active = t.gameObject.activeSelf }).ToArray();
var manager = all.Select(t => t.GetComponent<CablewayMovementManager>()).Single(m => m != null);
var buckets = manager.Buckets.Select(b => new { path = AnimationUtility.CalculateTransformPath(b, null), position = V(b.position), rotation = V(b.eulerAngles) }).ToArray();
string Hash(string p) => System.BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(System.IO.File.ReadAllBytes(p))).Replace("-", "");
var terrainFiles = System.IO.Directory.GetFiles("Assets/TerrainData/SheepRangeGenerated", "*.asset").Concat(new[] { "Assets/TerrainData/SheepRangeDEM/SheepRange_Native_Main.asset", "Assets/TerrainData/SheepRangeDEM/SheepRange_Native_Draft.asset" });
var terrains = terrainFiles.Select(p => new { path = p.Replace('\\', '/'), hash = Hash(p) }).ToArray();
System.IO.File.WriteAllText(dir + "/baseline.json", Newtonsoft.Json.JsonConvert.SerializeObject(new { scene = scene.path, sceneWasDirty = scene.isDirty, transforms, buckets, routePoints = new SerializedObject(manager).FindProperty("routePoints").arraySize, terrains }, Newtonsoft.Json.Formatting.Indented));
return new { backup = dir, transforms = transforms.Length, buckets = buckets.Length, terrainAssets = terrains.Length, sceneWasDirty = scene.isDirty };
