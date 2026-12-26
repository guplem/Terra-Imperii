"""The first well: a hole that people dug, a ring of stones from the field, and a rope over a branch under a hat of straw."""

import math

from kit import palette as c, stages

from shared import palette as p, sticks, straw, yard

DEEP = tuple(v * 0.62 for v in c.WATER)  # the water is far down, in the shade
R = 0.82
H = 1.95


def build(m):
    b = m.body
    _ground(b)
    _ring(b)
    _posts(b)
    _rope(b)
    _hat(m.roof)
    _around(b)
    m.marker("Door", 0, -2.6, 0, 180)
    m.work((0, -1.25, 0.03, 180), (1.6, -1.35, 0.03, 200))
    m.marker("Store", -0.85, -1.75, 0.03)
    m.marker("Corner1", -2.15, -2.15, 0)
    m.marker("Corner2", 2.15, 2.15, 0)
    m.marker("StockWater_8x1x1_bend138", 0, 0, 0.03)
    m.marker("SiteWood_2x1x1", 2.9, -3.0, 0)
    m.marker("SiteStone", 1.0, -3.0, 0)
    _site(m.stages)


def _site(parts):
    """First the hole with its earth, then the ring of stones, then the posts."""
    one, two, three = parts
    stages.marked(one, -1.45, -1.45, 1.45, 1.45, pile=False, earth=False)
    one.lathe(0, 0, 0.02, [(0.95, 0), (0.85, 0.13), (0.7, 0.13), (0.62, 0.02)], c.EARTH[0], sides=12, smooth=False, top=False, wobble=0.05)
    one.lathe(0, 0, 0.02, [(0.66, 0), (0.1, 0.012)], c.SOOT, sides=12)
    one.lump(-1.35, 1.0, 0, (1.0, 0.9, 0.5), c.EARTH, sides=8)
    sticks.branch(one, (0.4, -0.3, 0.02), (0.62, -0.45, 1.5), 0.04, c.PALE_WOOD, bend=0.02, sides=5)  # a digging stick
    for part in (two, three):
        _ground(part)
        _ring(part)
    for part in (two, three):
        part.lump(-1.4, 1.1, 0, (0.9, 0.8, 0.35), c.EARTH, sides=8)
        sticks.stones(part, [(1.35, -1.2), (1.65, -0.9), (1.3, 1.3)], 0.36)
    _posts(three)


def _ground(b):
    yard.field_stones(b, [(-1.9, -1.8), (0, -2.1), (1.9, -1.8), (2.1, 0), (1.8, 1.8), (0, 2.05), (-1.85, 1.8), (-2.1, 0)], 0)


def _ring(b):
    """Two rows of round stones. No stone is like its neighbor."""
    r = b.rng
    for row, (count, z, size) in enumerate(((11, -0.03, 0.5), (10, 0.25, 0.46))):
        for k in range(count):
            a = math.tau * (k + row * 0.5) / count + r.uniform(-0.06, 0.06)
            wide = size * r.uniform(0.9, 1.12)
            with b.placed(math.cos(a) * R, math.sin(a) * R, z, turn=math.degrees(a) + 90):
                b.lump(0, 0, 0, (wide, wide * 0.8, 0.34 * r.uniform(0.92, 1.1)), p.FIELD_STONE, sides=7, rough=0.09, smooth=True)
    b.lathe(0, 0, 0.0, [(0.72, 0.0), (0.7, 0.42)], p.WET, sides=12, top=False)
    b.lathe(0, 0, 0.0, [(0.62, 0.42), (0.62, 0.05)][::-1], p.WET, sides=12, top=False)
    b.lathe(0, 0, 0.06, [(0.66, 0), (0.05, 0.004)], DEEP, sides=12)


def _posts(b):
    for x in (-1.18, 1.18):
        sticks.fork(b, x, 0.1, H - 0.05, 0.085, turn=90, bend=0.02)
        sticks.stones(b, [(x * 1.12, -0.08), (x * 1.1, 0.29)], 0.25)
    sticks.branch(b, (-1.45, 0.1, H + 0.02), (1.45, 0.1, H + 0.05), 0.075, bend=0.012, sides=7)


def _rope(b):
    """The rope lies in a groove of the branch. Its other end has a knot around the post."""
    z = H + 0.05
    b.bar([(0.12, -0.03, 0.72), (0.12, -0.02, z - 0.05), (0.12, 0.1, z + 0.085), (0.13, 0.22, z - 0.05), (0.7, 0.24, 1.35), (1.13, 0.16, 0.95)], 0.018, p.ROPE, sides=4)
    sticks.tie(b, (1.18, 0.1, 0.95), (0, 0, 1), 0.105)
    _bucket(b, 0.12, -0.03, 0.42)


def _bucket(b, x, y, z):
    """A bag of hide with a hoop of wood."""
    b.lathe(x, y, z, [(0.05, 0), (0.15, 0.07), (0.17, 0.2), (0.15, 0.27)], p.HIDE, sides=8, bottom=True, top=False)
    b.lathe(x, y, z + 0.2, [(0.15, 0), (0.05, 0.005)], c.SOOT, sides=8)
    b.bar([(x + math.cos(a) * 0.155, y + math.sin(a) * 0.155, z + 0.265) for a in (math.tau * k / 8 for k in range(8))], 0.02, c.PALE_WOOD, sides=4, closed=True)
    b.bar([(x - 0.15, y, z + 0.26), (x, y, z + 0.4), (x + 0.15, y, z + 0.26)], 0.015, p.ROPE, sides=4)


def _hat(part):
    with part.placed(0, 0.1, 0):
        thatch = straw.Roof(part, 1.15, 0.72, H + 0.22, 0.72, eave=0.34, ridge=0.4, points=30, layers=3, power=0.62, sag=0.04)
        thatch.draw()
        for x in (-0.85, 0.85):
            sticks.branch(part, (x, -0.8, H + 0.1), (x, 0.8, H + 0.1), 0.045, c.WOOD, bend=0.01, sides=5, parts=2)


def _around(b):
    # A flat stone to stand on, a hollow trunk for the animals, and grass where the water falls.
    b.lump(0, -1.22, -0.05, (0.95, 0.6, 0.11), p.FIELD_STONE, sides=8, rough=0.1)
    with b.placed(-1.82, -0.5, 0, turn=94, scale=0.8):
        b.bar([(-0.85, 0, 0.17), (0.85, 0, 0.17)], 0.2, c.BARK, sides=9)
        b.face([(-0.72, -0.12, 0.372), (0.72, -0.12, 0.372), (0.72, 0.12, 0.372), (-0.72, 0.12, 0.372)], c.WATER)
        for y in (-0.135, 0.135):
            b.box(0, y, 0.3, 1.56, 0.05, 0.1, c.PALE_WOOD, bevel=0.0)
        for x in (-0.76, 0.76):
            b.box(x, 0, 0.3, 0.08, 0.26, 0.1, c.PALE_WOOD, bevel=0.0)
    r = b.rng
    for x, y in ((-1.75, 1.35), (1.7, 1.45), (1.95, 0.75), (0.3, 1.9)):
        for _ in range(5):
            u, v = x + r.uniform(-0.14, 0.14), y + r.uniform(-0.14, 0.14)
            b.rod((u, v, 0), (u + r.uniform(-0.12, 0.12), v + r.uniform(-0.12, 0.12), r.uniform(0.25, 0.5)), 0.03, c.LEAF, sides=3, radius_b=0.004)
