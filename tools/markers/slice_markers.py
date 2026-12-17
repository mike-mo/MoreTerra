"""Slices markers.png into the per-marker PNGs that MoreTerra embeds.

markers.png is the source art: a grid of 16x16 cells. markers.json says which cell
becomes which file in WorldView/Resources. To change a marker, edit its cell in any
pixel editor (no antialiasing, keep pixels fully opaque or fully transparent),
then run:

    python tools/markers/slice_markers.py

New markers also need an entry in markers.json, WorldView/Properties/Resources.resx and
the markers section of WorldView/Resources/Items.xml.
"""
import json
import os
import sys

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
RESOURCES = os.path.join(HERE, "..", "..", "WorldView", "Resources")


def main():
    with open(os.path.join(HERE, "markers.json"), encoding="utf-8") as f:
        manifest = json.load(f)
    size = manifest["cellSize"]
    sheet = Image.open(os.path.join(HERE, "markers.png")).convert("RGBA")

    problems = []
    for m in manifest["markers"]:
        c, r = m["cell"]
        cell = sheet.crop((c * size, r * size, (c + 1) * size, (r + 1) * size))
        if sum(cell.getchannel("A").histogram()[1:255]):
            problems.append(f"{m['file']}: partially transparent pixels (antialiasing?)")
        cell.save(os.path.join(RESOURCES, m["file"] + ".png"))

    print(f"Wrote {len(manifest['markers'])} markers to {os.path.normpath(RESOURCES)}")
    if problems:
        print("\n".join(problems))
        sys.exit(1)


if __name__ == "__main__":
    main()
