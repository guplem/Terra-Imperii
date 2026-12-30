"""The stone pit: two people break rock with picks in a rough hollow. It has no crane and no cut wall, and it is smaller than a hut."""

import math

from kit import palette as c, props, stages

from shared import sticks, straw, yard

RAIL = (-2.35, -2.0)  # the picks lean here
STOCK = (0.55, -1.95)
HEAP = (2.0, -0.85)  # what the picks broke, before somebody carries it
X, Y, H = -2.1, -0.45, 1.72  # the small roof
WORK = ((-0.75, 0.75), (0.95, 0.8))
FLOOR = tuple(v * 0.78 for v in c.ROCK[3])  # wet ground from below the grass, darker than all around it
EDGE = tuple(v * 0.68 for v in c.ROCK[3])
DEEP = tuple(v * 0.58 for v in c.ROCK[3])
RAW = [tuple(v * k for v in c.ROCK[n]) for n, k in ((1, 0.92), (3, 0.95), (1, 1.02), (0, 0.9))]  # rock that no sun made pale yet


def build(m):
    b = m.body
    _ground(b)
    _rock(b, 2)
    _loose(b)
    _heap(b)
    _roof(m.roof)
    _seat(m.interior)
    _things(b)
    m.marker("Door", 0.0, -2.75, 0)
    m.work(*((x, y, 0.02, 180) for x, y in WORK))
    m.marker("Store", -0.6, -1.2, 0.02)
    m.marker("Corner1", -3, -3, 0)
    m.marker("Corner2", 3, 3, 0)
    m.marker("StockStone_2x2x2", *STOCK, 0.02)
    m.marker("StockStonePick_1x1x2", *RAIL, 0.3)
    m.marker("SiteWood_3x1x2", 0.6, -3.75, 0)
    _site(m.stages)


def _site(parts):
    """The rock is there from the start. People break it down from the front."""
    one, two, three = parts
    stages.marked(one, -2.5, -2.0, 2.5, 0.9, pile=False, earth=False)
    for n, part in enumerate(parts):
        _rock(part, n)
    for part in (two, three):
        _ground(part)
    _posts(two)
    _loose(three)
    _heap(three)
    _roof(three)
    _seat(three)


def _ground(b):
    yard.field_stones(b, [(-2.6, -2.0), (-0.9, -2.7), (1.6, -2.6), (2.7, -1.4), (2.75, 0.8), (-2.75, 0.9)], 6, keep=[(0, -2.5, 0.8), (*STOCK, 1.0), (*HEAP, 1.1), (*RAIL, 0.8), (X, Y, 1.0), (0.1, 0.4, 1.5)])
    b.yard([(-2.5, -1.9, 0), (-0.8, -2.5, 0), (1.7, -2.4, 0), (2.6, -1.3, 0), (2.7, 1.2, 0), (-2.7, 1.2, 0)], FLOOR)
    # The lowest place is before the rock, where the people stand.
    b.lathe(0.15, 0.75, 0.006, [(1.72, 0), (1.5, 0.006), (0.05, 0.007)], EDGE, sides=17, wobble=0.14)
    b.lathe(0.12, 0.9, 0.014, [(1.3, 0), (1.1, 0.006), (0.05, 0.007)], DEEP, sides=15, wobble=0.14)


def _rock(b, cuts):
    """A half ring of broken rock, high behind and low at both ends. The earth and the grass above it hang over the edge."""
    with b.seeded(23):
        r = b.rng
        count = 11
        for k in range(count):
            turn = math.pi * (k + 0.5) / count
            side = abs(math.cos(turn))
            high = (1.5 - 0.95 * side**1.6) * r.uniform(0.82, 1.14)
            x, y = 0.05 + 2.42 * math.cos(turn), 0.72 + 1.42 * math.sin(turn)
            wide = r.uniform(1.0, 1.32)
            b.lump(x, y, -0.12, (wide, wide * 0.9, high), RAW, sides=r.choice((6, 7)), rough=0.24, vary=0.09)
            # Only the back is as high as a person's belt, so the grass is there.
            if side < 0.86:
                b.lump(x * 1.02, y + 0.42, high * 0.62, (wide * 1.05, 0.85, high * 0.3), c.EARTH, sides=8, rough=0.2)
                b.lump(x * 1.02, y + 0.5, high * 0.76, (wide * 1.12, 0.9, 0.28), c.LEAF, sides=8, rough=0.24)
            if cuts and side < 0.8:
                size = r.uniform(0.5, 0.72)
                b.lump(x * 0.9, y - 0.52, -0.06, (size, size, high * r.uniform(0.3, 0.52)), RAW, sides=6, rough=0.26, vary=0.09)
            elif not cuts and side < 0.6:
                b.lump(x * 0.75, y - 0.75, -0.08, (0.95, 0.9, high * 0.5), RAW, sides=7, rough=0.22, vary=0.08)
        props.bush(b, -1.95, 2.5, 0.6, 0.5)
        props.bush(b, 1.5, 2.6, 0.8, 0.42)


def _loose(b):
    """What the picks broke off lies at the foot of the rock, but not where the two people stand."""
    r = b.rng
    for _ in range(30):
        turn = r.uniform(0.12, math.pi - 0.12)
        far = r.uniform(0.62, 0.86)
        x, y = 0.05 + 2.3 * far * math.cos(turn), 0.65 + 1.3 * far * math.sin(turn)
        if min(math.dist((x, y), place) for place in WORK) < 0.5:
            continue
        size = r.uniform(0.12, 0.3)
        b.lump(x, y, 0.0, (size, size, size * 0.7), c.ROCK, sides=6, small=size < 0.2)


def _heap(b):
    """The sign of the place from far: a heap of small pale stones, and the basket that carries them."""
    x, y = HEAP
    with b.seeded(5):
        r = b.rng
        b.lump(x, y, -0.05, (1.35, 1.25, 0.62), c.ROCK, sides=9, rough=0.12)
        for ring, count, high in ((0.62, 11, 0.02), (0.46, 9, 0.2), (0.28, 6, 0.36), (0.06, 2, 0.5)):
            for k in range(count):
                turn = math.tau * (k + r.uniform(-0.25, 0.25)) / count
                size = r.uniform(0.23, 0.34)
                b.lump(x + ring * math.cos(turn), y + ring * math.sin(turn) * 0.92, high, (size, size * r.uniform(0.8, 1), size * 0.8), c.STONE, sides=6, rough=0.2, small=True)
    yard.basket(b, x - 0.05, y - 1.05, 0.02, 0.58, fill=c.STONE[1])
    for dx, dy in ((-0.1, 0.03), (0.09, -0.06), (0.03, 0.12)):
        b.lump(x - 0.05 + dx, y - 1.05 + dy, 0.36, (0.2, 0.19, 0.15), c.STONE, sides=6, small=True)


def _posts(b):
    for x in (X - 0.62, X + 0.62):
        for y in (Y - 0.6, Y + 0.6):
            sticks.fork(b, x, y, H - 0.03, 0.06, turn=90, bend=0.015)


def _roof(b):
    """A little straw for the shade. The posts belong to it: without the straw, they would look like something else."""
    _posts(b)
    for y in (Y - 0.6, Y + 0.6):
        sticks.branch(b, (X - 0.85, y, H), (X + 0.85, y, H + 0.02), 0.05, bend=0.01, sides=6)
    with b.placed(X, Y, 0):
        straw.Roof(b, 0.75, 0.72, H + 0.08, 0.8, eave=0.3, ridge=0.25, points=26, layers=3, power=0.62, sag=0.04).draw()


def _seat(b):
    """Who rests sits on a piece of a trunk, in the shade."""
    yard.block(b, X + 0.15, Y + 0.1, 0.36, 0.24)


def _things(b):
    x, y = RAIL
    for side in (x - 0.3, x + 0.3):
        for end in (y - 0.4, y + 0.4):
            b.rod((side, end, 0), (side, end, 0.24), 0.045, c.BARK, sides=6)
        b.rod((side, y - 0.48, 0.262), (side, y + 0.48, 0.262), 0.035, c.BARK, sides=5)
