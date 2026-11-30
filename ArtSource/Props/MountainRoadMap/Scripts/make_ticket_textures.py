"""Draws both sides of Jianguo's mountain road map, an old work ticket from 1980:
the printed and filled-in front, and the pencil route map on the back.

The map is traced from layout.json (exported from the scene by export_layout.cs): dorm 207, down the main
road to its end, the small road to the lower cableway station, then up the cableway tower by tower to the
upper station and a cross on the ridge. The plant is drawn to scale; the mountain above it is squeezed
so the whole climb fits the slip, the way a hand sketch would.

Usage: python make_ticket_textures.py <out_dir> [preview_dir]
Writes MountainRoadMap_Front.png and MountainRoadMap_Back.png (2048 x 1424, an 18 x 12.5 cm slip),
and MountainRoadMap_Translations.json: where each piece of writing sits on either face, with its English
for the hover translation in the game.
"""
import json
import math
import os
import sys

import contourpy  # ships with matplotlib
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter, maximum_filter

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..'))
PROJECT = os.path.normpath(os.path.join(ROOT, '../../..'))
FONT_HAND = os.path.join(ROOT, 'Fonts', 'LongCang-Regular.ttf')
NEWS_FONTS = os.path.join(PROJECT, 'Assets/Art Resources/UI/NewspaperMenu/Fonts')
FONT_TITLE = os.path.join(NEWS_FONTS, 'SourceHanSerifCN-Heavy.otf')
FONT_SERIF = os.path.join(NEWS_FONTS, 'SourceHanSerifCN-Regular.otf')
FONT_FORM = os.path.join(NEWS_FONTS, 'ZhuqueFangsong-Regular.ttf')

W, H = 2048, 1424
SS = 2  # strokes and text are drawn at twice the size and box-filtered down
rng = np.random.default_rng(19801204)

GRAPHITE = np.array([58, 58, 64], np.float32) / 255
PRINT_RED = np.array([176, 64, 52], np.float32) / 255
NUMBER_RED = np.array([150, 40, 40], np.float32) / 255
STAMP_RED = np.array([196, 46, 40], np.float32) / 255
BLUE_BLACK = np.array([40, 52, 92], np.float32) / 255

SPOTS = []  # hover translations, written to MountainRoadMap_Translations.json


# ---------------------------------------------------------------- noise and paper

def value_noise(h, w, cell):
    gh, gw = int(h / cell) + 3, int(w / cell) + 3
    grid = Image.fromarray(rng.random((gh, gw)).astype(np.float32), mode='F')
    big = grid.resize((int(gw * cell), int(gh * cell)), Image.BICUBIC)
    ox, oy = rng.integers(0, int(cell) + 1), rng.integers(0, int(cell) + 1)
    return np.asarray(big, np.float32)[oy:oy + h, ox:ox + w]


def fbm(h, w, cells, weights):
    out = sum(wt * value_noise(h, w, c) for c, wt in zip(cells, weights))
    return (out - out.min()) / (out.max() - out.min() + 1e-6)


def blur(a, radius):
    return gaussian_filter(a.astype(np.float32), radius)


def make_sheet():
    """Paper features that go through the sheet (tone, stains, fold, worn edges), seen from the front."""
    tone = fbm(H, W, [420, 160, 60], [0.5, 0.32, 0.18])
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    edge = np.minimum.reduce([xx, W - 1 - xx, yy, H - 1 - yy])
    wobble = 14 * value_noise(H, W, 90)
    edge_age = np.clip(1 - (edge - wobble) / 70, 0, 1) ** 1.6

    stain = np.zeros((H, W), np.float32)
    # A tea-coloured ring where a cup once stood, and a few foxing spots.
    cx, cy, r = 0.78 * W, 0.30 * H, 150
    d = np.hypot(xx - cx, (yy - cy) * 1.08)
    ring = np.exp(-((d - r) / 7) ** 2) * 0.7 + np.clip(1 - d / r, 0, 1) * 0.18
    stain += ring * (0.6 + 0.4 * value_noise(H, W, 40))
    for _ in range(40):
        fx, fy = rng.uniform(40, W - 40), rng.uniform(40, H - 40)
        fr = rng.uniform(2, 9)
        stain += np.exp(-(((xx - fx) ** 2 + (yy - fy) ** 2) / (2 * fr * fr))) * rng.uniform(0.2, 0.7)
    stain = np.clip(stain, 0, 1)

    # It was folded once down the middle to fit the drawer.
    fold_x = 0.53 * W + 8 * value_noise(H, 1, 120)[:, 0]
    dx = xx - fold_x[:, None]
    fold_line = np.exp(-(dx / 1.2) ** 2)
    fold_shade = np.exp(-(dx / 30) ** 2) * np.sign(dx)
    return dict(tone=tone, edge=edge_age, stain=stain, fold_line=fold_line, fold_shade=fold_shade)


def paper_rgb(sheet):
    base = np.array([226, 214, 184], np.float32) / 255
    rgb = base[None, None, :] * (0.94 + 0.09 * sheet['tone'][..., None])
    grain = blur(rng.normal(0, 1, (H, W)).astype(np.float32), 0.7)
    grain /= grain.std() + 1e-6
    rgb *= (1 + 0.022 * grain[..., None])
    # Fibres: short faint curls in the pulp.
    fib = Image.new('F', (W, H), 0)
    draw = ImageDraw.Draw(fib)
    for _ in range(2600):
        x, y = rng.uniform(0, W), rng.uniform(0, H)
        ang, length = rng.uniform(0, math.pi), rng.uniform(6, 26)
        bend = rng.uniform(-0.6, 0.6)
        pts = []
        for t in np.linspace(0, 1, 5):
            a = ang + bend * t
            pts.append((x + math.cos(a) * length * t, y + math.sin(a) * length * t))
        draw.line(pts, fill=float(rng.choice([-1, 1]) * rng.uniform(0.3, 1)), width=1)
    fib = blur(np.asarray(fib, np.float32), 0.5)
    rgb *= (1 + 0.035 * fib[..., None])
    aged = np.array([0.78, 0.66, 0.46], np.float32)
    rgb = rgb * (1 - 0.32 * sheet['edge'][..., None]) + aged * 0.32 * sheet['edge'][..., None] * rgb.mean(axis=2, keepdims=True) / 0.8
    stain_col = np.array([0.62, 0.46, 0.27], np.float32)
    s = sheet['stain'][..., None] * 0.28
    rgb = rgb * (1 - s) + rgb * stain_col * s
    rgb *= (1 - 0.10 * sheet['fold_line'][..., None])
    rgb *= (1 + 0.025 * sheet['fold_shade'][..., None])
    return np.clip(rgb, 0, 1), grain


def mirrored(sheet):
    return {k: np.ascontiguousarray(v[:, ::-1]) for k, v in sheet.items()}


# ---------------------------------------------------------------- drawing layers

class Layer:
    """Darkness 0..1 at SS times the texture size; strokes and glyphs add up like layered pencil or ink."""

    def __init__(self):
        self.a = np.zeros((H * SS, W * SS), np.float32)

    def _add(self, img, x0, y0, alpha):
        crop = np.asarray(img, np.float32) / 255 * alpha
        h, w = crop.shape
        x1, y1 = x0 + w, y0 + h
        cx0, cy0, cx1, cy1 = max(x0, 0), max(y0, 0), min(x1, W * SS), min(y1, H * SS)
        if cx0 >= cx1 or cy0 >= cy1:
            return
        part = crop[cy0 - y0:cy1 - y0, cx0 - x0:cx1 - x0]
        dst = self.a[cy0:cy1, cx0:cx1]
        dst[:] = 1 - (1 - dst) * (1 - part)

    def stroke(self, pts, width=2.2, alpha=0.8, wobble=1.2, overshoot=2.5, dash=None):
        """A hand-drawn line through pts (texture pixels): resampled, wobbled sideways, ends overshooting."""
        pts = np.asarray(pts, np.float32)
        if len(pts) < 2:
            return
        seg = np.diff(pts, axis=0)
        seg_len = np.hypot(seg[:, 0], seg[:, 1])
        total = float(seg_len.sum())
        if total < 1:
            return
        start_dir = seg[0] / (seg_len[0] + 1e-6)
        end_dir = seg[-1] / (seg_len[-1] + 1e-6)
        pts = np.vstack([pts[0] - start_dir * rng.uniform(0, overshoot), pts, pts[-1] + end_dir * rng.uniform(0, overshoot)])
        seg = np.diff(pts, axis=0)
        seg_len = np.hypot(seg[:, 0], seg[:, 1])
        cum = np.concatenate([[0], np.cumsum(seg_len)])
        total = float(cum[-1])
        n = max(2, int(total / 3))
        s = np.linspace(0, total, n)
        x = np.interp(s, cum, pts[:, 0])
        y = np.interp(s, cum, pts[:, 1])
        dx, dy = np.gradient(x), np.gradient(y)
        norm = np.hypot(dx, dy) + 1e-6
        nx, ny = -dy / norm, dx / norm
        off = np.zeros(n, np.float32)
        for freq, amp in ((1 / 70, 1.0), (1 / 27, 0.45), (1 / 9, 0.18)):
            off += amp * np.sin(2 * math.pi * (freq * s + rng.random()))
        x, y = x + nx * off * wobble, y + ny * off * wobble
        runs = [(0, n)]
        if dash:
            on, gap = dash
            runs = []
            pos = rng.uniform(0, on)
            while pos < total:
                a, b = pos, min(pos + on * rng.uniform(0.8, 1.2), total)
                runs.append((int(a / total * (n - 1)), max(int(b / total * (n - 1)), int(a / total * (n - 1)) + 2)))
                pos = b + gap * rng.uniform(0.8, 1.25)
        for a, b in runs:
            xs, ys = x[a:b] * SS, y[a:b] * SS
            if len(xs) < 2:
                continue
            pad = int(width * SS) + 4
            x0, y0 = int(xs.min()) - pad, int(ys.min()) - pad
            w, h = int(xs.max()) + pad - x0, int(ys.max()) + pad - y0
            img = Image.new('L', (w, h), 0)
            draw = ImageDraw.Draw(img)
            lw = max(1, int(round(width * SS)))
            draw.line(list(zip(xs - x0, ys - y0)), fill=255, width=lw, joint='curve')
            r = lw / 2
            for px, py in ((xs[0] - x0, ys[0] - y0), (xs[-1] - x0, ys[-1] - y0)):
                draw.ellipse((px - r, py - r, px + r, py + r), fill=255)
            self._add(img, x0, y0, alpha * rng.uniform(0.85, 1.0))

    def glyphs(self, text, x, y, size, font_path, alpha=0.85, angle=0.0, jitter=True, spacing=0.0, anchor='left'):
        """Writes text starting at (x, y) on its baseline, one glyph at a time, along direction angle (degrees)."""
        font = ImageFont.truetype(font_path, int(size * SS))
        widths = []
        for ch in text:
            widths.append(font.getlength(ch) / SS if ch != ' ' else size * 0.45)
        total = sum(widths) + spacing * (len(text) - 1)
        rad = math.radians(angle)
        ux, uy = math.cos(rad), math.sin(rad)
        if anchor == 'center':
            x, y = x - ux * total / 2, y - uy * total / 2
        elif anchor == 'right':
            x, y = x - ux * total, y - uy * total
        self.last_box = text_box(x, y, ux, uy, total, size)
        pos = 0.0
        for ch, w in zip(text, widths):
            if ch != ' ':
                scale = rng.uniform(0.93, 1.06) if jitter else 1.0
                rot = angle + (rng.uniform(-4, 4) if jitter else 0)
                lift = rng.uniform(-0.06, 0.06) * size if jitter else 0
                f = ImageFont.truetype(font_path, int(size * SS * scale)) if jitter else font
                box = f.getbbox(ch)
                pad = int(size * SS * 0.4)
                img = Image.new('L', (box[2] - box[0] + 2 * pad, box[3] - box[1] + 2 * pad), 0)
                ImageDraw.Draw(img).text((pad - box[0], pad - box[1]), ch, font=f, fill=255)
                # glyph origin: baseline-left of the character
                ascent = f.getmetrics()[0]
                gx = x + ux * pos - uy * lift
                gy = y + uy * pos + ux * lift
                # pivot around the glyph's baseline-left corner
                piv = (pad - box[0], pad - box[1] + ascent)
                img = img.rotate(-rot, resample=Image.BICUBIC, center=piv, expand=False)
                self._add(img, int(gx * SS - piv[0]), int(gy * SS - piv[1]), alpha * (rng.uniform(0.82, 1.0) if jitter else 1.0))
            pos += w + spacing
        return total

    def rect(self, x0, y0, x1, y1, **kw):
        self.stroke([(x0, y0), (x1, y0)], **kw)
        self.stroke([(x1, y0), (x1, y1)], **kw)
        self.stroke([(x1, y1), (x0, y1)], **kw)
        self.stroke([(x0, y1), (x0, y0)], **kw)

    def circle(self, cx, cy, r, turns=1.08, **kw):
        a0 = rng.uniform(0, 2 * math.pi)
        t = np.linspace(0, 2 * math.pi * turns, 60)
        rr = r * (1 + 0.05 * np.sin(3 * t + rng.random() * 6))
        self.stroke(np.c_[cx + rr * np.cos(a0 + t), cy + rr * np.sin(a0 + t)], overshoot=0, **kw)

    def result(self):
        a = self.a.reshape(H, SS, W, SS).mean(axis=(1, 3))
        return a


def text_box(x, y, ux, uy, length, size):
    """Corners of a box around a line of text starting at (x, y) on its baseline, with a margin to point at."""
    pad, ascent, descent = size * 0.15, size * 0.95, size * 0.25
    nx, ny = uy, -ux  # up from the baseline; sheet y grows downward
    x0, y0 = x - ux * pad, y - uy * pad
    x1, y1 = x + ux * (length + pad), y + uy * (length + pad)
    up, down = ascent + pad, descent + pad
    return [(x0 + nx * up, y0 + ny * up), (x1 + nx * up, y1 + ny * up),
            (x1 - nx * down, y1 - ny * down), (x0 - nx * down, y0 - ny * down)]


def spot(face, english, *boxes):
    """Records writing on a face for the hover translation. Several boxes become one upright box around them all."""
    if len(boxes) == 1:
        corners = boxes[0]
    else:
        xs = [x for box in boxes for x, _ in box]
        ys = [y for box in boxes for _, y in box]
        corners = [(min(xs), min(ys)), (max(xs), min(ys)), (max(xs), max(ys)), (min(xs), max(ys))]
    SPOTS.append(dict(face=face, english=english, corners=corners))


def chevron(layer, x, y, ang, size=16, **kw):
    """A small hand-drawn arrowhead pointing along ang (radians)."""
    ux, uy = math.cos(ang), math.sin(ang)
    nx, ny = -uy, ux
    tip = (x + ux * size * 0.5, y + uy * size * 0.5)
    a = (x - ux * size * 0.5 + nx * size * 0.55, y - uy * size * 0.5 + ny * size * 0.55)
    b = (x - ux * size * 0.5 - nx * size * 0.55, y - uy * size * 0.5 - ny * size * 0.55)
    layer.stroke([a, tip, b], overshoot=0.5, **kw)


def arrows_along(layer, pts, every, size=18, offset=0.0, **kw):
    pts = np.asarray(pts, np.float32)
    seg = np.diff(pts, axis=0)
    seg_len = np.hypot(seg[:, 0], seg[:, 1])
    cum = np.concatenate([[0], np.cumsum(seg_len)])
    s = every * 0.5 + offset
    while s < cum[-1] - every * 0.3:
        i = int(np.searchsorted(cum, s) - 1)
        i = min(max(i, 0), len(seg) - 1)
        t = (s - cum[i]) / (seg_len[i] + 1e-6)
        x, y = pts[i] + seg[i] * t
        chevron(layer, x, y, math.atan2(seg[i][1], seg[i][0]), size=size, **kw)
        s += every


# ---------------------------------------------------------------- map projection

U_LEFT, U_RIGHT = 334.0, -180.0
MX, MY_BOTTOM, MY_TOP = 108.0, 98.0, 250.0
S = (W - 2 * MX) / (U_LEFT - U_RIGHT)          # plant scale, pixels per metre
V_BOTTOM, V_BAND, V_TOP = -84.0, 58.0, 845.0
BAND = (V_BAND - V_BOTTOM) * S
S2 = (H - MY_BOTTOM - MY_TOP - BAND) / (V_TOP - V_BAND)  # the squeezed mountain above the plant


def sheet(u, v):
    x = MX + (U_LEFT - u) * S
    if v <= V_BAND:
        y = H - MY_BOTTOM - (v - V_BOTTOM) * S
    else:
        y = H - MY_BOTTOM - BAND - (v - V_BAND) * S2
    return x, y


def to_sheet(points):
    return [sheet(u, v) for u, v in points]


def offset_polyline(pts, d):
    pts = np.asarray(pts, np.float32)
    dx, dy = np.gradient(pts[:, 0]), np.gradient(pts[:, 1])
    norm = np.hypot(dx, dy) + 1e-6
    return np.c_[pts[:, 0] - dy / norm * d, pts[:, 1] + dx / norm * d]


def nearest_index(pts, p):
    pts = np.asarray(pts)
    return int(np.argmin(np.hypot(pts[:, 0] - p[0], pts[:, 1] - p[1])))


# ---------------------------------------------------------------- back: the pencil route map

def draw_map(layout):
    lay = Layer()
    light = dict(width=1.6, alpha=0.42, wobble=1.0)
    mid = dict(width=2.0, alpha=0.62, wobble=1.1)
    firm = dict(width=2.6, alpha=0.82, wobble=1.2)

    # Hills: broken contour lines of the real terrain, only above the plant's rear wall.
    t = layout['terrain']
    hgt = np.array(t['h'], np.float32)
    us = t['u0'] + t['step'] * np.arange(t['nu'])
    vs = t['v0'] + t['step'] * np.arange(t['nv'])
    gen = contourpy.contour_generator(us, vs, hgt)
    for level in (40, 85, 130, 175, 215):
        for line in gen.lines(level):
            keep = [(u, v) for u, v in line if v > 48 and U_RIGHT + 6 < u < U_LEFT - 6 and v < V_TOP + 10]
            if len(keep) < 6:
                continue
            pts = to_sheet(keep)
            # sketch it in pieces, leaving gaps the way a quick hand does
            i = 0
            while i < len(pts) - 3:
                j = min(len(pts), i + int(rng.integers(6, 18)))
                if rng.random() < 0.72:
                    lay.stroke(pts[i:j], width=1.4, alpha=0.32 + 0.1 * (level > 150), wobble=1.6)
                i = j + int(rng.integers(1, 4))

    # Plant wall, with the gate gap left open.
    seen = set()
    for (a, b) in layout['walls']:
        key = (round(a[0]), round(a[1]), round(b[0]), round(b[1]))
        if key in seen:
            continue
        seen.add(key)
        if min(a[1], b[1]) < V_BOTTOM:
            continue
        lay.stroke(to_sheet([a, b]), width=1.5, alpha=0.5, wobble=0.6, overshoot=1.5)

    # Buildings and silos (silos are round), no sand: this is 1980.
    for b in layout['buildings']:
        (u0, u1), (v0, v1) = b['u'], b['v']
        if v0 < V_BOTTOM:
            continue
        x0, y1 = sheet(u1, v0)
        x1, y0 = sheet(u0, v1)
        lay.rect(x0, y0, x1, y1, **(mid if b['name'] == 'WorkersDormitory' else light))
    for s in layout['silos']:
        (u0, u1), (v0, v1) = s['u'], s['v']
        cx, cy = sheet((u0 + u1) / 2, (v0 + v1) / 2)
        lay.circle(cx, cy, max(u1 - u0, v1 - v0) * S / 2 * 0.85, width=1.3, alpha=0.38, wobble=0.5)

    # Dorm: hatch its roof lightly so it stands out, and ring room 207.
    dorm = next(b for b in layout['buildings'] if b['name'] == 'WorkersDormitory')
    dx0, dy1 = sheet(dorm['u'][1], dorm['v'][0])
    dx1, dy0 = sheet(dorm['u'][0], dorm['v'][1])
    for k in np.arange(dx0 - (dy1 - dy0), dx1, 14):
        a = (max(k, dx0), dy1 - (max(k, dx0) - k))
        b = (min(k + (dy1 - dy0), dx1), dy1 - (min(k + (dy1 - dy0), dx1) - k))
        if b[0] > a[0] + 3:
            lay.stroke([a, b], width=1.2, alpha=0.3, wobble=0.4, overshoot=0)

    roads = layout['roads']
    main = roads['工厂道路向内']
    to_station = roads['支路 至索道站 LineB']
    station_a = roads['支路 至索道站 LineA']

    # Roads: two edges for the main road, a single dashed line for the small road to the station.
    main_px = np.array(to_sheet([p for p in main if p[0] > -8]))
    for d in (-12, 12):
        lay.stroke(offset_polyline(main_px, d), **mid)
    for name, pts in roads.items():
        if name.startswith('支路') and 'LineB' not in name and 'LineA' not in name:
            px = np.array(to_sheet(pts))
            for d in (-6, 6):
                lay.stroke(offset_polyline(px, d), **light)
    lay.stroke(to_sheet(to_station), width=1.8, alpha=0.6, wobble=1.2, dash=(16, 9))
    lay.stroke(to_sheet(station_a), width=1.5, alpha=0.42, wobble=1.2, dash=(12, 9))

    # Coal yard: a scribbled heap.
    (u0, u1), (v0, v1) = layout['coal'][0]['u'], layout['coal'][0]['v']
    cx, cy = sheet((u0 + u1) / 2, (v0 + v1) / 2)
    rx, ry = (u1 - u0) * S / 2, (v1 - v0) * S / 2
    heap = [(cx + rx * math.cos(a), cy + ry * 0.55 * math.sin(a) + ry * 0.25) for a in np.linspace(math.pi, 2 * math.pi, 20)]
    lay.stroke(heap, **mid)
    for k in range(9):
        hx = cx - rx * 0.8 + k * rx * 0.2
        lay.stroke([(hx, cy + ry * 0.2), (hx + 10, cy - ry * 0.25)], width=1.3, alpha=0.4, overshoot=0)

    # Stations.
    stations = {s['name']: s for s in layout['stations']}
    foot, summit = stations['CablewayFoothillStation'], stations['CablewaySummitStation']
    fx0, fy1 = sheet(foot['u'][1], foot['v'][0])
    fx1, fy0 = sheet(foot['u'][0], foot['v'][1])
    lay.rect(fx0, fy0, fx1, fy1, **firm)
    scx, scy = sheet((summit['u'][0] + summit['u'][1]) / 2, (summit['v'][0] + summit['v'][1]) / 2)
    sx0, sy0, sx1, sy1 = scx - 64, scy - 30, scx + 64, scy + 30
    lay.rect(sx0, sy0, sx1, sy1, **firm)

    # Cableway: the line climbs from the lower station through the towers to the upper station.
    towers = sorted(layout['towers'], key=lambda t: t['name'])
    foot_c = ((foot['u'][0] + foot['u'][1]) / 2, (foot['v'][0] + foot['v'][1]) / 2)
    summit_c = ((summit['u'][0] + summit['u'][1]) / 2, (summit['v'][0] + summit['v'][1]) / 2)
    cable = to_sheet([foot_c] + [t['p'] for t in towers] + [summit_c])
    lay.stroke(cable, width=2.4, alpha=0.8, wobble=0.8)
    lay.stroke(offset_polyline(np.array(cable), 7), width=1.4, alpha=0.45, wobble=0.9)
    for i, t in enumerate(towers, 1):
        x, y = sheet(*t['p'])
        lay.stroke([(x - 9, y + 4), (x + 9, y + 4)], width=2.0, alpha=0.75, overshoot=1)
        lay.stroke([(x, y + 4), (x, y + 26)], width=2.0, alpha=0.75, overshoot=1)
        lay.glyphs(str(i), x + 14, y + 24, 30, FONT_HAND, alpha=0.7)
        spot('back', f'Tower {i}', lay.last_box)

    # The route: from 207 across the yard to the main road, to its end, down the small road to the station.
    room = ((dorm['u'][0] + dorm['u'][1]) / 2, (dorm['v'][0] + dorm['v'][1]) / 2)
    yard = [room, (dorm['u'][0] - 1, 21.0), (17, 15), (13, 6)]
    join = nearest_index(main, to_station[0])
    start = nearest_index(main, (12, 1))
    walk = yard + main[start:join + 1] + to_station
    walk_px = np.array(to_sheet(walk))
    walk_px = offset_polyline(walk_px, -4)
    lay.stroke(walk_px, width=2.6, alpha=0.85, wobble=1.0, dash=(22, 10))
    arrows_along(lay, walk_px, 170, size=20, width=2.3, alpha=0.85)
    arrows_along(lay, cable, 150, size=22, offset=70, width=2.4, alpha=0.85)

    # The boardwalk from the back of the upper station to the lookout on the ridge. The squeezed mountain would
    # flatten it to a few pixels, so it is sketched at the plant's scale in both directions around the station,
    # the way a hand draws a detail: a plank bridge, then steps up to the lookout deck. The steps really turn
    # 10 degrees left; the sketch doubles that so the bend shows at this size.
    walk = layout['boardwalk']
    wu0, wv0 = walk['bridge'][0]
    bx, by = scx + (summit_c[0] - wu0) * S, min(scy - (wv0 - summit_c[1]) * S, sy0)
    kx, ky = bx + (wu0 - walk['stairs'][0][0]) * S, by - (walk['stairs'][0][1] - wv0) * S
    bend = math.radians(10)

    def walk_sheet(p, turned=False):
        x, y = bx + (wu0 - p[0]) * S, by - (p[1] - wv0) * S
        if not turned:
            return x, y
        dx, dy = x - kx, y - ky
        return kx + dx * math.cos(bend) + dy * math.sin(bend), ky - dx * math.sin(bend) + dy * math.cos(bend)

    def walkway(pts, spacing):
        for side in (-6, 6):
            lay.stroke(offset_polyline(pts, side), width=1.8, alpha=0.75, wobble=0.6)
        a, b = pts[0], pts[-1]
        d = b - a
        n = max(2, int(np.hypot(*d) / spacing))
        nrm = np.array([-d[1], d[0]]) / np.hypot(*d)
        for k in range(1, n):
            p = a + d * k / n
            lay.stroke([tuple(p - nrm * 6), tuple(p + nrm * 6)], width=1.3, alpha=0.6, overshoot=0)

    walkway(np.array([walk_sheet(p) for p in walk['bridge']], np.float32), 11)
    walkway(np.array([walk_sheet(p, True) for p in walk['stairs']], np.float32), 4.5)
    deck = np.array([walk_sheet(p, True) for p in walk['lookout']], np.float32)
    cx, cy = deck.mean(axis=0)
    deck = (deck - (cx, cy)) * 1.8 + (cx, cy)
    lay.stroke([tuple(p) for p in deck] + [tuple(deck[0])], width=2.0, alpha=0.78, wobble=0.6)

    # The cross on the lookout deck, ringed.
    for k in range(2):
        lay.stroke([(cx - 11, cy - 11), (cx + 11, cy + 11)], width=3.0, alpha=0.9, wobble=0.5)
        lay.stroke([(cx + 11, cy - 11), (cx - 11, cy + 11)], width=3.0, alpha=0.9, wobble=0.5)
    lay.circle(cx, cy, 36, turns=1.15, width=1.8, alpha=0.55, wobble=0.8)

    # Labels in Jianguo's hand.
    hand = FONT_HAND
    gx, gy = sheet(0, 3)
    lay.glyphs('大门', gx + 30, gy + 14, 44, hand)
    spot('back', 'Gate', lay.last_box)
    rcx, rcy = sheet(*room)
    lay.circle(rcx, rcy, 18, width=2.4, alpha=0.85)
    lay.glyphs('宿舍', dx0 - 118, dy0 - 46, 44, hand)
    spot('back', 'Dormitory', lay.last_box)
    lay.glyphs('207', dx0 - 10, dy0 - 44, 42, hand, alpha=0.92)
    spot('back', 'Room 207', lay.last_box)
    lay.stroke([(dx0 + 20, dy0 - 36), (rcx - 2, rcy - 20)], width=1.6, alpha=0.6, overshoot=0)
    rx, ry = sheet(150, -8)
    lay.glyphs('主路', rx, ry + 44, 46, hand)
    spot('back', 'Main road', lay.last_box)
    wx, wy = sheet(150, -30)
    lay.glyphs('车间', wx - 20, wy + 16, 36, hand, alpha=0.7)
    spot('back', 'Workshop', lay.last_box)
    (cu0, cu1), (cv0, cv1) = layout['coal'][0]['u'], layout['coal'][0]['v']
    cxl, cyl = sheet(cu0, cv0)  # right-hand foot of the heap
    lay.glyphs('煤场', cxl + 16, cyl + 34, 38, hand, alpha=0.75)
    spot('back', 'Coal yard', lay.last_box)
    px_, py_ = sheet(*to_station[len(to_station) // 3])
    lay.glyphs('小路', px_ + 26, py_ + 10, 40, hand)
    spot('back', 'Small road', lay.last_box)
    lay.glyphs('下站', fx0 - 6, fy1 + 52, 46, hand)
    spot('back', 'Lower station', lay.last_box)
    lay.glyphs('扒吊斗', MX - 6, fy0 - 28, 44, hand, alpha=0.9)
    spot('back', 'Climb into a bucket', lay.last_box)
    mid_a = (np.array(cable[3]) + np.array(cable[4])) / 2
    ang = math.degrees(math.atan2(cable[4][1] - cable[3][1], cable[4][0] - cable[3][0]))
    lay.glyphs('吊斗往上走', mid_a[0] - 20, mid_a[1] - 34, 42, hand, angle=ang, anchor='center')
    spot('back', 'The buckets go up', lay.last_box)
    lay.glyphs('上站', sx0 - 108, scy + 16, 46, hand)
    spot('back', 'Upper station', lay.last_box)
    mbx, mby = walk_sheet(np.mean(walk['bridge'], axis=0))
    lay.glyphs('栈道', mbx - 104, mby + 16, 40, hand, alpha=0.85)
    spot('back', 'Boardwalk', lay.last_box)
    lay.glyphs('山脊', cx - 150, cy + 16, 44, hand)
    spot('back', 'Ridge', lay.last_box)
    lay.glyphs('看灯', cx + 54, cy + 16, 42, hand, alpha=0.88)
    spot('back', 'Watch the lights', lay.last_box)

    # North arrow and a note in the empty corner.
    nx_, ny_ = 230, 300
    north = layout['north']
    nang = math.atan2(-north[1] * S, -north[0] * S)  # sheet x grows with -u, y grows with -v
    lay.stroke([(nx_ - math.cos(nang) * 50, ny_ - math.sin(nang) * 50), (nx_ + math.cos(nang) * 50, ny_ + math.sin(nang) * 50)], **firm)
    chevron(lay, nx_ + math.cos(nang) * 44, ny_ + math.sin(nang) * 44, nang, size=24, width=2.4, alpha=0.85)
    lay.glyphs('北', nx_ + math.cos(nang) * 70 - 14, ny_ + math.sin(nang) * 70 + 14, 44, hand)
    spot('back', 'North', lay.last_box)
    note = []
    for text, x, y, size, alpha in (('歇班那晚', 170, 520, 54, 0.88), ('一起上去', 196, 590, 54, 0.88), ('80.12.4', 214, 660, 36, 0.7)):
        lay.glyphs(text, x, y, size, hand, alpha=alpha)
        note.append(lay.last_box)
    spot('back', 'The night we are off, go up together. 4 Dec 1980', *note)

    # A line rubbed out and drawn again near tower 5.
    t5 = sheet(*towers[4]['p'])
    smudge = Layer()
    smudge.stroke([(t5[0] - 140, t5[1] + 40), (t5[0] + 30, t5[1] - 60)], width=5, alpha=0.5, wobble=2)
    return lay.result(), blur(smudge.result(), 6) * 0.35


# ---------------------------------------------------------------- front: the printed work ticket

def draw_front():
    prt, num, ink, stamp = Layer(), Layer(), Layer(), Layer()
    form = dict(jitter=False)
    rule = dict(wobble=0.0, overshoot=0.0)

    prt.rect(62, 62, W - 62, H - 62, width=3.4, alpha=0.95, **rule)
    prt.rect(76, 76, W - 76, H - 76, width=1.4, alpha=0.9, **rule)
    prt.glyphs('石炭井洗煤厂', W / 2, 168, 50, FONT_SERIF, alpha=0.95, spacing=14, anchor='center', **form)
    spot('front', 'Shitanjing Coal Washing Plant', prt.last_box)
    prt.glyphs('工作票', W / 2, 290, 104, FONT_TITLE, alpha=0.95, spacing=60, anchor='center', **form)
    spot('front', 'Work Ticket', prt.last_box)
    prt.glyphs('№', 1640, 196, 46, FONT_SERIF, alpha=0.95, **form)
    number = prt.last_box
    num.glyphs('0417', 1712, 198, 50, FONT_SERIF, alpha=0.9, spacing=6, **form)
    spot('front', 'No. 0417', number, num.last_box)

    labels = {}
    y = 400
    for label, x, blank in (('车间', 120, 300), ('班组', 740, 300), ('姓名', 1360, 380)):
        w = prt.glyphs(label, x, y, 46, FONT_FORM, alpha=0.95, spacing=8, **form)
        labels[label] = prt.last_box
        prt.stroke([(x + w + 16, y + 10), (x + w + 16 + blank, y + 10)], width=1.6, alpha=0.9, **rule)
    y = 478
    for label, x in (('年', 1452), ('月', 1622), ('日', 1792)):
        prt.glyphs(label, x, y, 44, FONT_FORM, alpha=0.95, **form)
        labels[label] = prt.last_box

    top, head, bottom = 530, 616, 1160
    cols = [96, 1150, 1400, 1650, W - 96]
    prt.stroke([(cols[0], top), (cols[-1], top)], width=2.4, alpha=0.95, **rule)
    prt.stroke([(cols[0], head), (cols[-1], head)], width=1.6, alpha=0.95, **rule)
    rows = np.linspace(head, bottom, 5)
    for r in rows[1:]:
        prt.stroke([(cols[0], r), (cols[-1], r)], width=1.4 if r < bottom else 2.4, alpha=0.9, **rule)
    for c in cols:
        prt.stroke([(c, top), (c, bottom)], width=1.6, alpha=0.95, **rule)
    for text, a, b, english in (('工作内容', cols[0], cols[1], 'Work done'), ('数量', cols[1], cols[2], 'Quantity'),
                                ('工时', cols[2], cols[3], 'Hours'), ('备注', cols[3], cols[4], 'Remarks')):
        prt.glyphs(text, (a + b) / 2, head - 24, 44, FONT_FORM, alpha=0.95, spacing=20, anchor='center', **form)
        spot('front', english, prt.last_box)

    y = 1262
    for label, x, blank in (('班长', 120, 360), ('记工员', 1100, 360)):
        w = prt.glyphs(label, x, y, 44, FONT_FORM, alpha=0.95, spacing=8, **form)
        labels[label] = prt.last_box
        prt.stroke([(x + w + 16, y + 10), (x + w + 16 + blank, y + 10)], width=1.6, alpha=0.9, **rule)
    prt.glyphs('此票当日交记工员　涂改无效', W - 120, 1336, 30, FONT_FORM, alpha=0.9, spacing=4, anchor='right', **form)
    spot('front', 'Hand this to the recorder the same day. Altered tickets are void.', prt.last_box)

    # Filled in with a blue-black fountain pen.
    hand = FONT_HAND
    ink.glyphs('运输', 250, 390, 56, hand)
    spot('front', 'Workshop: Haulage', labels['车间'], ink.last_box)
    ink.glyphs('索道', 870, 390, 56, hand)
    spot('front', 'Crew: Cableway', labels['班组'], ink.last_box)
    ink.glyphs('赵建国', 1500, 392, 60, hand, spacing=4)
    spot('front', 'Name: Zhao Jianguo', labels['姓名'], ink.last_box)
    date = [labels['年'], labels['月'], labels['日']]
    for text, x in (('1980', 1340), ('11', 1546), ('20', 1712)):
        ink.glyphs(text, x, 470, 50, hand)
        date.append(ink.last_box)
    spot('front', '20 Nov 1980', *date)
    r0 = rows[0]
    step = rows[1] - rows[0]
    ink.glyphs('下站发吊斗  清理落煤', 140, r0 + step * 0.66, 56, hand)
    spot('front', 'Sent buckets off at the lower station, cleared spilled coal', ink.last_box)
    ink.glyphs('—', 1250, r0 + step * 0.62, 50, hand)
    ink.glyphs('4', 1510, r0 + step * 0.66, 56, hand)
    spot('front', '4 hours', ink.last_box)
    ink.glyphs('托轮加油', 140, r0 + step * 1.66, 56, hand)
    spot('front', 'Oiled the support rollers', ink.last_box)
    ink.glyphs('12个', 1220, r0 + step * 1.66, 52, hand)
    spot('front', '12 of them', ink.last_box)
    ink.glyphs('4', 1510, r0 + step * 1.66, 56, hand)
    spot('front', '4 hours', ink.last_box)
    ink.glyphs('李', 250, 1250, 60, hand, alpha=0.9)
    spot('front', 'Crew leader: Li', labels['班长'], ink.last_box)
    ink.stroke([(300, 1236), (330, 1214), (352, 1248), (388, 1220)], width=2.4, alpha=0.8)
    ink.glyphs('王', 1290, 1252, 56, hand, alpha=0.85)
    spot('front', 'Recorded by: Wang', labels['记工员'], ink.last_box)

    # Red "recorded" stamp over the clerk's line.
    sx, sy, sw, sh = 1500, 1140, 300, 120
    ang = -7
    st = Layer()
    st.rect(sx, sy, sx + sw, sy + sh, width=5, alpha=0.95, wobble=0.3, overshoot=0)
    st.glyphs('已记工', sx + sw / 2, sy + sh * 0.74, 74, FONT_TITLE, alpha=0.95, spacing=10, anchor='center', jitter=False)
    img = Image.fromarray((st.a * 255).astype(np.uint8)).rotate(ang, resample=Image.BICUBIC,
                                                                  center=((sx + sw / 2) * SS, (sy + sh / 2) * SS))
    stamp.a = np.asarray(img, np.float32) / 255
    # PIL turns a negative angle clockwise on the sheet, whose y grows downward.
    turn = math.radians(-ang)
    mx, my = sx + sw / 2, sy + sh / 2
    spot('front', 'Recorded', [(mx + dx * math.cos(turn) - dy * math.sin(turn), my + dx * math.sin(turn) + dy * math.cos(turn))
                               for dx, dy in ((-sw / 2, -sh / 2), (sw / 2, -sh / 2), (sw / 2, sh / 2), (-sw / 2, sh / 2))])
    return prt.result(), num.result(), ink.result(), stamp.result()


# ---------------------------------------------------------------- compositing

def multiply(rgb, darkness, color, strength):
    a = np.clip(darkness * strength, 0, 1)[..., None]
    return rgb * (1 - a + a * color[None, None, :])


def pencil(rgb, darkness, tooth):
    # Graphite skips across the paper's tooth; light strokes show more grain than heavy ones.
    t = np.clip(0.5 + 0.22 * tooth, 0, 1)
    a = np.clip(darkness * (1 - 0.65 * (1 - t) * (1 - darkness * 0.5)), 0, 1)
    a = (a * 0.88)[..., None]
    return rgb * (1 - a) + GRAPHITE[None, None, :] * a


def speckle(darkness, amount, cell=3.0):
    n = value_noise(H, W, cell)
    holes = value_noise(H, W, 18)
    return darkness * np.clip(1 - amount * (n - 0.35) - 0.5 * np.clip(holes - 0.8, 0, 1), 0, 1)


def main():
    out_dir = sys.argv[1]
    preview_dir = sys.argv[2] if len(sys.argv) > 2 else None
    os.makedirs(out_dir, exist_ok=True)
    layout = json.load(open(os.path.join(ROOT, 'layout.json'), encoding='utf-8'))

    sheet_front = make_sheet()
    prt, num, ink, stamp = draw_front()
    prt_t = speckle(prt, 0.55)
    ink_t = blur(ink, 0.6) * 0.92
    stamp_t = speckle(stamp, 0.9, cell=2.5)

    front, _ = paper_rgb(sheet_front)
    front = multiply(front, prt_t, PRINT_RED, 0.85)
    front = multiply(front, speckle(num, 0.4), NUMBER_RED, 0.9)
    front = multiply(front, ink_t, BLUE_BLACK, 0.95)
    front = multiply(front, stamp_t, STAMP_RED, 0.7)

    sheet_back = mirrored(sheet_front)
    back, tooth = paper_rgb(sheet_back)
    # The front's print and ink show through faintly, mirrored.
    through = blur(np.ascontiguousarray(prt_t[:, ::-1]), 2.2)
    back = multiply(back, through, PRINT_RED, 0.08)
    back = multiply(back, blur(np.ascontiguousarray(ink_t[:, ::-1]), 2.0), BLUE_BLACK, 0.07)
    back = multiply(back, blur(np.ascontiguousarray(stamp_t[:, ::-1]), 2.5), STAMP_RED, 0.06)
    lines, smudge = draw_map(layout)
    # Pressed harder: drawn as they were, the strokes came out a quarter of a millimetre wide on the 18 cm sheet
    # and faded away on the desk and in photos. A pixel wider on each side and a little darker.
    lines = np.clip(np.maximum(lines, maximum_filter(lines, size=3) * 0.85) * 1.2, 0, 1)
    back = back * (1 - smudge[..., None]) + GRAPHITE[None, None, :] * smudge[..., None] * 0.9 + back * smudge[..., None] * 0.1
    back = pencil(back, lines, tooth)

    # Unity quads put uv (0, 0) at the bottom left; the sheet's y grows downward.
    spots = [dict(face=s['face'], english=s['english'],
                  corners=[dict(x=round(float(x) / W, 5), y=round(1 - float(y) / H, 5)) for x, y in s['corners']]) for s in SPOTS]
    with open(os.path.join(out_dir, 'MountainRoadMap_Translations.json'), 'w', encoding='utf-8') as f:
        json.dump(dict(spots=spots), f, ensure_ascii=False, indent=1)

    paths = []
    for name, rgb in (('MountainRoadMap_Front.png', front), ('MountainRoadMap_Back.png', back)):
        path = os.path.join(out_dir, name)
        Image.fromarray((np.clip(rgb, 0, 1) * 255 + 0.5).astype(np.uint8)).save(path)
        paths.append(path)
        print('wrote', path)
    if preview_dir:
        os.makedirs(preview_dir, exist_ok=True)
        a, b = (Image.open(p) for p in paths)
        both = Image.new('RGB', (W, H * 2 + 40), (40, 40, 40))
        both.paste(a, (0, 0))
        both.paste(b, (0, H + 40))
        both.resize((W // 2, (H * 2 + 40) // 2), Image.LANCZOS).save(os.path.join(preview_dir, 'both-sides.png'))


if __name__ == '__main__':
    main()
