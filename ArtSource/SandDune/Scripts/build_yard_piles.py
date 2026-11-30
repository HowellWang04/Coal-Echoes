"""Build the low sand piles in the yard between the front gate and the dormitory.

Same factory frame as build_dunes.py: u runs from the FactoryGate pivot into the factory along the main road, v points
to the right of it, both in metres, and Blender X is v and Y is u relative to the origin. The yard floor is flat, so the
piles sit on the factory floor. Sand banks up against the front wall, the right wall and the dormitory foundation, and a
few loose mounds lie in the open yard; where they overlap the heights add up. The way from the main road to the
dormitory entrance (v 19 to 22.5) stays clear, and every slope stays under 35 degrees so the player walks over them.
"""
import bpy
import bmesh
import math
from mathutils import Vector, noise

NAME = 'SandDune_DormYard'
SEED = 23
CELL = 0.2
SINK = 0.05  # mesh edges end below the ground so the terrain hides them
ORIGIN = (9.6, 18.3)  # 20 m from SandDune_Right's origin on both axes, so the texture runs on where the two meet
DOMAIN = ((0.0, 24.8), (6.0, 40.05))  # ends inside the front wall, the right wall and the dormitory foundation

# Drifts banked against a wall: (axis the wall is fixed on, its face, side the yard lies on, span along the wall where
# the drift fades to nothing, height at the wall, reach into the yard). A span past the yard keeps the corner full.
DRIFTS = [
    ('u', 0.25, 1, (16.5, 45.0), 1.1, 5.0),  # front wall, from the guardhouse to the right corner
    ('v', 39.81, -1, (-5.0, 45.0), 0.85, 3.6),  # right wall, from the corner on under SandDune_Right
    ('u', 24.6, -1, (24.5, 34.5), 0.5, 2.6),  # dormitory foundation, right of the entrance
]
# Loose mounds: (u, v, height, reach toward the gate, reach away from it, half width along v). The wind comes down u
# toward the gate, so the lee side is the short, steeper one.
MOUNDS = [
    (10.5, 29.0, 0.9, 2.6, 4.5, 2.6),
    (17.5, 33.0, 0.6, 2.0, 3.0, 2.0),
    (7.5, 20.0, 0.5, 1.8, 2.8, 1.8),
    (15.0, 25.5, 0.35, 1.4, 2.2, 1.5),
]


def smoothstep(e0, e1, x):
    t = min(max((x - e0) / (e1 - e0), 0.0), 1.0)
    return t * t * (3 - 2 * t)


def drift(u, v, cfg, i):
    axis, wall, side, (lo, hi), height, reach = cfg
    x, along = ((u - wall) * side, v) if axis == 'u' else ((v - wall) * side, u)
    x = max(x, 0.0)  # the part inside the wall carries the wall height
    ends = smoothstep(lo, lo + 3.0, along) * smoothstep(hi, hi - 3.0, along)
    h = height * (1 + 0.25 * noise.noise(Vector((along * 0.12, i * 3.7, SEED)))) * ends
    t = x / (reach * (1 + 0.15 * noise.noise(Vector((along * 0.09, i * 3.7 + 1.3, SEED)))))
    return h * (1 - 0.2 * t) * (1 - smoothstep(0.15, 1.0, t))


def mound(u, v, cfg, i):
    uc, vc, height, lee, stoss, half = cfg
    du, dv = u - uc, v - vc
    r = math.hypot(du / (lee if du < 0 else stoss), dv / half)
    r *= 1 + 0.15 * noise.noise(Vector((u * 0.35, v * 0.35, SEED + 10.0 + i)))  # break up the oval outline
    return height * (1 - smoothstep(0.0, 1.0, r))


def surface(u, v):
    """Sand height above the floor, zero outside the piles."""
    h = sum(drift(u, v, d, i) for i, d in enumerate(DRIFTS)) + sum(mound(u, v, m, i) for i, m in enumerate(MOUNDS))
    if h <= 0.0:
        return 0.0

    body = smoothstep(0.0, 0.4, h)
    h += body * (0.05 * noise.noise(Vector((u * 0.3, v * 0.3, SEED + 1.0)))
                 + 0.02 * noise.noise(Vector((u * 1.1, v * 1.1, SEED + 2.0))))
    # Wind ripples, crests running across the wind.
    phase = u / 0.6 + 1.4 * noise.noise(Vector((u * 0.1, v * 0.1, SEED + 3.0)))
    h += body * 0.015 * math.sin(2 * math.pi * phase)
    return max(h, 0.0)


def build():
    (ua, ub), (va, vb) = DOMAIN
    u0, v0 = ORIGIN

    nx, ny = round((vb - va) / CELL), round((ub - ua) / CELL)
    bm = bmesh.new()
    grid = [[bm.verts.new((va + i * CELL - v0, ua + j * CELL - u0, 0.0)) for i in range(nx + 1)] for j in range(ny + 1)]
    for j in range(ny):
        for i in range(nx):
            bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))

    depth = {vert: surface(vert.co.y + u0, vert.co.x + v0) for vert in bm.verts}
    empty = [f for f in bm.faces if all(depth[v] <= 0.0 for v in f.verts)]
    bmesh.ops.delete(bm, geom=empty, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    for vert in bm.verts:
        vert.co.z = depth[vert] - SINK
    for f in bm.faces:
        f.smooth = True
        if f.normal.z < 0:
            f.normal_flip()

    uv = bm.loops.layers.uv.new('UVMap')
    for f in bm.faces:
        for loop in f.loops:
            loop[uv].uv = (loop.vert.co.x, loop.vert.co.y)

    mesh = bpy.data.meshes.get(NAME) or bpy.data.meshes.new(NAME)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.clear()
    mesh.materials.append(bpy.data.materials.get('SandDune') or bpy.data.materials.new('SandDune'))

    coll = bpy.data.collections.get('SandDunes')
    if coll is None:
        coll = bpy.data.collections.new('SandDunes')
        bpy.context.scene.collection.children.link(coll)
    ob = bpy.data.objects.get(NAME) or bpy.data.objects.new(NAME, mesh)
    ob.data = mesh
    if ob.name not in coll.objects:
        coll.objects.link(ob)

    us = [v.co.y + u0 for v in mesh.vertices]
    vs = [v.co.x + v0 for v in mesh.vertices]
    zs = [v.co.z for v in mesh.vertices]
    print(NAME, 'verts', len(mesh.vertices), 'faces', len(mesh.polygons), 'height', round(max(zs) + SINK, 2),
          'u', round(min(us), 1), round(max(us), 1), 'v', round(min(vs), 1), round(max(vs), 1))


build()
