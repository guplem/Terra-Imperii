"""The first oven: a dome of clay on field stones, with a fire in its mouth, and a table for the dough under a roof of straw."""

import math

from kit import furniture, palette as c, stages

from shared import palette as p, red, sticks, straw, yard

OX, OY = -1.75, 0.95  # the middle of the dome
R = 1.12
FOOT = 0.42  # the top of the stones
X, Y = 1.75, 0.85  # the middle of the roof
H = 2.15


def build(m):
    b = m.body
    _ground(b)
    _foot(b)
    _dome(b)
    _mouth(b)
    _frame(b)
    with m.roof.placed(X, Y, 0):
        _roof(m.roof).draw()
    _table(b, m.interior)
    _things(b)
    m.marker("Door", 0.0, -3.7, 0)
    m.work((-1.75, -1.0, 0.02, 180), (1.6, -0.15, 0.02, 180), (0.1, -1.7, 0.02, 0))
    m.marker("Store", 0.55, -0.9, 0.02)
    m.marker("Corner1", -4, -4, 0)
    m.marker("Corner2", 4, 4, 0)
    m.marker("Smoke", OX, OY + 0.35, FOOT + 1.62)
    m.marker("StockFlour_2x2x1", 1.2, 1.8, 0.02)
    m.marker("StockWater_2x2x1", 2.35, 1.65, 0.02)
    m.marker("StockBread_2x1x2", 2.6, -1.7, 0.02)
    m.marker("StockWood_3x1x1_posts", -2.6, -2.3, 0)
    m.marker("SiteWood_3x1x2", 2.6, -4.9, 0)
    m.marker("SiteClay_4x1x1", -1.6, -4.8, 0)
    _site(m.stages)


def _roof(part):
    return straw.Roof(part, 1.35, 1.2, H + 0.1, 1.05, eave=0.4, ridge=0.32, points=34, layers=4, power=0.62, sag=0.04)


def _site(parts):
    """First the ring of stones, then half of the dome, then the whole dome without its smooth skin."""
    one, two, three = parts
    stages.marked(one, -2.9, -1.0, 2.9, 2.2, pile=False, earth=False)
    for part in parts:
        _ground(part)
        _foot(part)
    red.heap(one, 0.2, -0.9, 0.02, 1.0)
    for x in (X - 1.2, X + 1.2):
        for y in (Y - 1.0, Y + 1.0):
            yard.hole(one, x, y)
    # Bent branches carry the wet clay until the first fire burns them.
    for part in (two, three):
        _frame(part, beams=part is three)
        for k in range(5):
            a = math.pi * k / 5
            x, y = math.cos(a) * (R - 0.06), math.sin(a) * (R - 0.06)
            part.bar([(OX - x, OY - y, FOOT), (OX - x * 0.72, OY - y * 0.72, FOOT + 0.75), (OX, OY, FOOT + 1.12), (OX + x * 0.72, OY + y * 0.72, FOOT + 0.75), (OX + x, OY + y, FOOT)], 0.03, c.PALE_WOOD, sides=5)
    red.heap(two, 0.2, -0.9, 0.02, 0.8)
    two.lathe(OX, OY, FOOT, [(R, 0), (R * 1.02, 0.3), (R * 0.93, 0.52), (R * 0.78, 0.5), (R * 0.8, 0)], lambda _ring, _side: two.pick(red.CLAY, 0.04), sides=14, top=False, wobble=0.03)
    _dome(three, wet=True)


def _ground(b):
    yard.field_stones(b, [(-3.5, -3.0), (0, -3.7), (3.5, -3.0), (3.8, 1.0), (3.2, 3.4), (-3.2, 3.4), (-3.8, 0.6)], 6, keep=[(0, -3.2, 1.0), (OX, OY, 1.8), (X, Y, 1.9), (-2.6, -2.3, 1.2), (2.6, -1.7, 1.0), (-1.75, -1.0, 0.7)])


def _foot(b):
    """Stones from the field keep the clay dry. Earth fills their middle."""
    r = b.rng
    for row, (count, z, far) in enumerate(((13, -0.04, R + 0.13), (12, 0.17, R + 0.06))):
        for k in range(count):
            a = math.tau * (k + row * 0.5) / count + r.uniform(-0.05, 0.05)
            wide = r.uniform(0.5, 0.62)
            with b.placed(OX + math.cos(a) * far, OY + math.sin(a) * far, z, turn=math.degrees(a) + 90):
                b.lump(0, 0, 0, (wide, wide * 0.72, 0.31), p.FIELD_STONE, sides=7, rough=0.09, smooth=True)
    b.lathe(OX, OY, 0, [(R + 0.08, 0), (R + 0.08, FOOT - 0.015)], p.WET, sides=14, bottom=False)


def _dome(b, wet=False):
    """Clay with straw in it. The fire made it pale."""
    shades = red.CLAY if wet else red.DRY
    rows = [(R, 0), (R * 1.03, 0.22), (R * 0.97, 0.55), (R * 0.8, 0.86), (R * 0.52, 1.08), (0.24, 1.17), (0.2, 1.3), (0.13, 1.3), (0.12, 1.2)]
    b.lathe(OX, OY, FOOT, rows, lambda ring, _side: c.SOOT if ring >= 7 else b.pick(shades, 0.03), sides=16, wobble=0.018, top=False)
    b.lathe(OX, OY, FOOT + 1.2, [(0.125, 0), (0.02, 0.004)], c.SOOT, sides=8)


def _mouth(b):
    """An arch of clay stands out from the dome, and a flat stone before it holds the hot loaves."""
    y = OY - R
    wide, high = 0.36, 0.56
    arch = [(OX + math.cos(a) * (wide + 0.1), y - 0.06, FOOT + 0.06 + max(0.0, math.sin(a)) * high) for a in (math.pi * k / 8 for k in range(9))]
    b.bar([(OX + wide + 0.1, y - 0.06, FOOT - 0.04), *arch, (OX - wide - 0.1, y - 0.06, FOOT - 0.04)], 0.12, red.DRY[2], sides=7)
    inside = [(OX + math.cos(a) * (wide + 0.06), y - 0.05, FOOT + 0.04 + math.sin(a) * (high - 0.02)) for a in (math.pi * k / 8 for k in range(9))]
    b.face(inside, c.SOOT)
    b.lump(OX, y - 0.3, FOOT - 0.12, (1.15, 0.66, 0.14), p.FIELD_STONE[2], sides=9, rough=0.06, small=True)
    # Old ashes, so that no flame hangs over the gap between the stone and the foot.
    b.lathe(OX, y - 0.12, FOOT - 0.1, [(0.3, 0), (0.3, 0.11), (0.24, 0.13)], c.SOOT, sides=9)
    furniture.fire(b, OX, y - 0.12, FOOT + 0.03, 0.46)


def _frame(b, beams=True):
    for x in (X - 1.2, X + 1.2):
        for y in (Y - 1.0, Y + 1.0):
            sticks.fork(b, x, y, H - 0.05, 0.08, turn=90, bend=0.015)
    if beams:
        for y in (Y - 1.0, Y + 1.0):
            sticks.branch(b, (X - 1.5, y, H), (X + 1.5, y, H + 0.02), 0.062, bend=0.01, sides=6)


def _table(b, i):
    """Half a trunk on two blocks. Round loaves of dough wait on it."""
    y = 0.62
    for x in (X - 0.62, X + 0.62):
        yard.block(b, x, y, 0.62, 0.17)
    b.box(X, y, 0.62, 1.9, 0.58, 0.09, c.PALE_WOOD, bevel=0.02, bottom=True)
    for k in range(4):
        i.lump(X - 0.72 + k * 0.33, y + 0.02 * (-1) ** k, 0.7, (0.25, 0.25, 0.13), c.LINEN, sides=7, rough=0.05, smooth=True)
    i.lathe(X + 0.68, y + 0.02, 0.71, [(0.09, 0), (0.17, 0.08), (0.15, 0.1)], c.WOOD, sides=9)
    i.lathe(X + 0.68, y + 0.02, 0.77, [(0.14, 0), (0.03, 0.03)], c.WHITE, sides=8)


def _things(b):
    # A long flat branch moves the bread, and a bundle of twigs lights the fire.
    b.rod((OX + 1.42, OY - 1.35, 0.02), (OX + 1.36, OY - 0.35, 1.75), 0.028, c.PALE_WOOD, sides=5)
    b.box(OX + 1.355, OY - 0.3, 1.72, 0.26, 0.035, 0.36, c.PALE_WOOD, bevel=0.0, bottom=True)
    b.rod((OX + 1.36, OY - 0.2, 0.0), (OX + 1.36, OY - 0.2, 1.62), 0.045, c.BARK, sides=6)
    straw.bundle(b, -3.15, -0.55, 0.02, 0.8, turn=80)
    yard.basket(b, 0.2, 0.35, 0.02, 0.5, fill=c.GRAIN)
