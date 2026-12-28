"""Write Lantern Vale, a synthetic MoreTerra reader fixture, not a playable save.

Run `python tools\\make_demo.py <new path.wld>` with Pillow installed.
The six sections follow MoreTerra.Tests/WorldFixture.cs. No source world is read.
"""
from math import sin
from pathlib import Path
from random import Random
from struct import pack
import sys

from PIL import Image, ImageDraw


WIDTH, HEIGHT = 900, 560
NAME = "Lantern Vale"
AIR, WATER = -1, -2
CHESTS = [
    # x, y, chest style, name, (item ID, quantity)
    (350, 84, 13, "Cloud loft", [(65, 1), (158, 1), (305, 3)]),
    (408, 174, 12, "Hollow oak", [(50, 1), (8, 16)]),
    (550, 139, 0, "Trail supplies", [(8, 42), (2350, 3)]),
    (336, 214, 1, "Lower gallery", [(54, 1), (166, 12), (19, 6), (2350, 2)]),
    (481, 231, 1, "Old mineshaft", [(49, 1), (21, 10), (53, 1)]),
    (591, 202, 17, "Blue grotto", [(863, 1), (181, 4)]),
]


def landscape():
    rng = Random(726)
    tiles = Image.new("I", (WIDTH, HEIGHT), AIR)
    draw = ImageDraw.Draw(tiles)

    def oval(x, y, w, h, tile):
        draw.ellipse((x - w, y - h, x + w, y + h), tile)

    def clump(x, y, w, h, tile):
        oval(x, y, w, h, tile)
        for _ in range(9):
            oval(x + rng.randint(-w, w), y + rng.randint(-h, h),
                 rng.randint(1, w // 2 + 1), rng.randint(1, h // 2 + 1), tile)

    def tree(x, y, height, spread):
        draw.line((x, y, x, y - height), 191, max(2, spread // 3))
        for direction in (-1, 1):
            draw.line((x, y - 5, x + direction * spread, y + 2), 191, 3)
            for i in range(3):
                dx = direction * (spread + rng.randrange(spread))
                ty = y - height + (i + 1) * height // 5
                draw.line((x, ty + 5, x + dx, ty - 4), 191, max(1, spread // 4))
                clump(x + dx, ty - 6, spread, spread // 2, 170)
                clump(x + dx, ty - 9, spread, spread // 2, 192)
        clump(x, y - height, spread + 3, spread, 192)
        clump(x - 2, y - height - 4, spread, spread // 2, 60)

    def cabin(x, floor, width, roof):
        for level in range(2):
            y = floor - level * 10
            draw.rectangle((x - width, y - 10, x + width, y), -6, 30, 2)
            for dx in range(-width + 4, width - 1, 6):
                draw.rectangle((x + dx, y - 7, x + dx + 2, y - 4), 42)
        draw.polygon([(x - width - 4, y - 10), (x, y - 20), (x + width + 4, y - 10)], roof)
        draw.line((x - width - 4, y - 10, x + width + 4, y - 10), 124, 2)
        draw.rectangle((x - 1, floor - 6, x + 1, floor - 1), 124)

    ground = []
    for x in range(WIDTH):
        y = round(152 + 8*sin(x/31) + 4*sin(x/11) + 2*sin(x/4) + rng.uniform(-1, 1))
        ground.append(y)
        draw.line((x, y, x, HEIGHT), 0)
        draw.line((x, y, x, y + 2), 2)
        draw.line((x, y - 1, x, y - rng.randint(1, 4)), 192)
        draw.line((x, y + rng.randint(55, 70), x, HEIGHT), 1)
    for _ in range(1150):
        x = rng.randrange(WIDTH)
        y = rng.randrange(ground[x] + 13, HEIGHT)
        clump(x, y, rng.randint(3, 10), rng.randint(1, 4), rng.choice([0, 1, 40, 59]))
    for y in range(185, HEIGHT, 35):
        for x in range(0, WIDTH, 3):
            cy = round(y + 12*sin(x/23 + y) + 5*sin(x/9) + 2*sin(x/4))
            radius = round(6 + 3*sin(x/14 + y) + rng.random()*3)
            oval(x, cy, radius, radius // 2 + 2, -4 if cy < 205 else AIR)
            if rng.randrange(22) == 0:
                clump(x, cy, 7, 10, -4 if cy < 205 else AIR)
    for x in range(60, WIDTH, 79):
        for depth in range(193, HEIGHT, 48):
            clump(x + rng.randint(-15, 15), depth, 3, 2, rng.choice([6, 7, 8, 9]))

    for x in (253, 281, 303, 324, 365, 428, 523, 578, 601, 630):
        tree(x, ground[x], rng.randint(18, 33), rng.randint(3, 5))
    tree(409, 161, 65, 13)
    draw.line((410, 126, 410, 172), 124, 3)
    draw.line((410, 126, 410, 172), 213)
    for x, y, radius in [(294, 69, 10), (352, 90, 31), (468, 48, 16), (572, 83, 18), (639, 61, 9)]:
        clump(x, y, radius, radius // 5, 196)
        clump(x, y - 3, radius, radius // 5, 189)
    draw.ellipse((328, 80, 376, 94), 0)
    draw.rectangle((325, 77, 378, 85), AIR)
    draw.line((330, 86, 374, 86), 2, 2)
    cabin(352, 86, 11, 181)
    draw.line((367, 94, 367, ground[367]), 213)
    draw.rectangle((534, 141, 568, 154), 0)
    draw.line((533, 141, 569, 141), 2, 2)
    cabin(547, 141, 13, 39)
    draw.rectangle((561, 121, 565, 140), 38)
    for i in range(7):
        oval(563 + i * 2, 117 - i * 4, 1 + i // 3, 2, 189)
    # A footbridge across a spring and a cascade into the lower caves.
    draw.polygon([(428, 151), (460, 142), (490, 161), (520, 138), (540, 151),
                  (535, 172), (443, 173)], 0)
    draw.line([(428, 151), (460, 142), (490, 161), (520, 138), (540, 151)], 2, 2)
    oval(486, 150, 30, 16, AIR)
    for x in range(456, 517):
        draw.line((x, 153, x, 169 - (x - 486)**2 // 58), WATER)
        y = 148 - (x - 486)**2 // 175
        draw.point((x, y), 124)
        draw.point((x, y - 4), 30)
        if x % 6 == 0:
            draw.line((x, y - 4, x, y), 30)
    draw.line((499, 162, 499, 195), WATER, 3)
    oval(499, 197, 14, 4, WATER)
    for x in range(280, 620):
        for y in range(164, 261):
            tile = tiles.getpixel((x, y))
            if tile in (0, 1, 40, 59) and rng.randrange(22) == 0:
                draw.point((x, y), 1 if tile == 0 else 0)
            if tile == -4 and tiles.getpixel((x, y - 1)) == 0 and rng.randrange(5) == 0:
                draw.line((x, y, x, y + rng.randrange(6)), 170)
    for x, y, *_ in CHESTS[1:]:
        if y > 150:
            draw.rectangle((x - 9, y - 8, x + 10, y + 1), -6, 124, 1)
            draw.line((x - 9, y + 2, x + 10, y + 2), 30, 2)
            draw.point((x - 6, y - 5), 42)
    return tiles


def write_world(path):
    terrain = landscape()
    frames = {}
    for x, y, style, *_ in CHESTS:
        for dx in range(2):
            for dy in range(2):
                frames[x + dx, y + dy] = (21, style * 36 + dx * 18, dy * 18)
    for x, y in [(306, 180), (376, 225), (454, 191), (546, 233), (605, 168)]:
        for dx in range(2):
            for dy in range(2):
                frames[x + dx, y + dy] = (12, dx * 18, dy * 18)
    for index, x in enumerate((324, 358, 397, 447, 498, 526, 571)):
        frames[x, (201, 247, 202, 239, 210, 177, 221)[index]] = (178, 18 * index, 0)
    frames[326, 202] = (178, 0, 0)
    frames[449, 238] = (178, 54, 0)

    def string(value):
        data = value.encode("ascii")
        assert len(data) < 128
        return bytes([len(data)]) + data

    # Negative values distinguish empty cells, water and background walls.
    def cell(x, y):
        if (x, y) in frames:
            return pack("<BBhh", 2, *frames[x, y])
        tile = terrain.getpixel((x, y))
        if tile == AIR:
            return b"\0"
        if tile == WATER:
            return bytes([8, 255])
        return bytes([4, -tile - 2]) if tile < 0 else bytes([2, tile])

    header = string(NAME) + string("726") + bytes(8) + b"LanternValeDemo!"
    header += pack("<7i", 726, 0, WIDTH * 16, 0, HEIGHT * 16, HEIGHT, WIDTH)
    header += bytes(13 + 16 + 69) + pack("<iidd", 444, 145, 171, 268) + bytes(512)
    tiles = b"".join(cell(x, y) for x in range(WIDTH) for y in range(HEIGHT))
    chests = pack("<h", len(CHESTS))
    for x, y, _, name, items in CHESTS:
        chests += pack("<ii", x, y) + string(name) + pack("<i", len(items))
        chests += b"".join(pack("<hiB", count, item, 0) for item, count in items)
    signs = pack("<h", 1) + string("Follow the bridge to the lodge.") + pack("<ii", 513, 141)
    people = pack("<iBi", 0, 1, 22) + string("Rowan") + pack("<ff?iiBBB", 536*16, 138*16, False, 536, 138, 0, 1, 0)
    footer = b"\1" + string(NAME) + pack("<i", 726)
    sections = [header, tiles, chests, signs, people, footer]
    flags = bytearray(32)
    for tile in (12, 21, 178):
        flags[tile // 8] |= 1 << (tile % 8)
    with path.open("xb") as out:
        out.write(pack("<i8sIQh", 318, b"relogic\x02", 1, 0, len(sections)))
        offset = out.tell() + 4 * len(sections) + 2 + len(flags)
        for section in sections:
            out.write(pack("<i", offset))
            offset += len(section)
        out.write(pack("<h", 256) + flags)
        out.writelines(sections)


if __name__ == "__main__":
    write_world(Path(sys.argv[1]))
