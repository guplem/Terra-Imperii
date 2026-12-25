"""The camp of the gatherers: a roof of straw on four posts, with baskets, bundles and a drying rack."""

import math

from kit import furniture, palette as c, props, roofs, stages

W, D, H = 1.9, 1.35, 2.15
Y = 0.75


def build(m):
    b, i = m.body, m.interior
    _ground(b)
    _frame(b)
    roofs.thatch_roof(m.roof, -W, Y - D, W, Y + D, H + 0.08, 1.15, eave=0.42, layers=5, points=36, ridge_part=0.5)
    _back(b)
    # A low bench of trunks, where somebody cleans the roots.
    b.rod((-0.62, 1.6, 0.36), (0.62, 1.6, 0.36), 0.14, c.BARK, sides=8, end_color=c.PALE_WOOD)
    for x in (-0.45, 0.45):
        b.rod((x, 1.6, 0), (x, 1.6, 0.3), 0.08, c.WOOD, sides=6)
    props.basket(i, 0.2, 1.62, 0.5, 0.36, fill=c.LEAF)
    _rack(b)
    _baskets(b)
    # A mat for the things to sort, and two empty baskets that wait in each other.
    i.box(-0.1, 0.15, 0.03, 1.1, 0.75, 0.02, c.STRAW, bevel=0.0)
    props.basket(b, 2.45, -0.35, 0.02, 0.5, fill=c.STRAW[0], count=1)
    m.marker("Door", 0.0, -2.9, 0)
    m.marker("Store", 0.35, -0.95, 0.02, 180)
    m.work((-0.65, -0.95, 0.02, 180), (0.0, 0.9, 0.03, 180))
    m.marker("SiteStraw", -1.3, -4.3, 0)
    _site(m.stages)


def _site(parts):
    """First the marks and the holes, then the posts, then the poles of the roof."""
    one, two, three = parts
    stages.marked(one, -W, Y - D, W, Y + D, pile=False)
    for x in (-W, W):
        for y in (Y - D, Y + D):
            one.lathe(x, y, 0.02, [(0.3, 0), (0.24, 0.1), (0.14, 0.1), (0.12, 0.02)], c.EARTH[0], sides=8, smooth=False)
    for part in (two, three):
        _ground(part)
        _frame(part, beams=part is three)
    for k in range(3):
        two.lump(-0.8 + k * 0.75, 0.7, 0, (0.5, 1.0, 0.34), c.STRAW, sides=8, rough=0.12)
    top = H + 1.23
    three.rod((-1.25, Y, top), (1.25, Y, top), 0.06, c.WOOD, sides=6)
    for x in (-W, -0.65, 0.65, W):
        for side in (-1, 1):
            three.rod((x * 1.1, Y + side * (D + 0.3), H - 0.12), (x * 0.55, Y, top), 0.05, c.PALE_WOOD, sides=5)


def _ground(b):
    furniture.ground(b, [(-2.75, -1.7), (-0.9, -2.75), (1.1, -2.75), (2.75, -1.6), (2.8, 0.9), (2.5, 2.7), (0, 2.85), (-2.6, 2.7), (-2.85, 0.8)], 0.02)


def _frame(b, beams=True):
    for x in (-W, W):
        for y in (Y - D, Y + D):
            b.rod((x, y, 0), (x, y, H + 0.1), 0.085, c.BARK, sides=7, end_color=c.PALE_WOOD)
    if beams:
        for y in (Y - D, Y + D):
            b.rod((-W - 0.25, y, H + 0.05), (W + 0.25, y, H + 0.05), 0.07, c.WOOD, sides=6)
        for x in (-W, W):
            b.rod((x, Y - D - 0.2, H - 0.04), (x, Y + D + 0.2, H - 0.04), 0.065, c.WOOD, sides=6)


def _back(b):
    """A screen of woven sticks keeps the wind out at the back."""
    y = Y + D - 0.02
    for k in range(7):
        b.rod((-W + 0.3 + k * 0.533, y, 0), (-W + 0.3 + k * 0.533, y, 1.35), 0.03, c.WOOD, sides=5)
    for row in range(8):
        side = 0.04 if row % 2 else -0.04
        b.beam((-W + 0.1, y + side, 0.12 + row * 0.16), (W - 0.1, y - side, 0.12 + row * 0.16), 0.045, 0.12, c.PALE_WOOD if row % 3 else c.STRAW, ends=False)


def _baskets(b):
    """Empty baskets that wait for hands, and two bundles of straw for a seat."""
    for x, y, size, turn in ((-1.35, 0.15, 0.62, 0), (-1.3, 0.85, 0.55, 20), (1.35, 0.1, 0.6, 10)):
        props.basket(b, x, y, 0.02, size, fill=c.EARTH[2], count=0)
        b.bar([(x + math.cos(a) * size * 0.46, y + math.sin(turn) * 0.02, 0.02 + size * 0.5 + math.sin(a) * size * 0.38) for a in (math.pi * k / 7 for k in range(8))], (0.03, 0.03), c.STRAW, up=(0, 1, 0))
    for x, y in ((1.2, 1.55), (1.5, 1.1)):
        b.rod((x, y, 0.02), (x, y, 0.42), 0.13, c.STRAW, sides=9, radius_b=0.12)
        b.rod((x, y, 0.42), (x, y, 0.85), 0.12, c.STRAW, sides=9, radius_b=0.2)
        b.rod((x, y, 0.38), (x, y, 0.46), 0.135, c.WOOD, sides=9)


def _rack(b):
    """Herbs dry beside the camp."""
    for y in (-1.0, 0.55):
        b.rod((-2.45, y, 0), (-2.45, y, 1.4), 0.04, c.WOOD, sides=5)
    b.rod((-2.45, -1.15, 1.36), (-2.45, 0.7, 1.36), 0.032, c.PALE_WOOD, sides=5)
    for k in range(5):
        b.lathe(-2.45, -0.75 + k * 0.28, 0.9 + b.rng.uniform(0, 0.07), [(0.02, 0), (0.09, 0.12), (0.06, 0.34), (0.02, 0.43)], [c.LEAF[k % 4], c.STRAW[0]], sides=5)
