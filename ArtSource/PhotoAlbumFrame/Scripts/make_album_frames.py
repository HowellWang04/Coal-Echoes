"""Photo album frames: the player's modern print, the 1980 photo's old card, and the soft shadow under both.

Usage: python -I make_album_frames.py <project root>
"""
import os
import random
import sys

from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

ROOT = sys.argv[1]
ALBUM = os.path.join(ROOT, "Assets", "Art Resources", "UI", "Player Panel", "Photo Album")

W, H = 1672, 941
# The photo shows through this hole; it matches the 5% inset of the photo in the thumbnail and the preview.
HOLE = (84, 47, 1588, 894)
CREAM = (232, 219, 192)


def shade(rgb, k):
    return tuple(int(c * k) for c in rgb)


def cut_hole(card):
    card = card.convert("RGBA")
    ImageDraw.Draw(card).rectangle(HOLE, fill=(0, 0, 0, 0))
    return card


def keyline(card, rgba, width):
    """Thin dark line where the paper meets the photo, as if the print sits slightly proud of it."""
    x0, y0, x1, y1 = HOLE
    ImageDraw.Draw(card).rectangle((x0 - width, y0 - width, x1 + width - 1, y1 + width - 1), outline=rgba, width=width)


def modern_print():
    random.seed(3)
    card = Image.new("RGBA", (W, H), CREAM + (255,))
    # fine paper grain, dark specks only so the colour stays where it was picked
    grain = Image.effect_noise((W, H), 22).filter(ImageFilter.GaussianBlur(0.8))
    card.paste(Image.new("RGBA", (W, H), shade(CREAM, 0.93) + (255,)), (0, 0), grain.point(lambda v: max(0, v - 128) * 2))
    # a faint sheen from top left to bottom right
    sheen = Image.linear_gradient("L").rotate(-35, expand=False).resize((W, H)).point(lambda v: int(v * 0.10))
    card.paste(Image.new("RGBA", (W, H), shade(CREAM, 0.94) + (255,)), (0, 0), sheen)
    ImageDraw.Draw(card).rectangle((0, 0, W - 1, H - 1), outline=shade(CREAM, 0.82) + (255,), width=3)
    card = cut_hole(card)
    keyline(card, (80, 62, 44, 120), 3)
    return card


def old_card():
    src = Image.open(os.path.join(ALBUM, "Photo_Album_Thumbnail_Frame_16x9.png")).convert("RGB")
    src = src.crop((14, 12, src.width - 14, src.height - 12)).resize((W, H), Image.LANCZOS)
    card = cut_hole(ImageEnhance.Brightness(src).enhance(1.04))
    keyline(card, (60, 42, 28, 150), 3)
    return card


def shadow():
    """Soft rectangle for a sliced Image; the 96 px border keeps the blur out of the stretched middle."""
    size, inset, blur = 256, 64, 22
    a = Image.new("L", (size, size), 0)
    ImageDraw.Draw(a).rectangle((inset, inset, size - inset - 1, size - inset - 1), fill=150)
    a = a.filter(ImageFilter.GaussianBlur(blur))
    img = Image.new("RGBA", (size, size), (36, 24, 14, 0))
    img.putalpha(a)
    return img


modern_print().save(os.path.join(ALBUM, "Photo_Album_Print_Frame_16x9.png"))
old_card().save(os.path.join(ALBUM, "Photo_Album_Old_Frame_16x9.png"))
shadow().save(os.path.join(ALBUM, "Photo_Album_Print_Shadow.png"))
print("written to", ALBUM)
