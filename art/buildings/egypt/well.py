"""The well with a shaduf: a long pole with a weight of mud lifts the water, and a channel takes it to the garden."""

import math

from shared import goods, ground, palette as e, plants, roofs

WX, WY = -0.5, 0.5  # the middle of the well
PIVOT = (WX + 1.55, WY + 0.35, 2.15)


def build(m):
    b = m.body
    ground.yard(b, [(-3.5, -2.3), (0, -2.9), (2.9, -2.6), (3.1, 0), (2.9, 2.7), (0, 2.9), (-2.9, 2.5), (-3.5, 0)], 0.03)
    _well(b)
    _shaduf(b)
    _channel(b)
    _rest(m)
    plants.palm(b, -2.4, 1.95, 0, 4.3, (0.4, -0.2), size=0.75, seed=3)
    plants.papyrus(b, 0.75, 2.35, 0.02, 1.35, stalks=6)
    m.marker("Door", 0, -3.4, 0, 180)
    m.work((WX, WY - 1.6, 0.03, 180), (1.4, -2.4, 0.03, 180))
    m.marker("Store", -1.4, -2.2, 0.03)
    m.marker("StockWater_6x2x1", -1.45, -2.15, 0)
    m.marker("SiteWood", 1.750, -3.425, 0)
    m.marker("SiteStone", -0.900, -3.425, 0)
    _site(m.stages)


def _well(b, rows=2):
    """A ring of mud brick around the dark water."""
    for row in range(rows):
        count = 10
        for i in range(count):
            a = math.tau * (i + row * 0.5) / count
            with b.placed(WX + math.cos(a) * 1.0, WY + math.sin(a) * 1.0, row * 0.26, turn=math.degrees(a) + 90):
                b.box(0, 0, 0, 0.64, 0.34, 0.255, e.BRICKS, bevel=0.024 if row else 0.0)
    b.lathe(WX, WY, 0.02, [(0.86, 0.45), (0.86, 0.0)], e.SANDSTONE[1], sides=14, top=False)
    b.face([(WX + math.cos(math.tau * i / 14) * 0.88, WY + math.sin(math.tau * i / 14) * 0.88, 0.17) for i in range(14)], e.WATER)


def _posts(b):
    """Two thick pillars of mud hold the bar on which the pole turns."""
    x, y, z = PIVOT
    for side in (-1, 1):
        b.box(x, y + side * 0.36, 0, 0.5, 0.34, z + 0.12, [e.MUD, e.MUD_PALE], bevel=0.05, taper=0.72)
        b.box(x, y + side * 0.36, 0, 0.62, 0.44, 0.3, e.MUD_DARK, bevel=0.04)
    b.rod((x, y - 0.62, z), (x, y + 0.62, z), 0.055, e.PALM_WOOD, sides=6)


def _shaduf(b):
    _posts(b)
    x, y, z = PIVOT
    # From the pivot, the long arm reaches the middle of the well, and the short one holds the weight.
    away = math.atan2(WY - y, WX - x)
    way = (math.cos(away), math.sin(away))
    far = math.hypot(WX - x, WY - y)
    rise = 0.95
    head = (WX, WY, z + rise)
    tail = (x - way[0] * 1.35, y - way[1] * 1.35, z - rise * 1.35 / far)
    b.bar([tail, (x, y, z + 0.09), head], [0.085, 0.075, 0.045], e.PALM_WOOD)
    b.lump(tail[0] - way[0] * 0.05, tail[1] - way[1] * 0.05, tail[2] - 0.4, (0.78, 0.78, 0.74), e.SILT, sides=8, rough=0.1)
    for k in range(3):
        b.rod((x - 0.05 + k * 0.05, y - 0.02, z + 0.04), (x + 0.02 + k * 0.05, y + 0.02, z + 0.04), 0.135, e.REED, sides=6)
    b.beam((WX, WY, 0.95), (WX, WY, head[2] - 0.02), 0.035, 0.035, e.LINEN, up=(0, 1, 0), ends=False)
    _bucket(b, WX, WY, 0.62)


def _bucket(b, x, y, z):
    b.lathe(x, y, z, [(0.1, 0), (0.2, 0.12), (0.21, 0.27)], e.CLAY[1], sides=8, top=False)
    b.lathe(x, y, z + 0.2, [(0.19, 0), (0.05, 0.005)], e.WATER, sides=8)
    for side in (-1, 1):
        b.beam((x + side * 0.2, y, z + 0.26), (x, y, z + 0.44), 0.025, 0.025, e.LINEN, ends=False)


def _channel(b):
    """The water runs from a basin to the garden beds."""
    x0, x1, y = 0.95, 2.75, -0.95
    b.box((x0 + x1) / 2, y, 0, x1 - x0, 0.7, 0.1, e.SILT, bevel=0.0)
    for side in (-1, 1):
        b.box((x0 + x1) / 2, y + side * 0.3, 0, x1 - x0, 0.18, 0.28, e.MUD_DARK, bevel=0.05)
    for x in (x0, x1):
        b.box(x, y, 0, 0.18, 0.78, 0.29, e.MUD_DARK, bevel=0.05)
    b.face([(x0, y - 0.25, 0.19), (x1, y - 0.25, 0.19), (x1, y + 0.25, 0.19), (x0, y + 0.25, 0.19)], e.WATER)
    plants.bed_of_greens(b, 2.35, -1.95, 0.02, 0.9, 1.0, rows=2, kinds=[e.PAPYRUS])
    plants.bed_of_greens(b, 2.35, 1.8, 0.02, 1.1, 1.4, rows=3, kinds=[e.FROND, [e.RED, e.YELLOW]])


def _rest(m):
    """People wait for their water in the shade, and they talk."""
    b = m.body
    for x in (-3.3, -1.75):
        for y in (-1.55, 0.0):
            b.rod((x, y, 0), (x, y, 2.28 + (0.12 if y == 0.0 else 0)), 0.055, e.PALM_WOOD, sides=6)
    roofs.shade(m.roof, -3.55, -1.8, -1.5, 0.2, 0.02, height=2.3, posts=False)
    b.box(-2.65, -0.2, 0, 1.4, 0.45, 0.42, e.MUD_PALE, bevel=0.05)
    goods.jar(b, -3.15, -1.15, 0.03, 0.85, painted=True)
    goods.jar(b, -2.6, -1.3, 0.03, 0.75)
    goods.jar(b, WX + 0.75, WY - 1.55, 0.03, 0.72)
    goods.jar(b, WX - 1.45, WY + 0.9, 0.03, 0.8)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -2.9, -2.2, 2.7, 2.3, bricks=False)
    ground.drying(one, 2.0, 0.9, 4, 3)
    ground.pit(one, 1.9, -1.3)
    one.lathe(WX, WY, 0.03, [(1.15, 0), (1.05, 0.16), (0.86, 0.16), (0.8, 0.02)], e.SILT, sides=12, smooth=False, top=False)
    one.lathe(WX, WY, 0.035, [(0.84, 0), (0.1, 0.01)], e.SOOT, sides=12)
    for part in (two, three):
        ground.yard(part, [(-3.4, -2.6), (3.0, -2.6), (3.0, 2.7), (-3.4, 2.7)], 0.03)
    _well(two, 1)
    ground.heaps(two, 2.0, 1.7)
    ground.pit(two, -2.3, -1.3)
    for side in (-1, 1):
        two.box(PIVOT[0], PIVOT[1] + side * 0.36, 0, 0.5, 0.34, 0.8, e.BRICKS, bevel=0.0)
    _well(three)
    _posts(three)
    three.rod((-2.6, -1.9, 0.12), (1.0, -2.2, 0.12), 0.08, e.PALM_WOOD, sides=6)
    for x in (-3.3, -1.75):
        for y in (-1.55, 0.0):
            three.rod((x, y, 0), (x, y, 2.15), 0.055, e.PALM_WOOD, sides=6)
