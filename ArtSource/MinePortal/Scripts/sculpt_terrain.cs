// Unity MCP execute_code body. Cuts the mine yard into the slope west of the summit station and buries the
// portal walls, following ArtSource/MinePortal/layout.json. Heights are always computed from the originals
// saved in ArtSource/MinePortal/Before/ on the first run, so rerunning after a layout change is safe; the
// window also covers the gully east of the station where the yard used to be, so that ground goes back too.
// Edits the native Main and Draft terrains, their MapMagic edge caches and the fixed TerrainHeightSource
// matrices, then realigns the terrain textures. Does not save the scene.
const string Root = "ArtSource/MinePortal/";
if (EditorApplication.isPlaying) throw new System.Exception("Exit Play Mode first");
var mm = UnityEngine.Object.FindFirstObjectByType<MapMagic.Core.MapMagicObject>();
if (mm.IsGenerating()) throw new System.Exception("MapMagic is generating");
var L = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(Root + "layout.json"));
var station = GameObject.Find("CablewaySummitStation").transform;
var foundation = station.Find("StationFoundation").GetComponent<MeshFilter>();
float top = foundation.transform.TransformPoint(new Vector3(0, foundation.sharedMesh.bounds.max.y, 0)).y;
Vector3 O = station.position, R = station.right, F = station.forward;
// The layout frame on the station (see layout.json placement).
var place = L["placement"];
var turn = station.rotation * Quaternion.Euler(0, (float)place["turn_deg"], 0);
Vector3 LO = O + (float)place["offset_uv"][0] * R + (float)place["offset_uv"][1] * F, LR = turn * Vector3.right, LF = turn * Vector3.forward;
float u0 = (float)L["origin_uv"][0], v0 = (float)L["origin_uv"][1], Yf = (float)L["floor"];
var hw = L["headwall"];
float W = (float)hw["half_width"], D = (float)hw["depth"], Ht = (float)hw["height"];
float slopeFrom = (float)hw["east_slope_from"], eastEnd = (float)hw["east_end_height"];
float T = (float)L["wall_thickness"], cut = (float)L["cut_slope"], fill = (float)L["fill_slope"], bury = (float)L["bury_slope"], fall = (float)L["yard_fall"];
var yard = L["yard"].Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
float back = (float)L["wing_back"];
var wings = L["wings"].Select(w =>
{
    float s = (float)w["side"], a = (float)w["angle_deg"] * Mathf.Deg2Rad, len = (float)w["length"];
    var st = new Vector2(s * W, 0); var dir = new Vector2(s * Mathf.Cos(a), Mathf.Sin(a));
    return (st, bk: st - dir * back, en: st + dir * len, len, ta: (float)w["start_height"], tb: (float)w["end_height"]);
}).ToArray();

bool Inside(Vector2[] poly, Vector2 p)
{
    bool c = false;
    for (int i = 0; i < poly.Length; i++)
    {
        var a = poly[i]; var b = poly[(i + 1) % poly.Length];
        if ((a.y > p.y) != (b.y > p.y) && p.x < a.x + (p.y - a.y) * (b.x - a.x) / (b.y - a.y)) c = !c;
    }
    return c;
}
(float dist, float t) Seg(Vector2 p, Vector2 a, Vector2 b)
{
    var ab = b - a; float t = Vector2.Dot(p - a, ab) / ab.sqrMagnitude;
    return (Vector2.Distance(p, a + ab * Mathf.Clamp01(t)), t);
}
float PolyDist(Vector2[] poly, Vector2 p)
{
    if (Inside(poly, p)) return 0;
    float d = float.MaxValue;
    for (int i = 0; i < poly.Length; i++) d = Mathf.Min(d, Seg(p, poly[i], poly[(i + 1) % poly.Length]).dist);
    return d;
}
float HeadTop(float x)
{
    x = Mathf.Clamp(x, -W, W);
    return x <= slopeFrom ? Ht : Mathf.Lerp(Ht, eastEnd, (x - slopeFrom) / (W - slopeFrom));
}
float Side(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
// Distance behind the wall face (behind the back for the headwall block) and the wall top there, or null
// in front of the walls. inWing marks points within a wing's front 1.2 m, which stay at the yard floor so
// the ground rises inside the wall body instead of poking out of the wall face.
(float dist, float top, bool inWing)? Behind(Vector2 p)
{
    (float dist, float top, bool inWing)? best = null;
    void Take(float d, float t, bool w) { if (best == null || d < best.Value.dist) best = (d, t, w); }
    if (p.y < 0 && Mathf.Abs(p.x) <= W) Take(Mathf.Max(0, -p.y - D), HeadTop(p.x), false);
    foreach (var w in wings)
    {
        // The wing body starts wing_back inside the headwall so it closes the outer corner.
        var (dist, t) = Seg(p, w.bk, w.en);
        float along = t * (w.len + back) - back;
        bool outer = Side(w.st, w.en, p) > 0 != Side(w.st, w.en, new Vector2(0, 5)) > 0;
        if (outer && t >= 0 && t <= 1) Take(Mathf.Max(0, dist - T), Mathf.Lerp(w.ta, w.tb, Mathf.Clamp01(along / w.len)), dist < T - 0.8f);
        if (outer && t < 0 && p.y < 0 && Mathf.Abs(p.x) > W) Take(Vector2.Distance(p, w.bk), w.ta, false);
    }
    return best;
}
// Target height relative to the foundation top, from the original height e; u, v in the layout frame,
// su, sv in the station frame.
float Target(float u, float v, float su, float sv, float e)
{
    var p = new Vector2(u - u0, v - v0);
    float floor = Yf - fall * Mathf.Max(0, p.y), t;
    if (Mathf.Abs(p.x) <= W && p.y >= -D && p.y < -1.4f) t = Yf + HeadTop(p.x) - 0.15f;   // hidden inside the headwall
    else if (Inside(yard, p)) t = floor;
    else
    {
        var b = Behind(p);
        if (b == null)
        {
            float d = PolyDist(yard, p);
            t = e > floor ? Mathf.Min(e, floor + cut * d) : Mathf.Max(e, floor - fill * d);
        }
        else if (b.Value.inWing) t = floor;
        else t = Mathf.Max(e, Yf + b.Value.top + 0.15f - bury * b.Value.dist);   // walls retain the hill; only fill up to them
    }
    if (su > -9f) t = Mathf.Max(t, e);                  // foundation walls end at the old ground
    if (su > -7.5f && sv > 11.5f) t = e;                // boardwalk bridge posts behind the station
    return t;
}

// World rectangle around the work area, plus the old site east of the station so it is restored and repainted.
var corners = new[] { (-3.5f, 6f), (30f, 6f), (30f, 40f), (-3.5f, 40f) };
var world = corners.Select(c => LO + c.Item1 * LR + c.Item2 * LF).Concat(corners.Select(c => O + c.Item1 * R + c.Item2 * F)).ToArray();
var region = Rect.MinMaxRect(world.Min(c => c.x), world.Min(c => c.z), world.Max(c => c.x), world.Max(c => c.z));
float WorldTarget(float wx, float wz, float worldHeight)
{
    var d = new Vector3(wx - LO.x, 0, wz - LO.z);
    var s = new Vector3(wx - O.x, 0, wz - O.z);
    return Target(Vector3.Dot(d, LR), Vector3.Dot(d, LF), Vector3.Dot(s, R), Vector3.Dot(s, F), worldHeight - top) + top;
}

System.IO.Directory.CreateDirectory(Root + "Before");
var report = new System.Collections.Generic.List<object>();
bool automatic = EditorPrefs.GetBool("ProjectCoal.AutoAlignTerrainTextures", true);
EditorPrefs.SetBool("ProjectCoal.AutoAlignTerrainTextures", false);
Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Sculpt summit mine yard");
try
{
    foreach (var t in mm.GetComponentsInChildren<Terrain>(true))
    {
        var td = t.terrainData; var pos = t.transform.position; var size = td.size; int n = td.heightmapResolution;
        if (!new Rect(pos.x, pos.z, size.x, size.z).Overlaps(region)) continue;
        int x0 = Mathf.Clamp(Mathf.FloorToInt((region.xMin - pos.x) / size.x * (n - 1)), 0, n - 1);
        int x1 = Mathf.Clamp(Mathf.CeilToInt((region.xMax - pos.x) / size.x * (n - 1)), 0, n - 1);
        int z0 = Mathf.Clamp(Mathf.FloorToInt((region.yMin - pos.z) / size.z * (n - 1)), 0, n - 1);
        int z1 = Mathf.Clamp(Mathf.CeilToInt((region.yMax - pos.z) / size.z * (n - 1)), 0, n - 1);
        int w = x1 - x0 + 1, h = z1 - z0 + 1;
        string backup = Root + "Before/" + td.name + ".json";
        Undo.RegisterCompleteObjectUndo(td, "Sculpt summit mine yard");
        if (System.IO.File.Exists(backup))
        {
            // Put the saved originals back; the current window then captures them plus untouched ground.
            var b = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(backup));
            td.SetHeights((int)b["x0"], (int)b["z0"], b["heights"].ToObject<float[,]>());
        }
        float[,] original = td.GetHeights(x0, z0, w, h);
        System.IO.File.WriteAllText(backup, Newtonsoft.Json.JsonConvert.SerializeObject(new { terrain = td.name, x0, z0, w, h, heights = original }));
        var patch = new float[h, w]; int changed = 0; float raised = 0, lowered = 0, border = 0;
        for (int z = 0; z < h; z++)
            for (int x = 0; x < w; x++)
            {
                float wx = pos.x + (x0 + x) * size.x / (n - 1), wz = pos.z + (z0 + z) * size.z / (n - 1);
                float old = original[z, x] * size.y + pos.y, next = WorldTarget(wx, wz, old);
                patch[z, x] = (next - pos.y) / size.y;
                if (Mathf.Abs(next - old) > 0.001f) { changed++; raised = Mathf.Max(raised, next - old); lowered = Mathf.Min(lowered, next - old); }
                if (x < 2 || z < 2 || x >= w - 2 || z >= h - 2) border = Mathf.Max(border, Mathf.Abs(next - old));
            }
        td.SetHeights(x0, z0, patch); t.Flush(); EditorUtility.SetDirty(td);
        var tile = t.GetComponentInParent<MapMagic.Terrains.TerrainTile>();
        var lod = tile.main != null && tile.main.terrain == t ? tile.main : tile.draft;
        lod.edges.heightEdges.ReadFloats2D(td.GetHeights(0, 0, n, n)); lod.data?.Clear(inSubs: true); EditorUtility.SetDirty(tile);
        int painted = MapMagicTerrainTextureSync.RefreshTerrain(t, region, true);
        report.Add(new { terrain = td.name, changed, raised, lowered, border, painted });
    }
    // Keep the fixed height source consistent with the edited native terrain.
    var source = mm.graph.generators.OfType<TerrainHeightSource>().Single();
    foreach (var asset in new[] { source.main, source.draft })
    {
        var m = asset.matrix; int nx = m.rect.size.x, nz = m.rect.size.z;
        int x0 = Mathf.Max(0, Mathf.FloorToInt((region.xMin - mm.transform.position.x - source.offset.x) / source.size.x * (nx - 1)));
        int x1 = Mathf.Min(nx - 1, Mathf.CeilToInt((region.xMax - mm.transform.position.x - source.offset.x) / source.size.x * (nx - 1)));
        int z0 = Mathf.Max(0, Mathf.FloorToInt((region.yMin - mm.transform.position.z - source.offset.y) / source.size.y * (nz - 1)));
        int z1 = Mathf.Min(nz - 1, Mathf.CeilToInt((region.yMax - mm.transform.position.z - source.offset.y) / source.size.y * (nz - 1)));
        int w = x1 - x0 + 1, h = z1 - z0 + 1;
        string backup = Root + "Before/" + asset.name + ".source.json";
        Undo.RegisterCompleteObjectUndo(asset, "Sculpt summit mine yard");
        if (System.IO.File.Exists(backup))
        {
            var b = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(backup));
            int bx = (int)b["x0"], bz = (int)b["z0"]; var saved = b["values"].ToObject<float[,]>();
            for (int z = 0; z < saved.GetLength(0); z++) for (int x = 0; x < saved.GetLength(1); x++) m.arr[(bz + z) * nx + bx + x] = saved[z, x];
        }
        var original = new float[h, w];
        for (int z = 0; z < h; z++) for (int x = 0; x < w; x++) original[z, x] = m.arr[(z0 + z) * nx + x0 + x];
        System.IO.File.WriteAllText(backup, Newtonsoft.Json.JsonConvert.SerializeObject(new { asset = asset.name, x0, z0, w, h, values = original }));
        int changed = 0;
        for (int z = 0; z < h; z++)
            for (int x = 0; x < w; x++)
            {
                float wx = mm.transform.position.x + source.offset.x + (x0 + x) * source.size.x / (nx - 1);
                float wz = mm.transform.position.z + source.offset.y + (z0 + z) * source.size.y / (nz - 1);
                float old = original[z, x] * mm.globals.height + mm.transform.position.y, next = WorldTarget(wx, wz, old);
                m.arr[(z0 + z) * nx + x0 + x] = (next - mm.transform.position.y) / mm.globals.height;
                if (Mathf.Abs(next - old) > 0.001f) changed++;
            }
        EditorUtility.SetDirty(asset);
        report.Add(new { source = asset.name, changed });
    }
}
finally { EditorPrefs.SetBool("ProjectCoal.AutoAlignTerrainTextures", automatic); }
Physics.SyncTransforms();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
return Newtonsoft.Json.JsonConvert.SerializeObject(new { region = region.ToString(), report });
