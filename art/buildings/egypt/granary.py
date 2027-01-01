"""The granary: round silos in a walled yard, a stair to fill them from above, and a scribe who counts every sack."""

import math

from kit import props

from shared import columns, goods, ground, palette as e, roofs, silo, walls
from shared.outline import rim

X, FRONT, BACK = 6.6, -5.4, 5.2
YARD = walls.rectangle(-X, FRONT, X, BACK)
GATE = (X - 1.1, X + 1.1)
R, H = 1.42, 2.0
SILOS = [(-4.75, 2.05), (-1.95, 2.05), (1.95, 2.05), (4.75, 2.05), (-4.6, -1.75)]
DECK = 2.0  # the height of the walk behind the silos


def build(m):
    b = m.body
    gap = [(0, *GATE)]
    rim(b, YARD, 0, 1.6, e.MUD, thick=0.4, gaps=gap, bands=[(0.45, e.MUD_DARK), (0.56, e.LIME)], step=1.6)
    _gate(b)
    ground.yard(b, [(-X + 0.25, FRONT + 0.3), (X - 0.25, FRONT + 0.3), (X - 0.25, BACK - 0.3), (-X + 0.25, BACK - 0.3)], 0.03, color=e.FLOOR, soft=0)
    ground.yard(b, [(-1.7, FRONT + 0.3), (-2.0, FRONT - 1.2), (0, FRONT - 1.6), (2.0, FRONT - 1.2), (1.7, FRONT + 0.3)], 0.025)
    for x, y in SILOS:
        silo.base(b, x, y, R, H)
        silo.dome(m.roof, x, y, R, H, 1.45)
        silo.grain(m.interior, x, y, R, 1.45)
    _walk(b)
    _scribe(m)
    _floor(b)
    m.marker("Door", 0, FRONT - 1.3, 0)
    m.work((-1.95, -0.2, 0.03, 180), (4.35, -2.5, 0.185, 0), (1.95, -0.2, 0.03, 180), (-2.2, -2.9, 0.03, 90))
    m.marker("Store", 1.6, -2.6, 0.03)
    for n, x in enumerate((-1.4, 1.4), 1):
        m.marker(f"Banner{n}", x, FRONT - 0.23, 2.4)
    # It hardly rains in Egypt, so the goods stand in the court between the round towers. The way in from the gate stays
    # free, and the stones lie outside before the wall.
    m.marker("StockWood_7x1x7_posts_each2", 1.694, -2.364, 0.03, 90)
    m.marker("StockStone_6x1x4_each4", -4.034, -6.298, 0)
    m.marker("StockBlock_3x2x5_each3", 2.2, -6.3, 0)
    m.marker("StockGrain_4x3x2_each5", 4.418, -0.63, 0.03)
    m.marker("StockFlour_4x3x2_each5", -2.138, -0.68, 0.03)
    m.marker("StockBread_5x1x3", 3.429, -4.482, 0.03)
    for n, tool in enumerate(("StoneAxe", "StonePick", "WoodSpade", "WoodFieldTools", "StoneFieldTools")):
        m.marker(f"Stock{tool}_1x1x16", -4.06 + (n - 2) * 0.37, -4.331, 0.03, 90)
    m.marker("StockWool_2x2x2_each10", 1.916, 2.023, 0.03)
    m.marker("StockClothes_2x2x2_each10", -1.916, 2.023, 0.03)
    m.marker("StockBricks_4x2x5_each2", 4.45, -6.25, 0)
    m.marker("StockStraw_1x3x6_each5", 6.05, -6.1, 0.03)
    m.marker("StockBerries_1x1x3", -5.6, 4.2, 0.03)
    m.marker("StockGreens_1x1x3", 5.6, 4.2, 0.03)
    m.marker("StockClay_2x1x2_each10", -4.45, -2.35, 0.03)
    m.marker("StockPot_2x1x2_each5", -4.44, -1.76, 0.03)
    m.marker("StockMeat_1x1x3", -3.15, 0.45, 0.03)
    m.marker("StockWoodSpear_1x4x4", -4.65, 2.25, 0.03)
    m.marker("StockStoneSpear_1x4x4", -4.65, 1.8, 0.03)
    # The goods of iron.
    m.marker("StockOre_1x1x2_each40", -5.40, -4.63, 0.00, 90)
    m.marker("StockCharcoal_2x1x2_each20", -1.61, -6.30, 0.00, 90)
    m.marker("StockMetal_1x1x3_each27", -4.03, -6.75, 0.00)
    m.marker("StockMetalAxe_1x1x3_each6", -5.40, -3.73, 0.03, 90)
    m.marker("StockMetalPick_1x1x6_each3", -3.73, -3.57, 0.03)
    m.marker("StockMetalSpade_1x1x6_each3", -4.03, -5.69, 0.03)
    m.marker("StockMetalFieldTools_1x1x6_each3", -2.67, -3.57, 0.03)
    _site(m.stages)


def _gate(b):
    y = FRONT + 0.22
    for x in (-1.4, 1.4):
        b.box(x, y, 0, 0.66, 0.66, 2.55, e.LIME, bevel=0.03, taper=0.92)
        b.box(x, y - 0.28, 1.0, 0.3, 0.12, 0.95, e.GREEN, bevel=0.0, bottom=True)
    b.box(0, y, 2.5, 3.6, 0.62, 0.34, e.LIME, bevel=0.0, bottom=True)
    b.box(0, y, 2.84, 3.8, 0.8, 0.12, e.RED, bevel=0.03, bottom=True)
    columns.text(b, -1.55, 1.55, 2.53, 0.27, first=2, y=y - 0.31)


def _walk(b):
    """A stair between the silos, and a walk behind them. People carry the grain up here."""
    ground.stair(b, 0, -0.55, 90, 1.0, DECK, 9)
    b.box(0, 2.95, 0, 1.0, 1.9, DECK - 0.007, e.MUD_PALE, bevel=0.0)
    y = 4.2
    for x0, x1 in ((-6.0, -2.0), (-2.0, 2.0), (2.0, 6.0)):
        b.box((x0 + x1) / 2, y, 0, x1 - x0 - 0.004, 1.0, DECK, [e.MUD, e.MUD_PALE], bevel=0.0)
    for k in range(14):
        # A low edge, so that nobody falls into the yard behind.
        b.box(-5.6 + k * 0.86, y + 0.42, DECK - 0.02, 0.84, 0.18, 0.3, [e.MUD_DARK, e.MUD], bevel=0.0)
    for x, tone in ((-3.2, None), (2.9, e.GRAIN[0]), (3.5, None)):
        props.sack(b, x, y + 0.02, DECK, 0.62, color=e.LINEN, open_top=tone)
    goods.basket(b, 0.1, y, DECK, 0.6, fill=e.GRAIN)
    # A ladder rests on the first silo.
    ground.ladder(b, (-5.4, -3.95, 0.03), (-5.4, -3.05, 2.1))


def _scribe(m):
    """The scribe sits in the shade and writes how much comes in and goes out."""
    b, x, y = m.body, 4.45, -2.6
    for px in (x - 1.45, x + 1.45):
        for py in (y - 1.25, y + 1.2):
            columns.papyrus(b, px, py, 0.03, 2.35, 0.12, sides=8)
    r = m.roof
    r.box(x, y, 2.36, 3.3, 2.85, 0.14, e.PALM_WOOD, bevel=0.0, bottom=True)
    roofs.mat(r, x - 1.8, y - 1.6, x + 1.8, y + 1.55, 2.54, 2.6)
    for k in range(6):
        with r.placed(x - 1.5 + k * 0.6, y + 1.65, 2.68, turn=180 + r.rng.uniform(-8, 8)):
            roofs.leaf(r, 3.4, 0.5, e.DRY_FROND if k % 3 else e.FROND)
    b.box(x + 0.1, y - 0.1, 0, 2.2, 1.8, 0.16, e.LIME, bevel=0.03)
    goods.rug(b, x + 0.1, y - 0.1, 0.16, 1.7, 1.3, border=e.BLUE)
    i = m.interior
    goods.table(i, x + 0.1, y - 0.75, 0.16, 0.8, 0.4, 0.34)
    goods.scroll(i, x, y - 0.75, 0.5, 0.42, turn=6)
    goods.bowl(i, x + 0.36, y - 0.75, 0.5, 0.13, fill=e.RED)
    goods.chest(i, x + 0.95, y + 0.55, 0.16, 0.7, turn=-90)
    for k in range(3):
        goods.scroll(i, x + 0.9, y - 0.35 + k * 0.13, 0.16, 0.36, turn=90 + 6 * k)


def _floor(b):
    """Grain on the floor of the yard, and the measures that count it."""
    goods.heap(b, -1.45, -3.6, 0.03, 1.5, e.GRAIN)
    goods.heap(b, -2.75, -4.35, 0.03, 0.9, e.GRAIN)
    for k, (x, y) in enumerate(((0.9, -3.9), (1.35, -4.35), (1.75, -3.85))):
        b.lathe(x, y, 0.03, [(0.2, 0), (0.22, 0.4)], e.WOOD, sides=9, top=False, smooth=False)
        b.lathe(x, y, 0.36, [(0.2, 0), (0.05, 0.1 if k else 0.01)], e.GRAIN[0] if k else e.SOOT, sides=9)
    for k in range(4):
        props.sack(b, 2.45 + (k % 2) * 0.5, -0.45 - (k // 2) * 0.42, 0.03, 0.62, color=e.LINEN, open_top=e.GRAIN[1] if k == 2 else None)
    for x in (-1.95, 1.95, -4.6):
        y = min(s[1] for s in SILOS if s[0] == x) - R
        goods.heap(b, x + 0.05, y - 0.28, 0.03, 0.55, e.GRAIN)
    goods.fan_palm(b, -6.0, 0.15, 0, turn=-90)
    goods.scoop(b, -0.68, 0.32, 0.03, turn=-90)
    goods.jar(b, 5.9, -4.6, 0.03, 0.85, painted=True)
    goods.jar(b, 5.3, -4.75, 0.03, 0.72)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, FRONT, X, BACK, bricks=False)
    ground.drying(one, 0.6, -2.1, 6, 4)
    ground.pit(one, 4.0, -2.4)
    for x, y in SILOS:
        one.lathe(x, y, 0.03, [(R, 0), (R, 0.12), (R - 0.25, 0.12), (R - 0.25, 0.0)], e.BRICKS, sides=14, smooth=False, top=False)
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(-X - 0.4, FRONT - 0.5), (X + 0.4, FRONT - 0.5), (X + 0.4, BACK + 0.4), (-X - 0.4, BACK + 0.4)], 0.03)
        ground.brick_walls(part, YARD, 1.5, share, [(0, *GATE)], wide=1.9)
        for x, y in SILOS:
            silo.base(part, x, y, R, H, bricks=True, share=share, door=part is three)
    ground.heaps(two, 2.8, -2.6)
    ground.ladder(two, (-1.95, -0.35, 0.03), (-1.95, 0.95, 1.38))
    ground.stair(three, 0, -0.55, 90, 1.0, DECK, 9)
    three.box(0, 3.6, 0, 11.8, 1.6, DECK - 0.1, e.BRICKS[1], bevel=0.0)
    for x, y in SILOS[:4]:
        # Each dome grows ring by ring, with no wood under it.
        rise = [(R * 0.95 * math.cos(t), H + 1.45 * math.sin(t)) for t in (0, 0.35, 0.7)]
        three.lathe(x, y, 0, rise, e.BRICKS, sides=14, smooth=False, top=False)
