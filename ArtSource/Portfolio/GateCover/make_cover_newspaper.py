# Bends a capture of the main menu into a newspaper blown up into the sky above the motorcycle, for the first page cover in Figma.
# Run: python make_cover_newspaper.py <menu capture png>   Writes Renders/1.2_Cover_Newspaper.png with a transparent background,
# and Renders/cover_newspaper_preview.png laid over the cover render. Coordinates are in the 2200 x 600 cover frame.
# The paper is a grid in 3D: the spread sags along its middle fold, billows in the wind and has two curled corners,
# then it is turned, projected and drawn triangle by triangle, so a curled corner shows the back of the paper.
import sys
from pathlib import Path
import cv2
import numpy as np
from PIL import Image, ImageFilter

HERE = Path(__file__).resolve().parent
SCALE = 2
BOX = (1590, 10, 2140, 274)            # the paper is fitted inside this box; the bottom stays above the motorcycle
GRID = (96, 54)                        # vertices across and down
FOLD = 0.08                            # how far the two pages sag back along the middle fold
BILLOW = 0.045                        # wave of the wind across the sheet
CURLS = [                              # corner, direction into the corner, how far in the curl starts, radius
    ((0.8, 0.45), (0.55, 0.83), 0.19, 0.07),    # top right lifts and rolls toward the viewer
    ((-0.8, -0.45), (-0.70, -0.71), 0.07, 0.04),  # bottom left curls a little
]
TURN = (30, -16, -3)                   # degrees about x, y, z: the sheet leans back and turns to face left
LIGHT = np.array((-0.45, 0.65, 0.6))   # from the upper left, the hazy sun of the cover
AMBIENT, DIFFUSE = 0.72, 0.34
SHADOW_OFFSET = (-18, 26)              # the paper floats, so the shadow sits further off and softer than on the road
SHADOW_BLUR = 16
SHADOW_ALPHA = 0.35
WARM = np.array((0.98, 0.90, 0.80))    # the sandy daylight of the cover


def sheet(nu, nv):
    u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv))
    x, y = (u - 0.5) * 1.6, (0.5 - v) * 0.9
    z = -FOLD * np.sqrt((x / 0.8) ** 2 + 0.02) + BILLOW * np.sin(x * 3.2 + y * 2.0 + 0.6)
    for corner, d, start, r in CURLS:
        d = np.array(d) / np.hypot(*d)
        s = (x - corner[0]) * d[0] + (y - corner[1]) * d[1] + start
        theta = np.clip(s, 0, None) / r
        roll = np.where(s > 0, r * np.sin(theta) - s, 0)
        x, y = x + roll * d[0], y + roll * d[1]
        z = z + np.where(s > 0, r * (1 - np.cos(theta)), 0)
    return u, v, np.stack([x, y, z], -1)


def turn(p):
    ax, ay, az = np.radians(TURN)
    rx = np.array([[1, 0, 0], [0, np.cos(ax), -np.sin(ax)], [0, np.sin(ax), np.cos(ax)]])
    ry = np.array([[np.cos(ay), 0, np.sin(ay)], [0, 1, 0], [-np.sin(ay), 0, np.cos(ay)]])
    rz = np.array([[np.cos(az), -np.sin(az), 0], [np.sin(az), np.cos(az), 0], [0, 0, 1]])
    return p @ (rz @ ry @ rx).T


def normals(p):
    du = np.gradient(p, axis=1)
    dv = np.gradient(p, axis=0)
    n = np.cross(du, -dv)
    return n / np.linalg.norm(n, axis=-1, keepdims=True)


menu = Image.open(sys.argv[1]).convert('RGB')
menu.thumbnail((3840, 2160), Image.LANCZOS)
tex = (np.array(menu).astype(np.float32) * WARM).astype(np.float32)
th, tw = tex.shape[:2]
luma = tex.mean(-1)
paper_tone = np.median(tex.reshape(-1, 3), 0)
back = paper_tone * (1 - 0.10 * (1 - luma[:, ::-1, None] / luma.max()))   # back of the paper, the print showing through

u, v, p = sheet(*GRID)
p = turn(p)
n = normals(p)
light = LIGHT / np.linalg.norm(LIGHT)
camera = 5.0
proj = p[..., :2] * camera / (camera - p[..., 2:3])
proj[..., 1] *= -1
lo, hi = proj.reshape(-1, 2).min(0), proj.reshape(-1, 2).max(0)
box = np.array(BOX, float) * SCALE
k = min((box[2] - box[0]) / (hi - lo)[0], (box[3] - box[1]) / (hi - lo)[1])
screen = (proj - lo) * k + box[:2] + ((box[2:] - box[:2]) - (hi - lo) * k) / 2

W, H = 2200 * SCALE, 600 * SCALE
depth = np.full((H, W), -np.inf, np.float32)
uv = np.zeros((H, W, 2), np.float32)
shade = np.zeros((H, W), np.float32)
front = np.zeros((H, W), bool)
cover = np.zeros((H, W), bool)

for j in range(GRID[1] - 1):
    for i in range(GRID[0] - 1):
        for tri in (((j, i), (j, i + 1), (j + 1, i)), ((j, i + 1), (j + 1, i + 1), (j + 1, i))):
            a, b, c = (screen[t] for t in tri)
            area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
            if abs(area) < 1e-6:
                continue
            x0, y0 = np.floor(np.minimum.reduce([a, b, c])).astype(int)
            x1, y1 = np.ceil(np.maximum.reduce([a, b, c])).astype(int)
            xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
            w0 = ((b[0] - xs) * (c[1] - ys) - (b[1] - ys) * (c[0] - xs)) / area
            w1 = ((c[0] - xs) * (a[1] - ys) - (c[1] - ys) * (a[0] - xs)) / area
            w2 = 1 - w0 - w1
            inside = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4)
            if not inside.any():
                continue
            ws = np.stack([w0, w1, w2])
            zt = sum(w * p[t][2] for w, t in zip(ws, tri))
            sl = (slice(y0, y1 + 1), slice(x0, x1 + 1))
            hit = inside & (zt > depth[sl])
            facing = area > 0                     # a front triangle keeps its winding after the flip to screen y down
            nt = sum(w[..., None] * n[t] for w, t in zip(ws, tri))
            nt = nt if facing else -nt
            lit = AMBIENT + DIFFUSE * np.clip((nt / np.linalg.norm(nt, axis=-1, keepdims=True)) @ light, 0, 1)
            depth[sl][hit] = zt[hit]
            uv[sl][hit] = np.stack([sum(w * u[t] for w, t in zip(ws, tri)), sum(w * v[t] for w, t in zip(ws, tri))], -1)[hit]
            shade[sl][hit] = lit[hit]
            front[sl][hit] = facing
            cover[sl][hit] = True

mx, my = uv[..., 0] * (tw - 1), uv[..., 1] * (th - 1)
face = cv2.remap(tex, mx, my, cv2.INTER_LINEAR)
rear = cv2.remap(back.astype(np.float32), mx, my, cv2.INTER_LINEAR)
rgb = np.where(front[..., None], face, rear * 0.94) * shade[..., None]
paper = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), cover * 255.0]).astype(np.uint8), 'RGBA')

size = (W, H)
shadow = Image.new('RGBA', size, (0, 0, 0, 0))
# Blur on a padded canvas: the paper nearly touches the top edge, and a blur clipped there would leave a straight line in the shadow.
pad = 4 * SHADOW_BLUR * SCALE
padded = Image.new('L', (W + 2*pad, H + 2*pad), 0)
padded.paste(paper.getchannel('A'), (pad, pad))
padded = padded.filter(ImageFilter.GaussianBlur(SHADOW_BLUR*SCALE)).point(lambda a: int(a*SHADOW_ALPHA))
ox, oy = SHADOW_OFFSET[0]*SCALE, SHADOW_OFFSET[1]*SCALE
mask = padded.crop((pad - ox, pad - oy, pad - ox + W, pad - oy + H))
shadow.paste((22, 14, 10, 255), (0, 0), mask)
shadow.alpha_composite(paper)
result = shadow.resize((2200, 600), Image.LANCZOS)
result.save(HERE/'Renders/1.2_Cover_Newspaper.png')

cover_img = Image.open(HERE/'Renders/1.1_Cover_Gate_Posters.png').convert('RGBA').resize((2200, 600), Image.LANCZOS)
cover_img.alpha_composite(result)
cover_img.convert('RGB').save(HERE/'Renders/cover_newspaper_preview.png')
print('written')
