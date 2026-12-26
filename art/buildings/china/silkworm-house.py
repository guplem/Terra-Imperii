"""The silkworm house: warm rooms with sealed walls, racks of trays, and mulberry trees in rows beside it."""

import math

from kit import furniture

from shared import frame, goods, palette as p, plants, walls
from shared.hall import Hall, ground, site, terrace

F = 0.15
HALL = Hall(8.6, 5.6, 2.6, 1.7, z=F, x=-1.9, y=1.2, eave=0.85, side=0.6, bays=3, wall=p.EARTH_WALL)
W, D = 4.3, 2.8
X0, X1, Y0, Y1 = HALL.x - W, HALL.x + W, HALL.y - D, HALL.y + D
SPLIT = HALL.x + 1.45  # the wall between the worms and the thread
ROWS = [(x, y) for x in (4.1, 5.9) for y in (-2.6, -0.5, 1.6, 3.6)]


def build(m):
    b = m.body
    ground(b, [(-6.7, -4.4), (0, -4.9), (6.8, -4.4), (7.0, 0), (6.8, 4.6), (0, 5.0), (-6.7, 4.6), (-7.0, 0)], 0.02)
    terrace(b, X0 - 0.4, Y0 - 0.45, X1 + 0.4, Y1 + 0.35, F)
    _house(b)
    _garden(b)
    _front(b)
    HALL.roof(m.roof)
    _worms(m.interior)
    _thread(m.interior)
    m.marker("Door", -3.9, -4.3, 0)
    m.work((-3.95, 0.75, F, 180), (0.95, 1.15, F, 180), (3.0, -1.4, 0.02, 90))
    m.marker("Store", -2.35, -0.75, F)
    _site(m)


def _house(b):
    with HALL.at(b):
        small = dict(w=0.75, h=0.5, z=1.55, bars=5)
        holes = [
            [walls.lattice(0.95, **small), walls.door(2.3, 1.2, 2.0), walls.lattice(4.1, **small), walls.door(7.1, 1.15, 2.0)],
            [walls.lattice(2.8, **small)],
            [walls.lattice(1.5, **small), walls.lattice(5.6, **small)],
            [walls.lattice(2.8, **small)],
        ]
        walls.house(b, HALL.corners, HALL.h, holes, walls.layers(HALL.h), walls.EARTH_ROOM, thick=0.34)
        ring = HALL.corners
        for n, (a, c) in enumerate(zip(ring, ring[1:] + ring[:1])):
            long = math.dist(a, c)
            marks = [0.05, 3.2, 5.75, long - 0.05] if n == 0 else [0.05, long - 0.05] if n % 2 else [0.05, long / 3, long * 2 / 3, long - 0.05]
            frame.studs(b, a, c, marks, HALL.h, color=p.WOOD)
        HALL.eaves(b, 0.55, color=p.WOOD)
        x = SPLIT - HALL.x
        walls.inner(b, (x, -2.47), (x, 2.47), HALL.h - 0.01, [walls.gap(1.3, 1.0, 2.0)], walls.EARTH_ROOM)
        with b.indoors():
            furniture.paving(b, -W + 0.3, -D + 0.3, W - 0.3, D - 0.3, 0.006, 1.5, colors=p.GROUND, made=furniture.EARTH)
        # Fresh clay closes each crack, because the worms hate a cold wind.
        with b.along(ring[0], ring[1]):
            for u, z, w, t in ((3.75, 0.95, 0.06, 0.85), (4.75, 0.8, 0.05, 0.7), (0.4, 0.75, 0.05, 0.75), (6.15, 1.1, 0.055, 0.8)):
                side = 1 if t > 0.76 else -1
                line = [(u + side * k * w * 1.5, z + t * k / 4 + 0.03 * (k % 2), w * (1 if 0 < k < 4 else 0.35)) for k in (0, 1, 2, 3, 4)]
                for (a0, z0, w0), (a1, z1, w1) in zip(line, line[1:]):
                    b.face([(a0 - w0, -0.012, z0), (a0 + w0, -0.012, z0), (a1 + w1, -0.012, z1), (a1 - w1, -0.012, z1)], p.EARTH_FOOT)


def _garden(b):
    """Mulberry trees in two rows. People cut them low, so that they reach the leaves."""
    for n, (x, y) in enumerate(ROWS):
        b.lathe(x, y, 0, [(0.62, 0.012), (0.5, 0.07), (0.2, 0.09)], p.EARTH_FOOT, sides=8, smooth=False)
        plants.mulberry(b, x, y, 0.05, 0.86 + 0.04 * (n % 3), picked=n == 0, seed=20 + n)
    # A step ladder and the baskets of the picker.
    for side in (-1, 1):
        b.beam((3.42 + side * 0.24, -3.3, 0.02), (3.42 + side * 0.17, -2.85, 1.5), 0.06, 0.06, p.PALE_WOOD)
    for k in range(4):
        t = 0.2 + k * 0.23
        b.beam((3.18 + 0.07 * t, -3.3 + 0.45 * t, 1.5 * t), (3.66 - 0.07 * t, -3.3 + 0.45 * t, 1.5 * t), 0.05, 0.05, p.WOOD)
    b.beam((3.42, -2.2, 0.02), (3.42, -2.84, 1.48), 0.055, 0.055, p.PALE_WOOD)
    goods.basket(b, 2.9, -2.9, 0.02, 0.62, fill=p.LEAF)
    goods.basket(b, 2.75, -2.05, 0.02, 0.56, fill=p.LEAF)


def _front(b):
    """Cocoons dry in the sun, and new silk hangs on a rod."""
    for x in (-0.55, 1.35):
        b.box(x, -3.75, 0, 0.09, 0.09, 1.62, p.DARK_WOOD, bevel=0.0)
        b.box(x, -3.75, 0, 0.11, 0.55, 0.08, p.DARK_WOOD, bevel=0.0)
    b.rod((-0.75, -3.75, 1.64), (1.55, -3.75, 1.64), 0.04, p.BAMBOO, sides=6)
    silk = [p.SILK, tuple(v * 0.97 for v in p.SILK), p.rgb("F0DDA8"), p.SILK, p.rgb("F0DDA8")]
    goods.hung(b, (-0.45, -3.75), (1.25, -3.75), 1.66, silk, 0.95, 0.24)
    goods.table(b, -5.55, -3.2, 0.02, 1.2, 0.9, 0.55)
    goods.tray(b, -5.55, -3.2, 0.57, 0.44, p.OLD_THATCH[2], things=p.SILK, count=14)
    goods.jar(b, -1.55, Y0 - 0.2, F, 0.5)


def _worms(i):
    """Racks up to the head hold flat trays. A fire of charcoal keeps the room warm."""
    for x, turn in ((-5.55, 0), (-3.95, 0), (-2.35, 0)):
        _rack(i, x, 3.05, turn)
    _rack(i, -5.4, 0.3, 90)
    i.lathe(-3.9, 0.05, F, [(0.36, 0), (0.42, 0.2), (0.37, 0.2), (0.33, 0.12)], p.BRONZE, sides=9, smooth=False, top=False)
    goods.disc(i, -3.9, 0.05, F + 0.13, 0.35, p.SOOT, 9)
    for k in range(6):
        a = k * 2.4
        i.lump(-3.9 + math.cos(a) * 0.17, 0.05 + math.sin(a) * 0.17, F + 0.1, (0.15, 0.14, 0.11), p.EMBER if k % 2 else p.SOOT, sides=5, small=True)
    goods.basket(i, -1.15, 0.9, F, 0.6, fill=p.LEAF)
    goods.table(i, -1.2, 2.6, F, 0.75, 1.2, 0.6)
    i.box(-1.2, 2.7, F + 0.6, 0.45, 0.6, 0.05, p.PALE_WOOD, bevel=0.0)
    for k in range(5):
        i.lump(-1.2 + (k % 2) * 0.16 - 0.08, 2.5 + k * 0.09, F + 0.65, (0.22, 0.12, 0.04), p.LEAF, sides=5, small=True)


def _rack(i, x, y, turn):
    with i.placed(x, y, F, turn=turn):
        for sx in (-0.68, 0.68):
            for sy in (-0.42, 0.42):
                i.rod((sx, sy, 0), (sx, sy, 1.95), 0.04, p.BAMBOO, sides=5)
        for row in range(5):
            z = 0.22 + row * 0.38
            for sy in (-0.42, 0.42):
                i.rod((-0.74, sy, z), (0.74, sy, z), 0.028, p.BAMBOO, sides=4)
            goods.tray(i, 0, 0, z + 0.028, 0.6, p.LEAF[row % 4], sides=8, worms=9 if row == 4 else 4)


def _thread(i):
    """Hot water loosens the cocoons, and a wheel winds their thread."""
    x = 1.0
    goods.stove(i, x, 2.15, F, length=1.25, deep=0.85, h=0.5, turn=0, pots=1, chimney=0)
    goods.vat(i, x - 0.08, 2.15, F + 0.6, 0.36, 0.2, p.BRONZE, fill=p.WATER)
    for k in range(6):
        a = k * 2.4
        i.lathe(x - 0.08 + math.cos(a) * 0.2, 2.15 + math.sin(a) * 0.2, F + 0.765, [(0.05, 0), (0.055, 0.03), (0.015, 0.06)], p.SILK, sides=5)
    # The reel: a frame with six arms on a stand.
    with i.placed(x + 0.1, 3.3, F):
        for side in (-0.5, 0.5):
            i.box(side, 0, 0, 0.08, 0.5, 0.08, p.DARK_WOOD, bevel=0.0)
            i.box(side, 0, 0, 0.08, 0.1, 1.05, p.DARK_WOOD, bevel=0.0)
        i.rod((-0.62, 0, 1.0), (0.62, 0, 1.0), 0.03, p.WOOD, sides=6)
        ends = [(math.cos(k * math.tau / 6) * 0.42, 1.0 + math.sin(k * math.tau / 6) * 0.42) for k in range(6)]
        for side in (-0.3, 0.3):
            for a, c in ends[:3]:
                i.beam((side, a, c), (side, -a, 2.0 - c), 0.04, 0.04, p.PALE_WOOD, up=(1, 0, 0))
        for a, c in ends:
            i.box(0, a, c - 0.02, 0.75, 0.05, 0.04, p.PALE_WOOD, bevel=0.0, bottom=True)
        i.bar([(0, a * 1.06, 1.0 + (c - 1.0) * 1.06) for a, c in ends], (0.03, 0.34), p.SILK, closed=True, up=(1, 0, 0))
    goods.basket(i, 0.05, 3.0, F, 0.55, fill=p.SILK)
    goods.shelf(i, 1.85, 0.0, F, 1.5, 1.25, 0.36, 3, lambda q, x, y, z, n: q.box(x, y, z, 0.3, 0.24, 0.12, (p.SILK, p.rgb("F0DDA8"), p.BLUE_GREEN, p.RED[1])[n % 4], bevel=0.03), 0.4, turn=-90)
    goods.mat(i, 0.55, -0.4, F + 0.006, 0.9, 0.8)


def _site(m):
    r = [(-W, -D), (W, -D), (W, D), (-W, D)]
    a = [(HALL, (-W, -D), (-2.65, -D)), (HALL, (-1.35, -D), (2.15, -D)), (HALL, (3.45, -D), (W, -D))] + [(HALL, r[k], r[(k + 1) % 4]) for k in (1, 2, 3)]
    site(m, [HALL], a, 1.8, base=(X0, Y0 - 0.3, 6.4, Y1))
    for stage in m.stages[1:]:
        for n, (x, y) in enumerate(ROWS):
            stage.lathe(x, y, 0.03, [(0.5, 0.0), (0.4, 0.07), (0.2, 0.08)], p.EARTH_FOOT, sides=8, smooth=False)
            stage.rod((x, y, 0.05), (x, y, 1.0), 0.05, p.BARK, sides=5)
            stage.lump(x, y, 0.85, (0.5, 0.5, 0.45), p.LEAF, sides=6, rough=0.2, small=True)
