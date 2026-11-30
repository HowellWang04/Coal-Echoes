// Lighting and window view for 207: backdrop plane outside the window, a local Volume for the interior
// (exposure, sky ambient, fog, SSAO), slanted sunlight through the window, window skylight, a weak fill light
// and a reflection probe. Same 207 local space as build-shell.cs. Re-running rebuilds the Lighting group and
// the backdrop; the two assets are updated in place.
var room = GameObject.Find("In-Scene Objects/室内空间/207").transform;
var folder = "Assets/Art Resources/Environment/Room207";
foreach (var n in new[]{"Lighting", "Window/Window View Backdrop"}) { var old = room.Find(n); if (old) Undo.DestroyObjectImmediate(old.gameObject); }
Transform Child(string name, Transform parent, Vector3 pos, Quaternion rot) {
  var g = new GameObject(name); Undo.RegisterCreatedObjectUndo(g, "Build 207 lighting");
  g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = rot; return g.transform;
}

// Backdrop. The photo was taken 0.45 m outside the dormitory's rear wall at eye height and tilted up 5 degrees.
// Here its centre is mapped 3 degrees below the window normal (8 degrees lower than reality) so that Tower 3 on the
// ridge, about 19 degrees up, still shows through the window from the middle of the room.
const float HFov = 110f, VFov = 93.93f, Dist = 30f, MapPitch = 3f;
var capture = new Vector3(0, 1.68f, 3.24f + 0.45f);
var dir = Quaternion.Euler(MapPitch, 0, 0) * Vector3.forward;
var viewTex = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/Room207_WindowView.png");
var viewPath = folder + "/Room207_WindowView.mat";
var viewMat = AssetDatabase.LoadAssetAtPath<Material>(viewPath);
if (viewMat == null) { viewMat = new Material(Shader.Find("HDRP/Unlit")); AssetDatabase.CreateAsset(viewMat, viewPath); }
viewMat.SetColor("_UnlitColor", Color.black);
viewMat.SetTexture("_EmissiveColorMap", viewTex);
viewMat.SetFloat("_UseEmissiveIntensity", 0);
viewMat.SetColor("_EmissiveColor", Color.white * 1.5f);    // exposure weight 0: shown as photographed, a bit brighter than the room
viewMat.SetFloat("_EmissiveExposureWeight", 0);
UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(viewMat);
EditorUtility.SetDirty(viewMat);
var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
Undo.RegisterCreatedObjectUndo(quad, "Build 207 lighting");
UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
quad.name = "Window View Backdrop";
quad.transform.SetParent(room.Find("Window"), false);
quad.transform.localPosition = capture + dir * Dist;
quad.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);
quad.transform.localScale = new Vector3(2 * Dist * Mathf.Tan(HFov * 0.5f * Mathf.Deg2Rad), 2 * Dist * Mathf.Tan(VFov * 0.5f * Mathf.Deg2Rad), 1);
var qr = quad.GetComponent<MeshRenderer>(); qr.sharedMaterial = viewMat;
qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; qr.receiveShadows = false;

var lighting = Child("Lighting", room, Vector3.zero, Quaternion.identity);

// Interior Volume: the global profile is fixed EV 14 for desert daylight and lights everything with the full sky;
// inside the room the sky ambient is cut to under one percent, exposure opened up, fog off and SSAO on.
var profilePath = folder + "/Room207_InteriorVolumeProfile.asset";
var profile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(profilePath);
if (profile == null) { profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>(); AssetDatabase.CreateAsset(profile, profilePath); }
T Comp<T>() where T : UnityEngine.Rendering.VolumeComponent {
  if (profile.TryGet<T>(out var c)) return c;
  c = profile.Add<T>(false); c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
  AssetDatabase.AddObjectToAsset(c, profile); return c;
}
var exposure = Comp<UnityEngine.Rendering.HighDefinition.Exposure>();
exposure.mode.Override(UnityEngine.Rendering.HighDefinition.ExposureMode.Fixed);
exposure.fixedExposure.Override(10.0f);
var ilc = Comp<UnityEngine.Rendering.HighDefinition.IndirectLightingController>();
ilc.indirectDiffuseLightingMultiplier.Override(0.008f);
var fog = Comp<UnityEngine.Rendering.HighDefinition.Fog>();
fog.enabled.Override(false);
var ao = Comp<UnityEngine.Rendering.HighDefinition.ScreenSpaceAmbientOcclusion>();
ao.intensity.Override(1.2f); ao.radius.Override(1.0f);
EditorUtility.SetDirty(profile); AssetDatabase.SaveAssets();
var volT = Child("207 Interior Volume", lighting, new Vector3(0, 1.45f, 0.1f), Quaternion.identity);
var box = volT.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(4.0f, 2.9f, 6.2f);
var vol = volT.gameObject.AddComponent<UnityEngine.Rendering.Volume>();
vol.isGlobal = false; vol.priority = 3; vol.blendDistance = 0.1f; vol.sharedProfile = profile;

Light AddLight(string name, LightType type, Vector3 pos, Quaternion rot) {
  var t = Child(name, lighting, pos, rot);
  var l = t.gameObject.AddComponent<Light>();
  if (t.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>() == null) t.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
  l.type = type; return l;
}
var sunColor = new Color(1.0f, 0.897f, 0.705f);
// Sunlight: enters from the right of the window and slants down onto the left half of the desk, the floor beside
// the half-open drawer and the left lower bunk, so from the door the bright patch sits on the drawer's side.
// The drawer itself is tucked under the desk top and stays out of the direct sun; the window skylight lights it.
// The real sun nearly grazes the dormitory's rear wall, so the angle is chosen for the room, not copied.
var sunDir = Quaternion.Euler(50, 205, 0) * Vector3.forward;
var windowCentre = new Vector3(0, 1.62f, 3.2f);
var sun = AddLight("Window Sunlight", LightType.Spot, windowCentre - sunDir * 5f, Quaternion.LookRotation(sunDir));
sun.color = sunColor; sun.lightUnit = UnityEngine.Rendering.LightUnit.Candela; sun.intensity = 900000f;
sun.spotAngle = 34; sun.innerSpotAngle = 22; sun.range = 16; sun.shadows = LightShadows.Soft;
// Sun blocker: an unseen sheet just outside the window that only casts a shadow. It covers the sun's side of the
// opening, so the shade of that jamb reaches over the desk's right part, where the Mountain Road Map is put down;
// in the sun patch the paper burnt out white and its pencil lines could not be read or photographed.
var blocker = GameObject.CreatePrimitive(PrimitiveType.Quad); blocker.name = "Window Sun Blocker";
Undo.RegisterCreatedObjectUndo(blocker, "Build 207 lighting");
Object.DestroyImmediate(blocker.GetComponent<Collider>());
blocker.transform.SetParent(lighting, false);
blocker.transform.localPosition = new Vector3(0.575f, 1.62f, 3.25f);
blocker.transform.localRotation = Quaternion.Euler(0, 180, 0);   // a quad only shadows from its front
blocker.transform.localScale = new Vector3(0.45f, 1.74f, 1f);
var blockerRenderer = blocker.GetComponent<MeshRenderer>();
blockerRenderer.sharedMaterial = room.Find("Room Shell/Wall Window").GetComponent<MeshRenderer>().sharedMaterial;
blockerRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
// Skylight: soft light from the window opening itself.
var sky = AddLight("Window Skylight", LightType.Rectangle, new Vector3(0, 1.62f, 3.04f), Quaternion.LookRotation(Vector3.back));
sky.color = new Color(0.86f, 0.9f, 1.0f); sky.lightUnit = UnityEngine.Rendering.LightUnit.Nits; sky.intensity = 14000f;
sky.areaSize = new Vector2(1.1f, 1.45f); sky.range = 10; sky.shadows = LightShadows.Soft;
// Fill: stands in for light bounced off the floor and walls, which nothing else provides here.
// Low and large so it leaves no hot spot on the ceiling.
var fill = AddLight("Room Fill Light", LightType.Point, new Vector3(0, 2.0f, 0.3f), Quaternion.identity);
fill.color = new Color(1.0f, 0.9f, 0.78f); fill.lightUnit = UnityEngine.Rendering.LightUnit.Candela; fill.intensity = 2500f;
fill.range = 8; fill.shadows = LightShadows.None;
fill.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>().shapeRadius = 0.6f;

var probeT = Child("Room Reflection Probe", lighting, new Vector3(0, 1.45f, 0), Quaternion.identity);
probeT.gameObject.AddComponent<ReflectionProbe>();
var probe = probeT.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData>();
if (probe == null) probe = probeT.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalReflectionData>();
probe.mode = UnityEngine.Rendering.HighDefinition.ProbeSettings.Mode.Realtime;
probe.realtimeMode = UnityEngine.Rendering.HighDefinition.ProbeSettings.RealtimeMode.OnEnable;
// The box reaches past the walls and the window glass with only a 0.1 m blend: wherever the probe fades out,
// HDRP falls back to the sky reflection, which at the interior exposure turns every surface milky blue.
probe.influenceVolume.shape = UnityEngine.Rendering.HighDefinition.InfluenceShape.Box;
probe.influenceVolume.boxSize = new Vector3(4.3f, 3.2f, 6.7f);
probe.influenceVolume.boxBlendDistancePositive = Vector3.one * 0.1f;
probe.influenceVolume.boxBlendDistanceNegative = Vector3.one * 0.1f;
return "backdrop " + quad.transform.localScale.ToString("F1") + " at " + quad.transform.localPosition.ToString("F1");
