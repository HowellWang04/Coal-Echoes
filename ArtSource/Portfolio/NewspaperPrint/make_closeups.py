"""Cut the same close-up of the factory out of each 2x stage render, for the Figma panel.

Run after render_print_stages.cs: python -I make_closeups.py
Output files are named after the Figma nodes. The 2x renders are deleted afterwards to keep the folder small;
rerun the Unity script to get them back.
"""
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
STAGES = {
    "1_camera": "8.1_Stage_1_Camera",
    "2_ink_tone": "8.2_Stage_2_Ink_Tone",
    "3_paper_and_worn_ink": "8.3_Stage_3_Paper_and_Worn_Ink",
}
# The dormitory and the plant buildings behind the wall. 1280 x 720 on the 3840 x 2160 render,
# a third of the game frame's width.
BOX = (320, 900, 1600, 1620)

out = HERE / "Renders"
out.mkdir(exist_ok=True)
for stage, node in STAGES.items():
    source = HERE / "Frames" / f"{stage}@2x.png"
    Image.open(source).convert("RGB").crop(BOX).save(out / f"{node}.png")
    source.unlink()
