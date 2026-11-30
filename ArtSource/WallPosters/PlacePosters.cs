// One-off Unity MCP execute_code script: imports the two posters like the faded figures, makes their decal materials,
// and moves the Gate Wall Murals decals onto the short wall between the pillar and the left gate post. Does not save the scene.
var dir = "Assets/Art Resources/Environment/WallMurals/";
UnityEditor.AssetDatabase.Refresh();
System.Func<string, Material> make = n => {
  var png = dir + n + "_Poster.png";
  var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(png);
  var old = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(dir + n + "_Faded.png");
  var st = new UnityEditor.TextureImporterSettings(); old.ReadTextureSettings(st); imp.SetTextureSettings(st);
  imp.alphaIsTransparency = old.alphaIsTransparency; imp.wrapMode = old.wrapMode; imp.maxTextureSize = 2048;
  imp.textureCompression = old.textureCompression; imp.SaveAndReimport();
  var matPath = dir + n + "_Poster.mat";
  if (UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(matPath) == null) UnityEditor.AssetDatabase.CopyAsset(dir + n + "_Faded.mat", matPath);
  var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(matPath);
  m.SetTexture("_BaseColorMap", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(png));
  UnityEditor.EditorUtility.SetDirty(m);
  return m;
};
System.Action<string, Vector3, float> place = (n, pos, roll) => {
  var go = GameObject.Find(n + "_Faded_Decal") ?? GameObject.Find(n + "_Poster_Decal");
  var d = go.GetComponent<UnityEngine.Rendering.HighDefinition.DecalProjector>();
  d.material = make(n); d.size = new Vector3(1.28f, 1.71f, 0.30f); d.fadeFactor = 0.92f;
  go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 227f, roll));
  go.name = n + "_Poster_Decal";
  UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(d);
  UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
  UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(go);
};
place("CoalWashWorker", new Vector3(-2225.694f, -428.73f, -1733.914f), 1.1f);
place("CoalQualityTechnician", new Vector3(-2226.683f, -428.68f, -1732.854f), -0.7f);
UnityEditor.AssetDatabase.SaveAssets();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
return "placed";
