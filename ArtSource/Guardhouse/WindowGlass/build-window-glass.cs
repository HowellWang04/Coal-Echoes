// Transparent glass, outward-facing blockers and a local reflection probe for the guardhouse windows. Run through
// Unity MCP execute_code after make_window_glass.py has written the textures.
// Replaces the opaque GH_DustyWindowGlass slot from the glb on Guard Post/Guardhouse_Rebuilt/Guardhouse_Shell with
// GH_WindowGlass (HDRP/Lit transparent, dust textures, shadow pass clipped so the sun still enters), then builds
// Guard Post/Window Glass: one GH_WindowBlocker quad just inside each window and the transom with its face pointing
// out, so it only shows from outside and hides the room, plus a realtime reflection probe wrapping the room.
// Re-running rebuilds the Window Glass group and refreshes both materials. The scene is left dirty, not saved.
var folder = "Assets/Art Resources/Environment/Gate Area/Guardhouse_Rebuilt/WindowGlass";
UnityEditor.AssetDatabase.Refresh();
var gh = GameObject.Find("Guard Post/Guardhouse_Rebuilt");
if (gh == null) throw new System.Exception("Guard Post/Guardhouse_Rebuilt not found");
var shell = gh.transform.Find("Guardhouse_Shell");
var mr = shell.GetComponent<MeshRenderer>();
var mesh = shell.GetComponent<MeshFilter>().sharedMesh;

Texture2D Tex(string name, bool srgb) {
  var path = folder + "/" + name;
  var imp = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
  if (imp == null) throw new System.Exception(path + " missing, run make_window_glass.py first");
  if (imp.sRGBTexture != srgb || imp.maxTextureSize != 1024 || imp.alphaSource != UnityEditor.TextureImporterAlphaSource.FromInput) {
    imp.sRGBTexture = srgb; imp.maxTextureSize = 1024; imp.alphaSource = UnityEditor.TextureImporterAlphaSource.FromInput; imp.alphaIsTransparency = false;
    imp.SaveAndReimport();
  }
  return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
}
var baseMap = Tex("GH_WindowGlass_BaseColor.png", true);
var maskMap = Tex("GH_WindowGlass_HDRP_Mask.png", false);

Material Mat(string name, System.Action<Material> setup) {
  var path = folder + "/" + name + ".mat";
  var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
  if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); UnityEditor.AssetDatabase.CreateAsset(m, path); }
  setup(m);
  UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(m);
  UnityEditor.EditorUtility.SetDirty(m);
  return m;
}
var glass = Mat("GH_WindowGlass", m => {
  UnityEngine.Rendering.HighDefinition.HDMaterial.SetSurfaceType(m, true);
  m.SetFloat("_BlendMode", 0);
  m.SetColor("_BaseColor", Color.white);
  m.SetTexture("_BaseColorMap", baseMap);
  m.SetTexture("_MaskMap", maskMap);
  m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", 0.9f);
  m.SetFloat("_DoubleSidedEnable", 0);
  m.SetFloat("_EnableFogOnTransparent", 1);
  // Alpha clipping exists only to give the shadow pass its own threshold: the main pass keeps every pixel,
  // the shadow pass drops the whole pane, so the sun comes through the windows like through real glass.
  UnityEngine.Rendering.HighDefinition.HDMaterial.SetAlphaClipping(m, true);
  UnityEngine.Rendering.HighDefinition.HDMaterial.SetAlphaCutoff(m, 0f);
  m.SetFloat("_UseShadowThreshold", 1); m.SetFloat("_AlphaCutoffShadow", 1f);
});
var blocker = Mat("GH_WindowBlocker", m => {
  UnityEngine.Rendering.HighDefinition.HDMaterial.SetSurfaceType(m, false);
  // Near black with a little gloss: seen through the glass from outside it reads as the dark room behind a window.
  m.SetColor("_BaseColor", new Color(0.02f, 0.024f, 0.024f, 1));
  m.SetTexture("_BaseColorMap", null); m.SetTexture("_MaskMap", null);
  m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", 0.55f);
  m.SetFloat("_DoubleSidedEnable", 0);
});

var mats = mr.sharedMaterials;
int gi = System.Array.FindIndex(mats, x => x != null && (x.name == "GH_DustyWindowGlass" || x.name == "GH_WindowGlass"));
if (gi < 0) throw new System.Exception("glass slot not found on Guardhouse_Shell");
UnityEditor.Undo.RecordObject(mr, "Guardhouse window glass");
mats[gi] = glass; mr.sharedMaterials = mats;

// Window openings from the glass submesh in guardhouse local space: faces joined by shared vertices, then clusters
// whose bounds come within 0.1 m merge (panes across a mullion), leaving the three windows and the transom.
var tris = mesh.GetTriangles(gi);
var verts = mesh.vertices;
var parent = new int[verts.Length]; for (int i = 0; i < parent.Length; i++) parent[i] = i;
System.Func<int,int> find = null; find = a => parent[a] == a ? a : (parent[a] = find(parent[a]));
for (int t = 0; t < tris.Length; t += 3) { parent[find(tris[t])] = find(tris[t + 1]); parent[find(tris[t + 1])] = find(tris[t + 2]); }
var bounds = new System.Collections.Generic.Dictionary<int, Bounds>();
foreach (var i in tris) { int r = find(i); if (!bounds.ContainsKey(r)) bounds[r] = new Bounds(verts[i], Vector3.zero); else { var b = bounds[r]; b.Encapsulate(verts[i]); bounds[r] = b; } }
var clusters = new System.Collections.Generic.List<Bounds>(bounds.Values);
bool merged = true;
while (merged) {
  merged = false;
  for (int i = 0; i < clusters.Count && !merged; i++) for (int j = i + 1; j < clusters.Count; j++) {
    var grown = clusters[i]; grown.Expand(0.2f);
    if (grown.Intersects(clusters[j])) { var b = clusters[i]; b.Encapsulate(clusters[j]); clusters[i] = b; clusters.RemoveAt(j); merged = true; break; }
  }
}
if (clusters.Count != 4) throw new System.Exception("expected 4 window openings, found " + clusters.Count);

var post = gh.transform.parent;
var old = post.Find("Window Glass");
if (old != null) UnityEditor.Undo.DestroyObjectImmediate(old.gameObject);
var group = new GameObject("Window Glass").transform;
UnityEditor.Undo.RegisterCreatedObjectUndo(group.gameObject, "Guardhouse window glass");
group.SetParent(post, false);
group.SetPositionAndRotation(gh.transform.position, gh.transform.rotation);
group.SetSiblingIndex(gh.transform.GetSiblingIndex() + 1);
var roomCenter = new Vector3(0, 1.6f, 0);
var report = new System.Collections.Generic.List<string>();
foreach (var c in clusters) {
  int thin = c.size.x < c.size.z ? 0 : 2;
  var outward = (thin == 0 ? Vector3.right : Vector3.forward) * Mathf.Sign(c.center[thin] - roomCenter[thin]);
  float width = thin == 0 ? c.size.z : c.size.x;
  string name = c.size.y < 0.3f ? "Transom Blocker" : thin == 2 ? "Service Window Blocker" : c.center.x > 0 ? "Observation Window Blocker" : "Right Window Blocker";
  var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
  q.name = name;
  UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
  q.transform.SetParent(group, false);
  // 2 cm inside the pane, still within the 7.5 cm frame depth, so the frame hides its edges from outside.
  q.transform.localPosition = c.center - outward * (c.size[thin] / 2 + 0.02f);
  q.transform.localRotation = Quaternion.LookRotation(-outward, Vector3.up); // the built-in Quad faces its -Z
  q.transform.localScale = new Vector3(width, c.size.y, 1);
  var r = q.GetComponent<MeshRenderer>();
  r.sharedMaterial = blocker;
  r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // the sun must still reach the room
  report.Add(name + " at " + q.transform.localPosition.ToString("F2") + " " + width.ToString("F2") + " x " + c.size.y.ToString("F2"));
}

var probeGo = new GameObject("Guardhouse Reflection Probe");
probeGo.transform.SetParent(group, false);
probeGo.transform.localPosition = roomCenter;
probeGo.AddComponent<ReflectionProbe>();
var probe = probeGo.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData>();
if (probe == null) probe = probeGo.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData>();
probe.mode = UnityEngine.Rendering.HighDefinition.ProbeSettings.Mode.Realtime;
probe.realtimeMode = UnityEngine.Rendering.HighDefinition.ProbeSettings.RealtimeMode.OnEnable;
// The box reaches past the panes (x +-2.82, z 2.35, back wall z -2.37) with a 0.1 m blend, as in 207: wherever the
// probe fades out HDRP falls back to the sky reflection and the room goes milky.
probe.influenceVolume.shape = UnityEngine.Rendering.HighDefinition.InfluenceShape.Box;
probe.influenceVolume.boxSize = new Vector3(5.92f, 3.6f, 5.03f);
probe.influenceVolume.boxBlendDistancePositive = Vector3.one * 0.1f;
probe.influenceVolume.boxBlendDistanceNegative = Vector3.one * 0.1f;
probe.enabled = false; probe.enabled = true;

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gh.scene);
UnityEditor.AssetDatabase.SaveAssets();
return "slot " + gi + " -> " + glass.name + "; " + string.Join("; ", report);
