"""The smelter: a tall oven of clay, with bellows that drive air into the fire."""

import math

from kit import furniture, palette as c, props, roofs, stages

OX, OY = 0.4, 1.2
CLAY = c.rgb("B07650")
OVEN = [(1.25, 0), (1.15, 0.8), (0.9, 1.7), (0.66, 2.6), (0.6, 2.95), (0.72, 3.05), (0.42, 3.05), (0.35, 2.9)]


def build(m):
    b = m.body
    _ground(b)
    b.lathe(OX, OY, 0.02, OVEN, CLAY, sides=14)
    for z, r in ((0.75, 1.17), (1.65, 0.93)):
        b.bar([(OX + math.cos(math.tau * k / 14) * r, OY + math.sin(math.tau * k / 14) * r, z) for k in range(14)], (0.06, 0.06), c.WOOD, closed=True, sides=5)
    _mouth(b)
    _bellows(b)
    _things(b, m.interior)
    # A small roof keeps the charcoal dry.
    for x in (2.1, 4.1):
        for y, high in ((-0.5, 2.2), (1.5, 2.6)):
            furniture.post(b, x, y, 0, high - 0.1, 0.12, color=c.WOOD, stone=False)
    roofs.board_roof(m.roof, 2.1, -0.5, 4.1, 1.5, 2.2, 0.4, eave=0.25, side=0.2)
    m.marker("Door", -0.3, -4.0, 0)
    m.work((-1.9, -0.9, 0.02, 180))
    m.marker("Store", 0.2, -2.6, 0.02)
    m.marker("Smoke", OX, OY, 3.25)
    m.marker("StockOre_2x1x2_each2", 2.9, -1.8, 0.07)
    m.marker("StockCharcoal_2x1x2_each2", 3.0, 0.4, 0.07, 90)
    m.marker("StockMetal_1x2x3", 1.3, -2.5, 0.02)
    m.marker("SiteWood_3x1x3", 1.8, -5.4, 0)
    m.marker("SiteStone_2x1x2", -1.0, -5.4, 0)
    m.marker("SiteClay_4x1x2", -3.2, -5.4, 0)
    one, two, three = m.stages
    stages.marked(one, OX - 1.4, OY - 1.4, OX + 1.4, OY + 1.4, pile=False)
    for part, high in ((two, 2), (three, 4)):
        _ground(part)
        part.lathe(OX, OY, 0.02, OVEN[:high], CLAY, sides=14)


def _ground(b):
    furniture.ground(b, [(-4.4, -3.6), (0, -4.1), (4.4, -3.5), (4.5, 0.5), (3.8, 4.1), (0, 4.5), (-4.0, 4.0), (-4.5, 0.4)], 0.02)


def _mouth(b):
    y = OY - 1.24
    b.face([(OX - 0.36, y, 0.04), (OX + 0.36, y, 0.04), (OX + 0.3, y + 0.04, 0.6), (OX, y + 0.07, 0.78), (OX - 0.3, y + 0.04, 0.6)], c.SOOT)
    for x in (-0.46, 0.46):
        b.box(OX + x, y, 0, 0.2, 0.24, 0.66, c.STONE, bevel=0.03)
    b.box(OX, y, 0.72, 1.14, 0.24, 0.18, c.STONE, bevel=0.03)
    furniture.fire(b, OX, y - 0.12, 0.03, 0.55)


def _bellows(b):
    """Two bags of hide with a board on each one, and a pipe of clay into the oven."""
    for y in (0.75, 1.55):
        b.box(-2.0, y, 0.02, 1.0, 0.6, 0.1, c.WOOD, bevel=0.02)
        b.lump(-2.0, y, 0.1, (0.95, 0.6, 0.45), [c.rgb("8E6241"), c.rgb("7A5236")], sides=9, rough=0.06)
        b.box(-2.05, y, 0.52, 0.75, 0.45, 0.06, c.PALE_WOOD, bevel=0.02)
        b.rod((-2.2, y, 0.58), (-2.35, y, 1.25), 0.035, c.WOOD, sides=5)
        b.rod((-1.55, y, 0.2), (OX - 1.05, OY + (y - OY) * 0.4, 0.3), 0.08, CLAY, sides=7, end_color=c.SOOT)


def _things(b, i):
    for k in range(10):
        s = b.rng.uniform(0.2, 0.42)
        b.lump(2.3 + b.rng.uniform(-0.5, 0.5), 2.7 + b.rng.uniform(-0.4, 0.4), 0, (s, s, s * 0.6), [c.SOOT, c.ROCK[3]], sides=5)
    props.tool(i, -3.4, 2.4, 0, "shovel", turn=15, tilt=10, length=1.3)
    props.amphora(i, -2.9, -1.9, 0.02, 0.65)
    props.bush(b, -3.7, 3.3, 0, 0.6)
    props.bush(b, 3.5, 3.4, 0, 0.55)
