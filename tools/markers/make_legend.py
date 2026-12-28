"""Builds docs/symbol-legend.png, the labeled marker legend shown in docs/explore.md.

Run after changing markers.png, markers.json, MarkerKeys.json or MoreTerra.ico:

    python tools/markers/make_legend.py
"""
import json
import os
import re

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
APP = os.path.join(HERE, "..", "..", "WorldView")
OUT = os.path.join(HERE, "..", "..", "docs", "symbol-legend.png")

GROUPS = [("Containers", "Chests and dressers"), ("Ores", "Ores"), ("Gems", "Gems"), ("Objects", "Objects"),
          ("People", "People and pets")]
COLS, CELL_W, CELL_H, ZOOM = 4, 302, 40, 2
PAGE, PANEL, TEXT, SUB = "#18243b", "#314464", "#f6f9ff", "#b9cee9"


def label(name):
    if name == "Heart":
        return "Life Crystal"
    # Some marker names are stored without spaces (TaxCollector).
    return name if " " in name else re.sub(r"(?<=[a-z])(?=[A-Z])", " ", name)


def main():
    with open(os.path.join(HERE, "markers.json"), encoding="utf-8") as f:
        manifest = json.load(f)
    with open(os.path.join(APP, "Desktop", "MarkerKeys.json"), encoding="utf-8") as f:
        keys = json.load(f)
    size = manifest["cellSize"]
    sheet = Image.open(os.path.join(HERE, "markers.png")).convert("RGBA")
    groups = [(title, [m for m in manifest["markers"] if m["set"] == key]) for key, title in GROUPS]
    chest = next(m for m in groups[0][1] if m["name"] == "Chest")
    groups[0][1].append({**chest, "name": "Unknown Chest"})
    mismatch = keys.keys() ^ {m["name"] for _, markers in groups for m in markers}
    if mismatch:
        raise ValueError(f"Marker keys and legend disagree: {sorted(mismatch)}")

    font = ImageFont.load_default(size=14)
    head = ImageFont.load_default(size=17)
    height = 64 + sum(34 + -(-len(ms) // COLS) * CELL_H + 8 for _, ms in groups)
    img = Image.new("RGB", (24 + COLS * CELL_W, height), PAGE)
    d = ImageDraw.Draw(img)
    glyph = Image.open(os.path.join(APP, "Resources", "MoreTerra.ico")).ico.getimage((48, 48)).convert("RGBA")
    img.paste(glyph, (12, 10), glyph)
    d.text((72, 13), "MoreTerra map markers", fill=TEXT, font=head)
    d.text((72, 37), "Turn on Marker labels in Layers > Appearance to show these codes on the map.", fill=SUB, font=font)

    y = 64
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
            d.rounded_rectangle((x0 + 46, y0 + 7, x0 + 89, y0 + 31), radius=4, fill="#0d1c35", outline=SUB)
            d.text((x0 + 68, y0 + 19), keys[m["name"]], fill=TEXT, font=font, anchor="mm")
            text = label(m["name"])
            if d.textlength(text, font=font) > CELL_W - 100:
                raise ValueError(f"Legend entry too wide: {text}")
            d.text((x0 + 96, y0 + 19), text, fill=TEXT, font=font, anchor="lm")
        y += -(-len(ms) // COLS) * CELL_H + 8

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    img.save(OUT)
    print(f"Wrote {os.path.normpath(OUT)} {img.size}")


if __name__ == "__main__":
    main()
