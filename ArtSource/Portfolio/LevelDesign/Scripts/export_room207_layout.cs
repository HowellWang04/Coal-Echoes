// Method body executed through Unity MCP execute_code. Exports the top-down layout of In-Scene Objects/室内空间/207
// to ../room207_layout.json for draw_level_design.py. All values are metres in 207 local space: x across the room
// (-2..2), z from the door wall (-3) to the window wall (3). Furniture footprints are axis-aligned rectangles from
// the mesh vertices. The sunlight footprint traces rays from Window Sunlight through the window opening (clipped by
// the wall thickness) down to the desk top, the lower bunk mattresses or the floor.
var room = GameObject.Find("In-Scene Objects/室内空间/207").transform;
var sb = new System.Text.StringBuilder();
string F(float v) => v.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
float[] Rect(Transform t) {
  float x0 = 99, x1 = -99, z0 = 99, z1 = -99, y1 = -99;
  foreach (var mf in t.GetComponentsInChildren<MeshFilter>()) foreach (var v in mf.sharedMesh.vertices) {
    var p = room.InverseTransformPoint(mf.transform.TransformPoint(v));
    x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); y1 = Mathf.Max(y1, p.y); }
  return new[]{x0, z0, x1, z1, y1};
}
string RectJson(string key, Transform t) { var r = Rect(t); return "\"" + key + "\": [" + F(r[0]) + ", " + F(r[1]) + ", " + F(r[2]) + ", " + F(r[3]) + "]"; }
string Point(string key, Vector3 p) => "\"" + key + "\": [" + F(p.x) + ", " + F(p.z) + "]";
var f = room.Find("Furniture");
var items = new System.Collections.Generic.List<string> {
  "\"room\": [-2.000, -3.000, 2.000, 3.000]",
  RectJson("bed_left", f.Find("Bunk Bed Left")), RectJson("bed_right", f.Find("Bunk Bed Right")),
  RectJson("locker_left", f.Find("Locker Left")), RectJson("locker_right", f.Find("Locker Right")),
  RectJson("desk", f.Find("Table/Model")), RectJson("drawer", f.Find("Table/Table Drawer/Model")),
  RectJson("stove", f.Find("Stove")), RectJson("stove_pipe", f.Find("Stove Pipe")),
  RectJson("door", room.Find("Door/Door Leaf")), RectJson("window", room.Find("Window/Window Frame")),
  Point("map_spot", room.InverseTransformPoint(f.Find("Table/Table Drawer/Map Spot").position)),
  Point("spawn", room.InverseTransformPoint(room.Find("207 Spawn").position)),
  Point("skylight", room.InverseTransformPoint(room.Find("Lighting/Window Skylight").position)),
  Point("fill_light", room.InverseTransformPoint(room.Find("Lighting/Room Fill Light").position)),
};
// Sunlight footprint.
var sun = room.Find("Lighting/Window Sunlight");
var src = room.InverseTransformPoint(sun.position);
const float WinHalf = 0.59f, Sill = 0.85f, WinTop = 2.39f, Inner = 3.0f, Outer = 3.24f;
var desk = Rect(f.Find("Table/Model"));
var beds = new[]{Rect(f.Find("Bunk Bed Left")), Rect(f.Find("Bunk Bed Right"))};
var hits = new System.Collections.Generic.List<string>();
for (int i = 0; i <= 24; i++) for (int j = 0; j <= 24; j++) {
  var onOuter = new Vector3(Mathf.Lerp(-WinHalf, WinHalf, i / 24f), Mathf.Lerp(Sill, WinTop, j / 24f), Outer);
  var d = (onOuter - src).normalized;
  if (d.z >= 0) continue;
  var atInner = onOuter + d * ((Inner - Outer) / d.z);
  if (Mathf.Abs(atInner.x) > WinHalf || atInner.y < Sill || atInner.y > WinTop) continue;   // blocked by the reveal
  // Highest surface first: desk top, lower bunk mattresses (about 0.5 m), then the floor.
  string surface = "floor"; Vector3 hit = Vector3.zero; bool found = false;
  float tDesk = (desk[4] - atInner.y) / d.y; var pDesk = atInner + d * tDesk;
  if (pDesk.x > desk[0] && pDesk.x < desk[2] && pDesk.z > desk[1] && pDesk.z < desk[3]) { surface = "desk"; hit = pDesk; found = true; }
  if (!found) foreach (var b in beds) { var pb = atInner + d * ((0.5f - atInner.y) / d.y); if (pb.x > b[0] && pb.x < b[2] && pb.z > b[1] && pb.z < b[3]) { surface = "bed"; hit = pb; found = true; break; } }
  if (!found) hit = atInner + d * ((0f - atInner.y) / d.y);
  if (Mathf.Abs(hit.x) > 2f || hit.z < -3f) continue;
  hits.Add("[" + F(hit.x) + ", " + F(hit.z) + ", \"" + surface + "\"]");
}
items.Add("\"sun_source\": [" + F(src.x) + ", " + F(src.z) + "]");
items.Add("\"sun_hits\": [" + string.Join(", ", hits) + "]");
var json = "{\n  " + string.Join(",\n  ", items) + "\n}\n";
System.IO.File.WriteAllText("ArtSource/Portfolio/LevelDesign/room207_layout.json", json);
return "sun hits " + hits.Count + "\n" + json.Substring(0, Mathf.Min(json.Length, 1500));
