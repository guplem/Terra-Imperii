"""The armory: a low strong house with racks. The painted shields on its front say from far what it keeps."""

import math

from kit import furniture, palette as c, walls

from craft import frame
from craft.frame import FLOOR as F, Room
from shared import palette as p, sticks, yard

HALL = Room(-3.2, -1.75, 3.2, 3.35, 2.75, [
    [walls.gap(3.2, 1.5, 2.1, F)],
    [walls.slit(u, z=1.75, h=0.5) for u in (1.3, 3.8)],
    [walls.slit(u, z=1.75, h=0.5) for u in (1.6, 4.8)],
    [walls.slit(u, z=1.75, h=0.5) for u in (1.3, 3.8)],
], bays=1.6)
X0, Y0, X1, Y1 = HALL.x0, HALL.y0, HALL.x1, HALL.y1
PAINT = ((p.OCHRE_RED, p.LIME), (c.OCHRE, p.OCHRE_RED), (p.OCHRE_RED, c.OCHRE), (c.OCHRE, c.SOOT))
SIDE, LOW, HIGH = 2.52, 0.86, 1.52  # the shelves at the right wall
BACK = -0.35  # the shelf at the back wall


def build(m):
    b = m.body
    HALL.draw(b)
    frame.earth_floor(b, HALL)
    roof = HALL.roof(m.roof, 2.0, eave=0.42, ridge=0.7, layers=5, old=True)
    roof.draw()
    _front(b)
    _racks(m.interior)
    m.marker("Door", 0, Y0 - 1.3, 0)
    m.work((0, Y0 - 0.75, 0.02), (0, 0.6, F, 180))
    m.marker("Store", 0, 1.3, F)
    m.marker("Corner1", -4, -4, 0)
    m.marker("Corner2", 4, 4, 0)
    # The tools of one kind lie on each other at the left, the arms at the right and the back.
    for n, tool in enumerate(("StoneAxe", "StonePick", "WoodSpade", "WoodFieldTools", "StoneFieldTools")):
        m.marker(f"Stock{tool}_1x2x20", -2.3, -0.98 + n * 0.79, F)
    m.marker("StockShield_2x2x10", 2.02, -0.6, F)
    m.marker("StockSpear_1x10x1_each4", 1.8, 1.72, F, 90)
    m.marker("StockHardenedSpear_1x5x8", SIDE, 1.72, LOW, 90)
    m.marker("StockWoodSpear_1x5x8", SIDE, 1.72, HIGH, 90)
    m.marker("StockStoneSpear_1x5x8", BACK, 2.7, F)
    m.marker("StockSword_1x2x20", BACK - 0.45, 2.7, LOW)
    m.marker("StockSling_1x2x20", BACK + 0.5, 2.7, LOW)
    m.marker("SiteWood_5x1x3", 2.6, -4.95, 0)
    m.marker("SiteStone_2x1x2", 0.4, -4.9, 0)
    frame.site(m, [HALL], [roof], _open)


def _open(part, stage):
    if stage == 3:
        _shed(part)


def _shield(b, x, z, size, colors):
    """A round shield of boards and hide on the wall, with a painted ring and a knob of wood."""
    y = Y0 - 0.12
    ring, sign = colors
    b.rod((x, y + 0.03, z), (x, y - 0.03, z), size, c.DARK_WOOD, sides=22)
    b.rod((x, y - 0.03, z), (x, y - 0.05, z), size * 0.93, ring, sides=22)
    b.rod((x, y - 0.05, z), (x, y - 0.066, z), size * 0.56, sign, sides=18)
    b.rod((x, y - 0.066, z), (x, y - 0.082, z), size * 0.4, ring, sides=16)
    b.lump(x, y - 0.1, z - size * 0.13, (size * 0.3, size * 0.26, size * 0.28), c.WOOD, sides=9, rough=0.02)


def _shed(b):
    """A rack before the front, under the eave: long poles stand in it for the next spears."""
    for side in (-1, 1):
        x = side * 2.35
        for dx in (-0.62, 0.62):
            sticks.branch(b, (x + dx, Y0 - 0.62, -0.03), (x + dx, Y0 - 0.62, 0.86), 0.05, bend=0.01, sides=6)
        b.beam((x - 0.74, Y0 - 0.62, 0.8), (x + 0.74, Y0 - 0.62, 0.8), 0.07, 0.09, c.WOOD, bevel=0.01)


def _front(b):
    for n, x in enumerate((-2.5, -1.45, 1.45, 2.5)):
        _shield(b, x, 1.36 + (0.1 if n in (1, 2) else 0.0), 0.44, PAINT[n])
    # Two crossed spears over the door.
    for side in (-1, 1):
        a, e = (side * -0.95, Y0 - 0.13 - 0.03 * side, 2.2), (side * 0.95, Y0 - 0.13 - 0.03 * side, 2.62)
        b.rod(a, e, 0.026, c.PALE_WOOD, sides=6)
        way = [(q - o) / math.dist(a, e) for o, q in zip(a, e)]
        b.lump(e[0] + way[0] * 0.07, e[1], e[2] + way[2] * 0.07 - 0.05, (0.2, 0.05, 0.09), p.FLINT, sides=6, small=True)
    _shed(b)
    r = b.rng
    for side in (-1, 1):
        for k in range(5):
            x = side * 2.35 - 0.5 + k * 0.25
            b.rod((x, Y0 - 0.86 + r.uniform(-0.04, 0.04), 0.0), (x + r.uniform(-0.05, 0.05), Y0 - 0.5, 1.02 + r.uniform(0, 0.12)), 0.024, c.PALE_WOOD, sides=6, end_color=p.TOP)
    yard.block(b, 1.15, Y0 - 1.35, 0.46, 0.24)
    yard.axe(b, 1.17, Y0 - 1.35, 0.42)
    yard.field_stones(b, [(-3.6, -3.4), (-1.2, -3.8), (1.2, -3.8), (3.6, -3.4), (3.7, 3.7), (-3.7, 3.7)], 6, keep=[(0, -3.0, 1.1), (1.15, -3.1, 0.6), (-2.35, -2.5, 1.0), (2.35, -2.5, 1.0)])


def _shelf(i, x0, y0, x1, y1, z):
    """A shelf of boards."""
    i.box((x0 + x1) / 2, (y0 + y1) / 2, z - 0.05, x1 - x0, y1 - y0, 0.045, c.PALE_WOOD, bevel=0.0, bottom=True)


def _racks(i):
    x0, x1, y0, y1 = SIDE - 0.27, SIDE + 0.33, 0.7, 2.75
    for z in (LOW, HIGH):
        _shelf(i, x0, y0, x1, y1, z)
        # The wall carries these, so the long spears have the whole floor below.
        for y in (y0 + 0.03, y1 - 0.03):
            i.beam((x1, y, z - 0.42), (x0 + 0.08, y, z - 0.08), 0.06, 0.06, c.WOOD)
    _shelf(i, BACK - 1.0, 2.4, BACK + 1.0, 3.02, LOW)
    for x in (BACK - 1.04, BACK + 1.04):
        for y in (2.42, 3.0):
            i.box(x, y, F, 0.08, 0.08, LOW + 0.1 - F, c.WOOD, bevel=0.0)
