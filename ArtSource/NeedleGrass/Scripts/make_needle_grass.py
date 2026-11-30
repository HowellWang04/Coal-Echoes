# Builds three tussocks of splendid needlegrass (芨芨草, Achnatherum splendens), the big bunch grass of the Helan foothills,
# as blade strips: OBJ meshes with two LODs each and one strip texture, written into Assets/Art Resources/Environment/NeedleGrass.
# Run: python make_needle_grass.py
# Colours are taken from T_DeadGrass_A1 of the RockyDesert pack so the new grass sits with the dead grass already on the ground.
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

OUT = Path(__file__).resolve().parents[3] / 'Assets/Art Resources/Environment/NeedleGrass'
VARIANTS = [                 # seed, blades, base radius, tallest blade (m)
    (11, 340, 0.20, 1.50),
    (23, 280, 0.17, 1.25),
    (37, 210, 0.14, 0.95),
]
LOD1_SHARE = 0.35            # LOD1 keeps this share of blades, each wider so the clump keeps its fill
SEGMENTS = 6
WIDTH = 0.016                # blade width at the base
# Strip texture: four tones side by side, base at the bottom of the image, tip at the top.
TONES = np.array([
    (210, 166, 122),         # straw, the mean of T_DeadGrass_A1
    (224, 190, 146),         # pale, sun-bleached
    (176, 150, 120),         # old grey leaves
    (196, 146, 98),          # warmer brown
], float)
TEX_W, TEX_H = 256, 1024


def strip_texture():
    rng = np.random.default_rng(5)
    col_w = TEX_W // len(TONES)
    img = np.zeros((TEX_H, TEX_W, 4), float)
    v = np.linspace(1, 0, TEX_H)[:, None]              # 0 at the base (bottom row), 1 at the tip
    for i, tone in enumerate(TONES):
        u = np.linspace(-1, 1, col_w)[None, :]
        streak = 1 + 0.10 * np.sin(u * 9 + rng.uniform(0, 6)) + 0.06 * rng.standard_normal((1, col_w))
        shade = 0.62 + 0.38 * np.clip(v / 0.25, 0, 1)    # dark, dusty base
        tip = 1 + 0.12 * np.clip((v - 0.7) / 0.3, 0, 1)  # paler tips
        rgb = tone[None, None, :] * (streak * shade * tip)[..., None]
        rgb *= 1 + 0.05 * rng.standard_normal((TEX_H, 1, 1))
        alpha = np.ones((TEX_H, col_w))
        alpha *= np.abs(u) < 0.92                         # soft side edge after the blur
        img[:, i*col_w:(i+1)*col_w, :3] = rgb
        img[:, i*col_w:(i+1)*col_w, 3] = alpha * 255
    im = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), 'RGBA')
    a = im.getchannel('A').filter(ImageFilter.GaussianBlur(1.2))
    im.putalpha(a)
    return im


def tussock(seed, blades, radius, tallest, share=1.0, widen=1.0):
    rng = np.random.default_rng(seed)
    count = int(blades * share)
    verts, uvs, norms, faces = [], [], [], []
    col_w = 1 / len(TONES)
    for b in range(count):
        r = radius * np.sqrt(rng.uniform())                # base spread over the crown
        theta = rng.uniform(0, 2*np.pi)
        out = np.array([np.cos(theta), 0, np.sin(theta)])
        edge = r / radius                                   # 0 in the middle, 1 on the rim
        old = rng.uniform() < 0.18                          # short, broken, greyer leaves at the base
        length = tallest * (rng.uniform(0.25, 0.5) if old else rng.uniform(0.65, 1.0) * (1 - 0.3*edge))
        tilt = np.radians(rng.uniform(2, 10) + 30*edge**1.5 + (25 if old else 0))
        droop = rng.uniform(0.03, 0.12) + 0.22*edge + (0.3 if old else 0)
        lean = out * np.sin(tilt) + np.array([0, np.cos(tilt), 0])
        side = np.cross(lean, np.array([0, 1, 0]))
        side = side / (np.linalg.norm(side) + 1e-6)
        roll = rng.uniform(-0.6, 0.6)                       # turn the strip a little around its own axis
        side = side*np.cos(roll) + np.cross(lean / np.linalg.norm(lean), side)*np.sin(roll)
        tone = 2 if old else rng.choice([0, 0, 1, 3])
        u0, u1 = tone*col_w + 0.01, (tone+1)*col_w - 0.01
        w = WIDTH * widen * rng.uniform(0.7, 1.2)
        base = np.array([r*np.cos(theta), -0.03, r*np.sin(theta)])
        normal = np.array([0, 0.85, 0]) + out*0.45          # up and a little outward, like the dead grass LODs
        normal /= np.linalg.norm(normal)
        start = len(verts)
        for s in range(SEGMENTS + 1):
            t = s / SEGMENTS
            p = base + length * (lean*t + np.array([0, -1, 0])*droop*t*t + out*droop*0.5*t*t)
            half = 0.5 * w * (1 - t)**0.8 + 0.0006
            for k in (-1, 1):
                verts.append(p + side*half*k)
                uvs.append((u0 if k < 0 else u1, t))
                norms.append(normal)
        for s in range(SEGMENTS):
            a = start + 2*s
            faces.append((a, a+1, a+3))
            faces.append((a, a+3, a+2))
    return np.array(verts), np.array(uvs), np.array(norms), faces


def write_obj(path, verts, uvs, norms, faces, name):
    lines = [f'o {name}']
    lines += [f'v {x:.5f} {y:.5f} {z:.5f}' for x, y, z in verts]
    lines += [f'vt {u:.5f} {v:.5f}' for u, v in uvs]
    lines += [f'vn {x:.4f} {y:.4f} {z:.4f}' for x, y, z in norms]
    lines += [f'f {a+1}/{a+1}/{a+1} {c+1}/{c+1}/{c+1} {b+1}/{b+1}/{b+1}' for a, b, c in faces]
    path.write_text('\n'.join(lines) + '\n')


OUT.mkdir(parents=True, exist_ok=True)
strip_texture().save(OUT / 'T_NeedleGrass.png')
for i, (seed, blades, radius, tallest) in enumerate(VARIANTS, 1):
    for lod, (share, widen) in enumerate([(1.0, 1.0), (LOD1_SHARE, 2.0)]):
        v, uv, n, f = tussock(seed, blades, radius, tallest, share, widen)
        write_obj(OUT / f'NeedleGrass_{i:02d}_LOD{lod}.obj', v, uv, n, f, f'NeedleGrass_{i:02d}_LOD{lod}')
        print(f'NeedleGrass_{i:02d}_LOD{lod}: {len(f)} triangles')
