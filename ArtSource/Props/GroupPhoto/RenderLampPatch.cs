// Render the 1980 Group Photo shot again in five street lamp variants for Scripts/patch_street_lamps.py:
// old (the Industrial Harbour lamps put back at their transforms from git), old_noshadow, none, new
// (the wooden pole lamps and wires now in the scene) and new_noshadow. Same 1980 set-up, camera and
// banner as RenderGateBackground.cs; on top of it the sandstorm and heat haze added after the original
// render are switched off through OpeningSkyMotion, keeping the plant's own fog and sky. Output goes to
// Background/LampPatch/lamps_<variant>.png. Run through the MCP execute_code tool outside Play Mode.
// Everything is restored afterwards and the scene is not saved.
if (UnityEditor.EditorApplication.isPlaying)
    throw new System.InvalidOperationException("Stop Play Mode before rendering the Group Photo background.");

// ---- settings ----
string projectDir = System.IO.Path.GetDirectoryName(UnityEngine.Application.dataPath);
string groupPhotoDir = System.IO.Path.Combine(projectDir, "ArtSource/Props/GroupPhoto");
string bannerTexture = System.IO.Path.Combine(groupPhotoDir, "Banner/Banner_brush.png");
string cleanGateDir = System.IO.Path.Combine(groupPhotoDir, "CleanGate");
string outputDir = System.IO.Path.Combine(groupPhotoDir, "Background/LampPatch");
int width = 3840, height = 2160;      // downscaled to 1920 x 1080 later; no TAA, so this is the antialiasing
// name, metres out from the gate along its outward normal, yaw to the right (toward the dormitory),
// pitch up, vertical field of view. Eye height matches the player's camera. The in-game retake
// spot is calibrated by hand for the game camera's wider view, so re-rendering leaves it alone.
var shot = ("gate_d16_y5_f42", 16f, 5f, 2f, 42f);
const float eyeHeight = 1.68f;
const float bannerWidth = 9.6f, bannerHeight = .8f, bannerTop = 3.95f, bannerOut = .55f, bannerSag = .09f;
// -------------------

var leftPier = UnityEngine.GameObject.Find("In-Scene Objects/工厂大门/FactoryGate/Left_Pier");
var rightPier = UnityEngine.GameObject.Find("In-Scene Objects/工厂大门/FactoryGate/Right_Pier");
UnityEngine.Bounds Bounds(UnityEngine.GameObject go)
{
    var rs = go.GetComponentsInChildren<UnityEngine.Renderer>();
    var b = rs[0].bounds;
    foreach (var r in rs) b.Encapsulate(r.bounds);
    return b;
}
var leftBounds = Bounds(leftPier);
var rightBounds = Bounds(rightPier);
float groundY = leftPier.transform.position.y;
// Left_Pier stands on the guardhouse side, which is screen right seen from outside.
var across = leftBounds.center - rightBounds.center; across.y = 0;
float pierGap = across.magnitude;
var screenRight = across / pierGap;
var outward = UnityEngine.Vector3.Cross(screenRight, UnityEngine.Vector3.up).normalized;
var gateCenter = (leftBounds.center + rightBounds.center) * .5f; gateCenter.y = groundY;
var player = UnityEngine.GameObject.Find("Player");
if (UnityEngine.Vector3.Dot(player.transform.position - gateCenter, outward) < 0) outward = -outward;

var newspaper = UnityEngine.Object.FindAnyObjectByType<NewspaperMenuUI>(UnityEngine.FindObjectsInactive.Include);
var fields = new UnityEditor.SerializedObject(newspaper);
var sand = (FactorySandAccumulation)fields.FindProperty("sandAccumulation").objectReferenceValue;
var dormitory = (DormitoryMaterialAging)fields.FindProperty("dormitoryAging").objectReferenceValue;
var sceneState = UnityEngine.Object.FindAnyObjectByType<OpeningSceneState>(UnityEngine.FindObjectsInactive.Include);
var skyMotion = UnityEngine.Object.FindAnyObjectByType<OpeningSkyMotion>(UnityEngine.FindObjectsInactive.Include);
var hidden = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var path in new[] { "In-Scene Objects/工厂大门/门口干草", "In-Scene Objects/工厂大门/门口补草",
             "In-Scene Objects/工厂大门/厂内干草", "In-Scene Objects/工厂建筑群/03 工业设备/天线" })
{
    var go = UnityEngine.GameObject.Find(path);
    if (go != null && go.activeSelf) hidden.Add(go);
}
var playerRenderers = new System.Collections.Generic.List<UnityEngine.Renderer>();
foreach (var r in player.GetComponentsInChildren<UnityEngine.Renderer>()) if (r.enabled) playerRenderers.Add(r);
var terrains = UnityEngine.Terrain.activeTerrains;
var terrainDetails = new bool[terrains.Length];

// Repainted gate and fresh guardhouse plaster: material copies whose textures are swapped by name
// for the clean ones that exist.
var temporary = new System.Collections.Generic.List<UnityEngine.Object>();
var gateRenderers = UnityEngine.GameObject.Find("In-Scene Objects/工厂大门/FactoryGate").GetComponentsInChildren<UnityEngine.Renderer>(true)
    .Concat(UnityEngine.GameObject.Find("In-Scene Objects/工厂大门/Guard Post/Guardhouse_Rebuilt").GetComponentsInChildren<UnityEngine.Renderer>(true));
var originalMaterials = new System.Collections.Generic.Dictionary<UnityEngine.Renderer, UnityEngine.Material[]>();
var cleanMaterials = new System.Collections.Generic.Dictionary<UnityEngine.Material, UnityEngine.Material>();
var cleanTextures = new System.Collections.Generic.Dictionary<string, UnityEngine.Texture2D>();
UnityEngine.Texture2D CleanTexture(string name)
{
    if (cleanTextures.TryGetValue(name, out var cached)) return cached;
    string file = System.IO.Path.Combine(cleanGateDir, name + ".png");
    UnityEngine.Texture2D tex = null;
    if (System.IO.File.Exists(file))
    {
        // Colour maps are sRGB; ORM and normal maps are data.
        tex = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, true, !name.EndsWith("_BaseColor"));
        UnityEngine.ImageConversion.LoadImage(tex, System.IO.File.ReadAllBytes(file));
        tex.anisoLevel = 8;
        temporary.Add(tex);
    }
    cleanTextures[name] = tex;
    return tex;
}
void RepaintGate()
{
    foreach (var r in gateRenderers)
    {
        var materials = r.sharedMaterials;
        for (int i = 0; i < materials.Length; i++)
        {
            var m = materials[i];
            if (m == null) continue;
            if (!cleanMaterials.TryGetValue(m, out var copy))
            {
                copy = new UnityEngine.Material(m);
                foreach (var property in m.GetTexturePropertyNames())
                {
                    var tex = m.GetTexture(property);
                    var clean = tex != null ? CleanTexture(tex.name) : null;
                    if (clean != null) copy.SetTexture(property, clean);
                }
                cleanMaterials[m] = copy;
                temporary.Add(copy);
            }
            materials[i] = copy;
        }
        originalMaterials[r] = r.sharedMaterials;
        r.sharedMaterials = materials;
    }
}

// Banner cloth: hung from its two top corners, so it sags in the middle and folds a little.
var bannerMesh = new UnityEngine.Mesh();
const int cols = 64, rows = 8;
var vertices = new UnityEngine.Vector3[(cols + 1) * (rows + 1)];
var uvs = new UnityEngine.Vector2[vertices.Length];
var bannerCenter = gateCenter + outward * bannerOut + UnityEngine.Vector3.up * (bannerTop - bannerHeight * .5f);
for (int y = 0; y <= rows; y++)
for (int x = 0; x <= cols; x++)
{
    float u = (float)x / cols, v = (float)y / rows;
    float sag = bannerSag * 4f * u * (1f - u) * (1.1f - .1f * v);
    float fold = .025f * UnityEngine.Mathf.Sin(u * 41f + 1.3f) * (1f - .6f * v)
               + .04f * UnityEngine.Mathf.Exp(-u * 18f) * (1f - v) + .04f * UnityEngine.Mathf.Exp(-(1f - u) * 18f) * (1f - v);
    vertices[y * (cols + 1) + x] = bannerCenter + screenRight * ((u - .5f) * bannerWidth)
        + UnityEngine.Vector3.up * ((v - .5f) * bannerHeight - sag) + outward * fold;
    uvs[y * (cols + 1) + x] = new UnityEngine.Vector2(u, v);
}
var triangles = new int[cols * rows * 6];
for (int y = 0, t = 0; y < rows; y++)
for (int x = 0; x < cols; x++, t += 6)
{
    int i = y * (cols + 1) + x;
    // Clockwise seen from outside.
    triangles[t] = i; triangles[t + 1] = i + cols + 1; triangles[t + 2] = i + cols + 2;
    triangles[t + 3] = i; triangles[t + 4] = i + cols + 2; triangles[t + 5] = i + 1;
}
bannerMesh.vertices = vertices; bannerMesh.uv = uvs; bannerMesh.triangles = triangles;
bannerMesh.RecalculateNormals(); bannerMesh.RecalculateTangents(); bannerMesh.RecalculateBounds();

var bannerTex = new UnityEngine.Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, true);
UnityEngine.ImageConversion.LoadImage(bannerTex, System.IO.File.ReadAllBytes(bannerTexture));
bannerTex.wrapMode = UnityEngine.TextureWrapMode.Clamp; bannerTex.anisoLevel = 8;
var bannerMaterial = new UnityEngine.Material(UnityEngine.Shader.Find("HDRP/Lit"));
bannerMaterial.SetTexture("_BaseColorMap", bannerTex);
bannerMaterial.SetFloat("_Smoothness", .12f);
bannerMaterial.SetFloat("_DoubleSidedEnable", 1f);
UnityEditor.Rendering.HighDefinition.HDShaderUtils.ResetMaterialKeywords(bannerMaterial);
var ropeMaterial = new UnityEngine.Material(UnityEngine.Shader.Find("HDRP/Lit"));
ropeMaterial.SetColor("_BaseColor", new UnityEngine.Color(.32f, .29f, .24f));
ropeMaterial.SetFloat("_Smoothness", .1f);

temporary.AddRange(new UnityEngine.Object[] { bannerMesh, bannerTex, bannerMaterial, ropeMaterial });
var banner = new UnityEngine.GameObject("Group Photo Banner (temporary)");
banner.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
banner.AddComponent<UnityEngine.MeshFilter>().sharedMesh = bannerMesh;
banner.AddComponent<UnityEngine.MeshRenderer>().sharedMaterial = bannerMaterial;
temporary.Add(banner);
// Ropes from the top corners to the inner faces of the piers, tied just under the caps.
foreach (int side in new[] { -1, 1 })
{
    var corner = vertices[rows * (cols + 1) + (side < 0 ? 0 : cols)];
    var pierBounds = side < 0 ? rightBounds : leftBounds;
    var tie = pierBounds.center + screenRight * (-side * .7f) + outward * .55f; tie.y = pierBounds.max.y - .3f;
    var rope = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cylinder);
    UnityEngine.Object.DestroyImmediate(rope.GetComponent<UnityEngine.Collider>());
    rope.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
    rope.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial = ropeMaterial;
    rope.transform.position = (corner + tie) * .5f;
    rope.transform.up = (tie - corner).normalized;
    rope.transform.localScale = new UnityEngine.Vector3(.014f, (tie - corner).magnitude * .5f, .014f);
    temporary.Add(rope);
}

// Street lamps: the new ones in the scene, and the old ones at their local transforms under 路灯 from the
// commit before the swap (47ad60c2).
var lampGroup = UnityEngine.GameObject.Find("In-Scene Objects/工厂建筑群/07 标识与路灯/路灯").transform;
var newLamps = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (UnityEngine.Transform c in lampGroup) if ((c.name.StartsWith("StreetLamp") || c.name == "电线") && c.gameObject.activeSelf) newLamps.Add(c.gameObject);
var oldPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Art Resources/ThirdPartyPacks/Industrial_Harbour/HDRP/Art/Prefabs/SM_StreetLight.prefab");
var oldData = new (UnityEngine.Vector3 p, UnityEngine.Quaternion q)[] {
    (new UnityEngine.Vector3(-210.37857f, 37.091255f, -392.4978f), new UnityEngine.Quaternion(0, -0.6544654f, 0, -0.756092f)),
    (new UnityEngine.Vector3(-213.83429f, 37.091255f, -353.83282f), new UnityEngine.Quaternion(0, 0.7071096f, 0, 0.7071041f)),
    (new UnityEngine.Vector3(-213.83426f, 37.091255f, -309.30103f), new UnityEngine.Quaternion(0, 0.7071096f, 0, 0.7071041f)),
    (new UnityEngine.Vector3(-213.83435f, 37.091255f, -268.76938f), new UnityEngine.Quaternion(0, 0.70716834f, 0, 0.7070452f)),
    (new UnityEngine.Vector3(-217.62077f, 37.091255f, -226.08562f), new UnityEngine.Quaternion(0, -0.5501067f, 0, -0.83509445f)),
    (new UnityEngine.Vector3(-228.87517f, 37.091255f, -184.05293f), new UnityEngine.Quaternion(0, -0.75383645f, 0, -0.65706205f)),
    (new UnityEngine.Vector3(-226.68283f, 37.091255f, -163.0972f), new UnityEngine.Quaternion(0, -0.6855724f, 0, -0.7280045f)),
    (new UnityEngine.Vector3(-271.92786f, 37.022285f, -234.91049f), new UnityEngine.Quaternion(0, -0.707104f, 0, 0.7071096f)),
};
var oldLamps = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var d in oldData)
{
    var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(oldPrefab);
    go.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
    go.transform.SetPositionAndRotation(lampGroup.TransformPoint(d.p), lampGroup.rotation * d.q);
    go.SetActive(false);
    oldLamps.Add(go); temporary.Add(go);
}
var shadowModes = new System.Collections.Generic.Dictionary<UnityEngine.Renderer, UnityEngine.Rendering.ShadowCastingMode>();
foreach (var go in newLamps.Concat(oldLamps))
    foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true)) shadowModes[r] = r.shadowCastingMode;

var sourceCamera = UnityEngine.GameObject.Find("Gameplay Root/MainMenuCamera");
var cameraObject = UnityEngine.Object.Instantiate(sourceCamera);
cameraObject.name = "Group Photo Render Camera";
cameraObject.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
temporary.Add(cameraObject);
var camera = cameraObject.GetComponent<UnityEngine.Camera>();
camera.enabled = false;
cameraObject.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>().antialiasing =
    UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.None;
var target = new UnityEngine.RenderTexture(width, height, 24, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB);
var capture = new UnityEngine.Texture2D(width, height, UnityEngine.TextureFormat.RGB24, false);
temporary.Add(capture);
var previousActive = UnityEngine.RenderTexture.active;
var log = new System.Text.StringBuilder();
System.IO.Directory.CreateDirectory(outputDir);
try
{
    sand.Prepare();
    dormitory.Prepare();
    sceneState.Prepare();
    // No sandstorm or heat haze, which came after the original render; the plant's own haze and sky stay.
    skyMotion.Prepare();
    var profileField = typeof(OpeningSkyMotion).GetField("profile", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    var skyProfile = (UnityEngine.Rendering.VolumeProfile)profileField.GetValue(skyMotion);
    skyProfile.Remove<UnityEngine.Rendering.HighDefinition.HDRISky>();
    skyProfile.Remove<UnityEngine.Rendering.HighDefinition.Fog>();
    RepaintGate();
    foreach (var go in hidden) go.SetActive(false);
    foreach (var r in playerRenderers) r.enabled = false;
    for (int i = 0; i < terrains.Length; i++) { terrainDetails[i] = terrains[i].drawTreesAndFoliage; terrains[i].drawTreesAndFoliage = false; }
    camera.targetTexture = target;
    camera.aspect = (float)width / height;
    float baseYaw = UnityEngine.Quaternion.LookRotation(-outward).eulerAngles.y;
    var position = gateCenter + outward * shot.Item2;
    if (UnityEngine.Physics.Raycast(position + UnityEngine.Vector3.up * 30f, UnityEngine.Vector3.down, out var hit, 60f))
        position.y = hit.point.y;
    position.y += eyeHeight;
    cameraObject.transform.SetPositionAndRotation(position, UnityEngine.Quaternion.Euler(-shot.Item4, baseYaw + shot.Item3, 0f));
    camera.fieldOfView = shot.Item5;
    foreach (var variant in new[] { "old", "old_noshadow", "none", "new", "new_noshadow" })
    {
        foreach (var go in newLamps) go.SetActive(variant.StartsWith("new"));
        foreach (var go in oldLamps) go.SetActive(variant.StartsWith("old"));
        foreach (var pair in shadowModes)
            pair.Key.shadowCastingMode = variant.EndsWith("noshadow") ? UnityEngine.Rendering.ShadowCastingMode.Off : pair.Value;
        for (int i = 0; i < 16; i++) camera.Render();
        UnityEngine.RenderTexture.active = target;
        capture.ReadPixels(new UnityEngine.Rect(0, 0, width, height), 0, 0);
        capture.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(outputDir, "lamps_" + variant + ".png"), capture.EncodeToPNG());
        log.AppendLine(variant + " done");
    }
}
finally
{
    UnityEngine.RenderTexture.active = previousActive;
    foreach (var pair in shadowModes) if (pair.Key != null) pair.Key.shadowCastingMode = pair.Value;
    foreach (var go in newLamps) go.SetActive(true);
    for (int i = 0; i < terrains.Length; i++) terrains[i].drawTreesAndFoliage = terrainDetails[i];
    foreach (var r in playerRenderers) r.enabled = true;
    foreach (var go in hidden) go.SetActive(true);
    foreach (var pair in originalMaterials) pair.Key.sharedMaterials = pair.Value;
    skyMotion.Restore();
    sceneState.Restore();
    dormitory.Restore();
    sand.Restore();
    camera.targetTexture = null;
    target.Release();
    UnityEngine.Object.DestroyImmediate(target);
    foreach (var o in temporary) if (o != null) UnityEngine.Object.DestroyImmediate(o);
}
return log.ToString();
