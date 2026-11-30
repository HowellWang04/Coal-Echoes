"""Return terminal for both stations: horizontal return wheel, its support frame and
the U-shaped transfer rail on which buckets leave the rope.

Exec in the namespace of build_tower.py (helpers and materials). Metres, z up.
Origin: on the line axis below the two entry roller frames, at their ground level.
+Y points back towards Tower 01. The ropes run at x = +/-2 (4 m gauge) at ROPE_Z.
"""
import bpy
import math

ROPE_Z = 4.85                 # rope centre over the roller frame sheaves
WHEEL_Y = -8.0                # return wheel centre, 8 m past the roller frames
WHEEL_R = 2.0                 # rope radius on the wheel = half the gauge
RAIL_R = 2.30                 # .30 outside the rope, under the bucket carriage wheels (build_bucket.py)
RAIL_Z = ROPE_Z - .51         # rail centre; bucket carriage wheels sit .46 below the rope
RAIL_START = -1.0
POST_R = 1.25                 # rail posts stand inside the loop; the trough's inner edge runs at 1.42
BRACKET_Z = RAIL_Z - .10      # bracket centre, its top face carries the rail

term_scene = bpy.data.scenes.new('Tajia02_Terminal')
bpy.context.window.scene = term_scene
parts = bpy.data.collections.new('Terminal_Parts')
term_scene.collection.children.link(parts)

conc = material('Terminal_Concrete', 2)

# ---------------------------------------------------------------- return wheel support
box('Wheel foundation', (0, WHEEL_Y, -.05), (2.0, 2.0, .70), conc, .02)
TOP = ROPE_Z - .45
for sx in (-1, 1):
    for sy in (-1, 1):
        angle('Wheel stand leg', (sx * .65, WHEEL_Y + sy * .65, .30), (sx * .55, WHEEL_Y + sy * .55, TOP), .100, .008, (-sx, -sy))
        box('Wheel stand sole plate', (sx * .65, WHEEL_Y + sy * .65, .3125), (.30, .30, .025), bare, .002)
        for bx in (-.09, .09):
            bolt((sx * .65 + bx, WHEEL_Y + sy * .65 + .09, .325), (0, 0, 1), .024)
for z in (1.6, 2.9, TOP - .05):
    h = .65 - .10 * (z - .3) / (TOP - .3)
    for s in (-1, 1):
        angle('Wheel stand horizontal', (-h, WHEEL_Y + s * h, z), (h, WHEEL_Y + s * h, z), .075, .006, (1, -s), paint, (0, 0, 1))
        angle('Wheel stand horizontal', (s * h, WHEEL_Y - h, z), (s * h, WHEEL_Y + h, z), .075, .006, (1, -s), paint, (0, 0, 1))
for z0, z1 in ((.35, 1.6), (1.6, 2.9), (2.9, TOP - .05)):
    for s in (-1, 1):
        angle('Wheel stand brace', (-.6, WHEEL_Y + s * .6, z0 + .05), (.6, WHEEL_Y + s * .6, z1 - .05), .063, .005, (1, 1), bare)
        angle('Wheel stand brace', (s * .6, WHEEL_Y - .6, z0 + .05), (s * .6, WHEEL_Y + .6, z1 - .05), .063, .005, (1, 1), bare)
box('Bearing platform plate', (0, WHEEL_Y, TOP + .015), (1.5, 1.5, .03), paint, .003)
box('Bearing housing', (0, WHEEL_Y, TOP + .14), (.42, .42, .22), bare, .006)
cylinder('Wheel shaft', (0, WHEEL_Y, ROPE_Z - .10), .085, .65, (0, 0, 1), 16, bare)
# Drive: gearbox and motor on the bearing platform.
box('Reduction gearbox', (.45, WHEEL_Y + .35, TOP + .25), (.50, .40, .45), bare, .01)
cylinder('Drive motor', (.45, WHEEL_Y + .78, TOP + .22), .17, .48, (0, 1, 0), 16, bare)
for dx in (-.15, .15):
    for dy in (-.12, .12):
        bolt((.45 + dx, WHEEL_Y + .35 + dy, TOP + .03), (0, 0, 1), .016)

# ---------------------------------------------------------------- return wheel
cylinder('Wheel hub', (0, WHEEL_Y, ROPE_Z), .26, .32, (0, 0, 1), 20, bare)
SEG = 48
for k in range(SEG):
    a0, a1 = 2 * math.pi * k / SEG, 2 * math.pi * (k + 1) / SEG
    p0 = (WHEEL_R * math.cos(a0), WHEEL_Y + WHEEL_R * math.sin(a0))
    p1 = (WHEEL_R * math.cos(a1), WHEEL_Y + WHEEL_R * math.sin(a1))
    # Grooved rim: two flanges either side of the rope plus a web inside.
    for dz in (-.055, .055):
        prism('Wheel rim flange', [(-.035, -.012), (.035, -.012), (.035, .012), (-.035, .012)],
              (p0[0], p0[1], ROPE_Z + dz), (p1[0], p1[1], ROPE_Z + dz), paint, 0, (0, 0, 1))
    q0 = ((WHEEL_R - .05) * math.cos(a0), WHEEL_Y + (WHEEL_R - .05) * math.sin(a0))
    q1 = ((WHEEL_R - .05) * math.cos(a1), WHEEL_Y + (WHEEL_R - .05) * math.sin(a1))
    prism('Wheel rim web', [(-.012, -.07), (.012, -.07), (.012, .07), (-.012, .07)], (q0[0], q0[1], ROPE_Z), (q1[0], q1[1], ROPE_Z), paint, 0, (0, 0, 1))
for k in range(8):
    a = 2 * math.pi * k / 8
    c, s = math.cos(a), math.sin(a)
    for dz in (-.08, .08):
        rod('Wheel spoke', (.24 * c, WHEEL_Y + .24 * s, ROPE_Z + dz), ((WHEEL_R - .06) * c, WHEEL_Y + (WHEEL_R - .06) * s, ROPE_Z + dz * .4), .032, 8, paint)

# ---------------------------------------------------------------- U-shaped transfer rail
def rail_seg(a, b):
    # Flat-topped bar rail 60 x 100 mm with a top cap for the carriage wheels.
    prism('Transfer rail web', [(-.012, -.05), (.012, -.05), (.012, .03), (-.012, .03)], (*a, RAIL_Z), (*b, RAIL_Z), bare, 0, (0, 0, 1))
    prism('Transfer rail head', [(-.03, .03), (.03, .03), (.03, .05), (-.03, .05)], (*a, RAIL_Z), (*b, RAIL_Z), bare, 0, (0, 0, 1))


path = [(RAIL_R, RAIL_START), (RAIL_R, WHEEL_Y)]
for k in range(1, 25):
    a = math.pi * k / 24
    path.append((RAIL_R * math.cos(a), WHEEL_Y - RAIL_R * math.sin(a)))
path.append((-RAIL_R, RAIL_START))
for a, b in zip(path, path[1:]):
    rail_seg(a, b)
# Entry ramps where the carriage leaves the rope: rail rises slightly to meet the rope line.
for sx in (-1, 1):
    rail_seg((sx * RAIL_R, RAIL_START), (sx * RAIL_R, RAIL_START + .6))


# The bucket hangers come down outside the rail, so the rail is carried from inside the loop: brackets pass under
# the rope, below the grips and above the hanger's return under the rope.
def rail_bracket(start, direction, reach):
    end = (start[0] + direction[0] * reach, start[1] + direction[1] * reach)
    channel('Rail bracket', (*start, BRACKET_Z), (*end, BRACKET_Z), .100, .100, .006, paint, (0, 0, 1))
    seat = (end[0] - direction[0] * .09, end[1] - direction[1] * .09)
    bolt((*seat, BRACKET_Z + .05), (0, 0, 1), .016)


def rail_post(px, py, sx):
    """Square-tube post inside the loop with a cantilever bracket reaching out under the rail."""
    box('Rail post foot', (px, py, .15), (.45, .45, .30), conc, .015)
    prism('Rail post', [(-.06, -.06), (.06, -.06), (.06, .06), (-.06, .06)], (px, py, .30), (px, py, BRACKET_Z + .05), paint, .003)
    rail_bracket((px, py), (sx, 0), RAIL_R + .03 - abs(px))
    angle('Rail post knee', (px, py, BRACKET_Z - .55), (px + sx * .56, py, BRACKET_Z - .05), .05, .005, (1, 1), bare)


def rail_outrigger(deg):
    """Bracket and strut cantilevered from the return wheel stand, for the rail round the wheel."""
    a = math.radians(deg)
    c, s = math.cos(a), -math.sin(a)
    diagonal = deg % 90 != 0
    inner = .78 if diagonal else .50
    rail_bracket((inner * c, WHEEL_Y + inner * s), (c, s), RAIL_R + .03 - inner)
    foot = .83 if diagonal else .587
    angle('Rail outrigger strut', (foot * c, WHEEL_Y + foot * s, 2.92), (1.50 * c, WHEEL_Y + 1.50 * s, BRACKET_Z - .05), .063, .005, (1, 1), bare)


for y in (-1.95, -4.2, -6.3):
    for sx in (-1, 1):
        rail_post(sx * POST_R, y, sx)
for deg in (0, 45, 90, 135, 180):
    rail_outrigger(deg)

term_scene['rope_z'] = ROPE_Z
term_scene['wheel_y'] = WHEEL_Y
print('TERMINAL', len(parts.objects), 'parts')
