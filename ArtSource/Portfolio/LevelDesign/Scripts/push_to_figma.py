"""Builds the 207 Level design page as editable layers in the portfolio Figma file (王冠豪-总排版), through the
Figwright MCP server and its Figma plugin.

Values follow the old Level design in Frame 15 (node 641:547) as read from Figma: title Inter Regular 32 #000DFF,
labels and goals Inter Regular 12, floor #EEEEEE, bed white, table #A3A3A3, cabinet #D2DFB3, lighting markers
#FFF09A and interactable markers #FF9A9A at 0.69 opacity, black / #8C8C8C 2 px guide lines, 39 px legend swatches,
333 px wide screenshots. Layout comes from ../room207_layout.json, the same data draw_level_design.py uses.

Needs figwright-bridge.mjs running (it exposes the Figwright tools on http://127.0.0.1:47555) and the Figwright
plugin open in the portfolio file. Creates a new frame to the right of Frame 15; the old page is left alone.
Run: python push_to_figma.py
"""
import json
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REPO = ROOT.parents[2]
L = json.loads((ROOT / 'room207_layout.json').read_text(encoding='utf-8'))
BRIDGE = 'http://127.0.0.1:47555'
FRAME_POS, FRAME_SIZE = (22144, 11592), (1100, 600)    # right of Frame 15 (x 19824, width 2200)


def call(name, args):
    req = urllib.request.Request(BRIDGE, json.dumps({'name': name, 'args': args}).encode('utf-8'))
    raw = urllib.request.urlopen(req, timeout=300).read().decode('utf-8', 'replace')
    res = json.loads(raw)
    if 'error' in res or res.get('result', {}).get('isError'):
        raise RuntimeError(f'{name} failed: {raw[:800]}')
    return json.loads(res['result']['content'][0]['text'])


def hexrgb(h):
    h = h.lstrip('#')
    return {'r': int(h[0:2], 16) / 255, 'g': int(h[2:4], 16) / 255, 'b': int(h[4:6], 16) / 255}


def solid(h, opacity=1.0):
    return [{'type': 'SOLID', 'color': hexrgb(h), 'opacity': opacity}]


WALL, FLOOR, BED, TABLE, CABINET = '#404040', '#EEEEEE', '#FFFFFF', '#A3A3A3', '#D2DFB3'
DRAWER, STOVE, DOOR, WINDOW, SUN = '#808080', '#967058', '#B0C2CD', '#C4DEF0', '#FCF6D6'
SUN_ALPHA = 0.75                         # same as draw_level_design.py
LIGHT, INTERACT, MARK_ALPHA = '#FFF09A', '#FF9A9A', 0.69
TITLE_BLUE, BLACK, GREY_LINE = '#000DFF', '#000000', '#8C8C8C'

# Plan: door wall on the left, window wall on the right; the room's left side (-x) at the top.
S, WALL_T = 85, 0.24                     # px per metre; wall thickness as built by Room207/Scripts/build-shell.cs
OX, OY = 40, 125                         # outer corner of the walls
FX, FY = OX + WALL_T * S, OY + WALL_T * S


def P(x, z):
    return FX + (z + 3) * S, FY + (x + 2) * S


def rect_of(r):
    x0, z0, x1, z1 = r
    (a, b), (c, d) = P(x0, z0), P(x1, z1)
    return min(a, c), min(b, d), abs(c - a), abs(d - b)


def hull(points):
    pts = sorted(set(points))
    def half(seq):
        out = []
        for p in seq:
            while len(out) >= 2 and (out[-1][0] - out[-2][0]) * (p[1] - out[-2][1]) - (out[-1][1] - out[-2][1]) * (p[0] - out[-2][0]) <= 0:
                out.pop()
            out.append(p)
        return out
    return half(pts)[:-1] + half(list(reversed(pts)))[:-1]


frame = call('create_frame', {'name': 'Level design (Room 207)', 'x': FRAME_POS[0], 'y': FRAME_POS[1],
                               'width': FRAME_SIZE[0], 'height': FRAME_SIZE[1]})['nodeId']
call('set_fills', {'nodeId': frame, 'fills': solid('#FFFFFF')})
W, H = FRAME_SIZE


def svg_layer(name, body):
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">{body}</svg>'
    node = call('import_svg', {'svg': svg, 'name': name, 'parentId': frame, 'x': 0, 'y': 0})['nodeId']
    call('set_fills', {'nodeId': node, 'fills': []})
    return node


def shapes(items):
    """items: (tool, name, x, y, w, h, fills, extra) -> creates them in order, then paints them in one batch."""
    ops = [{'tool': tool, 'params': {'parentId': frame, 'name': name, 'x': x, 'y': y, 'width': w, 'height': h}}
           for tool, name, x, y, w, h, *_ in items]
    ids = [r['nodeId'] for r in call('batch', {'ops': ops})['results']]
    paint = []
    for node, item in zip(ids, items):
        paint.append({'tool': 'set_fills', 'params': {'nodeId': node, 'fills': item[6]}})
        if len(item) > 7 and item[7]:
            paint.append({'tool': 'set_strokes', 'params': {'nodeId': node, **item[7]}})
    call('batch', {'ops': paint})
    return ids


def text(chars, x, y, size, colour=BLACK, right=None):
    node = call('create_text', {'characters': chars, 'parentId': frame, 'x': x, 'y': y})['nodeId']
    call('batch', {'ops': [
        {'tool': 'set_text_properties', 'params': {'nodeId': node, 'fontName': {'family': 'Inter', 'style': 'Regular'}, 'fontSize': size}},
        {'tool': 'set_fills', 'params': {'nodeId': node, 'fills': solid(colour)}}]})
    if right is not None:      # right-align: move so the text ends at x = right
        width = call('get_nodes_info', {'nodeIds': [node]})['nodes'][0]['width']
        call('set_position', {'nodeId': node, 'x': right - width, 'y': y})
    return node


# ---- walls and floor
rx0, rz0, rx1, rz1 = L['room']
shapes([('create_rectangle', 'Walls', *rect_of([rx0 - WALL_T, rz0 - WALL_T, rx1 + WALL_T, rz1 + WALL_T]), solid(WALL)),
        ('create_rectangle', 'Floor', *rect_of(L['room']), solid(FLOOR))])
sun = [(h[0], h[1], h[2]) for h in L['sun_hits']]
win = L['window']

# ---- furniture
st = L['stove']
sx, sz, sr = (st[0] + st[2]) / 2, (st[1] + st[3]) / 2, (st[2] - st[0]) / 2
scx, scy = P(sx, sz)
shapes([('create_rectangle', 'Bunk Bed Left', *rect_of(L['bed_left']), solid(BED)),
        ('create_rectangle', 'Bunk Bed Right', *rect_of(L['bed_right']), solid(BED)),
        ('create_rectangle', 'Locker Left', *rect_of(L['locker_left']), solid(CABINET)),
        ('create_rectangle', 'Locker Right', *rect_of(L['locker_right']), solid(CABINET)),
        ('create_rectangle', 'Drawer', *rect_of(L['drawer']), solid(DRAWER)),
        ('create_rectangle', 'Desk', *rect_of(L['desk']), solid(TABLE)),
        ('create_ellipse', 'Stove', scx - sr * S, scy - sr * S, 2 * sr * S, 2 * sr * S, solid(STOVE))])

# ---- door and window openings in the wall band, a thin line for the glass
door = L['door']
gx = P(0, (win[1] + win[3]) / 2)[0]
shapes([('create_rectangle', 'Door', *rect_of([door[0], rz0 - WALL_T, door[2], rz0]), solid(DOOR)),
        ('create_rectangle', 'Window', *rect_of([win[0], rz1, win[2], rz1 + WALL_T]), solid(WINDOW)),
        ('create_rectangle', 'Window glass', gx - .75, P(win[0], 0)[1], 1.5, (win[2] - win[0]) * S, solid(WALL))])

# ---- sunlight: one shape in one colour from the window opening to everywhere the rays land, over the furniture
# it lights (desk, floor and lower bunk beside the drawer) and under the markers
light_shape = hull([P(x, rz1) for x in (win[0], win[2])] + [P(x, z) for x, z, _ in sun])
svg_layer('Sunlight', '<polygon points="%s" fill="%s" fill-opacity="%s"/>' % (' '.join(f'{x:.1f},{y:.1f}' for x, y in light_shape), SUN, SUN_ALPHA))

# ---- markers, labels and guide lines
R, LR = 28, 17.5


def centre_of(*surfaces):
    pts = [(x, z) for x, z, s in sun if s in surfaces]
    return sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts)


drawer = L['drawer']
light_spots = [('Light on desk', P(*centre_of('desk'))), ('Light beside drawer', P(*centre_of('floor', 'bed')))]
interact_spots = [('Drawer (map)', P(L['map_spot'][0], (drawer[1] + L['desk'][1]) / 2)), ('Door (leave)', P(0, rz0))]
light_label, interact_label = (680, 80), (182, 527)
shapes([('create_ellipse', name, x - R, y - R, 2 * R, 2 * R, solid(LIGHT, MARK_ALPHA)) for name, (x, y) in light_spots] +
       [('create_ellipse', name, x - R, y - R, 2 * R, 2 * R, solid(INTERACT, MARK_ALPHA)) for name, (x, y) in interact_spots] +
       [('create_ellipse', 'Lighting label dot', light_label[0] - LR, light_label[1] - LR, 2 * LR, 2 * LR, solid(LIGHT, MARK_ALPHA)),
        ('create_ellipse', 'Interactable label dot', interact_label[0] - LR, interact_label[1] - LR, 2 * LR, 2 * LR, solid(INTERACT, MARK_ALPHA))])


def line(a, b, colour):
    (ax, ay), (bx, by) = a, b
    length = ((bx - ax) ** 2 + (by - ay) ** 2) ** .5
    ux, uy = (bx - ax) / length, (by - ay) / length
    x0, y0, x1, y1 = ax + ux * R * .55, ay + uy * R * .55, bx - ux * LR * .9, by - uy * LR * .9
    return f'<line x1="{x0:.1f}" y1="{y0:.1f}" x2="{x1:.1f}" y2="{y1:.1f}" stroke="{colour}" stroke-width="2"/>'


svg_layer('Guide lines', ''.join([line(p, light_label, BLACK) for _, p in light_spots] +
                                 [line(p, interact_label, GREY_LINE) for _, p in interact_spots]))
text('Lighting as visual guidance', 0, light_label[1] - 13, 12, right=light_label[0] + 28)
text('Interactable areas', 0, interact_label[1] - 4, 12, right=interact_label[0] + 8)

# ---- title, goals, legend
text('Level design', 40, 43, 32, TITLE_BLUE)
text('Level 2—Room 207, a dormitory bedroom', 40, 88, 14)
text('Goals:\n1. Diary-led search—find the clue from Grandpa’s words\n2. Light as guidance—lead the eye from the door to the drawer', 714, 66, 12)
legend = [('Wall', WALL), ('Table', TABLE), ('Bed', BED), ('Cabinet', CABINET), ('Stove', STOVE), ('Door', DOOR),
          ('Window', WINDOW), ('Sunlight', SUN)]
swatches, lx = [], 272
widths = {'Wall': 25, 'Table': 31, 'Bed': 23, 'Cabinet': 45, 'Stove': 32, 'Door': 28, 'Window': 45, 'Sunlight': 50}
positions = []
for name, colour in legend:
    stroke = {'strokes': solid(BLACK), 'strokeWeight': 1, 'strokeAlign': 'INSIDE'} if name == 'Bed' else None
    swatches.append(('create_rectangle', f'Legend {name}', lx, 551, 39, 39, solid(colour, SUN_ALPHA if name == 'Sunlight' else 1.0), stroke))
    positions.append((name, lx + 46))
    lx += 39 + 7 + widths[name] + 22
shapes(swatches)
for name, x in positions:
    text(name, x, 563, 12)

# ---- screenshots: from 207 Spawn, and the drawer in the light
shots = [REPO / 'ArtSource/Room207/Previews/eye-from-door.png', REPO / 'ArtSource/Room207/Previews/eye-drawer.png']
for i, path in enumerate(shots):
    call('import_image', {'path': str(path), 'name': path.stem, 'parentId': frame, 'x': W - 40 - 333, 'y': OY + i * 193,
                          'width': 333, 'height': 187, 'scaleMode': 'FILL'})
print('frame', frame)
