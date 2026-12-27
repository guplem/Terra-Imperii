"""
The market at the river: sellers in the shade, around a palm and a large balance. Two stalls have a painted front. The
other two are empty, because the game lays the goods of the city there.
"""

import math

from shared import columns, goods, ground, palette as e, plants, roofs

# The top of a mat on a bench.
HIGH = 0.455

# The low pole of the banner at the way in.
POLE = (-2.2, -3.45)


def build(m):
    b = m.body
    points = [(-4.8, -3.4), (0, -4.1), (4.8, -3.3), (5.2, 0.2), (4.7, 3.7), (0, 4.2), (-4.8, 3.6), (-5.2, 0)]
    ground.yard(b, points, 0.025)
    # (x, y, turn, width, two colors of the cloth and its front, or None for palm leaves, goods). A stall looks to -y before its turn.
    stalls = [
        (-2.7, 2.3, 5, 2.9, None, _food),
        (2.6, 2.4, -6, 2.9, [e.RED, e.BLUE], _pots),
        (-3.6, -1.35, 80, 2.5, [e.BLUE, e.RED], _cloth),
        (3.7, -1.2, -84, 2.5, None, _wares),
    ]
    for x, y, turn, width, cloth, sell in stalls:
        with b.placed(x, y, 0, turn=turn), m.roof.placed(x, y, 0, turn=turn), m.interior.placed(x, y, 0.025, turn=turn):
            _posts(b, width, front=not cloth)
            if cloth:
                _front(b, width, cloth[0])
            _cover(m.roof, width, cloth)
            sell(b, m.interior, width)
    _middle(b)
    b.rod((*POLE, 0), (*POLE, 2.57), 0.055, e.PALM_WOOD, sides=6)
    _site(m.stages, stalls)
    m.marker("Door", 0, -3.9, 0)
    seats = []
    for x, y, turn, *_ in stalls:
        # The seller stands between the goods and the back of the stall.
        a = math.radians(turn)
        seats.append((x - math.sin(a) * 0.42, y + math.cos(a) * 0.42, 0.025, turn))
    # Two guests before each stall. The first guests are at different stalls.
    for aside in (-0.55, 0.55):
        for x, y, turn, *_ in stalls:
            a, before = math.radians(turn), -1.55
            seats.append((x + math.cos(a) * aside - math.sin(a) * before, y + math.sin(a) * aside + math.cos(a) * before, 0.025, turn + 180))
    m.work(*seats)
    m.marker("Store", 0.2, 3.3, 0.025)
    m.marker("Banner1", POLE[0], POLE[1] - 0.12, 2.45)
    # The city has these goods, and the game lays them here. An empty table says that there is none.
    for stall, good, aside, *back in (
        (stalls[0], "StockBread_2x1x1", -0.7),
        (stalls[0], "StockGrain_1x1x2", 0.33),
        (stalls[0], "StockFlour_1x1x2", 0.98),
        (stalls[3], "StockStoneAxe_1x1x3", -0.5, -0.19),
        (stalls[3], "StockStoneFieldTools_1x1x3", -0.5, 0.19),
        (stalls[3], "StockWater_2x1x1", 0.58),
    ):
        _on_table(m, stall, good, aside, *back)


def _on_table(m, stall, good, aside, back=0.0):
    """A place for a good of the city on the table, this far from its middle to the side and to the back."""
    x, y, turn, *_ = stall
    a, before = math.radians(turn), back - 0.45
    m.marker(good, x + math.cos(a) * aside - math.sin(a) * before, y + math.sin(a) * aside + math.cos(a) * before, HIGH, turn)


def _front(b, w, color):
    """Two painted columns with a lintel, as on a chapel. No other people builds like this."""
    y = -1.15
    for x in (-w / 2, w / 2):
        columns.papyrus(b, x, y, 0.02, 2.06, 0.125, stalk=e.GREEN, sides=6)
    b.box(0, y, 2.07, w + 0.42, 0.2, 0.36, e.LIME, bevel=0.0, bottom=True)
    b.box(0, y, 2.423, w + 0.56, 0.32, 0.09, color, bevel=0.0, bottom=True)
    columns.text(b, -w / 2 - 0.1, w / 2 + 0.1, 2.12, 0.26, first=3, y=y - 0.1, count=6)


def _posts(b, w, front=True):
    for x in (-w / 2, w / 2):
        if front:
            b.rod((x, -0.85, 0), (x, -0.85, 2.1), 0.05, e.PALM_WOOD, sides=6)
        b.rod((x, 1.0, 0), (x, 1.0, 2.55), 0.05, e.PALM_WOOD, sides=6)
        b.rod((x, -1.0, 2.07), (x, 1.12, 2.56), 0.042, e.PALM_WOOD, sides=5)
    if front:
        b.rod((-w / 2 - 0.12, -0.85, 2.15), (w / 2 + 0.12, -0.85, 2.15), 0.042, e.PALM_WOOD, sides=5)
    b.rod((-w / 2 - 0.12, 1.0, 2.58), (w / 2 + 0.12, 1.0, 2.58), 0.042, e.PALM_WOOD, sides=5)


def _cover(r, w, cloth):
    x0, x1, y0, y1, z0, z1 = -w / 2 - 0.2, w / 2 + 0.2, -1.2, 1.2, 2.15, 2.68
    if cloth is None:
        roofs.mat(r, x0, y0, x1, y1, z0, z1)
        for k in range(5):
            with r.placed(x0 + (x1 - x0) * (k + 0.5) / 5, y1 + 0.12, z1 + 0.1, turn=180 + r.rng.uniform(-9, 9), tilt=-12.5):
                roofs.leaf(r, 2.6 + r.rng.uniform(-0.15, 0.1), 0.52, e.FROND if k % 2 else e.DRY_FROND)
        return
    # Plain linen with a colored edge on each side. The front stands on the painted lintel.
    # It hangs only in the middle, because the poles under its sides are straight.
    y0, z0, z1, count = -1.0, z0 + 0.03, z1 + 0.03, 7
    grid = [[(x0 + (x1 - x0) * i / count, y0 + (y1 - y0) * t, z0 + (z1 - z0) * t - 0.14 * math.sin(math.pi * t) * math.sin(math.pi * i / count)) for i in range(count + 1)] for t in (0, 0.33, 0.67, 1)]
    tones = [r.pick(cloth[0] if i in (0, count - 1) else e.LINEN[i % 2], 0.02) for i in range(count)]
    with r.solid():
        r.sheet(grid, lambda _r, i: tones[i], thick=0.04)


def _bench(b, w, h=0.4):
    """A low table of mud brick with a mat. The seller sits behind it."""
    b.box(0, -0.45, 0, w - 0.3, 0.85, h, e.MUD_PALE, bevel=0.05)
    goods.rug(b, 0, -0.45, h, w - 0.4, 0.75, border=e.MAT[1])
    return h + 0.026


def _food(b, i, w):
    """The game lays bread, grain and flour on the mat."""
    _bench(b, w)
    for k in range(4):
        # Leeks and onions in bundles.
        i.rod((-w / 2 - 0.35 + k * 0.17, 0.35, 0.07), (-w / 2 - 0.3 + k * 0.17, 0.75, 0.07), 0.06, [e.LINEN[0], e.FROND[2]], sides=5, end_color=e.LINEN[2])
    goods.stool(i, 0.95, 0.5, 0)


def _pots(b, i, w):
    z = _bench(b, w)
    for k, (x, y, size, painted) in enumerate(((-1.0, -0.4, 0.6, True), (-0.5, -0.6, 0.4, False), (-0.1, -0.35, 0.55, False), (0.4, -0.6, 0.42, True), (0.85, -0.4, 0.62, False))):
        goods.jar(b, x, y, z, size, color=[None, e.BLUE, None, None, e.CLAY[2]][k], painted=painted, sides=6)
    goods.jar(i, -w / 2 - 0.5, -1.0, 0, 0.95, painted=True)
    goods.jar(i, w / 2 + 0.48, -0.9, 0, 0.9)
    goods.seal(i, w / 2 - 0.42, -1.2, 0, 0.7)
    goods.stool(i, -0.95, 0.5, 0)


def _cloth(b, i, w):
    z = _bench(b, w)
    for x, colors in ((-0.75, e.LINEN), (0.82, [e.LINEN[0], e.BLUE])):
        goods.cloth(b, x, -0.45, z, 0.44, 0.5, layers=3, colors=colors)
    for k, tone in enumerate((e.LINEN[1], e.RED, e.LINEN[0], e.GREEN, e.LINEN[2])):
        # Rolls of linen in two rows.
        x, up = (-0.28 + k * 0.29, 0.1) if k < 3 else (-0.135 + (k - 3) * 0.29, 0.31)
        b.rod((x, -0.75, z + up), (x, -0.15, z + up), 0.125, tone, sides=7, end_color=e.LINEN[2])
    # Long cloths hang from the back pole.
    for k, tone in enumerate((e.LINEN[0], e.RED, e.LINEN[2])):
        b.box((k - 1) * 0.72, 1.0, 1.15, 0.6, 0.1, 1.42, tone, bevel=0.0, bottom=True)
        b.box((k - 1) * 0.72, 1.0, 1.25, 0.61, 0.12, 0.08, e.BLUE, bevel=0.0, bottom=True)
    goods.basket(i, w / 2 + 0.45, -0.8, 0, 0.55, fill=e.LINEN)
    goods.stool(i, 0.85, 0.4, 0)


def _wares(b, i, w):
    """The game lays tools and jars with water on the mat."""
    _bench(b, w)
    for k in range(4):
        # Rope and mats for sale hang from a line under the roof.
        b.box(-0.75 + k * 0.5, 1.0, 1.62, 0.3, 0.1, 0.66, (e.MAT[0], e.LINEN[0], e.MAT[1], e.LINEN[1])[k], bevel=0.0, bottom=True)
    b.rod((-w / 2, 1.0, 2.28), (w / 2, 1.0, 2.28), 0.02, e.LINEN[1], sides=4)
    goods.jar(i, w / 2 + 0.3, -0.75, 0, 0.8)


def _middle(b):
    """A palm in a ring of mud, where people sit, and the balance of the market."""
    b.lathe(-0.35, 0.35, 0, [(0.95, 0), (0.9, 0.36), (0.82, 0.42), (0.6, 0.42), (0.56, 0.3)], e.MUD_PALE, sides=12, smooth=False)
    plants.palm(b, -0.35, 0.35, 0.25, 4.6, (0.45, -0.35), leaves=10, seed=6)
    x, y = 0.75, -1.75
    b.lathe(x, y, 0.02, [(0.3, 0), (0.24, 0.12), (0.07, 0.16), (0.055, 1.75)], e.WOOD, sides=8, smooth=False)
    b.lathe(x, y, 1.76, [(0.05, 0), (0.1, 0.07), (0.02, 0.18)], e.GOLD, sides=7)
    b.beam((x - 0.75, y, 1.66), (x + 0.75, y, 1.72), 0.06, 0.07, e.RED)
    for side, z, fill in ((-1, 0.72, e.GOLD), (1, 0.8, e.GRAIN[1])):
        px, top = x + side * 0.72, 1.66 if side < 0 else 1.7
        for dx in (-0.2, 0.2):
            b.beam((px + dx, y, z + 0.08), (px, y, top), 0.02, 0.02, e.LINEN[1], ends=False)
        b.lathe(px, y, z, [(0.1, 0), (0.26, 0.08)], e.CLAY[2], sides=9, bottom=True, top=False)
        b.lathe(px, y, z + 0.06, [(0.22, 0), (0.06, 0.1)], fill, sides=8)


def _site(parts, stalls):
    one, two, three = parts
    ground.marked(one, -4.2, -2.8, 4.2, 3.2, bricks=False)
    ground.drying(one, 0.3, 0.2, 5, 4)
    for part in (two, three):
        ground.yard(part, [(-4.8, -3.4), (4.8, -3.4), (4.8, 3.6), (-4.8, 3.6)], 0.03)
    for x, y, turn, width, *_ in stalls:
        for k in range(3):
            with one.placed(x * 1.02, y * 0.95, 0.03, turn=turn + 70):
                one.rod((-1.0, k * 0.16, 0.05), (1.0, k * 0.17, 0.05), 0.05, e.PALM_WOOD, sides=5, end_color=e.REED[1])
        for part in (two, three):
            with part.placed(x, y, 0, turn=turn):
                if part is two:
                    for px in (-width / 2, width / 2):
                        for py, top in ((-0.85, 2.1), (1.0, 2.55)):
                            part.rod((px, py, 0), (px, py, top), 0.05, e.PALM_WOOD, sides=6)
                else:
                    _posts(part, width)
                    part.box(0, -0.45, 0, width - 0.3, 0.85, 0.4, e.BRICKS, bevel=0.0)
    ground.heaps(two, 0.0, 0.4)
    three.lathe(-0.35, 0.35, 0, [(0.95, 0), (0.9, 0.36), (0.82, 0.42), (0.6, 0.42), (0.56, 0.1)], e.BRICKS, sides=12, smooth=False)
