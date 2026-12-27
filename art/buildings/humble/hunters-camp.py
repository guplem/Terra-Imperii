"""The camp of the hunters: a low roof of branches and bark, a rack for the spears, a pole for the game, and a skin that dries."""

import math

from kit import palette as c, stages

from shared import palette as p, sticks, yard

# The roof leans against a rail between two forks, and it falls to the back.
X0, X1, FRONT, BACK = -3.1, -0.1, 0.25, 2.2
HIGH, LOW = 2.15, 0.75
RACK = (1.0, 1.75)  # the middle of the rack


def build(m):
    b = m.body
    _ground(b)
    _frame(b)
    _bark(m.roof)
    _rack(b)
    _pole(b)
    _skin(b)
    _things(b, m.interior)
    m.marker("Door", 0.2, -2.7, 0)
    m.work((-1.0, -0.75, 0.02, 180), (1.3, 0.55, 0.02, 0))
    m.marker("Store", 0.3, 0.3, 0.02)
    m.marker("Corner1", -4, -3, 0)
    m.marker("Corner2", 4, 3, 0)
    m.marker("StockMeat_2x1x2", 2.75, -1.15, 0.5)
    m.marker("StockWoodSpear_1x3x1", 0.35, RACK[1], 0.06, 90)
    m.marker("StockStoneSpear_1x3x1", 1.35, RACK[1], 0.06, 90)
    m.marker("SiteWood_3x1x2", -2.6, -3.9, 0)
    m.marker("SiteStraw_2x1x1", 1.6, -3.9, 0)
    _site(m.stages)


def _site(parts):
    one, two, three = parts
    stages.marked(one, -3.2, -1.4, 3.2, 2.3, pile=False, earth=False)
    for x in (X0, X1):
        yard.hole(one, x, FRONT)
    one.rod((-1.6, -0.5, 0.1), (0.9, -0.2, 0.1), 0.1, c.BARK, sides=8, end_color=c.PALE_WOOD)
    for part in (two, three):
        _ground(part)
        _frame(part, poles=part is three)
    for x, y in ((-2.2, 1.0), (-1.2, 1.3)):
        two.lump(x, y, 0, (0.8, 0.9, 0.4), c.LEAF, sides=7)
    _pole(three)


def _ground(b):
    yard.field_stones(b, [(-3.5, -1.9), (-1.0, -2.8), (1.6, -2.75), (3.6, -1.8), (3.7, 1.6), (2.6, 2.7), (-0.4, 2.75), (-3.4, 2.6), (-3.8, 0.4)], 6, keep=[(0.2, -2.3, 1.1), (-1.6, 0.6, 2.2), (2.75, -1.15, 1.1), (1.0, 1.4, 1.6), (-1.0, -1.2, 1.0)])


def _z(y):
    return HIGH + (LOW - HIGH) * (y - FRONT) / (BACK - FRONT)


def _frame(b, poles=True):
    for x in (X0, X1):
        sticks.fork(b, x, FRONT, HIGH - 0.15, 0.08, turn=90, bend=0.02)
        b.rod((x, BACK, -0.05), (x, BACK, LOW + 0.02), 0.055, c.BARK, sides=6, end_color=c.PALE_WOOD)
        sticks.stones(b, [(x + 0.15, FRONT - 0.04), (x - 0.13, FRONT + 0.09)], 0.22)
    sticks.branch(b, (X0 - 0.35, FRONT, HIGH - 0.06), (X1 + 0.35, FRONT, HIGH - 0.03), 0.065, bend=0.015, sides=7)
    if poles:
        for k in range(6):
            x = X0 + (X1 - X0) * k / 5
            sticks.branch(b, (x, FRONT - 0.4, _z(FRONT - 0.4) - 0.02), (x + 0.04, BACK + 0.25, _z(BACK + 0.25) - 0.02), 0.04, c.WOOD, bend=0.012, sides=5, parts=2)


def _bark(part):
    """Pieces of bark lie like tiles. Two skins and some branches with leaves lie over them."""
    r = part.rng
    rows, count = 5, 7
    top, end = FRONT - 0.46, BACK + 0.32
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
            rings = [[(x + u * half, y, _z(y) + lift * (1.5 if y == a else 1) + bend) for u, bend in ((-1, 0.0), (0, 0.07), (1, 0.0), (0.0, 0.03))] for y in (a, b)]
            part.loft(rings, lambda ring, side, shade=shade: shade if side < 2 else tuple(v * 0.7 for v in shade), smooth=False, bottom=True)
    lean = math.degrees(math.atan(slope))
    for k in range(11):
        x, y = r.uniform(X0 - 0.1, X1 + 0.1), top + (end - top) * (0.1 + 0.82 * (k % 4) / 3) + r.uniform(-0.1, 0.1)
        with part.placed(x, y, _z(y) + 0.12, turn=r.uniform(-60, 60)):
            with part.placed(tilt=lean):
                part.lump(0, 0, 0, (r.uniform(0.45, 0.8), r.uniform(0.35, 0.6), 0.13), p.MOSS if k % 3 else c.LEAF, sides=7, rough=0.3, small=True)
    for y in (0.75, 1.75):
        sticks.branch(part, (X0 - 0.35, y, _z(y) + 0.3), (X1 + 0.35, y, _z(y) + 0.31), 0.04, c.BARK, bend=0.012, sides=5)


def _rack(b):
    """The spears lie in the forks of two low posts, away from the wet grass."""
    x, y = RACK
    for side in (-1.45, 1.45):
        for z in (0.0,):
            b.rod((x + side * 0.95, y - 0.36, z), (x + side * 0.95, y + 0.36, z + 0.03), 0.05, c.BARK, sides=6, end_color=c.PALE_WOOD)
    b.rod((x, y - 0.36, 0.0), (x, y + 0.36, 0.02), 0.045, c.BARK, sides=6, end_color=c.PALE_WOOD)


def _pole(b):
    """The game lies on a low table of branches, below a bar with cords."""
    x, y = 2.75, -1.15
    for sx in (-0.85, 0.85):
        for sy in (-0.42, 0.42):
            b.rod((x + sx, y + sy, 0), (x + sx * 0.97, y + sy * 0.95, 0.44), 0.045, c.BARK, sides=6)
        b.rod((x + sx * 0.98, y - 0.5, 0.42), (x + sx * 0.98, y + 0.5, 0.42), 0.04, c.WOOD, sides=6)
    for k in range(7):
        b.rod((x - 0.98, y - 0.42 + k * 0.14, 0.462), (x + 0.98, y - 0.42 + k * 0.14, 0.462), 0.038, c.PALE_WOOD if k % 2 else c.WOOD, sides=5, end_color=c.PALE_WOOD)


def _skin(b):
    """A skin dries in a frame of four branches."""
    x, y = 3.2, 1.2
    with b.placed(x, y, 0, turn=-68):
        for side in (-1, 1):
            sticks.branch(b, (side * 0.72, 0.08, -0.05), (side * 0.66, -0.12, 1.85), 0.045, bend=0.02, sides=6)
        for z in (0.32, 1.62):
            sticks.branch(b, (-0.9, 0.05 - z * 0.1, z), (0.9, 0.05 - z * 0.1, z + 0.02), 0.04, bend=0.015, sides=6)
        outline = [(-0.32, 0.46), (0.0, 0.52), (0.32, 0.46), (0.46, 0.62), (0.36, 0.95), (0.46, 1.36), (0.22, 1.46), (0.0, 1.38), (-0.22, 1.46), (-0.46, 1.36), (-0.36, 0.95), (-0.46, 0.62)]
        front = [(u, 0.02 - w * 0.1 - 0.012, w) for u, w in outline]
        back = [(u, 0.02 - w * 0.1 + 0.012, w) for u, w in outline]
        with b.solid():
            b.face(front, p.HIDE[2])
            b.face(back[::-1], p.HIDE[1])
        for u, w in ((-0.46, 0.62), (0.46, 0.62), (-0.46, 1.36), (0.46, 1.36)):
            b.rod((u, 0.02 - w * 0.1, w), (u * 1.45, 0.03 - w * 0.1, w + (0.08 if w > 1 else -0.06)), 0.012, c.STRAW, sides=4)


def _things(b, i):
    # Beds of leaves and hide for the noon rest, a block to work the flint, and a bag.
    for x in (-2.45, -1.2):
        i.lump(x, 1.25, 0.02, (1.0, 1.15, 0.16), p.OLD, sides=9, rough=0.14)
        i.box(x, 1.25, 0.14, 0.62, 0.8, 0.085, p.HIDE, bevel=0.03, jitter=0.04)
    yard.block(b, -1.0, -1.35, 0.42, 0.27)
    r = b.rng
    for _ in range(8):
        a, far = r.uniform(0, 6.28), r.uniform(0.36, 0.62)
        b.lump(-1.0 + math.cos(a) * far, -1.35 + math.sin(a) * far, 0.0, (0.11, 0.09, 0.05), p.FLINT, sides=5, rough=0.2, small=True)
    b.lump(-1.02, -1.33, 0.41, (0.2, 0.16, 0.12), p.FLINT, sides=6, rough=0.15, small=True)
    i.lathe(X1 - 0.02, FRONT - 0.13, 1.15, [(0.05, 0), (0.13, 0.08), (0.11, 0.24), (0.04, 0.32)], p.HIDE, sides=7)
