"""The lined well: a ring of brick with a rim of stone, a winch for a large bucket and a small tiled roof. One pull fills two jars."""

import math

from kit import furniture, palette as c, props, roofs, stages

RACK = (-1.74, 0.12)  # the middle of the rack
FLOOR = 0.14  # the boards of the rack, on which the jars stand


MIDDLE = 0.68  # the well stands at the right side of its site, because the jars need the left one


def build(m):
    b = m.body
    with b.placed(MIDDLE, 0, 0):
        _steps(b)
        _ring(b)
        _posts(b)
        _winch(b)
    with m.roof.placed(MIDDLE, 0, 0):
        roofs.gable_roof(m.roof, -1.15, -0.75, 1.15, 0.75, 2.5, 0.72, eave=0.32, side=0.32, col=0.38, row=0.42, wall=None)
    _rack(b, *RACK)
    with b.seeded(1):
        _around(b)
    m.marker("Corner1", -2.4, -2.4, 0)
    m.marker("Corner2", 2.4, 2.4, 0)
    m.marker("Door", MIDDLE, -2.6, 0, 180)
    m.work((MIDDLE, -1.2, 0.35, 180), (-0.3, -2.0, 0, 180))
    m.marker("Store", RACK[0], -2.0, 0)
    m.marker("StockWater_2x6x1", *RACK, FLOOR)
    # The well fills its whole site, so they stand in a row before it.
    m.marker("SiteWood_4x1x1", 1.55, -3.15, 0)
    m.marker("SiteStone_2x1x2", -0.35, -3.0, 0)
    m.marker("SiteBricks_2x1x2", -1.75, -2.95, 0)
    _site(m.stages)


def _site(parts):
    """First the hole and the round step, then the stone ring, then the wood."""
    one, two, three = parts
    with one.seeded(1):
        stages.marked(one, -2.3, -1.9, 2.3, 1.9, pile=False)
    with one.placed(MIDDLE, 0, 0), two.placed(MIDDLE, 0, 0), three.placed(MIDDLE, 0, 0):
        _first(one)
        _later(two, three)


def _first(one):
    one.lathe(0, 0, 0.02, [(1.0, 0), (0.92, 0.12), (0.7, 0.12), (0.62, 0.02)], c.EARTH[0], sides=12, smooth=False, top=False)
    one.lathe(0, 0, 0.02, [(0.66, 0), (0.1, 0.012)], c.SOOT, sides=12)
    for i in range(12):
        a = math.tau * i / 12
        if i % 4:
            with one.placed(math.cos(a) * 1.48, math.sin(a) * 1.48, 0, turn=math.degrees(a) + 90):
                one.box(0, 0, 0, 0.8, 0.4, 0.17, c.STONE, bevel=0.03)
    props.tool(one, -1.2, 0.9, 0.05, "shovel", tilt=-14, length=1.3)


def _later(two, three):
    for part in (two, three):
        _steps(part)
        _ring(part)
    for i, (x, y, z) in enumerate(((-1.5, -1.6, 0), (-1.0, -1.75, 0), (-1.25, -1.65, 0.28), (1.9, -1.4, 0))):
        two.box(x, y, z + 0.15 * (i != 3), 0.45, 0.4, 0.27, c.STONE, bevel=0.03, jitter=0.02)
    for a in (0.5, 2.6, 4.7):
        two.rod((math.cos(a) * 1.15, math.sin(a) * 1.15, 0.3), (0, 0, 2.7), 0.055, c.PALE_WOOD, sides=6)
    two.beam((0, 0, 1.0), (0, 0, 2.6), 0.03, 0.03, c.LINEN, up=(0, 1, 0), ends=False)
    _posts(three)
    stages.trusses(three, -1.15, -0.75, 1.15, 0.75, 2.5, 0.72, step=1.2, post=False)


def _steps(b):
    b.lathe(0, 0, 0, [(1.7, 0), (1.7, 0.12), (1.64, 0.17)], c.STONE[0], sides=12, smooth=False)
    b.lathe(0, 0, 0.17, [(1.45, 0), (1.45, 0.13), (1.39, 0.18)], c.STONE[1], sides=12, smooth=False)


def _posts(b):
    for x in (-1.12, 1.12):
        furniture.post(b, x, 0, 0.17, 2.35, 0.19, color=c.WOOD, stone=True)
        b.beam((x, -0.62, 2.42), (x, 0.62, 2.42), 0.14, 0.15, c.WOOD, bevel=0.03)
        for side in (-1, 1):
            b.beam((x, 0, 1.92), (x, side * 0.5, 2.38), 0.1, 0.1, c.WOOD)
    b.beam((-1.35, 0, 2.55), (1.35, 0, 2.55), 0.14, 0.15, c.WOOD, bevel=0.03)


def _ring(b):
    """Curved bricks in rows, a rim of stone and dark water."""
    outer = 0.92
    for row in range(4):
        for i in range(11):
            a, e = math.tau * (i + row * 0.5) / 11 + 0.012, math.tau * (i + 1 + row * 0.5) / 11 - 0.012
            z0, z1 = 0.35 + row * 0.165, 0.35 + (row + 1) * 0.165 - 0.012
            r = outer + b.rng.uniform(-0.02, 0.025)
            mid = (a + e) / 2
            p = [(math.cos(t) * r, math.sin(t) * r) for t in (a, mid, e)]
            shade = b.pick(c.BRICK)
            for q, s in zip(p, p[1:]):
                b.face([(*q, z0), (*s, z0), (*s, z1), (*q, z1)], shade)
    b.lathe(0, 0, 0.3, [(0.895, 0), (0.895, 0.75)], c.DARK_RED, sides=18, top=False)
    b.lathe(0, 0, 1.0, [(0.93, 0), (1.02, 0.02), (1.02, 0.1), (0.96, 0.15), (0.64, 0.15), (0.6, 0.1), (0.6, -0.6)], c.STONE[1], sides=14, smooth=False, top=False)
    b.face([(math.cos(i * math.tau / 14) * 0.6, math.sin(i * math.tau / 14) * 0.6, 0.5) for i in range(14)], c.WATER)


def _winch(b):
    b.rod((-1.3, 0, 1.72), (1.45, 0, 1.72), 0.06, c.PALE_WOOD, sides=6)
    b.rod((-0.42, 0, 1.72), (0.42, 0, 1.72), 0.13, c.PALE_WOOD, sides=8)
    for i in range(5):
        x = -0.2 + i * 0.075
        b.rod((x, 0, 1.72), (x + 0.06, 0, 1.72), 0.155, c.LINEN, sides=8)
    b.beam((0.14, -0.14, 1.48), (0.14, -0.14, 1.75), 0.03, 0.03, c.LINEN, up=(0, 1, 0), ends=False)
    # Two jars go into this one, and one jar into the bag of the first well. It hangs so high that its rim shows over the stones.
    with b.placed(0.14, -0.14, 0.78, scale=1.8):
        _bucket(b, 0, 0, 0)
    for i in range(4):
        a = i * math.pi / 2 + 0.4
        b.beam((1.42, 0, 1.72), (1.42, math.cos(a) * 0.42, 1.72 + math.sin(a) * 0.42), 0.05, 0.05, c.WOOD, up=(1, 0, 0))


def _bucket(b, x, y, z):
    b.lathe(x, y, z, [(0.13, 0), (0.17, 0.27)], c.PALE_WOOD, sides=10, top=False, smooth=False)
    for up in (0.05, 0.19):
        r = 0.13 + 0.148 * up
        b.lathe(x, y, z + up, [(r, 0), (r + 0.01, 0.005), (r + 0.015, 0.035), (r + 0.005, 0.04)], c.IRON, sides=10, top=False)
    b.lathe(x, y, z + 0.22, [(0.16, 0), (0.05, 0.005)], c.WATER, sides=10)
    b.bar([(x + a, y, z + up) for a, up in ((-0.17, 0.25), (-0.12, 0.355), (0, 0.4), (0.12, 0.355), (0.17, 0.25))], (0.022, 0.022), c.IRON, up=(0, 1, 0), ends=False)


def _rack(b, x, y):
    """Boards with a rail around them. A jar has a small foot, so it stands safe between the rails."""
    wide, deep, rail = 0.61, 1.66, 0.44
    for side in (-1, 0, 1):
        b.box(x, y + side * (deep - 0.2), 0, 2 * wide, 0.14, FLOOR - 0.05, c.WOOD, bevel=0.0)
    for i in range(3):
        b.box(x + (i - 1) * 0.4, y, FLOOR - 0.05, 0.385, 2 * deep, 0.05, c.PALE_WOOD, bevel=0.0)
    for sx in (-1, 1):
        for sy in (-1, 0, 1):
            b.box(x + sx * wide, y + sy * deep, 0, 0.09, 0.09, rail + 0.1, c.WOOD, bevel=0.015)
        b.beam((x + sx * wide, y - deep, rail), (x + sx * wide, y + deep, rail), 0.05, 0.07, c.WOOD, bevel=0.012)
    for sy in (-1, 1):
        b.beam((x - wide, y + sy * deep, rail), (x + wide, y + sy * deep, rail), 0.05, 0.07, c.WOOD, bevel=0.012)


def _around(b):
    # One pull fills these two.
    for x, y in ((1.62, -1.82), (2.08, -1.62)):
        props.pot(b, x, y, 0, 0.42, fill=c.WATER)
    # A trough for the animals.
    with b.placed(MIDDLE, 2.05, 0):
        b.box(0, 0, 0, 1.7, 0.62, 0.14, c.STONE[2], bevel=0.03)
        for y in (-0.25, 0.25):
            b.box(0, y, 0.1, 1.7, 0.13, 0.42, c.STONE[0], bevel=0.035)
        for x in (-0.78, 0.78):
            b.box(x, 0, 0.1, 0.14, 0.4, 0.42, c.STONE[0], bevel=0.0)
        b.face([(-0.72, -0.2, 0.42), (0.72, -0.2, 0.42), (0.72, 0.2, 0.42), (-0.72, 0.2, 0.42)], c.WATER)
    props.bush(b, -0.65, 2.08, 0, 0.28)
    props.bush(b, 2.08, 1.95, 0, 0.3)
