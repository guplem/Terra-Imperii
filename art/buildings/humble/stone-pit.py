"""The stone pit: a low rock in the grass that two people break with picks. It has no crane, and it is smaller than a hut."""

import math

from kit import palette as c, props, stages

from shared import sticks, straw, yard

RAIL = (-2.3, -1.45)  # the picks lean here
HEAP = (0.75, -1.75)


def build(m):
    b = m.body
    _ground(b)
    _rock(b, 2)
    _loose(b)
    _screen(b)
    _mat(m.roof)
    _seat(m.interior)
    _things(b)
    m.marker("Door", 0.0, -2.75, 0)
    m.work((-0.75, 0.75, 0.02, 180), (0.95, 0.8, 0.02, 180))
    m.marker("Store", -0.6, -1.2, 0.02)
    m.marker("Corner1", -3, -3, 0)
    m.marker("Corner2", 3, 3, 0)
    m.marker("StockStone_2x2x2", *HEAP, 0.02)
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
    _loose(three)
    _screen(three)
    _mat(three)
    _seat(three)


def _ground(b):
    yard.field_stones(b, [(-2.6, -2.0), (-0.9, -2.7), (1.6, -2.6), (2.7, -1.4), (2.75, 0.8), (-2.75, 0.9)], 5, keep=[(0, -2.5, 0.8), (*HEAP, 1.0), (*RAIL, 0.9), (0.1, 0.4, 1.5)])
    b.yard([(-2.5, -1.9, 0), (-0.8, -2.5, 0), (1.7, -2.4, 0), (2.6, -1.3, 0), (2.7, 1.2, 0), (-2.7, 1.2, 0)], c.ROCK[2])


def _rock(b, cuts):
    """The grass still grows on the top. The front is broken in rough steps, and not cut in straight ones."""
    with b.seeded(23):
        r = b.rng
        for k in range(6):
            x = -2.3 + 4.6 * (k + 0.5) / 6
            side = abs(x) / 2.3
            high = 1.12 * (1 - 0.55 * side**2) * r.uniform(0.9, 1.08)
            front = 1.62 + 0.35 * side**2 + r.uniform(0.0, 0.14) - (0.3 if cuts == 0 else 0.12 if cuts == 1 else 0)
            step = 0.38 + r.uniform(-0.05, 0.08) if cuts == 2 else 0.12
            b.box(x, (front + 2.9) / 2, -0.05, 0.82, 2.9 - front, high * 0.55, c.ROCK, bevel=0.1, jitter=0.07)
            b.box(x + r.uniform(-0.05, 0.05), (front + step + 2.9) / 2, high * 0.45, 0.8, 2.9 - front - step, high * 0.52, c.ROCK, bevel=0.12, jitter=0.08)
            b.lump(x, 2.55, high * 0.9, (0.98, 0.8, 0.22), c.LEAF, sides=8, rough=0.18)
        for x, y, size in ((-2.55, 2.0, 0.95), (2.5, 2.05, 1.05), (-1.9, 2.6, 0.8), (1.75, 2.6, 0.75)):
            b.lump(x, y, -0.05, (size, size * 0.85, size * 0.66), c.ROCK, sides=7, rough=0.2)
        props.bush(b, -2.3, 2.62, 0.45, 0.55)
        props.bush(b, 1.1, 2.66, 0.95, 0.42)


def _loose(b):
    """What the picks broke off lies at the foot of the rock, but not where the two people stand."""
    r = b.rng
    for _ in range(26):
        x, y = r.uniform(-2.4, 2.4), r.uniform(0.95, 1.5)
        if min(math.dist((x, y), place) for place in ((-0.75, 0.75), (0.95, 0.8))) < 0.5:
            continue
        size = r.uniform(0.12, 0.34)
        b.lump(x, y, 0.0, (size, size, size * 0.7), c.ROCK, sides=6, small=size < 0.2)
    for x, y, size in ((2.25, 0.35, 0.62), (2.05, -0.2, 0.42), (-2.35, 0.6, 0.55)):
        b.lump(x, y, 0.0, (size, size * 0.9, size * 0.66), c.ROCK, sides=7, rough=0.18)


def _screen(b):
    """Four thin posts for the mat. It keeps the sun from the water and the food."""
    for x in (-2.8, -1.6):
        for y, high in ((-0.95, 2.52), (0.5, 2.22)):
            sticks.fork(b, x, y, high, 0.05, turn=90, bend=0.015)
    for y, high in ((-0.95, 2.5), (0.5, 2.2)):
        sticks.branch(b, (-3.0, y, high), (-1.4, y, high + 0.02), 0.04, bend=0.01, sides=6)


def _mat(b):
    """Five strips of straw. No two are equally long, because somebody made them by hand."""
    ends = ((-1.3, 0.62), (-1.12, 0.8), (-1.26, 0.7), (-1.16, 0.84), (-1.34, 0.66))
    for k, (front, back) in enumerate(ends):
        x = -2.84 + 0.32 * k
        lift = 0.03 * (k % 2)
        b.beam((x, front, 2.6 + lift - 0.2 * (front + 1.25)), (x, back, 2.6 + lift - 0.2 * (back + 1.25)), 0.34, 0.07, c.STRAW, up=(0, 0, 1))


def _seat(b):
    """Who rests sits on straw in the shadow of the mat."""
    straw.bundle(b, -2.25, -0.35, 0.02, 0.6)


def _things(b):
    x, y = RAIL
    for end in (y - 0.42, y + 0.42):
        for side in (x - 0.32, x + 0.32):
            b.rod((side, end, 0), (side, end, 0.24), 0.045, c.BARK, sides=6)
    for side in (x - 0.32, x + 0.32):
        b.rod((side, y - 0.52, 0.262), (side, y + 0.52, 0.262), 0.035, c.PALE_WOOD, sides=5)
    yard.basket(b, 1.95, -0.85, 0.02, 0.5, fill=c.ROCK[1])
    yard.basket(b, -0.95, -1.75, 0.02, 0.46)
