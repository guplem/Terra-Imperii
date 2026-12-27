"""The sheepfold: a yard inside a low wall of field stones, an open shelter with straw, and the room of the shepherd.

The middle of the yard stays free, because the game puts the sheep there.
"""

import math

from kit import furniture, lamps, palette as c, props, roofs, stages, walls

X, Y0, Y1 = 6.3, -4.9, 5.2  # the yard
HX0, HX1, HY0, HY1, H = -6.3, -2.2, 1.5, 5.2, 2.5  # the room of the shepherd
SX0, SX1, SY0, SY1, SH = -1.9, 6.1, 2.3, 5.1, 2.0  # the shelter
GATE = (-1.35, 1.35)
WOOL = [c.rgb("F1E8D4"), c.rgb("E6D9BE"), c.rgb("F7F0E0")]


def build(m):
    b = m.body
    furniture.ground(b, [(-6.8, -5.3), (-1.8, -6.0), (1.8, -6.0), (6.8, -5.3), (7.0, 1), (6.7, 5.6), (-6.7, 5.6), (-7.0, 1)], 0.02)
    _wall(b)
    _gate(b)
    # The torch hangs on the gate. A stand on the ground would be in the way of the sheep.
    with m.porch.placed(GATE[0], Y0 - 0.31, 0):
        m.porch.light(*lamps.torch(m.porch, 1.25), way=(0, -1, 0))
    _room(m)
    _shelter(m)
    _yard(b)
    m.marker("Door", 0, -5.9, 0)
    m.work((2.4, 0.75, 0.02, 90))
    m.marker("Store", -3.7, 3.1, 0.12)
    m.marker("StockWool_3x2x2_each4", -5.15, 2.46, 0.13)
    room = stages.Shape(walls.rectangle(HX0, HY0, HX1, HY1), H, 1.0, "y", door=(0, 2.9))
    stages.brick_site(m, room, scaffold=((0, 0),))
    for part, rows in zip(m.stages, (1, 2, 4)):
        _wall(part, rows)
    for x in (SX0 + 0.2, (SX0 + SX1) / 2, SX1 - 0.2):
        for y, tall in ((SY0, SH), (SY1 - 0.3, SH + 0.7)):
            m.stages[2].box(x, y, 0, 0.18, 0.18, tall, c.WOOD, bevel=0.0)


def _wall(part, rows=4):
    """Field stones with no mortar. Each row is a little narrower, and flat stones cover the top."""
    runs = [((-X, Y0), (GATE[0], Y0)), ((GATE[1], Y0), (X, Y0)), ((X, Y0), (X, Y1)), ((X, Y1), (HX1, Y1)), ((-X, HY0), (-X, Y0))]
    # Two stones at one height would flicker in a corner.
    for (a, b), up in zip(runs, (0.015, 0.015, 0, 0.015, 0)):
        length = math.dist(a, b)
        with part.along(a, b):
            for row in range(rows):
                count = max(1, round(length / 0.86))
                shift = 0.5 if row % 2 else 0.0
                for k in range(count + (1 if shift else 0)):
                    low, high = max(0.0, (k - shift) * length / count), min(length, (k + 1 - shift) * length / count)
                    if high - low < 0.1:
                        continue
                    deep = 0.5 - row * 0.035 + part.rng.uniform(-0.03, 0.03)
                    part.box((low + high) / 2, 0.0, row * 0.235, high - low - 0.018, deep, 0.225, c.ROCK if row % 3 == 1 else c.STONE, bevel=0.0)
            if rows == 4:
                count = max(1, round(length / 1.15))
                for k in range(count):
                    part.box((k + 0.5) * length / count, 0, 0.94 + up, length / count - 0.03, 0.56, 0.1, c.STONE, bevel=0.028, bottom=True, jitter=0.02)


def _gate(b):
    for x in GATE:
        b.box(x, Y0, 0, 0.42, 0.62, 1.42, c.STONE, bevel=0.05)
        b.box(x, Y0, 1.42, 0.54, 0.74, 0.12, c.BRICK, bevel=0.03, bottom=True)
    # The gate is open: it stands inside, beside the way.
    with b.placed(GATE[1] - 0.05, Y0 + 0.36, 0.08, turn=82):
        for z in (0.12, 0.45, 0.78):
            b.beam((0.05, 0, z), (2.1, 0, z), 0.05, 0.11, c.PALE_WOOD)
        for x in (0.1, 2.05):
            b.box(x, 0, 0, 0.1, 0.1, 1.05, c.WOOD, bevel=0.0, bottom=True)
        b.beam((0.12, 0.05, 0.14), (2.0, 0.05, 0.82), 0.04, 0.09, c.WOOD)


def _room(m):
    b, i = m.body, m.interior
    corners = walls.rectangle(HX0, HY0, HX1, HY1)
    front = [walls.window(1.15, 0.75, 0.8, 1.2, shutter=c.TEAL), walls.door(2.9, 1.05, 1.98, color=c.TEAL)]
    walls.enclosure(b, corners, H, [front, [], [walls.window(2.0, 0.7, 0.7, 1.3, shutter=c.TEAL)], [walls.slit(1.8, z=1.6)]], [(0.85, c.STONE[2]), (9, c.WHITE)], [(9, c.CREAM)])
    walls.quoins(b, corners, H, (0, 1), rise=0.42, size=0.44, bevel=0.0)
    walls.bricks(b, corners[0], corners[1], 1.95, 1.75)
    walls.bricks(b, corners[3], corners[0], 2.7, 1.2, color=c.STONE)
    with m.roof.placed((HX0 + HX1) / 2, (HY0 + HY1) / 2, 0, turn=-90):
        half, wide = (HY1 - HY0) / 2, (HX1 - HX0) / 2
        roofs.gable_roof(m.roof, -half, -wide, half, wide, H, 1.0, col=0.5, row=0.7, wall=c.WHITE, eave=0.35, side=0.3)
    with b.indoors():
        furniture.boards(b, HX0 + 0.2, HY0 + 0.2, HX1 - 0.2, HY1 - 0.2, 0.12, 0.42)
    # The bed, a bench and the things of the shepherd. The wool lies below the window.
    furniture.bed(i, HX0 + 0.75, HY1 - 1.3, 0.12, blanket=c.OCHRE, w=0.9)
    furniture.rug(i, -3.7, 3.3, 0.12, 1.3, 0.9, color=c.RED, inner=c.LINEN)
    furniture.shelf(i, -3.4, HY1 - 0.5, 0.12, w=1.2, h=1.5, rows=3, goods=lambda p, x, y, z: props.jar(p, x, y, z, 0.24))
    i.rod((HX1 - 0.5, 2.2, 0.12), (HX1 - 0.36, 2.2, 1.85), 0.028, c.PALE_WOOD, sides=5)
    i.lathe(HX1 - 0.36, 2.2, 1.8, [(0.05, 0), (0.09, 0.08), (0.03, 0.16)], c.WOOD[1], sides=6)


def _shelter(m):
    b, i = m.body, m.interior
    # The back wall is the wall of the yard, only higher. A dark core closes the joints between the stones.
    b.box((SX0 + SX1) / 2, SY1, 1.02, SX1 - SX0 - 0.06, 0.26, 1.68, c.ROCK, bevel=0.0)
    for row in range(4):
        count, shift = 9, 0.5 * (row % 2)
        for k in range(count + (row % 2)):
            low, high = max(0.0, k - shift), min(count, k + 1 - shift)
            wide = (SX1 - SX0) / count
            b.box(SX0 + (low + high) / 2 * wide, SY1 - 0.02 + 0.02 * (row % 2), 1.04 + row * 0.42, (high - low) * wide - 0.02, 0.4, 0.41, c.STONE if (row + k) % 3 else c.ROCK, bevel=0.0)
    for x in (SX0 + 0.2, SX0 + 2.8, SX0 + 5.3, SX1 - 0.2):
        furniture.post(b, x, SY0, 0, SH + 0.02, 0.17, brace=0.38)
    b.beam((SX0 - 0.1, SY0, SH + 0.1), (SX1 + 0.1, SY0, SH + 0.1), 0.17, 0.17, c.WOOD)
    for x in (SX0 + 0.05, SX1 - 0.05):
        b.beam((x, SY0, SH + 0.12), (x, SY1 - 0.2, SH + 0.72), 0.12, 0.14, c.WOOD)
    # The front is open, so nobody needs to look through this roof. It stays when the roof of the room goes away.
    roofs.shed_roof(b, SX0, SY0, SX1, SY1, SH + 0.2, 0.75, eave=0.45, side=0.25, col=0.54, row=0.72)
    with b.indoors():
        furniture.ground(b, walls.rectangle(SX0 + 0.1, SY0 + 0.05, SX1 - 0.1, SY1 - 0.25), 0.045, color=c.STRAW[1], soft=0, rings=4)
    # A long rack with hay at the wall, and straw to lie on.
    for x in (0.2, 2.2, 4.2):
        i.box(x, SY1 - 0.62, 0.05, 0.1, 0.5, 0.95, c.WOOD, bevel=0.0)
    for y, z in ((SY1 - 0.9, 0.95), (SY1 - 0.4, 0.98), (SY1 - 0.62, 0.42)):
        i.beam((0.0, y, z), (4.4, y, z), 0.07, 0.09, c.PALE_WOOD)
    for k in range(9):
        x = 0.35 + k * 0.46
        i.beam((x, SY1 - 0.64, 0.42), (x, SY1 - 0.9, 0.95), 0.035, 0.035, c.PALE_WOOD, ends=False)
    for k in range(4):
        i.lump(0.75 + k * 1.0, SY1 - 0.62, 0.55, (1.15, 0.42, 0.55), c.STRAW, sides=8, rough=0.16)
    i.lump(5.35, SY1 - 0.85, 0.04, (1.1, 1.0, 0.85), c.STRAW, sides=9, rough=0.14)
    for x, y in ((-0.9, 3.4), (2.0, 3.1), (4.3, 3.3)):
        i.lump(x, y, 0.03, (1.3, 0.9, 0.16), c.STRAW, sides=8, rough=0.16, small=True)


def _yard(b):
    # The trough with water, against the left wall.
    with b.placed(-5.35, -1.6, 0.02, turn=90):
        b.box(0, 0, 0, 2.5, 0.8, 0.14, c.STONE[2], bevel=0.0)
        for y in (-0.33, 0.33):
            b.box(0, y, 0.14, 2.5, 0.14, 0.32, c.STONE, bevel=0.03)
        for x in (-1.18, 1.18):
            b.box(x, 0, 0.14, 0.14, 0.52, 0.32, c.STONE, bevel=0.0)
        b.face([(-1.1, -0.26, 0.37), (1.1, -0.26, 0.37), (1.1, 0.26, 0.37), (-1.1, 0.26, 0.37)], c.WATER)
    # The place of the shears: a low bench with a fleece, and baskets with wool.
    furniture.bench(b, 3.35, 0.75, 0.02, 1.5, 0.62, 0.36, turn=90)
    b.lump(3.35, 0.75, 0.37, (0.62, 1.05, 0.2), WOOL, sides=9, rough=0.12, smooth=True)
    basket(b, 4.35, 1.35, 0.02, 0.72)
    basket(b, 4.5, 0.45, 0.02, 0.62)
    # A line with fleeces to dry, along the right wall.
    for y in (-3.9, -0.9):
        b.rod((5.2, y, 0), (5.2, y, 1.75), 0.055, c.WOOD, sides=6)
        b.beam((4.95, y, 1.72), (5.45, y, 1.72), 0.06, 0.07, c.WOOD)
    b.rod((5.2, -4.05, 1.68), (5.2, -0.75, 1.68), 0.035, c.PALE_WOOD, sides=5)
    for k, y in enumerate((-3.35, -2.4, -1.45)):
        fleece(b, 5.2, y, 1.72, 0.72, WOOL[k % 3])
    # The shepherd rests beside the door, and herbs grow at the wall.
    furniture.bench(b, -5.3, HY0 - 0.36, 0.02, 1.3)
    props.amphora(b, -4.35, HY0 - 0.3, 0.02, 0.75)
    props.potted(b, -2.65, HY0 - 0.35, 0.02, 0.42)
    props.barrel(b, HX1 + 0.4, HY0 + 0.35, 0.02, 0.8)
    props.tool(b, SX1 - 0.35, SY0 - 0.15, 0.02, "rake", turn=-10, tilt=8, length=1.5)
    props.bush(b, -X - 0.5, 3.6, 0, 0.7)
    props.bush(b, X + 0.45, -3.4, 0, 0.6)


def basket(part, x, y, z, size):
    """A basket full of wool."""
    s = size
    part.lathe(x, y, z, [(0.36 * s, 0), (0.47 * s, 0.4 * s), (0.5 * s, 0.42 * s), (0.49 * s, 0.5 * s)], c.STRAW[1], sides=9, smooth=False, top=False)
    part.lump(x, y, z + 0.3 * s, (0.95 * s, 0.95 * s, 0.5 * s), WOOL, sides=8, rough=0.12, smooth=True, small=True)


def fleece(part, x, y, top, wide, color):
    """A fleece over a pole: thick at the pole, with a ragged edge."""
    r = part.rng
    with part.solid():
        for side in (-1, 1):
            low = [top - r.uniform(0.62, 0.86) for _ in range(5)]
            us = [y - wide / 2 + wide * k / 4 for k in range(5)]
            for k in range(4):
                out = [side * (0.06 + 0.05 * math.sin(k + j)) for j in (0, 1)]
                quad = [(x + out[0], us[k], low[k]), (x + out[1], us[k + 1], low[k + 1]), (x + side * 0.055, us[k + 1], top), (x + side * 0.055, us[k], top)]
                part.face(quad if side > 0 else quad[::-1], part.pick(color, 0.04))
                back = [(x + out[0] - side * 0.03, us[k], low[k]), (x + out[1] - side * 0.03, us[k + 1], low[k + 1]), (x + side * 0.025, us[k + 1], top), (x + side * 0.025, us[k], top)]
                part.face(back[::-1] if side > 0 else back, part.pick(color, 0.04))
        part.face([(x - 0.055, y - wide / 2, top), (x + 0.055, y - wide / 2, top), (x + 0.055, y + wide / 2, top), (x - 0.055, y + wide / 2, top)], color)
