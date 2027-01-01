"""The clay pit: a bank of red earth that two people cut with spades, wet ground before it, and a small roof for the clay."""

import math

from kit import palette as c, stages

from shared import palette as p, red, sticks, straw, yard

X, Y = -3.15, -0.35  # the middle of the small roof
H = 1.75


def build(m):
    b = m.body
    _ground(b)
    _bank(b)
    _wet(b)
    _frame(b)
    with m.roof.placed(X, Y, 0):
        _roof(m.roof).draw()
    _things(b, m.interior)
    m.marker("Door", 0.2, -3.7, 0)
    m.work((-0.75, 0.55, 0.02, 180), (1.55, 0.45, 0.02, 180), (2.6, -1.9, 0.02, 200))
    m.marker("Store", -1.4, -1.4, 0.02)
    m.marker("Corner1", -5, -4, 0)
    m.marker("Corner2", 5, 4, 0)
    m.marker("StockClay_2x3x1", X, Y, 0.06)
    m.marker("StockWoodSpade_1x1x2", 3.75, -1.3, 0.3)
    m.marker("SiteWood_2x1x2", -2.4, -4.9, 0)
    m.marker("SiteStraw_2x1x2", 1.9, -4.8, 0)
    # The goods of iron.
    m.marker("StockMetalSpade_1x1x1_each2", 3.40, -0.95, 0.30)
    _site(m.stages)


def _roof(part):
    return straw.Roof(part, 1.15, 0.95, H + 0.1, 0.85, eave=0.35, ridge=0.35, points=30, layers=3, power=0.62, sag=0.04)


def _site(parts):
    """The bank is there from the start, but nobody cut it. Then come the posts and the poles of the roof."""
    one, two, three = parts
    stages.marked(one, -4.2, -1.8, 3.9, 1.0, pile=False, earth=False)
    for part in parts:
        _bank(part, cuts=0 if part is one else 1 if part is two else 2)
    for x in (X - 1.0, X + 1.0):
        for y in (Y - 0.8, Y + 0.8):
            yard.hole(one, x, y)
    for part in (two, three):
        _ground(part)
        _frame(part, beams=part is three)
    straw.bundle(two, -1.3, -1.2, 0.02, 0.8)
    straw.bundle(two, -1.0, -1.6, 0.02, 0.8, turn=50)
    _wet(three)


def _ground(b):
    yard.field_stones(b, [(-4.5, -2.6), (-1.5, -3.7), (2.2, -3.6), (4.6, -2.4), (4.7, 0.6), (-4.6, 1.6)], 5, keep=[(0.2, -3.2, 1.2), (X, Y, 1.6), (3.75, -1.3, 0.9), (0.4, 0.4, 2.4)])
    # The pit lies in red ground, so its yard is no island of yellow earth.
    b.yard([(-4.5, -2.6, 0), (4.6, -2.4, 0), (4.7, 0.6, 0), (-4.6, 1.6, 0)], red.SOIL)
    red.earth(b, 0.35, 0.3, 3.5, 1.75, seeds=3)


def _bank(b, cuts=2):
    """The land rises behind the pit. Each cut goes one step deeper into the red clay."""
    with b.seeded(11):
        r = b.rng
        count = 9
        for k in range(count):
            x = -3.35 + 7.3 * (k + 0.5) / count
            wide = 7.3 / count
            # The middle is cut away, and the ends run out into the grass.
            side = abs(x - 0.35) / 3.65
            back = 3.55
            high = 1.32 * (1 - 0.62 * side**2.4) * r.uniform(0.95, 1.05)
            front = 1.35 + (0.35 if cuts == 0 else 0.0) + 0.5 * side**2 + r.uniform(-0.1, 0.1)
            if cuts:
                b.box(x, (front + back) / 2, -0.03, wide + 0.05, back - front, high * 0.52, red.CLAY, bevel=0.09, jitter=0.05)
            deep = front + (0.55 + r.uniform(-0.08, 0.1) if cuts else 0.0)
            b.box(x, (deep + back) / 2, high * 0.42 if cuts else -0.03, wide + 0.05, back - deep, high * 0.6 if cuts else high, red.CLAY if cuts else c.EARTH, bevel=0.1, jitter=0.06)
            # Grass still grows on the top.
            b.lump(x, back - 0.55, high * 0.93, (wide * 1.45, 1.7, 0.26), c.LEAF, sides=8, rough=0.16)
            if cuts == 2 and side < 0.8:
                for n in range(3):
                    u = x + wide * (n - 1) * 0.3
                    b.box(u, front - 0.015, high * r.uniform(0.1, 0.16), 0.13, 0.04, high * 0.3, red.WET, bevel=0.0)
        for x, y, size in ((-3.7, 2.7, 1.5), (4.0, 2.8, 1.6), (0.3, 3.55, 1.4)):
            b.lump(x, y, -0.05, (size, size * 0.8, size * 0.45), c.LEAF, sides=8, rough=0.18)


def _wet(b):
    """Water from the ground stands in the lowest place."""
    b.lathe(0.4, 0.95, 0.045, [(0.62, 0), (0.05, 0.004)], tuple(v * 0.8 for v in c.WATER), sides=11, wobble=0.2)
    red.heap(b, 3.15, 0.45, 0.02, 1.25)
    red.heap(b, -1.75, 0.95, 0.02, 0.85)
    r = b.rng
    for _ in range(10):
        x, y, size = r.uniform(-1.2, 2.4), r.uniform(-0.75, 0.0), r.uniform(0.12, 0.24)
        b.lump(x, y, 0.015, (size, size, size * 0.6), red.CLAY, sides=6, small=True)


def _frame(b, beams=True):
    for x in (X - 1.0, X + 1.0):
        for y in (Y - 0.8, Y + 0.8):
            sticks.fork(b, x, y, H - 0.05, 0.07, turn=90, bend=0.015)
    if beams:
        for y in (Y - 0.8, Y + 0.8):
            sticks.branch(b, (X - 1.25, y, H), (X + 1.25, y, H + 0.02), 0.055, bend=0.01, sides=6)


def _things(b, i):
    # Wet clay needs shade, so it lies on branches below the straw.
    for k in range(5):
        b.rod((X - 0.72 + k * 0.36, Y - 0.95, 0.03), (X - 0.72 + k * 0.36, Y + 0.95, 0.03), 0.035, c.BARK, sides=5, end_color=c.PALE_WOOD)
    # The spades lie on a rail between forked branches.
    for x in (3.4, 4.1):
        for y in (-1.75, -0.85):
            b.rod((x, y, 0), (x, y, 0.24), 0.05, c.BARK, sides=6)
        b.rod((x, -1.85, 0.262), (x, -0.75, 0.262), 0.035, c.PALE_WOOD, sides=5)
    yard.basket(b, 0.45, -1.3, 0.02, 0.6, fill=red.CLAY[0])
    yard.basket(b, 1.15, -1.6, 0.02, 0.52)
    yard.block(b, 2.6, -2.45, 0.4, 0.2)
    i.lathe(X - 0.98, Y - 0.95, 1.05, [(0.05, 0), (0.12, 0.08), (0.1, 0.22), (0.04, 0.3)], p.HIDE, sides=7)
