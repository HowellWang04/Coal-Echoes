# Composes the two faded worker figures into 1980s propaganda posters with a paper border, a slogan and torn edges.
# Run: python make_wall_posters.py   Writes *_Poster.png next to the figures in Assets, and previews into Previews/.
import numpy as np
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter, binary_erosion

HERE = Path(__file__).resolve().parent
ASSETS = HERE.parents[1] / 'Assets/Art Resources/Environment/WallMurals'
W, H = 1536, 2048
MARGIN, PANEL_BOTTOM = 92, 1660        # paper border and the bottom of the painted panel
SLOGAN_FONT = 'C:/Windows/Fonts/STZHONGS.TTF'
PRINT_FONT = 'C:/Windows/Fonts/simhei.ttf'

POSTERS = [
    dict(figure='CoalWashWorker_Faded', seed=11, slogan='安全生产  人人有责', rays=True,
         sky_top=(186, 74, 52), sky_bottom=(232, 190, 128), figure_scale=1.2, figure_x=20, figure_y=70),
    dict(figure='CoalQualityTechnician_Faded', seed=23, slogan='质量第一  精益求精', rays=False,
         sky_top=(112, 150, 158), sky_bottom=(226, 214, 176), figure_scale=1.2, figure_x=-10, figure_y=70),
]


def fractal(rng, h, w, base, octaves=5):
    out = np.zeros((h, w))
    amp, size = 1.0, base
    for _ in range(octaves):
        out += gaussian_filter(rng.standard_normal((h, w)), size, mode='wrap')*amp*size
        amp *= 0.55
        size = max(size/2, 0.6)
    return (out - out.mean())/out.std()


def backdrop(p):
    h, w = PANEL_BOTTOM - MARGIN, W - 2*MARGIN
    t = np.linspace(0, 1, h)[:, None, None]
    rgb = np.array(p['sky_top'])[None, None]*(1 - t) + np.array(p['sky_bottom'])[None, None]*t
    rgb = np.repeat(rgb, w, axis=1)
    if p['rays']:      # sun rays spreading from behind the figure's shoulder
        y, x = np.mgrid[0:h, 0:w]
        angle = np.arctan2(y - h*0.62, x - w*0.74)
        rays = (np.sin(angle*18) > 0)[..., None]
        rgb = rgb*(1 - rays*0.13) + np.array((244, 214, 150))*rays*0.13
    else:              # plant skyline along the bottom of the panel
        img = Image.new('L', (w, h), 0)
        d = ImageDraw.Draw(img)
        for x0, x1, top in ((0, 220, 1120), (220, 380, 1000), (380, 520, 1160), (900, 1080, 1060), (1080, w, 980)):
            d.rectangle((x0, top, x1, h), fill=255)
        d.rectangle((270, 640, 330, 1000), fill=255)
        d.rectangle((1180, 700, 1232, 980), fill=255)
        m = np.array(img)[..., None]/255
        rgb = rgb*(1 - m*0.32) + np.array((84, 104, 112))*m*0.32
    return rgb


def compose(p):
    rng = np.random.default_rng(p['seed'])
    paper = np.array((226, 212, 176), float)
    grain = fractal(rng, H, W, 40)
    rgb = np.ones((H, W, 3))*paper*(1 + 0.05*grain[..., None])

    canvas = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8))
    panel = Image.fromarray(np.clip(backdrop(p), 0, 255).astype(np.uint8))
    fig = Image.open(ASSETS/f"{p['figure']}.png").convert('RGBA')
    fw, fh = int(fig.width*p['figure_scale']), int(fig.height*p['figure_scale'])
    fig = fig.resize((fw, fh), Image.LANCZOS)
    a = np.array(fig)
    keep = binary_erosion(a[..., 3] > 200, iterations=3)   # drops the coloured fringe the cut-out left around the figure
    a[..., 3] = (gaussian_filter(keep.astype(float), 1.5)*255).astype(np.uint8)
    fig = Image.fromarray(a)
    panel.paste(fig, ((panel.width - fw)//2 + p['figure_x'], p['figure_y']), fig)
    canvas.paste(panel, (MARGIN, MARGIN))

    d = ImageDraw.Draw(canvas)
    d.rectangle((MARGIN, MARGIN, W - MARGIN, PANEL_BOTTOM), outline=(120, 74, 56), width=5)
    font = ImageFont.truetype(SLOGAN_FONT, 150)
    box = d.textbbox((0, 0), p['slogan'], font=font)
    d.text(((W - box[2] + box[0])/2 - box[0], PANEL_BOTTOM + 64), p['slogan'], font=font, fill=(166, 44, 34),
           stroke_width=3, stroke_fill=(166, 44, 34))
    small = ImageFont.truetype(PRINT_FONT, 38)
    line = '石炭井洗煤厂工会  宣'
    box = d.textbbox((0, 0), line, font=small)
    d.text(((W - box[2])/2, H - 126), line, font=small, fill=(92, 78, 62))
    rgb = np.array(canvas, float)

    # Age: bleached print, soft blotches, rain streaks from the top edge, dust settling towards the bottom, two fold lines.
    grey = rgb.mean(2, keepdims=True)
    rgb = rgb*0.86 + grey*0.14
    rgb = rgb*0.93 + np.array((206, 190, 158))*0.07
    blotch = fractal(rng, H, W, 90)
    rgb *= 1 + 0.09*blotch[..., None]
    streaks = gaussian_filter(rng.standard_normal((H, W)), (260, 5), mode='wrap')
    streaks = np.clip(streaks/streaks.std(), 0, 3)*np.linspace(1, 0.2, H)[:, None]
    rgb *= 1 - 0.09*streaks[..., None]
    rgb = rgb*(1 - np.linspace(0, 0.3, H)[:, None, None]**1.6) + np.array((176, 138, 98))*np.linspace(0, 0.3, H)[:, None, None]**1.6
    for y0, x0 in ((H*0.5, None), (None, W*0.5)):
        line = np.zeros((H, W))
        if y0 is not None:
            line[int(y0) + (fractal(rng, 1, W, 80, 2)[0]*4).astype(int), np.arange(W)] = 1
        else:
            line[np.arange(H), int(x0) + (fractal(rng, H, 1, 80, 2)[:, 0]*4).astype(int)] = 1
        line = gaussian_filter(line, 2.2)
        rgb *= 1 - 1.5*line[..., None]
        rgb += 45*np.roll(line, 5, axis=0 if y0 is not None else 1)[..., None]
    speck = fractal(rng, H, W, 2.2, 3)
    rgb = np.where((speck > 2.5)[..., None], rgb*0.7 + np.array((236, 226, 200))*0.3, rgb)

    # Torn outline and peeled patches, where the wall shows through.
    y, x = np.mgrid[0:H, 0:W]
    edge = np.minimum.reduce([x, W - 1 - x, y, H - 1 - y]).astype(float)
    tear = fractal(rng, H, W, 34)*18 + fractal(rng, H, W, 5, 3)*6
    alpha = np.clip((edge - 24 - tear)/7, 0, 1)
    cx = np.array((0.0, 1.0, 0.0, 1.0))*W
    cy = np.array((0.0, 0.0, 1.0, 1.0))*H
    bites = rng.uniform(50, 150, 4)
    bites[rng.integers(2)] += 150       # one corner has come away much further
    for bx, by, r in zip(cx, cy, bites):
        corner = np.hypot(x - bx, y - by) + fractal(rng, H, W, 26)*34
        alpha = np.minimum(alpha, np.clip((corner - r)/6, 0, 1))
    peel = fractal(rng, H, W, 58) + 0.012*(np.abs(x - W/2)/W*120 + np.abs(y - H*0.45)/H*120)
    holes = np.clip((peel - 3.15 + fractal(rng, H, W, 6, 3)*0.25)/0.08, 0, 1)
    holes *= (y < PANEL_BOTTOM + 30) | (y > H - 80)       # the slogan stays readable
    alpha = np.minimum(alpha, 1 - holes)

    # A lifted rim of paper reads as a pale edge beside each tear.
    rim = np.clip(gaussian_filter(alpha, 7) - alpha*0.5, 0, 1)*(alpha > 0.5)
    rgb = rgb*(1 - rim[..., None]*0.7) + np.array((232, 222, 196))*rim[..., None]*0.7
    return np.dstack([np.clip(rgb, 0, 255), alpha*255]).astype(np.uint8)


if __name__ == '__main__':
    (HERE/'Previews').mkdir(exist_ok=True)
    for p in POSTERS:
        img = Image.fromarray(compose(p), 'RGBA')
        name = p['figure'].replace('_Faded', '_Poster')
        img.save(ASSETS/f'{name}.png')
        brick = Image.new('RGBA', img.size, (118, 76, 60, 255))
        brick.alpha_composite(img)
        brick.convert('RGB').resize((W//3, H//3), Image.LANCZOS).save(HERE/'Previews'/f'{name}.png')
        print('written', name)
