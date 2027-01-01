"""The charcoal mound: a dome of earth over logs that glow slowly inside."""

import math

from kit import furniture, palette as c, props, roofs, stages

MX, MY = 0.6, 0.9
DOME = [(1.75, 0), (1.68, 0.45), (1.42, 0.95), (0.95, 1.35), (0.4, 1.56), (0.18, 1.6)]
EARTH = c.rgb("5C4433")


def build(m):
    b = m.body
    _ground(b)
    _foot(b)
    b.lathe(MX, MY, 0.02, DOME, EARTH, sides=14)
    b.lathe(MX, MY, 1.6, [(0.2, 0), (0.15, 0.08), (0.08, 0.08)], c.SOOT, sides=8)
    _things(b, m.interior)
    # A small roof keeps the charcoal dry.
    for x in (1.5, 3.4):
        for y, high in ((-2.8, 2.2), (-1.2, 2.6)):
            furniture.post(b, x, y, 0, high - 0.1, 0.12, color=c.WOOD, stone=False)
    roofs.board_roof(m.roof, 1.5, -2.8, 3.4, -1.2, 2.2, 0.4, eave=0.25, side=0.2)
    m.marker("Door", -0.4, -3.4, 0)
    m.work((MX, -1.45, 0.02, 180))
    m.marker("Store", -0.5, -2.2, 0.02)
    m.marker("Smoke", MX, MY, 1.9)
    m.marker("StockWood_3x1x4_posts", -2.5, 0.3, 0.02, 90)
    m.marker("StockCharcoal_2x1x2_each3", 2.4, -2.1, 0.07)
    m.marker("SiteWood_3x1x3", 1.4, -4.4, 0)
    m.marker("SiteStraw_2x1x2", -2.2, -4.4, 0)
    one, two, three = m.stages
    stages.marked(one, MX - 1.6, MY - 1.6, MX + 1.6, MY + 1.6, pile=False)
    for part in (two, three):
        _ground(part)
        _foot(part)
        _stack(part)
    three.lathe(MX, MY, 0.02, DOME[:3], EARTH, sides=14)


def _ground(b):
    furniture.ground(b, [(-3.5, -2.8), (0, -3.2), (3.5, -2.8), (3.6, 0.5), (3.0, 3.3), (0, 3.6), (-3.1, 3.2), (-3.6, 0.4)], 0.02)


def _foot(b):
    """The ends of the logs show all around, below the earth."""
    for k in range(18):
        a = math.tau * k / 18
        x, y = math.cos(a), math.sin(a)
        b.rod((MX + x * 1.5, MY + y * 1.5, 0.12), (MX + x * 1.86, MY + y * 1.86, 0.12), 0.1, c.BARK, sides=6, end_color=c.SOOT)


def _stack(b):
    for k in range(10):
        a = math.tau * k / 10
        b.rod((MX + math.cos(a) * 1.3, MY + math.sin(a) * 1.3, 0), (MX + math.cos(a) * 0.25, MY + math.sin(a) * 0.25, 1.45), 0.12, c.BARK, sides=6, end_color=c.PALE_WOOD)


def _things(b, i):
    b.lump(2.6, 2.3, 0, (1.0, 0.9, 0.45), [EARTH, c.EARTH[0]], sides=9, rough=0.15)
    for k in range(3):
        b.lump(-2.4 + k * 0.4, 2.5, 0, (0.7, 0.8, 0.35), c.STRAW, sides=8, rough=0.12)
    props.tool(i, 2.9, 1.3, 0, "shovel", turn=20, tilt=10, length=1.3)
    props.bush(b, -3.0, 2.4, 0, 0.55)
