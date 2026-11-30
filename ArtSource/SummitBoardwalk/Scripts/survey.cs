// Unity MCP execute_code 的一次性脚本：记录栈道起点和站房朝向、基础顶面范围和吊斗经过基础前沿的位置，
// 导出路线一带的地形高度。结果写到 ArtSource/SummitBoardwalk/Survey/，build_boardwalk.py 读它们。
var sb = new System.Text.StringBuilder();
var inv = System.Globalization.CultureInfo.InvariantCulture;
var root = GameObject.Find("In-Scene Objects/索道群/站房/CablewaySummitStation").transform;
var fd = root.Find("StationFoundation");
// 栈道起点：基础顶面后沿，LineB 站棚正后方（站房局部 x = -5.5，后沿 z = 12）
float topY = -0.03f;
Vector3 origin = fd.TransformPoint(new Vector3(-5.5f, topY, 12f));
Vector3 right = root.right, fwd = root.forward;
System.Func<Vector3, float> U = w => Vector3.Dot(w - origin, right);
System.Func<Vector3, float> V = w => Vector3.Dot(w - origin, fwd);
// 基础顶面：网格里最高一层顶点的范围
var fm = fd.GetComponent<MeshFilter>().sharedMesh;
float ymax = fm.bounds.max.y, u0 = 1e9f, u1 = -1e9f, v0 = 1e9f, v1 = -1e9f;
foreach (var p in fm.vertices) if (Mathf.Abs(p.y - ymax) < 0.01f) { var w = fd.TransformPoint(p); u0 = Mathf.Min(u0, U(w)); u1 = Mathf.Max(u1, U(w)); v0 = Mathf.Min(v0, V(w)); v1 = Mathf.Max(v1, V(w)); }
// 两条缆线穿过基础前沿处的横向位置，吊斗从这里进出
var lines = new System.Collections.Generic.List<string>();
foreach (var n in new[]{"Cable route 1", "Cable route 2"})
{
    var go = GameObject.Find(n); float sum = 0; int cnt = 0;
    foreach (var p in go.GetComponent<MeshFilter>().sharedMesh.vertices) { var w = go.transform.TransformPoint(p); if (Mathf.Abs(V(w) - v0) < 0.5f && U(w) > u0 && U(w) < u1) { sum += U(w); cnt++; } }
    lines.Add((sum / cnt).ToString("F3", inv));
}
string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../ArtSource/SummitBoardwalk/Survey"));
System.IO.Directory.CreateDirectory(dir);
string F(float v) => v.ToString("F4", inv);
System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "site.json"),
  "{\n" +
  "  \"note\": \"Boardwalk origin on the summit station foundation top, back edge behind shell LineB. Axes follow the station root: u = right, v = forward. foundation_top_uv = [u_min, u_max, v_min, v_max]; bucket_lines_u = where the two cable lines cross the foundation front edge.\",\n" +
  $"  \"origin\": [{F(origin.x)}, {F(origin.y)}, {F(origin.z)}],\n" +
  $"  \"rotation_y\": {F(root.eulerAngles.y)},\n" +
  $"  \"right\": [{F(right.x)}, {F(right.z)}],\n" +
  $"  \"forward\": [{F(fwd.x)}, {F(fwd.z)}],\n" +
  $"  \"foundation_top_uv\": [{F(u0)}, {F(u1)}, {F(v0)}, {F(v1)}],\n" +
  $"  \"bucket_lines_u\": [{string.Join(", ", lines)}]\n" +
  "}\n");
var ts = Terrain.activeTerrains;
System.Func<float,float,float> H = (x,z) => { foreach (var tt in ts){ var tp=tt.transform.position; var sz=tt.terrainData.size; if (x>=tp.x && x<=tp.x+sz.x && z>=tp.z && z<=tp.z+sz.z) return tt.SampleHeight(new Vector3(x,0,z))+tp.y;} return float.NaN; };
float x0=-2714f, x1=-2678f, z0=-1016f, z1=-952f, step=0.5f;
int nx = Mathf.RoundToInt((x1-x0)/step)+1, nz=Mathf.RoundToInt((z1-z0)/step)+1;
var j = new System.Text.StringBuilder();
j.Append("{\n  \"note\": \"Main Terrain heights (Unity world Y) on a grid; row r is z = z0 + r*step, column c is x = x0 + c*step\",\n");
j.Append($"  \"x0\": {x0}, \"z0\": {z0}, \"step\": {step}, \"nx\": {nx}, \"nz\": {nz},\n  \"heights\": [\n");
for (int r=0;r<nz;r++){ j.Append("    ["); for(int c=0;c<nx;c++){ j.Append(H(x0+c*step, z0+r*step).ToString("F3", inv)); if(c<nx-1) j.Append(','); } j.Append(r<nz-1?"],\n":"]\n"); }
j.Append("  ]\n}\n");
System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "terrain_heights.json"), j.ToString());
sb.AppendLine($"origin {origin.ToString("F3")} rotY {root.eulerAngles.y:F2} grid {nx}x{nz}");
return sb.ToString();
