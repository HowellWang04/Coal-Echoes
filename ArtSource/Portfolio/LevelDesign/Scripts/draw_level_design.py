"""Draws the portfolio Level design page for room 207 in the style of Reference/old-level-design.png.

Layout comes from ../room207_layout.json (export_room207_layout.cs): flat top-down blocks with no outlines,
yellow circles for lighting as visual guidance joined by black lines to their label, red circles for
interactable spots joined by grey lines to theirs, a swatch legend underneath and two Unity shots on the right.
The sunlight is drawn from the real Window Sunlight rays as one shape in one colour: from the window opening to
where the rays land on the desk, the floor and the lower bunk beside the half-open drawer.
Output: ../LevelDesign_207.png. Run: python draw_level_design.py
"""
import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
REPO = ROOT.parents[2]
L = json.loads((ROOT / 'room207_layout.json').read_text(encoding='utf-8'))
SS = 2                                     # supersampling, scaled down at the end
W, H = 1940, 1120                          # final page size in pixels
FONT = 'C:/Windows/Fonts/segoeui.ttf'

BLUE, BLACK, GREY_LINE = (49, 31, 250), (0, 0, 0), (140, 140, 140)
FLOOR, BED, TABLE, CABINET = (238, 238, 238), (255, 255, 255), (163, 163, 163), (210, 222, 181)
DRAWER, STOVE, DOOR, WINDOW = (128, 128, 128), (150, 112, 88), (176, 194, 205), (196, 222, 240)
WALL = (64, 64, 64)
LIGHT, INTERACT = (248, 239, 184), (245, 181, 181)
SUN = (252, 246, 214)                      # paler than the lighting markers so they stay readable on top
SUN_ALPHA = .75

# Room plan: door wall on the left, window wall on the right; the room's left side (-x) at the top.
S, X0, Y0 = 165, 100, 262                  # pixels per metre, top-left corner of the floor (inside the walls)
WALL_T = 0.24                              # wall thickness, as built by Room207/Scripts/build-shell.cs

def P(x, z):
    return ((X0 + (z + 3) * S) * SS, (Y0 + (x + 2) * S) * SS)

def rect_px(r):
    x0, z0, x1, z1 = r
    (a, b), (c, d) = P(x0, z0), P(x1, z1)
    return [min(a, c), min(b, d), max(a, c), max(b, d)]

def hull(points):
    pts = sorted(set(points))
    if len(pts) < 3:
        return pts
    def half(seq):
        out = []
        for p in seq:
            while len(out) >= 2 and (out[-1][0] - out[-2][0]) * (p[1] - out[-2][1]) - (out[-1][1] - out[-2][1]) * (p[0] - out[-2][0]) <= 0:
                out.pop()
            out.append(p)
        return out
    lower, upper = half(pts), half(reversed(pts))
    return lower[:-1] + upper[:-1]

def font(size):
    return ImageFont.truetype(FONT, size * SS)

page = Image.new('RGBA', (W * SS, H * SS), (255, 255, 255, 255))

def layer(draw_fn, alpha):
    over = Image.new('RGBA', page.size, (0, 0, 0, 0))
    draw_fn(ImageDraw.Draw(over))
    if alpha < 1:
        a = over.getchannel('A').point(lambda v: int(v * alpha))
        over.putalpha(a)
    page.alpha_composite(over)

d = ImageDraw.Draw(page)

# ---- floor plan: walls as a dark band round the floor, with the window and door openings cut through them
rx0, rz0, rx1, rz1 = L['room']
d.rectangle(rect_px([rx0 - WALL_T, rz0 - WALL_T, rx1 + WALL_T, rz1 + WALL_T]), fill=WALL)
d.rectangle(rect_px(L['room']), fill=FLOOR)
win = L['window']
sun = [(h[0], h[1], h[2]) for h in L['sun_hits']]
for key in ('bed_left', 'bed_right'):
    d.rectangle(rect_px(L[key]), fill=BED)
for key in ('locker_left', 'locker_right'):
    d.rectangle(rect_px(L[key]), fill=CABINET)
d.rectangle(rect_px(L['drawer']), fill=DRAWER)
d.rectangle(rect_px(L['desk']), fill=TABLE)
st = L['stove']
sx, sz, sr = (st[0] + st[2]) / 2, (st[1] + st[3]) / 2, (st[2] - st[0]) / 2
cx, cy = P(sx, sz)
d.ellipse([cx - sr * S * SS, cy - sr * S * SS, cx + sr * S * SS, cy + sr * S * SS], fill=STOVE)
# Door and window fill their openings in the wall band; a thin line marks the glass.
door = L['door']
d.rectangle(rect_px([door[0], rz0 - WALL_T, door[2], rz0]), fill=DOOR)
d.rectangle(rect_px([win[0], rz1, win[2], rz1 + WALL_T]), fill=WINDOW)
glass_z = (win[1] + win[3]) / 2
d.line([P(win[0], glass_z), P(win[2], glass_z)], fill=WALL, width=2 * SS)
# Sunlight: one shape from the window opening to everywhere the rays land, over the furniture it lights and under
# the markers, in one colour and one opacity.
light_shape = hull([P(x, rz1) for x in (win[0], win[2])] + [P(x, z) for x, z, _ in sun])
layer(lambda o: o.polygon(light_shape, fill=SUN), SUN_ALPHA)

# ---- markers
R, LABEL_R = 40, 34
def centre_of(*surfaces):
    pts = [(x, z) for x, z, s in sun if s in surfaces]
    return sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts)
# Lighting markers sit on the two sunlit pools: the desk top above the drawer and the floor beside it.
# The drawer marker sits on the part pulled out of the desk, where the map lies.
light_spots = [P(*centre_of('desk')), P(*centre_of('floor', 'bed'))]
drawer = L['drawer']
interact_spots = [P(L['map_spot'][0], (drawer[1] + L['desk'][1]) / 2), P(0, -3.0)]
light_label = (1080 * SS, 150 * SS)
interact_label = (330 * SS, 1000 * SS)

def edge_line(a, b, colour, ra, rb):
    ax, ay = a; bx, by = b
    length = ((bx - ax) ** 2 + (by - ay) ** 2) ** .5
    ux, uy = (bx - ax) / length, (by - ay) / length
    d.line([(ax + ux * ra, ay + uy * ra), (bx - ux * rb, by - uy * rb)], fill=colour, width=3 * SS)

def circles(spots, colour, radius):
    def draw(o):
        for x, y in spots:
            o.ellipse([x - radius * SS, y - radius * SS, x + radius * SS, y + radius * SS], fill=colour)
    layer(draw, .8)

circles(light_spots, LIGHT, R)
circles(interact_spots, INTERACT, R)
circles([light_label], LIGHT, LABEL_R)
circles([interact_label], INTERACT, LABEL_R)
for spot in light_spots:
    edge_line(spot, light_label, BLACK, R * SS * .55, LABEL_R * SS * .9)
for spot in interact_spots:
    edge_line(spot, interact_label, GREY_LINE, R * SS * .55, LABEL_R * SS * .9)
d.text((light_label[0] + 18 * SS, light_label[1] - 8 * SS), 'Lighting as visual guidance', font=font(26), fill=BLACK, anchor='rm')
d.text((interact_label[0] + 18 * SS, interact_label[1]), 'Interactable areas', font=font(26), fill=BLACK, anchor='rm')

# ---- title and goals
d.text((60 * SS, 150 * SS), 'Level design', font=font(56), fill=BLUE, anchor='ls')
d.text((60 * SS, 196 * SS), 'Level 2—Room 207, a dormitory bedroom', font=font(28), fill=BLACK, anchor='ls')
goals = ['Goals:',
         '1. Diary-led search\u2014find the clue from Grandpa\u2019s words',
         '2. Light as guidance\u2014lead the eye from the door to the drawer']
for i, line in enumerate(goals):
    d.text((1140 * SS, (130 + i * 34) * SS), line, font=font(26), fill=BLACK, anchor='lm')

# ---- legend
legend = [('Wall', WALL, False), ('Table', TABLE, False), ('Bed', BED, True), ('Cabinet', CABINET, False),
          ('Stove', STOVE, False), ('Door', DOOR, False), ('Window', WINDOW, False),
          ('Sunlight', tuple(round(c * SUN_ALPHA + 255 * (1 - SUN_ALPHA)) for c in SUN), False)]   # as the light shows on white
lx, ly, sw = 140, 1075, 62
for name, colour, outline in legend:
    box = [lx * SS, (ly - sw / 2) * SS, (lx + sw) * SS, (ly + sw / 2) * SS]
    d.rectangle(box, fill=colour, outline=BLACK if outline else None, width=2 * SS)
    d.text(((lx + sw + 18) * SS, ly * SS), name, font=font(26), fill=BLACK, anchor='lm')
    lx += sw + 18 + font(26).getlength(name) / SS + 64

# ---- Unity shots: from 207 Spawn, and the drawer in the light; together as tall as the walled plan
top = (Y0 - WALL_T * S)
shots = [REPO / 'ArtSource/Room207/Previews/eye-from-door.png', REPO / 'ArtSource/Room207/Previews/eye-drawer.png']
for i, path in enumerate(shots):
    shot = Image.open(path).convert('RGBA').resize((640 * SS, 360 * SS), Image.LANCZOS)
    page.alpha_composite(shot, (1290 * SS, int((top + i * 380) * SS)))

page.convert('RGB').resize((W, H), Image.LANCZOS).save(ROOT / 'LevelDesign_207.png')
print('saved', ROOT / 'LevelDesign_207.png')
