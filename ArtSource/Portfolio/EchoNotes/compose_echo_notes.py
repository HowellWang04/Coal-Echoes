"""Portfolio image: a scrapbook page with one normal photo and two Echo photos and their notes.

Rebuilt offline from the game's own art and numbers so it matches what ScrapBookCanvas draws:
photo prefab 120 x 67.5 canvas units with the 16:9 rounded frame overlay, the warmer Echo frame
colour and the ECHO stamp, and the taped handwritten note (sliced paper, Nothing You Could Do,
ECHO tag) placed by each EchoTrigger's note layout. Photos are renders from the Echo
viewpoints in Renders/, plus the 1980 group photo prop. Also writes the gate Echo alone on a
transparent background as Renders/5.4_Echo_Photo_with_Note.png.

    python -I compose_echo_notes.py <repo root> <output png>
"""
import sys
from pathlib import Path
REPO = Path(sys.argv[1]).resolve()
OUT = Path(sys.argv[2]).resolve()
sys.path.insert(0, str(REPO / 'Library/GradientTerrainExampleTools/python-deps'))
from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
UI = REPO / 'Assets/Art Resources/UI/Player Panel'
BG = Image.open(UI / 'Scrapbook/Scrapbook_Tab_BG.png').convert('RGBA')
FRAME = Image.open(UI / 'Photo Album/Photo_Album_Thumbnail_Frame_16x9_Overlay_Rounded.png').convert('RGBA')
STAMP = Image.open(UI / 'Photo Album/Echo_Stamp.png').convert('RGBA')
PAPER = Image.open(UI / 'Scrapbook/Echo_Note_Paper.png').convert('RGBA')
TAPE = Image.open(UI / 'Scrapbook/Echo_Note_Tape.png').convert('RGBA')
FONT = str(REPO / 'Assets/Art Resources/UI/Fonts/NothingYouCouldDo-Regular.ttf')

# Values from ScrapBookCanvas / Photo_Thumbnail_Prefab / EchoPhotoMark in the scene.
PHOTO = (120.0, 120.0 / (16 / 9))
PHOTO_INSET = (12 * 120 / 240, 14 * 67.5 / 135)
FRAME_NORMAL = (0.847, 0.765, 0.592)
FRAME_ECHO = (0.839, 0.71, 0.478)
STAMP_ANCHORS = ((0.78, 0.84), (1.04, 1.07))
STAMP_ANGLE = -11
NOTE_WIDTH, NOTE_PAD = 130.0, (9, 9, 8, 13)          # left, right, top, bottom
NOTE_BORDER = (12, 22, 12, 12)                        # sprite px: left, bottom, right, top (PPU 200 -> half size)
NOTE_OVERLAP, NOTE_FONT = 6.0, 10.0
TAPE_SIZE = (46.0, 13.0)
TEXT_COLOR = (92, 72, 50)                             # 0.361, 0.282, 0.196
TAG_COLOR = (168, 67, 44)                             # 0.659, 0.263, 0.173
SHADOW = ((61, 41, 20, 77), (1.5, 2.0))
LINE = 1.34                                           # font line height in em

def tint(img, rgb):
    r, g, b, a = img.split()
    r = r.point(lambda v: int(v * rgb[0])); g = g.point(lambda v: int(v * rgb[1])); b = b.point(lambda v: int(v * rgb[2]))
    return Image.merge('RGBA', (r, g, b, a))

def cover(img, size):
    """Crop to the target aspect, then resize (the photo fills its rect)."""
    w, h = img.size; tw, th = size
    if w / h > tw / th:
        nw = int(h * tw / th); img = img.crop(((w - nw) // 2, 0, (w - nw) // 2 + nw, h))
    else:
        nh = int(w * th / tw); img = img.crop((0, (h - nh) // 2, w, (h - nh) // 2 + nh))
    return img.resize((int(round(tw)), int(round(th))), Image.LANCZOS)

def nine_slice(img, size, border, scale):
    l, b, r, t = border
    w, h = img.size
    W, H = int(round(size[0])), int(round(size[1]))
    L, B, R, T = (int(round(v * scale)) for v in (l, b, r, t))
    out = Image.new('RGBA', (W, H))
    xs = [(0, l, 0, L), (l, w - r, L, W - R), (w - r, w, W - R, W)]
    ys = [(0, t, 0, T), (t, h - b, T, H - B), (h - b, h, H - B, H)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            if dx1 > dx0 and dy1 > dy0:
                out.paste(img.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.LANCZOS), (dx0, dy0))
    return out

def wrap(text, font, width):
    lines = []
    for para in text.split('\n'):
        words, cur = para.split(' '), ''
        for w in words:
            trial = (cur + ' ' + w).strip()
            if font.getlength(trial) <= width or not cur:
                cur = trial
            else:
                lines.append(cur); cur = w
        lines.append(cur)
    return lines

def note(text, U):
    """The note in its own layer, pivot = middle of its top edge. Returns (layer, pivot)."""
    font = ImageFont.truetype(FONT, int(round(NOTE_FONT * U)))
    tag_font = ImageFont.truetype(FONT, int(round(NOTE_FONT * 0.7 * U)))
    inner = (NOTE_WIDTH - NOTE_PAD[0] - NOTE_PAD[1]) * U
    lines = wrap(text, font, inner)
    tag_h, line_h = LINE * NOTE_FONT * 0.7 * U, LINE * NOTE_FONT * U
    W = NOTE_WIDTH * U
    H = NOTE_PAD[2] * U + tag_h + line_h * len(lines) + NOTE_PAD[3] * U
    m = int(40 * U)                                   # margin for shadow and tape
    layer = Image.new('RGBA', (int(W) + 2 * m, int(H) + 2 * m))
    paper = nine_slice(PAPER, (W, H), NOTE_BORDER, U * 0.5)
    shade = Image.new('RGBA', paper.size, SHADOW[0][:3] + (0,))
    shade.putalpha(paper.getchannel('A').point(lambda a: a * SHADOW[0][3] // 255))
    layer.alpha_composite(shade, (m + int(SHADOW[1][0] * U), m + int(SHADOW[1][1] * U)))
    layer.alpha_composite(paper, (m, m))
    d = ImageDraw.Draw(layer)
    x0, y = m + NOTE_PAD[0] * U, m + NOTE_PAD[2] * U
    x = x0
    for ch in 'ECHO':                                 # cspace 0.15em on the 70% tag
        d.text((x, y), ch, font=tag_font, fill=TAG_COLOR)
        x += tag_font.getlength(ch) + 0.15 * NOTE_FONT * 0.7 * U
    y += tag_h
    for ln in lines:
        d.text((x0, y), ln, font=font, fill=TEXT_COLOR); y += line_h
    return layer, (m + W / 2, m)

def element(photo, U, echo_text=None, layout=None):
    """One scrapbook photo element (photo, frame, optional note and stamp) around its centre."""
    pw, ph = PHOTO[0] * U, PHOTO[1] * U
    m = int(170 * U)
    layer = Image.new('RGBA', (int(pw) + 2 * m, int(ph) + 2 * m))
    cx, cy = layer.size[0] / 2, layer.size[1] / 2
    img = cover(photo.convert('RGBA'), (pw - 2 * PHOTO_INSET[0] * U, ph - 2 * PHOTO_INSET[1] * U))
    layer.alpha_composite(img, (int(cx - img.size[0] / 2), int(cy - img.size[1] / 2)))
    frame = tint(FRAME, FRAME_ECHO if echo_text else FRAME_NORMAL).resize((int(pw), int(ph)), Image.LANCZOS)
    layer.alpha_composite(frame, (int(cx - pw / 2), int(cy - ph / 2)))
    if echo_text:
        side, shift, angle = layout
        assert side == 'Below'
        n, (px, py) = note(echo_text, U)
        tape = TAPE.resize((int(TAPE_SIZE[0] * U), int(TAPE_SIZE[1] * U)), Image.LANCZOS).rotate(12 if angle < 0 else -12, expand=True, resample=Image.BICUBIC)
        n.alpha_composite(tape, (int(px - tape.size[0] / 2), int(py - tape.size[1] / 2)))
        # rotate the note about its pivot, then put the pivot under the photo's bottom edge
        big = Image.new('RGBA', (n.size[0] * 2, n.size[1] * 2)); ox, oy = int(n.size[0] - px), int(n.size[1] - py)
        big.alpha_composite(n, (ox, oy)); big = big.rotate(angle, center=(n.size[0], n.size[1]), resample=Image.BICUBIC)
        tx, ty = cx + shift * pw, cy + ph / 2 - NOTE_OVERLAP * U
        layer.alpha_composite(big, (int(tx - n.size[0]), int(ty - n.size[1])))
        (ax0, ay0), (ax1, ay1) = STAMP_ANCHORS
        sw, sh = (ax1 - ax0) * pw, (ay1 - ay0) * ph
        scx, scy = cx - pw / 2 + (ax0 + ax1) / 2 * pw, cy + ph / 2 - (ay0 + ay1) / 2 * ph
        st = STAMP.resize((int(sw), int(sh)), Image.LANCZOS).rotate(STAMP_ANGLE, expand=True, resample=Image.BICUBIC)
        layer.alpha_composite(st, (int(scx - st.size[0] / 2), int(scy - st.size[1] / 2)))
    return layer

B = 4.0                                               # output px per canvas unit
CROP = (300, 0, 940, 330)                             # region of the 1224 x 756 scrapbook page, canvas units
S = 1.35                                              # element scale the player gave each photo
page = BG.crop(CROP).resize((int((CROP[2] - CROP[0]) * B), int((CROP[3] - CROP[1]) * B)), Image.LANCZOS)
group = Image.open(REPO / 'Assets/Art Resources/Props/GroupPhoto/GroupPhoto_1980.png')
gate = Image.open(HERE / 'Renders/gate_retake.png')
road = Image.open(HERE / 'Renders/mountain_road_map.png')
items = [  # photo, echo text, note layout, centre (canvas units in the crop), element rotation
    (group, None, None, (112, 112), 3.0),
    (gate, "Tried to match the angle of your photo. Close enough.\nThe banner is gone, the gate is chained, and the wind is full of sand.", ('Below', 0.25, -4), (300, 94), -2.0),
    (road, "Jianguo's pencil. \"The night we are off, go up together.\"\nI put it back in the drawer. A photo is enough for me.", ('Below', 0.25, -4), (488, 102), 2.0),
]
for photo, text, layout, (x, y), rot in items:
    el = element(photo, B * S, text, layout).rotate(rot, resample=Image.BICUBIC)
    page.alpha_composite(el, (int(x * B - el.size[0] / 2), int(y * B - el.size[1] / 2)))
page.convert('RGB').save(OUT)
print('written', OUT, page.size)

# The gate Echo on its own, transparent and trimmed, for dropping into a layout.
photo, text, layout, _, rot = items[1]
el = element(photo, B * S, text, layout).rotate(rot, resample=Image.BICUBIC)
el = el.crop(el.getbbox())
single = HERE / 'Renders/5.4_Echo_Photo_with_Note.png'
el.save(single)
print('written', single, el.size)
