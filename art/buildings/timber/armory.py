"""The armory: a low strong house with racks. The shields and the spears of the city are at its front, so a player sees from far how many it has."""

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
RACK, SPEARS, SHIELDS = 2.08, Y0 - 0.66, 1.28  # at each side of the door: the middle, the line of the spears, the height of the shields
SIDE, LOW, HIGH = 2.52, 0.86, 1.52  # the shelves at the right wall
BACK = -0.35  # the shelf at the back wall
BENCH = 0.5  # the low bench of the tools at the left wall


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
    # The tools of one kind lie on the bench at the left, and what a soldier takes is at the front.
    for n, tool in enumerate(("StoneAxe", "StonePick", "WoodSpade", "WoodFieldTools", "StoneFieldTools")):
        m.marker(f"Stock{tool}_1x2x5_each4", -2.3, -0.98 + n * 0.79, BENCH)
    m.marker("StockShield_2x2x1_each5_hung", RACK, Y0 - 0.14, SHIELDS)
    m.marker("StockShield_2x2x1_each5_hung_then2", -RACK, Y0 - 0.14, SHIELDS)
    m.marker("StockSpear_1x7x1_each6_upright", RACK, SPEARS + 0.02, 1.0)
    m.marker("StockHardenedSpear_1x14x1_each3_upright", -RACK, SPEARS + 0.02, 0.98)
    m.marker("StockWoodSpear_1x5x2_each4", SIDE, 1.72, LOW, 90)
    m.marker("StockStoneSpear_1x5x2_each4", SIDE, 1.72, HIGH, 90)
    m.marker("StockSword_1x2x5_each4", BACK - 0.45, 2.7, LOW)
    m.marker("StockSling_1x2x5_each4", BACK + 0.5, 2.7, LOW)
    m.marker("SiteWood_5x1x3", 2.6, -4.95, 0)
    m.marker("SiteStone_2x1x2", 0.4, -4.9, 0)
    # The goods of iron.
    m.marker("StockMetalAxe_1x1x6_each7", -2.35, -0.95, 0.02, 90)
    m.marker("StockMetalPick_1x1x6_each7", -2.35, -0.20, 0.02)
    m.marker("StockMetalSpade_1x1x6_each7", -2.35, 0.55, 0.02, 90)
    m.marker("StockMetalFieldTools_1x1x6_each7", -2.35, 2.20, 0.02, 90)
    frame.site(m, [HALL], [roof], _open)


def _open(part, stage):
    if stage == 3:
        _shed(part)


def _shed(b):
    """A rack at each side of the door. The spears of the city stand between its two rails, and an empty rack is empty."""
    for side in (-1, 1):
        x = side * RACK
        for dx in (-0.8, 0.8):
            sticks.branch(b, (x + dx, SPEARS, -0.03), (x + dx, SPEARS, 0.98), 0.05, bend=0.01, sides=6)
        for y in (SPEARS - 0.12, SPEARS + 0.09):
            b.beam((x - 0.9, y, 0.84), (x + 0.9, y, 0.84), 0.06, 0.08, c.WOOD, bevel=0.01)
        b.box(x, SPEARS - 0.015, -0.02, 1.74, 0.24, 0.05, c.DARK_WOOD, bevel=0.01)


def _front(b):
    """Pegs for the shields, and a painted board over the door. The board is the sign of the house, also when it is empty."""
    for side in (-1, 1):
        for dx in (-0.37, 0.37):
            for z in (SHIELDS - 0.37, SHIELDS + 0.37):
                b.rod((side * RACK + dx, Y0, z), (side * RACK + dx, Y0 - 0.13, z + 0.02), 0.022, c.DARK_WOOD, sides=6)
    y = Y0 - 0.14
    b.box(0, y, 2.2, 2.2, 0.06, 0.4, p.OCHRE_RED, bevel=0.01, bottom=True)
    for k in range(6):
        x = -0.9 + k * 0.36
        b.beam((x - 0.17, y - 0.035, 2.29), (x, y - 0.035, 2.51), 0.02, 0.05, p.LIME, bevel=0.0)
        b.beam((x, y - 0.035, 2.51), (x + 0.17, y - 0.035, 2.29), 0.02, 0.05, p.LIME, bevel=0.0)
    _shed(b)
    yard.block(b, 1.15, Y0 - 1.35, 0.46, 0.24)
    yard.axe(b, 1.17, Y0 - 1.35, 0.42)
    yard.field_stones(b, [(-3.6, -3.4), (-1.2, -3.8), (1.2, -3.8), (3.6, -3.4), (3.7, 3.7), (-3.7, 3.7)], 6, keep=[(0, -3.0, 1.1), (1.15, -3.1, 0.6), (-2.35, -2.5, 1.0), (2.35, -2.5, 1.0)])


def _shelf(i, x0, y0, x1, y1, z):
    """A shelf of boards."""
    i.box((x0 + x1) / 2, (y0 + y1) / 2, z - 0.05, x1 - x0, y1 - y0, 0.045, c.PALE_WOOD, bevel=0.0, bottom=True)


def _racks(i):
    _shelf(i, -2.86, -1.42, -1.74, 2.62, BENCH)
    for y in (-1.36, 0.6, 2.56):
        for x in (-2.8, -1.8):
            i.box(x, y, F, 0.09, 0.09, BENCH - 0.05 - F, c.WOOD, bevel=0.0)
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
