"""Real-size monocable coal bucket (about 1 m3): rope grip, C-shaped hanger, rail carriage and tipping trough.

Exec in the namespace of build_tower.py (helpers and materials). Metres, z up.
Origin is the rope centre at the grip; +Y runs along the rope. Overall height about 2.75 m; the trough is
1.5 m long, 1.1 m wide and 0.9 m deep.

The rope lies on top of the support sheaves, so nothing may hang straight down from it. The grip clamps the rope
from the outer side and the hanger drops outside the sheaves and their brackets, then swings back under the rope
below them, which keeps the trough centred under the rope. The outer side is -X here (Unity +X): away from the
other line, from the tower shaft and from the station frames, on both lines and round both return wheels.
The carriage wheels sit 0.455 m below the rope, inboard of the hanger, where the station transfer rail runs
(build_station_terminal.py).
"""
import bpy
import bmesh
import math

bucket_scene = bpy.data.scenes.new('Tajia02_Bucket')
bpy.context.window.scene = bucket_scene
parts = bpy.data.collections.new('Bucket_Parts')
bucket_scene.collection.children.link(parts)

OUT = -1                       # sign of X on the outer side
ARM_U = .385                   # hanger centre line, outward from the rope
ARM_HALF_W, ARM_HALF_D = .035, .045
RAIL_U = .30                   # carriage wheels and transfer rail, outward from the rope


def bent_bar(name, path, half_w, half_d, mat=paint, bevel=.003):
    """Rectangular bar swept along a polyline of (u, z) points in the XZ plane, u measured outward."""
    verts = []
    n = len(path)
    for i, (u, z) in enumerate(path):
        a, b = path[max(i - 1, 0)], path[min(i + 1, n - 1)]
        tu, tz = b[0] - a[0], b[1] - a[1]
        length = math.hypot(tu, tz)
        nu, nz = -tz / length, tu / length
        for sy, sw in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            verts.append((OUT * (u + nu * half_w * sw), sy * half_d, z + nz * half_w * sw))
    faces = [(0, 1, 2, 3), tuple(4 * (n - 1) + k for k in range(4))]
    for i in range(n - 1):
        for k in range(4):
            faces.append((4 * i + k, 4 * i + (k + 1) % 4, 4 * i + (k + 1) % 4 + 4, 4 * i + k + 4))
    ob = mesh_obj(name, verts, faces, mat, bevel)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(ob.data)
    bm.free()
    return ob


def arc(centre, radius, start_deg, end_deg, steps=6):
    return [(centre[0] + radius * math.cos(math.radians(start_deg + (end_deg - start_deg) * k / steps)),
             centre[1] + radius * math.sin(math.radians(start_deg + (end_deg - start_deg) * k / steps))) for k in range(steps + 1)]


# ---------------------------------------------------------------- grip
# The jaw reaches over the rope from outside and stays above the rope centre, so it clears the sheave rims below
# the rope and the flanges of the horizontal return wheels. It is short along the rope: the bucket hangs level
# while the rope climbs at up to 31 degrees, and a long jaw would dip into the rim of a sheave under a bend.
box('Grip jaw tongue', (OUT * .019, 0, .025), (.082, .06, .026), bare, .004)
box('Grip body', (OUT * .105, 0, .015), (.09, .30, .13), bare, .008)
cylinder('Grip spring housing', (OUT * .105, 0, .105), .040, .24, (0, 1, 0), 12, bare)
PIVOT_U = .19
for s in (-1, 1):
    box('Hanger pivot lug', (OUT * (PIVOT_U - .01), s * .058, .02), (.10, .020, .10), bare, .003)
    bolt((OUT * PIVOT_U, s * .068, .02), (0, s, 0), .024)
cylinder('Hanger pivot pin', (OUT * PIVOT_U, 0, .02), .020, .14, (0, 1, 0), 12, bare)

# ---------------------------------------------------------------- trough size (about 1 m3)
LEN = 1.50
DEPTH = .90
# Real tubs are 6 to 8 mm plate; 20 mm walls and a flat rim are used so the trough reads as steel plate, not
# paper, from inside it at arm's length. The outer faces stay where they were.
HALF_TOP_W, HALF_BOT_W, T = .55, .29, .02
END_T = .026                   # end plates, their outer faces 6 mm beyond LEN / 2
PIVOT_Z = -1.72
TOP_Z = PIVOT_Z + .04
ARM_Y = LEN / 2 + .05          # yoke drop arms just outside the trough end plates

# ---------------------------------------------------------------- hanger
# One bent bar: out from the pivot above the sheaves, down the outer side to below the tower crosshead, back under
# the rope, then down into the yoke beam (centre PIVOT_Z + .25). The outer leg stays 0.35 m out from the rope:
# some tower crossheads sit askew to the rope and reach 0.27 m. The return runs 1.06 m below the rope: the
# crosshead's lower chord is 0.78 m down, and on a 22 degree slope its uphill face meets the bucket 0.17 m lower.
hanger = [(PIVOT_U - .03, .02)]
hanger += arc((ARM_U - .07, -.05), .07, 90, 0)
hanger.append((ARM_U, -.94))
hanger += arc((ARM_U - .12, -.94), .12, 0, -90)[1:]
hanger += arc((.07, -1.13), .07, 90, 180)
hanger.append((0, PIVOT_Z + .25))
bent_bar('Hanger arm', hanger, ARM_HALF_W, ARM_HALF_D)
for s in (-1, 1):
    angle('Hanger yoke strut', (0, 0, PIVOT_Z + .56), (0, s * (ARM_Y - .04), PIVOT_Z + .28), .05, .005, (1, 1), paint)
channel('Hanger yoke beam', (0, -ARM_Y - .04, PIVOT_Z + .25), (0, ARM_Y + .04, PIVOT_Z + .25), .10, .05, .006, paint, (0, 0, 1))
for s in (-1, 1):
    box('Yoke drop arm', (0, s * ARM_Y, PIVOT_Z + .12), (.08, .012, .30), paint, .003)
    cylinder('Trough pivot pin', (0, s * (LEN / 2 + .025), PIVOT_Z), .025, .08, (0, 1, 0), 10, bare)
    bolt((0, s * (ARM_Y + .006), PIVOT_Z), (0, s, 0), .020)

# ---------------------------------------------------------------- rail carriage
# On the inner face of the hanger, outside the tower sheave brackets. The wheels run 5 mm above the rail head
# and the side plate ends above it.
box('Carriage side plate', (OUT * (ARM_U - ARM_HALF_W - .007), 0, -.375), (.014, .46, .15), paint, .003)
for y in (-.17, .17):
    cylinder('Carriage rail wheel', (OUT * RAIL_U, y, -.395), .060, .040, (1, 0, 0), 16, bare)
    cylinder('Carriage wheel axle', (OUT * (RAIL_U + .0175), y, -.395), .014, .075, (1, 0, 0), 8, bare)

# ---------------------------------------------------------------- tipping trough
outer = [(TOP_Z, -HALF_TOP_W), (TOP_Z - DEPTH, -HALF_BOT_W), (TOP_Z - DEPTH, HALF_BOT_W), (TOP_Z, HALF_TOP_W)]
inner = [(TOP_Z, HALF_TOP_W - T * 1.2), (TOP_Z - DEPTH + T, HALF_BOT_W - T), (TOP_Z - DEPTH + T, -HALF_BOT_W + T), (TOP_Z, -HALF_TOP_W + T * 1.2)]
# Profile is (z, x) because prism maps profile axes to (Z, X) for a rope-aligned (Y) axis.
prism('Trough shell', outer + inner, (0, -LEN / 2 + .02, 0), (0, LEN / 2 - .02, 0), paint, .002)
for s in (-1, 1):
    y = s * (LEN / 2 + .006 - END_T / 2)
    pts = [(-HALF_TOP_W, TOP_Z), (HALF_TOP_W, TOP_Z), (HALF_BOT_W, TOP_Z - DEPTH), (-HALF_BOT_W, TOP_Z - DEPTH)]
    mesh_obj('Trough end plate', [(x, y + dy, z) for dy in (-END_T / 2, END_T / 2) for x, z in pts],
             [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], paint, .002)
    box('Pivot boss plate', (0, s * (LEN / 2 + .012), PIVOT_Z), (.18, .012, .18), bare, .003)
# Flat top rim all round and stiffening ribs.
for sx in (-1, 1):
    box('Trough top rim', (sx * (HALF_TOP_W - .015), 0, TOP_Z + .006), (.07, LEN + .012, .012), paint, .003)
for s in (-1, 1):
    box('Trough top rim', (0, s * (LEN / 2 - .029), TOP_Z + .006), (2 * HALF_TOP_W - .10, .07, .012), paint, .003)
for y in (-.45, -.15, .15, .45):
    for sx in (-1, 1):
        prism('Trough rib', [(-.03, -.005), (.03, -.005), (.03, .005), (-.03, .005)],
              (sx * (HALF_TOP_W + .007), y, TOP_Z - .02), (sx * (HALF_BOT_W + .007), y, TOP_Z - DEPTH + .02), paint, 0, (0, 1, 0))
    prism('Trough rib', [(-.03, -.005), (.03, -.005), (.03, .005), (-.03, .005)],
          (-HALF_BOT_W, y, TOP_Z - DEPTH - .007), (HALF_BOT_W, y, TOP_Z - DEPTH - .007), paint, 0, (0, 1, 0))
# Tipping latch: lever on one end that holds the trough level until it is tripped.
angle('Latch lever', (.18, LEN / 2 + .03, TOP_Z + .04), (.44, LEN / 2 + .03, TOP_Z - .34), .04, .004, (1, 1), bare)
box('Latch catch', (.17, LEN / 2 + .025, TOP_Z + .06), (.06, .02, .06), bare, .002)
print('BUCKET', len(parts.objects), 'parts')
