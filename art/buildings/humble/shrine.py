"""The first holy place: a figure of old oak under a small roof of straw, a flat stone for the gifts, and a laurel with ribbons."""

import math

from kit import furniture, palette as c, stages

from shared import palette as p, sticks, straw, yard

Y = 1.55  # the figure
H = 2.28


def roof(part):
    return straw.Roof(part, 1.15, 0.92, H + 0.1, 1.1, eave=0.4, ridge=0.3, points=32, layers=4, power=0.6, sag=0.04)


def build(m):
    b = m.body
    _ground(b)
    _circle(b)
    _frame(b)
    with m.roof.placed(0, Y, 0):
        thatch = roof(m.roof)
        thatch.draw()
    _figure(b)
    _altar(b, m.interior)
    _laurel(b)
    _garland(b)
    m.marker("Door", 0, -3.5, 0)
    # Three stand before the altar, and the others in a half circle behind them.
    places = [(-0.95, -0.95), (0.95, -0.95), (0.0, -1.25), (-1.9, -1.3), (1.9, -1.3), (-1.15, -2.0), (1.15, -2.0), (0.0, -2.25), (-2.35, -0.35)]
    m.work(*((x, y, 0.02, 180 + math.degrees(math.atan2(-x, 1.55 - y))) for x, y in places))
    m.marker("Store", 0.0, -1.7, 0.02)
    m.marker("Corner1", -4, -4, 0)
    m.marker("Corner2", 4, 4, 0)
    m.marker("SiteWood_3x1x3", 2.8, -5.0, 0)
    m.marker("SiteStone_2x1x1", 0.85, -4.9, 0)
    m.marker("SiteStraw_2x1x2", -1.35, -4.8, 0)
    _site(m.stages)


def _site(parts):
    one, two, three = parts
    stages.marked(one, -2.6, -2.4, 2.6, 2.6, pile=False, earth=False)
    for x in (-1.0, 1.0):
        for y in (Y - 0.75, Y + 0.75):
            yard.hole(one, x, y)
    one.rod((-1.6, -0.6, 0.2), (0.3, -0.9, 0.2), 0.2, c.DARK_WOOD, sides=9, end_color=c.PALE_WOOD)
    for part in (two, three):
        _ground(part)
        _circle(part)
        _frame(part, beams=part is three)
    two.rod((-1.6, -0.6, 0.2), (0.3, -0.9, 0.2), 0.2, c.DARK_WOOD, sides=9, end_color=c.PALE_WOOD)
    _figure(three)
    with three.placed(0, Y, 0):
        roof(three).poles(three, count=8)


def _ground(b):
    yard.field_stones(b, [(-2.7, -2.6), (-1.0, -3.3), (1.0, -3.3), (2.7, -2.6), (3.25, 0), (2.7, 2.5), (0.6, 3.2), (-2.6, 2.6), (-3.25, 0.2)], 0)


def _circle(b):
    """Stones mark the holy ground. The front is open."""
    r = b.rng
    for k in range(17):
        a = math.radians(-58 + 296 * k / 16)
        far = 3.12 * r.uniform(0.97, 1.03)
        sticks.stones(b, [(math.cos(a) * far, math.sin(a) * far)], r.uniform(0.3, 0.52))


def _frame(b, beams=True):
    for x in (-1.0, 1.0):
        for y in (Y - 0.75, Y + 0.75):
            sticks.fork(b, x, y, H - 0.05, 0.08, turn=90, bend=0.015)
    if beams:
        for y in (Y - 0.75, Y + 0.75):
            sticks.branch(b, (-1.3, y, H), (1.3, y, H + 0.02), 0.06, bend=0.01, sides=6)


def _figure(b):
    # It is as tall as a person on its stone, so its face shows below the straw.
    with b.placed(0, Y * (1 - 1.06), 0, scale=1.06):
        _carved(b)


def _carved(b):
    """A trunk with a face: a calm brow, a long nose, and hands on the belly. Red earth colors its cheeks."""
    b.lump(0, Y, -0.03, (1.05, 0.85, 0.3), p.FIELD_STONE, sides=9, rough=0.1)
    b.lathe(0, Y, 0.2, [(0.24, 0), (0.225, 0.5), (0.25, 0.8), (0.155, 0.94), (0.19, 1.05), (0.2, 1.25), (0.15, 1.4), (0.05, 1.46)], c.WOOD[2], sides=10, wobble=0.02)
    y = Y - 0.19
    b.box(0, y + 0.0, 1.26, 0.055, 0.07, 0.17, c.PALE_WOOD, bevel=0.0, bottom=True)
    b.box(0, y - 0.0, 1.425, 0.25, 0.06, 0.04, c.DARK_WOOD, bevel=0.0, bottom=True)
    b.box(0, y + 0.02, 1.2, 0.11, 0.04, 0.022, c.SOOT, bevel=0.0, bottom=True)
    for s in (-1, 1):
        b.box(s * 0.072, y + 0.012, 1.36, 0.05, 0.04, 0.03, p.LIME, bevel=0.0, bottom=True)
        b.box(s * 0.1, y + 0.03, 1.27, 0.06, 0.04, 0.05, p.OCHRE_RED, bevel=0.0, bottom=True)
        b.bar([(s * 0.23, Y - 0.02, 1.02), (s * 0.27, Y - 0.12, 0.8), (s * 0.06, Y - 0.27, 0.72)], [0.05, 0.048, 0.04], c.PALE_WOOD, sides=5)
    # A crown of leaves.
    b.bar([(math.cos(a) * 0.185, Y + math.sin(a) * 0.185, 1.52) for a in (math.tau * k / 9 for k in range(9))], [0.04, 0.055, 0.045] * 3, c.LEAF[1], sides=5, closed=True)


def _altar(b, i):
    """A flat stone on two others. Gifts of the season lie on it."""
    for x in (-0.42, 0.42):
        b.lump(x, 0.05, -0.03, (0.42, 0.5, 0.52), p.FIELD_STONE, sides=7, rough=0.1, small=True)
    b.lump(0, 0.05, 0.44, (1.5, 0.85, 0.2), p.FIELD_STONE[2], sides=10, rough=0.07, small=True)
    top = 0.62
    yard.basket(i, -0.38, 0.08, top, 0.3, fill=c.FRUIT[0])
    i.lathe(0.42, 0.0, top, [(0.06, 0), (0.12, 0.06), (0.1, 0.07)], c.WOOD, sides=8)
    i.lathe(0.42, 0.0, top + 0.05, [(0.095, 0), (0.02, 0.02)], c.GRAIN, sides=7)
    for k in range(3):
        i.lathe(0.02 + k * 0.05, 0.12 - k * 0.03, top + 0.02 + 0.045 * (k == 1), [(0.03, 0), (0.05, 0.03), (0.02, 0.06)], c.BREAD, sides=6)
    # A small fire of twigs burns in a ring of stones before the altar.
    for k in range(6):
        a = math.tau * k / 6
        b.lump(1.75 + math.cos(a) * 0.27, 0.35 + math.sin(a) * 0.27, -0.02, (0.24, 0.24, 0.18), p.FIELD_STONE, sides=5, small=True)
    furniture.fire(b, 1.75, 0.35, 0.03, 0.34)


def _laurel(b):
    """People tie a ribbon to it for each wish."""
    r = b.rng
    x, y = -2.05, 1.5
    b.bar([(x, y, -0.05), (x + 0.05, y, 0.6), (x - 0.04, y + 0.03, 1.2), (x + 0.03, y, 1.75)], [0.1, 0.075, 0.065, 0.045], c.BARK, sides=6)
    b.bar([(x + 0.0, y, 0.95), (x + 0.3, y - 0.14, 1.3), (x + 0.42, y - 0.2, 1.6)], [0.05, 0.04, 0.03], c.BARK, sides=5)
    for u, v, z, size in ((0, 0.05, 1.45, 1.15), (0.42, -0.18, 1.45, 0.72), (-0.36, -0.1, 1.4, 0.7), (0.02, 0.0, 2.0, 0.78)):
        b.lump(x + u, y + v, z, (size, size, size * 0.85), c.LEAF, sides=8, rough=0.2)
    for k, (u, v, z) in enumerate(((0.3, -0.52, 1.52), (-0.16, -0.5, 1.6), (-0.52, -0.38, 1.5), (0.62, -0.38, 1.5), (0.08, -0.52, 1.85))):
        shade = (c.RED, p.LIME, c.YELLOW)[k % 3]
        long = r.uniform(0.35, 0.5)
        with b.placed(x + u, y + v, z, turn=r.uniform(-25, 25)):
            b.box(0, 0, -long, 0.055, 0.02, long, shade, bevel=0.0, bottom=True)


def _garland(b):
    """Leaves and flowers hang in a bow under the front beam."""
    y = Y - 0.86
    line = [(-0.92 + 0.23 * k, y, H - 0.08 - 0.3 * math.sin(math.pi * k / 8)) for k in range(9)]
    b.bar(line, [0.045, 0.06, 0.05, 0.065, 0.05, 0.065, 0.05, 0.06, 0.045], c.LEAF[0], sides=5)
    for k in (1, 3, 5, 7):
        x, _y, z = line[k]
        b.lathe(x, y - 0.05, z - 0.05, [(0.05, 0), (0.07, 0.04), (0.03, 0.08)], (c.RED, c.YELLOW)[k // 2 % 2], sides=6)
