// Run as the body of Unity MCP execute_code. Writes ../layout.json: the plant, roads, cableway and terrain
// in the plant frame (origin FactoryGate pivot, u along the main road into the plant, v to its right, metres),
// which make_ticket_textures.py draws the route map from.
var inv = System.Globalization.CultureInfo.InvariantCulture;
System.Func<float, string> f = v => v.ToString("0.0", inv);
var sb = new System.Text.StringBuilder();
var gate = GameObject.Find("In-Scene Objects/工厂大门/FactoryGate").transform;
Vector3 o = gate.position; float yaw = gate.eulerAngles.y * Mathf.Deg2Rad;
Vector2 U = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)); Vector2 V = new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw));
System.Func<Vector3, Vector2> uv = p => { var d = new Vector2(p.x - o.x, p.z - o.z); return new Vector2(Vector2.Dot(d, U), Vector2.Dot(d, V)); };
System.Func<Vector2, string> pt = q => "[" + f(q.x) + "," + f(q.y) + "]";

// Buckets parked under a station ride the line and are no part of its footprint.
System.Func<Transform, Transform, bool> inBucket = (x, root) => {
    for (; x != null && x != root; x = x.parent) if (x.name.StartsWith("CoalBucket")) return true;
    return false;
};
// Footprint of everything under t, as a rectangle in the plant frame.
System.Func<Transform, string> rect = t => {
    float u0 = 1e9f, u1 = -1e9f, v0 = 1e9f, v1 = -1e9f, top = -1e9f;
    foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
    {
        if (mf.sharedMesh == null || inBucket(mf.transform, t)) continue; var b = mf.sharedMesh.bounds;
        for (int i = 0; i < 8; i++)
        {
            var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            var w = mf.transform.TransformPoint(c); var q = uv(w);
            u0 = Mathf.Min(u0, q.x); u1 = Mathf.Max(u1, q.x); v0 = Mathf.Min(v0, q.y); v1 = Mathf.Max(v1, q.y); top = Mathf.Max(top, w.y);
        }
    }
    return "{\"name\":\"" + t.name + "\",\"u\":[" + f(u0) + "," + f(u1) + "],\"v\":[" + f(v0) + "," + f(v1) + "],\"h\":" + f(top - o.y) + "}";
};
System.Func<string, System.Collections.Generic.IEnumerable<Transform>> kids = path => {
    var list = new System.Collections.Generic.List<Transform>();
    foreach (Transform c in GameObject.Find(path).transform) list.Add(c);
    return list;
};

sb.Append("{\n\"gate\":{\"x\":" + f(o.x) + ",\"z\":" + f(o.z) + ",\"yaw\":" + f(gate.eulerAngles.y) + "},\n");
// World north (+z) as a direction in the plant frame.
sb.Append("\"north\":" + pt(new Vector2(U.y, V.y)) + ",\n");

sb.Append("\"roads\":{");
bool firstRoad = true;
foreach (var sc in GameObject.Find("In-Scene Objects").GetComponentsInChildren<UnityEngine.Splines.SplineContainer>(true))
{
    if (sc.transform.parent != null && sc.transform.parent.name == "厂外公路与连接路") continue;
    float len = sc.CalculateLength(0);
    int n = Mathf.Max(2, Mathf.CeilToInt(len / 3f));
    sb.Append(firstRoad ? "\n" : ",\n"); firstRoad = false;
    sb.Append("\"" + sc.name + "\":[");
    for (int i = 0; i <= n; i++) sb.Append((i > 0 ? "," : "") + pt(uv((Vector3)sc.EvaluatePosition(0, i / (float)n))));
    sb.Append("]");
}
sb.Append("},\n");

System.Action<string, System.Collections.Generic.IEnumerable<Transform>> group = (key, ts) => {
    sb.Append("\"" + key + "\":[");
    bool first = true;
    foreach (var t in ts) { sb.Append((first ? "\n" : ",\n") + rect(t)); first = false; }
    sb.Append("],\n");
};
var buildings = new System.Collections.Generic.List<Transform>();
// Grass tufts and the flagpole in front of the dormitory share the group but are not buildings.
foreach (var g in kids("In-Scene Objects/工厂建筑群/01 建筑与构筑物"))
    if (g.name != "立柱与支架")
        foreach (Transform c in g)
            if (!c.name.StartsWith("GrassDry") && c.name != "Flagpole") buildings.Add(c);
group("buildings", buildings);
group("silos", kids("In-Scene Objects/工厂建筑群/03 工业设备/料仓与储罐"));
group("dunes", kids("In-Scene Objects/沙丘"));
group("coal", new[] { GameObject.Find("In-Scene Objects/工厂建筑群/05 堆放物与杂物/煤堆").transform });
group("stations", kids("In-Scene Objects/索道群/站房"));

sb.Append("\"towers\":[");
var towers = new System.Collections.Generic.List<Transform>(kids("In-Scene Objects/索道群/塔架"));
towers.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
for (int i = 0; i < towers.Count; i++)
    sb.Append((i > 0 ? "," : "") + "\n{\"name\":\"" + towers[i].name + "\",\"p\":" + pt(uv(towers[i].position)) + ",\"h\":" + f(towers[i].position.y - o.y) + "}");
sb.Append("],\n");

// The summit boardwalk's centre line and lookout deck, from the layout in ArtSource/SummitBoardwalk/Scripts/build_boardwalk.py:
// a level bridge from the foundation's back edge along the station axis, a pad, then stairs turned 10 degrees left
// up to the deck. The object's local frame is that script's (u right, v forward), origin at the bridge's start.
var boardwalk = GameObject.Find("In-Scene Objects/山顶栈道/SummitBoardwalk").transform;
System.Func<float, float, Vector2> walkPt = (lu, lv) => uv(boardwalk.TransformPoint(new Vector3(lu, 0, lv)));
const float bridgeEnd = 21f, stairRun = 16.32f, deckDepth = 3.6f, deckHalf = 2.2f;
float turn = 10f * Mathf.Deg2Rad;
System.Func<float, float, Vector2> stairPt = (s, lat) =>
    walkPt(-Mathf.Sin(turn) * s + Mathf.Cos(turn) * lat, bridgeEnd + Mathf.Cos(turn) * s + Mathf.Sin(turn) * lat);
sb.Append("\"boardwalk\":{\"bridge\":[" + pt(walkPt(0, 0)) + "," + pt(walkPt(0, bridgeEnd)) + "],");
sb.Append("\"stairs\":[" + pt(stairPt(0, 0)) + "," + pt(stairPt(stairRun, 0)) + "],");
sb.Append("\"lookout\":[" + pt(stairPt(stairRun, -deckHalf)) + "," + pt(stairPt(stairRun, deckHalf)) + ","
    + pt(stairPt(stairRun + deckDepth, deckHalf)) + "," + pt(stairPt(stairRun + deckDepth, -deckHalf)) + "]},\n");

// Wall segments along each piece's long axis.
sb.Append("\"walls\":[");
bool firstWall = true;
foreach (var mf in GameObject.Find("In-Scene Objects/工厂围墙").GetComponentsInChildren<MeshFilter>(true))
{
    if (mf.sharedMesh == null || !mf.name.ToLower().Contains("wall")) continue;
    var b = mf.sharedMesh.bounds;
    Vector3 a, c;
    if (b.size.x >= b.size.z) { a = new Vector3(b.min.x, 0, b.center.z); c = new Vector3(b.max.x, 0, b.center.z); }
    else { a = new Vector3(b.center.x, 0, b.min.z); c = new Vector3(b.center.x, 0, b.max.z); }
    sb.Append((firstWall ? "" : ",") + "[" + pt(uv(mf.transform.TransformPoint(a))) + "," + pt(uv(mf.transform.TransformPoint(c))) + "]");
    firstWall = false;
}
sb.Append("],\n");

// Terrain height above the gate on a grid in the plant frame.
const float U0 = -320, V0 = -220, STEP = 10; const int NU = 76, NV = 112;
sb.Append("\"terrain\":{\"u0\":" + f(U0) + ",\"v0\":" + f(V0) + ",\"step\":" + f(STEP) + ",\"nu\":" + NU + ",\"nv\":" + NV + ",\"h\":[");
for (int j = 0; j < NV; j++)
{
    sb.Append(j > 0 ? ",\n[" : "\n[");
    for (int i = 0; i < NU; i++)
    {
        Vector2 w2 = new Vector2(o.x, o.z) + U * (U0 + STEP * i) + V * (V0 + STEP * j);
        var wp = new Vector3(w2.x, 0, w2.y);
        float h = 0;
        foreach (var t in Terrain.activeTerrains)
        {
            var tp = t.transform.position; var sz = t.terrainData.size;
            if (wp.x >= tp.x && wp.x <= tp.x + sz.x && wp.z >= tp.z && wp.z <= tp.z + sz.z) { h = t.SampleHeight(wp) + tp.y - o.y; break; }
        }
        sb.Append((i > 0 ? "," : "") + f(h));
    }
    sb.Append("]");
}
sb.Append("]}\n}\n");

var outPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../ArtSource/Props/MountainRoadMap/layout.json"));
System.IO.File.WriteAllText(outPath, sb.ToString());
return outPath + " " + sb.Length + " chars";
