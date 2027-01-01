"""The first camp of the wood cutters: a block with an axe, a trunk on crossed branches, and a small roof of bark and leaves."""

import math

from kit import palette as c, stages

from shared import palette as p, sticks, yard

# The roof leans against a rail between two forks, and it falls to the back.
X0, X1, FRONT, BACK = -2.55, 0.05, 0.55, 2.45
HIGH, LOW = 2.3, 0.95


def build(m):
    b = m.body
    _ground(b)
    _frame(b)
    _leaves(m.roof)
    _trunk(b)
    _chop(b)
    _things(b, m.interior)
    m.marker("Door", -0.2, -2.75, 0)
    m.work((-1.2, -0.7, 0.02, 180), (1.35, -0.55, 0.02, 180), (-1.35, 1.0, 0.02))
    m.marker("Store", 0.55, 0.35, 0.02)
    m.marker("Corner1", -3, -3, 0)
    m.marker("Corner2", 3, 3, 0)
    m.marker("StockStoneAxe_1x1x2", -0.75, 1.25, 0.06, 90)
    m.marker("StockWood_4x1x6_posts", 1.7, 1.55, 0, 90)
    # The goods of iron.
    m.marker("StockMetalAxe_1x1x1_each2", -0.75, 1.20, 0.02, 90)
    _site(m.stages)


def _site(parts):
    one, two, three = parts
    stages.marked(one, -2.1, -1.4, 2.1, 2.1, pile=False, earth=False)
    for x in (X0, X1):
        yard.hole(one, x, FRONT)
    one.rod((-1.0, -0.6, 0.13), (1.4, -0.2, 0.13), 0.13, c.BARK, sides=8, end_color=c.PALE_WOOD)
    for part in (two, three):
        _ground(part)
        _frame(part, poles=part is three)
    two.rod((0.8, -1.4, 0.16), (2.6, -1.1, 0.16), 0.16, c.BARK, sides=8, end_color=c.PALE_WOOD)
    for x, y in ((-1.7, 1.3), (-0.9, 1.5)):
        two.lump(x, y, 0, (0.8, 0.9, 0.4), c.LEAF, sides=7)
    _trunk(three)
    yard.block(three, -1.2, -1.45, 0.52, 0.3)


def _ground(b):
    yard.field_stones(b, [(-2.6, -2.3), (-0.6, -2.85), (1.6, -2.7), (2.8, -1.6), (2.85, 1.4), (2.4, 2.75), (0, 2.8), (-2.6, 2.75), (-2.85, 0.3)], 5, keep=[(0.8, -2.3, 1.4), (1.7, 1.55, 1.3), (-1.2, -1.2, 1.0), (1.5, -1.2, 1.1), (-0.2, -2.3, 0.6)])


def _z(y):
    return HIGH + (LOW - HIGH) * (y - FRONT) / (BACK - FRONT)


def _frame(b, poles=True):
    for x in (X0, X1):
        sticks.fork(b, x, FRONT, HIGH - 0.15, 0.085, turn=90, bend=0.015)
        b.rod((x, BACK, -0.05), (x, BACK, LOW + 0.02), 0.06, c.BARK, sides=6, end_color=c.PALE_WOOD)
        sticks.stones(b, [(x + 0.15, FRONT - 0.04), (x - 0.13, FRONT + 0.09)], 0.22)
    sticks.branch(b, (X0 - 0.3, FRONT, HIGH - 0.06), (X1 + 0.3, FRONT, HIGH - 0.03), 0.07, bend=0.012, sides=7)
    if poles:
        for k in range(5):
            x = X0 + (X1 - X0) * k / 4
            sticks.branch(b, (x, FRONT - 0.35, _z(FRONT - 0.35) - 0.02), (x + 0.04, BACK + 0.25, _z(BACK + 0.25) - 0.02), 0.042, c.WOOD, bend=0.01, sides=5, parts=2)


def _leaves(part):
    """Large pieces of bark lie like tiles, and branches with leaves lie on them."""
    r = part.rng
    rows, count = 5, 6
    top, end = FRONT - 0.42, BACK + 0.32
    wide = (X1 - X0 + 0.7) / count
    slope = (LOW - HIGH) / (BACK - FRONT)
    for row in range(rows):  # from the low edge to the high one
        low = end + (top - end) * row / rows
        high = end + (top - end) * min(1.0, (row + 1.35) / rows)
        for k in range(count):
            x = X0 - 0.35 + (k + 0.5) * wide + r.uniform(-0.05, 0.05) + (0.12 if row % 2 else -0.05)
            half = wide * r.uniform(0.52, 0.62)
            a, b = low + r.uniform(-0.06, 0.1), high
            lift = 0.045 + 0.022 * (k % 2) + 0.007 * (row % 2)
            shade = part.pick(c.BARK if r.random() < 0.6 else c.WOOD, 0.06)
            # Bark is bent as it was around the trunk.
            rings = [[(x + u * half, y, _z(y) + lift * (1.5 if y == a else 1) + bend) for u, bend in ((-1, 0.0), (0, 0.07), (1, 0.0), (0.0, 0.03))] for y in (a, b)]
            part.loft(rings, lambda ring, side, shade=shade: shade if side < 2 else tuple(v * 0.7 for v in shade), smooth=False, bottom=True)
    for k in range(9):
        x, y = r.uniform(X0 - 0.1, X1 + 0.1), top + (end - top) * (0.12 + 0.8 * (k % 4) / 3) + r.uniform(-0.1, 0.1)
        with part.placed(x, y, _z(y) + 0.12, turn=r.uniform(-60, 60), tilt=0):
            with part.placed(roll=0, tilt=math.degrees(math.atan(slope))):
                part.lump(0, 0, 0, (r.uniform(0.4, 0.75), r.uniform(0.35, 0.6), 0.13), p.MOSS if k % 3 else c.LEAF, sides=7, rough=0.3, small=True)
    # Two poles hold the leaves in the wind.
    for y in (1.0, 2.0):
        sticks.branch(part, (X0 - 0.35, y, _z(y) + 0.3), (X1 + 0.35, y, _z(y) + 0.31), 0.04, c.BARK, bend=0.012, sides=5)


def _trunk(b):
    """A trunk on two crosses of branches, half cut."""
    for x in (0.85, 2.15):
        for s in (-1, 1):
            sticks.branch(b, (x, -1.32 - s * 0.38, -0.03), (x, -1.32 + s * 0.26, 0.98), 0.05, bend=0.015, sides=6, parts=2)
        sticks.tie(b, (x, -1.35, 0.52), (1, 0, 0), 0.09, turns=2)
    b.rod((0.35, -1.36, 0.76), (1.78, -1.36, 0.77), 0.15, c.BARK, sides=9, end_color=c.PALE_WOOD)
    b.rod((1.82, -1.36, 0.77), (2.65, -1.36, 0.78), 0.148, c.BARK, sides=9, end_color=c.PALE_WOOD)
    b.rod((1.77, -1.36, 0.7), (1.83, -1.36, 0.7), 0.085, c.PALE_WOOD, sides=7)
    b.lump(1.8, -1.36, 0, (0.7, 0.55, 0.07), c.PALE_WOOD, sides=8, small=True)


def _chop(b):
    yard.block(b, -1.2, -1.45, 0.52, 0.3)
    yard.axe(b, -1.12, -1.45, 0.49, turn=14)
    # Split pieces and chips lie around the block.
    r = b.rng
    for x, y, turn in ((-1.8, -1.2, 20), (-1.75, -1.55, -35), (-0.7, -1.85, 60), (-1.95, -1.4, 5)):
        with b.placed(x, y, 0.02, turn=turn):
            b.loft([[(-0.24, -0.09, 0), (-0.24, 0.09, 0), (-0.24, 0, 0.14)][::-1], [(0.24, -0.09, 0), (0.24, 0.09, 0), (0.24, 0, 0.14)][::-1]], lambda _r, s: c.BARK[0] if s == 2 else c.PALE_WOOD[s % 3], smooth=False, bottom=True)
    for _ in range(9):
        a, far = r.uniform(0, 6.28), r.uniform(0.4, 0.75)
        with b.placed(-1.2 + math.cos(a) * far, -1.45 + math.sin(a) * far, 0.022, turn=r.uniform(0, 180)):
            b.box(0, 0, 0, 0.11, 0.06, 0.02, c.PALE_WOOD, bevel=0.0)


def _things(b, i):
    # A dry bed of leaves for the noon rest, a bag of hide, and wood for the fire in the corner.
    i.lump(-1.75, 1.45, 0.02, (1.25, 1.0, 0.16), p.OLD, sides=9, rough=0.14)
    i.box(-1.75, 1.5, 0.14, 0.8, 0.6, 0.085, p.HIDE, bevel=0.03, jitter=0.04)
    i.lathe(-2.35, 0.55, 1.2, [(0.05, 0), (0.13, 0.08), (0.11, 0.24), (0.04, 0.32)], p.HIDE, sides=7)
    i.box(-0.75, 1.25, 0.02, 0.5, 1.05, 0.03, p.OLD, bevel=0.0)
    for k in range(4):
        b.rod((-2.4 + k * 0.02, -0.15 + k * 0.17, 0.09), (-1.85 + k * 0.03, -0.1 + k * 0.17, 0.09), 0.07, c.BARK, sides=6, end_color=c.PALE_WOOD)

