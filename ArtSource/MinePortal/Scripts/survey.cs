// Unity MCP execute_code body. Exports the station frame and 0.5 m terrain heights east of the summit
// station foundation to ArtSource/MinePortal/Survey/, for picking the portal site and for the Blender build.
var station = GameObject.Find("CablewaySummitStation").transform;
var foundation = station.Find("StationFoundation").GetComponent<MeshFilter>();
Terrain FindTerrain(Vector3 p)
{
    foreach (var t in Terrain.activeTerrains)
    {
        var o = t.transform.position; var s = t.terrainData.size;
        if (p.x >= o.x && p.x <= o.x + s.x && p.z >= o.z && p.z <= o.z + s.z) return t;
    }
    return null;
}
const float x0 = -2705f, z0 = -1050f, step = 0.5f;
const int nx = 121, nz = 181;
var rows = new System.Collections.Generic.List<float[]>();
for (int r = 0; r < nz; r++)
{
    var row = new float[nx];
    for (int c = 0; c < nx; c++)
    {
        var p = new Vector3(x0 + c * step, 0, z0 + r * step);
        var t = FindTerrain(p);
        row[c] = (float)System.Math.Round(t.SampleHeight(p) + t.transform.position.y, 3);
    }
    rows.Add(row);
}
// Foundation footprint in world XZ, from the mesh's local bounds.
var fb = foundation.sharedMesh.bounds; var ft = foundation.transform;
var corners = new[] { new Vector3(fb.min.x, fb.max.y, fb.min.z), new Vector3(fb.max.x, fb.max.y, fb.min.z), new Vector3(fb.max.x, fb.max.y, fb.max.z), new Vector3(fb.min.x, fb.max.y, fb.max.z) }
    .Select(v => ft.TransformPoint(v)).Select(v => new[] { v.x, v.y, v.z }).ToArray();
var result = new
{
    station = new { position = new[] { station.position.x, station.position.y, station.position.z }, yaw = station.eulerAngles.y, right = new[] { station.right.x, station.right.z }, forward = new[] { station.forward.x, station.forward.z } },
    foundationTop = ft.TransformPoint(new Vector3(0, fb.max.y, 0)).y,
    foundationBottom = ft.TransformPoint(new Vector3(0, fb.min.y, 0)).y,
    foundationCorners = corners,
    grid = new { x0, z0, step, nx, nz, heights = rows }
};
System.IO.Directory.CreateDirectory("ArtSource/MinePortal/Survey");
System.IO.File.WriteAllText("ArtSource/MinePortal/Survey/terrain_heights.json", Newtonsoft.Json.JsonConvert.SerializeObject(result));
return "ok " + corners.Length;
