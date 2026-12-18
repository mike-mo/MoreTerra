"""Builds docs/symbol-legend.png, the labeled marker legend shown in the README.

Run after changing markers.png or markers.json:

    python tools/markers/make_legend.py
"""
import json
import os
import re

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "docs", "symbol-legend.png")

GROUPS = [("Containers", "Chests"), ("Ores", "Ores"), ("Gems", "Gems"), ("Objects", "Objects"),
          ("People", "People and pets")]
COLS, CELL_W, CELL_H, ZOOM = 5, 236, 40, 2
PAGE, PANEL, TEXT, SUB = (28, 26, 34), (44, 41, 54), (236, 233, 242), (160, 155, 175)


def label(name):
    # Some marker names are stored without spaces (TaxCollector).
    return name if " " in name else re.sub(r"(?<=[a-z])(?=[A-Z])", " ", name)


def main():
    with open(os.path.join(HERE, "markers.json"), encoding="utf-8") as f:
        manifest = json.load(f)
    size = manifest["cellSize"]
    sheet = Image.open(os.path.join(HERE, "markers.png")).convert("RGBA")
    groups = [(title, [m for m in manifest["markers"] if m["set"] == key]) for key, title in GROUPS]

    font = ImageFont.load_default(size=12)
    head = ImageFont.load_default(size=15)
    height = 56 + sum(34 + -(-len(ms) // COLS) * CELL_H + 8 for _, ms in groups)
    img = Image.new("RGB", (24 + COLS * CELL_W, height), PAGE)
    d = ImageDraw.Draw(img)
    d.fontmode = "1"  # hard pixel text, no antialiasing

    d.text((16, 14), "MoreTerra map markers", fill=TEXT, font=head)
    d.text((16, 34), "Shown at 2x. Markers are 16x16 on the map.", fill=SUB, font=font)

    y = 56
    for title, ms in groups:
        d.text((16, y + 8), title, fill=TEXT, font=head)
        y += 34
        for i, m in enumerate(ms):
            r, c = divmod(i, COLS)
            x0, y0 = 12 + c * CELL_W, y + r * CELL_H
            d.rectangle([x0, y0, x0 + 37, y0 + 37], fill=PANEL)
            cx, cy = m["cell"]
            sprite = sheet.crop((cx * size, cy * size, (cx + 1) * size, (cy + 1) * size))
            sprite = sprite.resize((size * ZOOM, size * ZOOM), Image.NEAREST)
            img.paste(sprite, (x0 + 3, y0 + 3), sprite)
            d.text((x0 + 44, y0 + 12), label(m["name"]), fill=TEXT, font=font)
        y += -(-len(ms) // COLS) * CELL_H + 8

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    img.save(OUT)
    print(f"Wrote {os.path.normpath(OUT)} {img.size}")


if __name__ == "__main__":
    main()
