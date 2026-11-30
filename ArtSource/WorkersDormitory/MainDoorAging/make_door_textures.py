"""Weathered paint for the dormitory's main entrance doors.

One image covers both leaves: 2.84 m wide (the meeting edge in the middle) by 2.55 m tall, the leaves' own
object space, which the material maps by triplanar projection. The base is the Industrial Harbour scan of old
painted steel, recoloured to the doors' green; every stain, streak and chip on top is taken from that scan's own
mottling and scratches and only placed by height and by distance to the handles, so nothing is generated noise.

Run from the repository root: python ArtSource/WorkersDormitory/MainDoorAging/make_door_textures.py
"""
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, uniform_filter1d

SCAN = "Assets/Art Resources/ThirdPartyPacks/Industrial_Harbour/HDRP/Art/Textures/T_OldPaintSteel_"
OUT = "Assets/Art Resources/Environment/WorkersDormitory/MainDoor/Dorm_MainDoor_"

DOOR_W, DOOR_H = 2.84, 2.55            # metres, both leaves; the texture's u and v span exactly this
W = 2048
H = round(W * DOOR_H / DOOR_W)         # square texels, about 720 per metre
PAINT = (0.357, 0.417, 0.390)          # sRGB, the flat green of Dorm_FrameGreen the doors had
DUST = (0.60, 0.50, 0.40)              # sRGB, the yard's sand
BARE = (0.21, 0.15, 0.11)              # sRGB, dark steel with a little rust where paint is gone
GLASS_BOTTOM = 1.35                    # metres above the door's bottom edge
HANDLE_X, HANDLE_Y = 0.13, 1.00        # metres from the meeting edge, metres above the bottom edge


def to_linear(c):
    c = np.asarray(c, dtype=np.float32)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def to_srgb(c):
    c = np.clip(c, 0.0, 1.0)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def load(suffix):
    """The scan stretched once across both leaves, so no stain repeats from one leaf to the other."""
    image = Image.open(SCAN + suffix).convert("RGB").resize((W, W), Image.LANCZOS)
    return np.asarray(image, dtype=np.float32)[:H] / 255.0


def lerp(a, b, t):
    return a + (b - a) * t[..., None]


scan = to_linear(load("B.PNG"))
luminance = scan @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)

# Metres above the bottom edge for each row, metres from the meeting edge for each column.
height = ((H - 0.5 - np.arange(H)) / H * DOOR_H)[:, None] * np.ones((1, W), dtype=np.float32)
from_centre = np.abs((np.arange(W) + 0.5) / W * DOOR_W - DOOR_W / 2)[None, :] * np.ones((H, 1), dtype=np.float32)

# The scan's own variation at three sizes: blotches, fine speckle, and scratches darker than their surroundings.
blotch = gaussian_filter(luminance, 60)
blotch = (blotch - blotch.min()) / (blotch.max() - blotch.min())
speckle = luminance - gaussian_filter(luminance, 4)
scratch = np.clip((gaussian_filter(luminance, 12) - luminance) / 0.035 - 0.6, 0, 1)

# 1. Paint: the doors' green carrying the scan's stains at half strength, colour shifts included, slightly
#    sun-bleached.
paint = to_linear(PAINT)
colour = paint * (1 + (scan / scan.reshape(-1, 3).mean(axis=0) - 1) * 0.5)
colour = colour * 0.92 + colour.mean(axis=2, keepdims=True) * 0.05 + 0.006

# 2. Dust and splash along the bottom, thickest at the very edge; the scan's blotches make its upper limit uneven.
reach = 0.26 + 0.24 * blotch
dust = np.clip(1 - height / reach, 0, 1) ** 1.5 * 0.5
colour = lerp(colour, to_linear(DUST) * (0.85 + 0.3 * blotch[..., None]), dust)

# 3. Faint streaks where rain has carried dust off the glass and down the panel: the brightest few of the scan's
#    speckles drawn downward by a long vertical average, starting just under the glass and fading over half a metre.
seeds = (speckle > np.percentile(speckle, 97)).astype(np.float32)
seeds[height > GLASS_BOTTOM] = 0
streaks = uniform_filter1d(seeds, 260, axis=0, origin=-129)
streaks = gaussian_filter(streaks, (0, 2.0))
streaks = np.clip(streaks / np.percentile(streaks, 99.5), 0, 1)
below = GLASS_BOTTOM - height
runoff = streaks * np.clip(below / 0.03, 0, 1) * np.clip(1 - below / 0.55, 0, 1) * 0.22
colour = lerp(colour, to_linear(DUST), runoff)

# 4. Hands: paint darkened and polished in a soft patch by each handle.
hands = np.exp(-(((from_centre - HANDLE_X) / 0.15) ** 2 + ((height - HANDLE_Y) / 0.30) ** 2)) * 0.5
colour *= (1 - 0.22 * hands)[..., None]

# 5. Chips down to the steel, only where the scan already has scratches, and only along the bottom rail and the
#    meeting edge where a door gets kicked and knocked.
knocks = np.maximum(np.clip(1 - height / 0.16, 0, 1), np.clip(1 - from_centre / 0.05, 0, 1) * np.clip(1 - height / 1.6, 0, 1))
chips = np.clip(scratch * knocks * 1.2, 0, 0.6)
colour = lerp(colour, to_linear(BARE) * np.ones_like(colour), chips)

Image.fromarray((to_srgb(colour) * 255 + 0.5).astype(np.uint8)).save(OUT + "BaseColor.png")

# Normal map: the scan's, laid out the same way.
Image.fromarray((load("N.PNG") * 255 + 0.5).astype(np.uint8)).save(OUT + "Normal.png")

# HDRP mask: R metallic, G occlusion, B detail, A smoothness. The scan's ORM is occlusion, roughness, metallic.
orm = load("ORM.PNG")
roughness = np.clip(orm[..., 1] - orm[..., 1].mean() + 0.74, 0.45, 0.95)
roughness = roughness + (0.95 - roughness) * np.clip(dust * 1.6 + runoff, 0, 1)      # dust is matt
roughness = roughness - 0.22 * hands                                                 # worn paint is smoother
roughness = roughness + (0.6 - roughness) * chips
mask = np.stack([chips * 0.5, orm[..., 0], np.ones_like(roughness), 1 - roughness], axis=2)
Image.fromarray((np.clip(mask, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(OUT + "HDRP_Mask.png")

print("wrote", W, "x", H, "mean sRGB", (to_srgb(colour.reshape(-1, 3).mean(axis=0)) * 255).round(1))
