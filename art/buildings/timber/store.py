"""The store: a barn on feet of stone. The floor of boards stays dry, and the wind goes below it."""

import math

from kit import furniture, palette as c, props, walls

from craft import frame
from craft.frame import Room
from craft.gable import Gable
from shared import palette as p, sticks, straw, yard

FLOOR, FOOT = 0.9, 0.78
HOIST = 6.15  # over the hatch
BARN = Room(-4.4, -4.2, 4.4, 5.6, 3.1, [
    [walls.gap(4.4, 2.3, 2.45, 0.12)],
    [walls.slit(u, z=2.0, h=0.6) for u in (2.45, 5.7, 7.4)],
    [walls.slit(u, z=2.0, h=0.6) for u in (2.6, 6.2)],
    [walls.slit(u, z=2.0, h=0.6) for u in (2.45, 5.7, 7.4)],
], bays=1.6, foot=FOOT)
X0, Y0, X1, Y1 = BARN.x0, BARN.y0, BARN.x1, BARN.y1


def build(m):
    b = m.body
    _feet(b, ready=True)
    BARN.mud(b)
    BARN.timber(b)
    roof = Gable(m.roof, BARN, 3.9)
    roof.draw()
    _doors(b)
    _platform(b)
    _things(b)
    with b.indoors():
        furniture.boards(b, X0 + 0.25, Y0 + 0.02, X1 - 0.25, Y1 - 0.25, FLOOR, 0.45, c.PALE_WOOD)
    _goods(m.interior)
    m.marker("Door", 0, Y0 - 2.9, 0)
    m.work((0, Y0 - 1.0, FLOOR), (0, 0.6, FLOOR, 180))
    m.marker("Store", 0, 3.4, FLOOR)
    for n, x in enumerate((-1.98, 1.98), 1):
        m.marker(f"Banner{n}", x, Y0 - 0.17, 3.3)
    # Wood, stone and bricks are too heavy for the floor. They stand beside the walls, so the site is wider than the model. The
    # rest stays dry in the bays, at the two sides of the way through the middle.
    m.marker("Corner1", -5.494, -7.518, 0)
    m.marker("Corner2", 6.271, 6.6, 0)
    m.marker("StockWood_3x1x8_posts_apart120_blocks4", 5.682, -3.048, 0, 90)
    m.marker("StockStone_3x1x4_each2_blocks4", -5.3, -3.989, 0, 90)
    m.marker("StockBricks_4x2x5_each2", -5.2, 5.5, 0, 90)
    m.marker("StockBlock_2x2x4_blocks5", -2.2, 6.2, 0)
    m.marker("StockGrain_6x3x2_each3", -3.024, 3.211, FLOOR, 90)
    m.marker("StockFlour_6x3x2_each3", -3.024, -0.812, FLOOR, 90)
    m.marker("StockBread_4x2x2", 3.035, 0.658, FLOOR, 90)
    for n, tool in enumerate(("StoneAxe", "StonePick", "WoodSpade", "WoodFieldTools", "StoneFieldTools")):
        m.marker(f"Stock{tool}_1x1x16", 3.153, -2.459 + (n - 2) * 0.5, FLOOR)
    m.marker("StockWool_2x2x2_each10", 3.153, 2.894, FLOOR)
    m.marker("StockClothes_2x2x2_each10", 1.8, -2.4, FLOOR)
    m.marker("StockStraw_1x3x6_each5", -0.88, -1.9, FLOOR)
    m.marker("StockBerries_1x1x3", -3.55, -3.1, FLOOR)
    m.marker("StockGreens_1x1x3", -2.8, -3.1, FLOOR)
    m.marker("StockClay_2x1x2_each10", 1.45, 2.6, FLOOR)
    m.marker("StockPot_2x1x2_each5", 1.21, 1.42, FLOOR, 90)
    m.marker("StockMeat_1x1x3", 1.35, 0.3, FLOOR)
    m.marker("StockWoodSpear_1x4x4", -1.2, 0.3, FLOOR, 90)
    m.marker("StockStoneSpear_1x4x4", -1.2, 2.55, FLOOR, 90)
    m.marker("SiteWood_5x1x3", 2.9, -6.95, 0)
    m.marker("SiteStone_2x1x2", -2.6, -7.3, 0)
    # The goods of iron.
    m.marker("StockOre_1x1x1_each80", -4.44, -3.46, 0.00, 90)
    m.marker("StockCharcoal_1x1x2_each40", -4.44, -4.69, 0.00, 90)
    m.marker("StockMetal_1x1x3_each27", -4.61, -2.93, 0.00)
    m.marker("StockMetalAxe_1x1x6_each3", 1.92, -3.46, 0.89)
    m.marker("StockMetalPick_1x1x6_each3", 3.15, -2.93, 0.02, 90)
    m.marker("StockMetalSpade_1x1x6_each3", 3.15, -2.05, 0.02)
    m.marker("StockMetalFieldTools_1x1x6_each3", 1.92, -1.16, 0.89)
    frame.site(m, [BARN], [roof], _open)


def _open(part, stage):
    _feet(part, beams=stage > 1)
    if stage > 1:
        part.box(0, (Y0 + Y1) / 2, FOOT - 0.02, X1 - X0 - 0.5, Y1 - Y0 - 0.5, 0.08, c.PALE_WOOD, bevel=0.0, bottom=True)
        _platform(part)


def _feet(b, beams=True, ready=False):
    """Stones from the field carry the beams. Between them it is dark."""
    r = b.rng
    spots = [(X0 + 0.14 + k * (X1 - X0 - 0.28) / 5, y) for k in range(6) for y in (Y0 + 0.14, Y1 - 0.14)]
    spots += [(x, Y0 + 0.14 + k * (Y1 - Y0 - 0.28) / 5) for k in range(1, 5) for x in (X0 + 0.14, X1 - 0.14)]
    for x, y in spots:
        size = r.uniform(0.52, 0.66)
        b.lump(x, y, -0.04, (size, size, 0.42), p.FIELD_STONE, sides=7, rough=0.08, small=True)
        if ready:
            b.lump(x, y, 0.3, (size * 0.85, size * 0.85, 0.32), p.FIELD_STONE, sides=7, rough=0.08, small=True)
    if beams:
        b.box(0, (Y0 + Y1) / 2, 0, X1 - X0 - 1.1, Y1 - Y0 - 1.1, 0.55, c.SOOT, bevel=0.0)
        for y in (Y0 + 0.1, Y1 - 0.1):
            b.beam((X0 - 0.12, y, FOOT - 0.1), (X1 + 0.12, y, FOOT - 0.1), 0.34, 0.22, c.DARK_WOOD, bevel=0.02)
        for x in (X0 + 0.1, X1 - 0.1):
            b.beam((x, Y0 + 0.2, FOOT - 0.11), (x, Y1 - 0.2, FOOT - 0.11), 0.34, 0.2, c.DARK_WOOD, bevel=0.02)


def _doors(b):
    """Two leaves of boards. They stand open against the wall."""
    for side in (-1, 1):
        with b.placed(side * 1.2, Y0 - 0.1, FLOOR + 0.03, turn=90 - side * 90 + side * 9):
            for k in range(4):
                b.box(0.15 + k * 0.27, -0.03 * side, 0, 0.26, 0.05, 2.25, c.WOOD, bevel=0.0, bottom=True)
            for z in (0.35, 1.75):
                b.box(0.55, -0.075 * side, z, 1.06, 0.05, 0.12, c.DARK_WOOD, bevel=0.0, bottom=True)


def _platform(b):
    """The place where people put down their loads, with steps and a ramp for the hand cart."""
    y0, y1 = Y0 - 1.72, Y0 - 0.12
    count = 10
    for i in range(count):
        b.box(-3.2 + 6.4 * (i + 0.5) / count, (y0 + y1) / 2, FLOOR - 0.09, 6.4 / count - 0.015, y1 - y0, 0.08, c.PALE_WOOD, bevel=0.0, bottom=True)
    b.beam((-3.25, y0 + 0.12, FLOOR - 0.19), (3.25, y0 + 0.12, FLOOR - 0.19), 0.2, 0.2, c.DARK_WOOD, bevel=0.02)
    for k in range(5):
        x = -3.05 + k * 1.525
        if k != 2:
            b.box(x, y0 + 0.12, 0, 0.2, 0.2, FLOOR - 0.28, c.WOOD, bevel=0.0)
    b.box(0, (y0 + y1) / 2 + 0.1, 0, 6.0, y1 - y0 - 0.5, FLOOR - 0.3, c.SOOT, bevel=0.0)
    furniture.steps(b, 0, y0, FLOOR, 1.7, 5, rise=0.18, run=0.3, color=c.WOOD)
    with b.placed(3.2, Y0 - 0.95, 0):
        b.face([(0, -0.6, FLOOR - 0.02), (2.4, -0.6, 0), (2.4, 0.6, 0), (0, 0.6, FLOOR - 0.02)], c.WOOD[1])
        for y, order in ((-0.6, 1), (0.6, -1)):
            b.face([(0, y, 0), (2.4, y, 0), (0, y, FLOOR - 0.02)][::order], c.DARK_WOOD[0])
        for k in range(6):
            x = 0.25 + k * 0.37
            b.box(x, 0, (FLOOR - 0.02) * (1 - x / 2.4) - 0.02, 0.07, 1.2, 0.06, c.PALE_WOOD, bevel=0.0)


def _things(b):
    yard.basket(b, -2.75, Y0 - 0.55, FLOOR, 0.62, fill=c.GRAIN)
    yard.basket(b, -2.7, Y0 - 1.25, FLOOR, 0.55, fill=c.FRUIT[3])
    props.amphora(b, -2.1, Y0 - 1.35, FLOOR, 0.8)
    straw.bundle(b, 2.8, Y0 - 0.5, FLOOR, 0.75, turn=20)
    props.sack(b, 2.75, Y0 - 1.2, FLOOR, 0.62, color=p.HIDE)
    # A beam over the opening lifts the heavy loads with a rope.
    b.beam((0, Y0 + 0.2, HOIST), (0, Y0 - 1.05, HOIST), 0.16, 0.18, c.DARK_WOOD, bevel=0.03)
    b.beam((0, Y0 - 0.92, 3.1), (0, Y0 - 0.92, HOIST - 0.08), 0.035, 0.035, p.ROPE, up=(0, 1, 0), ends=False)
    b.bar([(math.sin(a) * 0.09, Y0 - 0.92, 3.02 + math.cos(a) * 0.09) for a in (math.tau * k / 8 for k in range(8))], 0.022, p.ROPE, sides=4, closed=True)


def _goods(i):
    for x in (-1.75, 1.75):
        for y in (-1.6, 1.1, 3.8):
            i.box(x, y, FLOOR, 0.26, 0.26, FOOT + BARN.height - FLOOR - 0.12, c.WOOD, bevel=0.03)
    # The bays at the sides stay free: the game puts the real goods there.
    for x, y in ((3.6, 4.1), (2.95, 4.2), (3.55, 4.8)):
        props.dolium(i, x, y, FLOOR, 0.62)
    furniture.shelf(i, 1.2, 5.05, FLOOR, w=2.6, h=1.6, d=0.42, rows=3, goods=lambda part, x, y, z: props.jar(part, x, y, z, 0.27))
    furniture.table(i, -0.2, -2.9, FLOOR, 0.9, 0.6, color=c.PALE_WOOD)
    # Notches in a stick count what comes and what goes.
    for k in range(3):
        sticks.branch(i, (-0.45, -3.02 + k * 0.12, FLOOR + 0.78), (0.05, -3.0 + k * 0.12, FLOOR + 0.78), 0.022, c.WOOD, bend=0.01, sides=5, parts=1)
