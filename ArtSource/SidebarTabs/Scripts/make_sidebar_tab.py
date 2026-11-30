"""Draws the Player's Panel sidebar index tab.

The tab is white so each button tints it with its own colour; the outline and the soft
shadow are baked in. The right edge is flat and runs under the page.

    python -I make_sidebar_tab.py <project root>
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(sys.argv[1])
OUT = ROOT / "Assets/Art Resources/UI/Player Panel/Scrapbook/Side Icons/Side_Tab.png"

W, H = 300, 240                 # 150 x 120 UI units at Pixels Per Unit Multiplier 2
TAB = (14, 10, W, 218)          # the visible tab; the rest is room for the shadow
RADIUS = 30
OUTLINE = 3
SS = 4                          # supersampling


def shape(box, scale):
    m = Image.new("L", (W * scale, H * scale), 0)
    x0, y0, x1, y1 = (v * scale for v in box)
    r = RADIUS * scale
    d = ImageDraw.Draw(m)
    d.rounded_rectangle((x0, y0, x1 + r, y1), r, fill=255)   # round only the outer side
    return m.resize((W, H), Image.LANCZOS)


tab = shape(TAB, SS)
inner = shape((TAB[0] + OUTLINE, TAB[1] + OUTLINE, W + OUTLINE, TAB[3] - OUTLINE), SS)

# Shadow: offset down and right, blurred, warm black. Pasted rather than ImageChops.offset, which wraps the
# tab's right edge round to the left and leaves a hard dark band down the outer side.
shifted = Image.new("L", (W, H), 0)
shifted.paste(tab, (4, 8))
shadow_a = shifted.filter(ImageFilter.GaussianBlur(9)).point(lambda v: v * 80 // 255)
img = Image.new("RGBA", (W, H), (60, 40, 25, 0))
img.putalpha(shadow_a)

# Paper: near white with a faint grain, and an outline that tints to a deeper shade of the tab colour.
noise = Image.effect_noise((W, H), 40).convert("L").filter(ImageFilter.GaussianBlur(0.6))
paper = noise.point(lambda v: max(0, min(255, 246 + (v - 128) * 6 // 64)))
outline = Image.new("L", (W, H), 158)
lum = Image.composite(paper, outline, inner)
fill = Image.merge("RGBA", (lum, lum, lum, tab))
img.alpha_composite(fill)

OUT.parent.mkdir(parents=True, exist_ok=True)
img.save(OUT)
print(OUT)
