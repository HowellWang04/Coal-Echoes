"""Paste the Windows arrow cursor onto a Play Mode screenshot.

ScreenCapture only grabs what Unity renders; the game uses the system cursor, which Windows draws on top,
so screenshots never have it. This reads the cursor from C:/Windows/Cursors/aero_arrow.cur and pastes it
with its hotspot at (x, y), measured from the top-left of the image.

    python -I add_cursor.py <input.png> <output.png> <x> <y> [size]

size is the cursor entry to use: 64 matches Windows at 200% scaling, which is what a 3840 x 2160 frame shows.
"""
import struct
import sys

from PIL import Image

CURSOR_FILE = "C:/Windows/Cursors/aero_arrow.cur"


def load_cursor(size):
    data = open(CURSOR_FILE, "rb").read()
    count = struct.unpack("<H", data[4:6])[0]
    for i in range(count):
        w, h, _, _, hot_x, hot_y, _, offset = struct.unpack("<BBBBHHII", data[6 + 16 * i:22 + 16 * i])
        w, h = w or 256, h or 256
        header_size, _, _, _, bpp = struct.unpack("<IiiHH", data[offset:offset + 16])
        if w != size or bpp != 32:
            continue
        # 32-bit DIB: BGRA rows stored bottom-up; the AND mask after them is ignored since alpha is present.
        pixels = data[offset + header_size:offset + header_size + w * h * 4]
        image = Image.frombuffer("RGBA", (w, h), pixels, "raw", "BGRA", 0, -1)
        return image, (hot_x, hot_y)
    raise SystemExit(f"no 32-bit {size}px entry in {CURSOR_FILE}")


def main():
    src, dst, x, y = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    size = int(sys.argv[5]) if len(sys.argv) > 5 else 64

    cursor, (hot_x, hot_y) = load_cursor(size)
    frame = Image.open(src).convert("RGBA")
    frame.alpha_composite(cursor, (x - hot_x, y - hot_y))
    frame.convert("RGB").save(dst)


if __name__ == "__main__":
    main()
