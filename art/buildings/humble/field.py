"""The first farm: a large chest of woven sticks under a small roof of split wood, a plough, and a man of straw against the birds."""

import math

from kit import furniture, palette as c, props, stages

from shared import palette as p, sticks, straw, yard

X, Y = 0.55, 1.1  # the middle of the chest
W, D = 1.12, 0.82
H, LOW = 2.1, 1.5  # the roof falls to the back


def _z(y):
    return H + (LOW - H) * (y - Y + D) / (2 * D)


def _roof(part):
    """Boards that an axe split from a trunk. The upper ones lie over the gaps, and two poles with ropes hold them."""
    r = part.rng
    front, back = Y - D - 0.42, Y + D + 0.36
    for layer in range(2):
        count = 7 - layer
        for k in range(count):
            x = X + (k - (count - 1) / 2) * 0.42 + r.uniform(-0.03, 0.03)
            y0, y1 = front + r.uniform(-0.1, 0.08), back + r.uniform(-0.08, 0.12)
            up = 0.1 + 0.075 * layer + r.uniform(0, 0.012)
            part.beam((x, y0, _z(y0) + up), (x + r.uniform(-0.05, 0.05), y1, _z(y1) + up), r.uniform(0.29, 0.35), 0.06, part.pick(c.PALE_WOOD if r.random() < 0.6 else c.WOOD, 0.08))
    for y in (Y - 0.45, Y + 0.6):
        sticks.branch(part, (X - 1.55, y, _z(y) + 0.25), (X + 1.55, y, _z(y) + 0.26), 0.045, c.BARK, bend=0.012, sides=6)
        for x in (X - 1.2, X + 1.2):
            sticks.tie(part, (x, y, _z(y) + 0.25), (1, 0, 0), 0.06, turns=2)
    straw.bundle(part, X + 0.75, Y - 0.1, _z(Y - 0.1) + 0.2, 0.7, turn=20)


def build(m):
    b = m.body
    _ground(b)
    _frame(b)
    _roof(m.roof)
    _chest(b, m.interior)
    _plough(b)
    _scarecrow(b)
    _things(b)
    m.marker("Door", 0.0, -2.75, 0)
    m.work((0.55, -0.35, 0.02, 180), (-1.0, -1.1, 0.02, 200))
    m.marker("Store", 0.3, -0.3, 0.02)
    m.marker("Corner1", -3, -3, 0)
    m.marker("Corner2", 3, 3, 0)
    m.marker("StockGrain_3x2x1_each3", X, Y, 0.3)
    m.marker("StockWoodFieldTools_1x1x2", 2.05, -1.3, 0.3)
    m.marker("StockStoneFieldTools_1x1x2", 2.05, -0.85, 0.3)
    # The goods of iron.
    m.marker("StockMetalFieldTools_1x1x2", 2.10, -0.90, 0.02, 90)
    _site(m.stages)


def _site(parts):
    """First the marks, then the posts and the floor of the chest, then its walls and the poles of the roof."""
    one, two, three = parts
    stages.marked(one, -2.0, -1.2, 2.0, 2.0, pile=False, earth=False)
    for x in (X - W, X + W):
        for y in (Y - D, Y + D):
            yard.hole(one, x, y)
    for k in range(4):
        one.rod((-1.5, -0.5 + k * 0.2, 0.1), (0.3, -0.45 + k * 0.2, 0.1), 0.06, c.BARK, sides=6, end_color=c.PALE_WOOD)
    for part in (two, three):
        _ground(part)
        _frame(part, beams=part is three)
        _bottom(part)
    straw.bundle(two, -1.2, 0.8, 0.02, 0.8)
    straw.bundle(two, -1.55, 0.6, 0.02, 0.75, turn=50)
    _sides(three)
    for x in (X - 1.15, X, X + 1.15):
        sticks.branch(three, (x, Y - D - 0.3, _z(Y - D - 0.3) + 0.03), (x, Y + D + 0.25, _z(Y + D + 0.25) + 0.03), 0.045, c.WOOD, bend=0.01, sides=5)


def _ground(b):
    yard.field_stones(b, [(-2.6, -2.2), (-0.8, -2.8), (1.4, -2.75), (2.75, -1.8), (2.8, 1.2), (2.3, 2.6), (-0.6, 2.75), (-2.5, 2.4), (-2.8, 0.2)], 6, keep=[(0.8, -2.3, 1.4), (X, Y, 1.5), (0, -1.6, 0.9), (2.05, -1.1, 0.8)])


def _frame(b, beams=True):
    for x in (X - W, X + W):
        for y in (Y - D, Y + D):
            sticks.fork(b, x, y, _z(y) - 0.06, 0.07, turn=90, bend=0.015)
    if beams:
        for y in (Y - D, Y + D):
            sticks.branch(b, (X - W - 0.2, y, _z(y)), (X + W + 0.2, y, _z(y) + 0.02), 0.055, bend=0.01, sides=6)


def _bottom(b):
    for x in (X - 0.7, X + 0.7):
        b.rod((x, Y - 0.72, 0.1), (x, Y + 0.72, 0.1), 0.1, c.BARK, sides=6, end_color=c.PALE_WOOD)
    for k in range(6):
        b.box(X, Y - 0.6 + k * 0.24, 0.2, 2.0, 0.215, 0.06, c.PALE_WOOD if k % 2 else c.WOOD, bevel=0.0)


def _sides(b):
    """The front is low, so an arm reaches the sacks."""
    x0, x1, y0, y1 = X - 1.0, X + 1.0, Y - 0.7, Y + 0.7
    sticks.woven(b, (x0, y0), (x1, y0), 0.26, 0.6, posts=5, row=0.11)
    sticks.woven(b, (x1, y0 + 0.06), (x1, y1 - 0.06), 0.26, 0.95, posts=3, row=0.14)
    sticks.woven(b, (x1, y1), (x0, y1), 0.26, 1.1, posts=5, row=0.14)
    sticks.woven(b, (x0, y1 - 0.06), (x0, y0 + 0.06), 0.26, 0.95, posts=3, row=0.14)


def _chest(b, i):
    _bottom(b)
    _sides(b)
    # Ears of the last harvest hang from the front beam, for the next year.
    for k in range(4):
        x = X - 0.75 + k * 0.5
        i.lathe(x, Y - D, H - 0.5, [(0.1, 0), (0.07, 0.16), (0.02, 0.26), (0.05, 0.42)], [c.GRAIN, p.NEW[1]], sides=6)


def _plough(b):
    """A plough of wood: one bent branch, with a hard point of burned oak and a handle."""
    with b.placed(-1.75, 1.2, 0, turn=62):
        b.bar([(0.55, 0, 0.03), (0.1, 0, 0.12), (-0.35, 0, 0.42), (-0.95, 0, 0.62), (-1.7, 0, 0.66)], [0.05, 0.08, 0.075, 0.06, 0.05], c.PALE_WOOD, sides=6)
        b.bar([(0.12, 0, 0.12), (0.3, 0, 0.5), (0.36, 0, 0.88), (0.52, 0, 0.98)], [0.05, 0.045, 0.04, 0.035], c.WOOD, sides=6)
        b.rod((0.5, 0, 0.035), (0.78, 0, 0.02), 0.045, c.SOOT, sides=5, radius_b=0.012)
        b.rod((-1.66, -0.3, 0.7), (-1.66, 0.3, 0.7), 0.04, c.WOOD, sides=5)
        sticks.tie(b, (-1.66, 0, 0.68), (0, 1, 0), 0.06, turns=2)
        b.rod((-1.6, 0.12, 0), (-1.62, 0.0, 0.62), 0.035, c.BARK, sides=5)


def _scarecrow(b):
    """It wears an old tunic and a hat of straw, and it is a little crooked."""
    with b.placed(-2.05, -1.55, 0, turn=24, roll=4):
        b.rod((0, 0, -0.05), (0, 0, 1.75), 0.04, c.BARK, sides=6)
        sticks.branch(b, (-0.72, 0, 1.32), (0.72, 0, 1.4), 0.033, c.BARK, bend=0.01, sides=5)
        b.lathe(0, 0, 0.62, [(0.3, 0), (0.25, 0.3), (0.21, 0.68), (0.09, 0.84)], c.RED, sides=8, wobble=0.06)
        for s in (-1, 1):
            b.lathe(s * 0.72, 0, 1.12 + s * 0.04, [(0.1, 0), (0.05, 0.16), (0.04, 0.26)], p.NEW, sides=6, smooth=False, wobble=0.1)
            b.beam((s * 0.12, 0, 1.36 + s * 0.01), (s * 0.56, 0, 1.36 + s * 0.035), 0.15, 0.17, c.RED)
        b.lathe(0, 0, 0.5, [(0.2, 0), (0.12, 0.2)], p.NEW, sides=7, smooth=False, wobble=0.1)
        b.lathe(0, 0, 1.47, [(0.08, 0), (0.145, 0.1), (0.13, 0.24), (0.06, 0.31)], c.SACK, sides=8)
        b.lathe(0, 0, 1.68, [(0.34, 0), (0.31, 0.035), (0.13, 0.08), (0.1, 0.2), (0.03, 0.23)], p.OLD, sides=9, smooth=False, bottom=True, wobble=0.05)
        for s in (-1, 1):
            b.box(s * 0.05, -0.14, 1.61, 0.028, 0.02, 0.035, c.SOOT, bevel=0.0, bottom=True)


def _things(b):
    # Two forked branches carry a rail, and the tools lie there. A block of wood is the seat.
    for x in (1.7, 2.4):
        b.rod((x, -1.5, 0), (x, -1.5, 0.24), 0.05, c.BARK, sides=6)
        b.rod((x, -0.65, 0), (x, -0.65, 0.24), 0.05, c.BARK, sides=6)
        b.rod((x, -1.62, 0.262), (x, -0.53, 0.262), 0.035, c.PALE_WOOD, sides=5)
    yard.basket(b, -0.95, 0.35, 0.02, 0.56, fill=c.GRAIN)
    yard.basket(b, 2.4, 0.75, 0.02, 0.44)
    straw.bundle(b, 2.3, 1.9, 0.02, 0.85, turn=20)
    straw.bundle(b, 2.0, 2.2, 0.02, 0.8, turn=70)
    yard.block(b, -0.6, -1.75, 0.38, 0.2)
