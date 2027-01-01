"""The first store: one long roof of straw on forked trunks, open to the front, with a floor of branches for what must stay dry."""

from kit import furniture, palette as c, stages

from shared import palette as p, sticks, straw, yard

# The roof stands at the right side. The logs lie at its left, under the open sky.
MID, BACK, FRONT = 1.05, 2.95, -0.35
POSTS = (-1.95, 1.05, 4.05)
H = 2.15
FLOOR = 0.2


def roof(part):
    return straw.Roof(part, 3.2, 1.75, H + 0.12, 1.3, eave=0.42, ridge=0.62, points=50, layers=4, y=0.0, power=0.42, sag=0.14)


def build(m):
    b = m.body
    _ground(b)
    _frame(b)
    with m.roof.placed(MID, (BACK + FRONT) / 2, 0):
        thatch = roof(m.roof)
        thatch.draw()
        thatch.ropes((38, 90, 142, 218, 322))
    _floor(b)
    _screens(b)
    _things(b, m.interior)
    m.marker("Door", 1.0, -3.4, 0)
    m.work((1.0, -1.25, 0.02, 180), (0.55, 0.75, FLOOR, 180))
    m.marker("Store", 1.15, 0.95, FLOOR)
    m.marker("Corner1", -5, -4, 0)
    m.marker("Corner2", 5, 4, 0)
    m.marker("StockWood_6x1x8_posts_apart120_blocks2", -3.75, 0.3, 0, 90)
    m.marker("StockStone_4x2x3_each4", -2.75, -2.45, 0.02)
    m.marker("StockBlock_2x2x4_blocks5", -1.15, 3.56, 0)
    m.marker("StockStraw_1x3x6_each5", -1.27, 2.1, FLOOR)
    m.marker("StockGrain_3x2x2_each4", 0.22, 2.2, FLOOR)
    m.marker("StockFlour_3x2x2_each4", 1.92, 2.2, FLOOR)
    m.marker("StockWool_2x1x2_each10", 3.32, 2.42, FLOOR)
    m.marker("StockClothes_2x1x2_each10", 3.32, 1.75, FLOOR)
    m.marker("StockBread_3x1x2", -0.85, 0.05, FLOOR)
    m.marker("StockGreens_1x1x3", -1.5, 0.85, FLOOR)
    m.marker("StockBerries_1x1x3", 3.6, 1.1, FLOOR)
    m.marker("StockClay_2x1x2_each10", -0.78, -2.45, 0.02)
    m.marker("StockBricks_5x2x4_each2", 3.6, -3.4, 0)
    m.marker("StockPot_2x1x2_each5", 1.9, 1.1, FLOOR)
    m.marker("StockMeat_1x1x3", -0.45, 1.35, FLOOR)
    m.marker("StockWoodSpear_1x2x8", 4.35, 2.55, 0.13, 90)
    m.marker("StockStoneSpear_1x2x8", 1.8, 1.5, FLOOR)
    m.marker("SiteWood_3x1x3", 2.9, -4.95, 0)
    m.marker("SiteStraw_2x1x2", -0.9, -4.8, 0)
    # The goods of iron.
    m.marker("StockOre_2x1x2_each8", -2.75, -1.40, 0.02)
    m.marker("StockCharcoal_2x1x2_each8", -2.75, -3.50, 0.02)
    m.marker("StockMetal_1x1x3_each10", -1.85, -3.20, 0.02)
    m.marker("StockMetalAxe_1x1x6_each3", 1.60, 0.25, 0.20, 90)
    m.marker("StockMetalPick_1x1x1_each16", 2.50, 0.25, 0.02)
    m.marker("StockMetalSpade_1x1x1_each16", 2.80, 0.70, 0.02)
    m.marker("StockMetalFieldTools_1x1x1_each16", 3.70, 0.25, 0.02)
    for n, tool in enumerate(("StoneAxe", "StonePick", "WoodSpade", "WoodFieldTools", "StoneFieldTools")):
        m.marker(f"Stock{tool}_1x1x16", 2.0 + n * 0.43, 0.2, FLOOR, 90)
    _site(m.stages)


def _site(parts):
    """First the marks and the holes, then the trunks and the floor, then the poles of the roof."""
    one, two, three = parts
    stages.marked(one, POSTS[0], FRONT, POSTS[2], BACK, pile=False, earth=False)
    for x in POSTS:
        for y in (FRONT, BACK):
            yard.hole(one, x, y)
    for k in range(4):
        one.rod((-1.2 + k * 0.1, 0.4 + k * 0.32, 0.12), (1.6 + k * 0.1, 0.5 + k * 0.3, 0.12), 0.09, c.BARK, sides=6, end_color=c.PALE_WOOD)
    straw.bundle(one, 2.7, 1.3, 0.02, 0.8)
    straw.bundle(one, 3.1, 1.1, 0.02, 0.75, turn=50)
    for part in (two, three):
        _ground(part)
        _frame(part, beams=part is three)
        _floor(part)
    for k in range(3):
        two.lump(-0.8 + k * 0.8, 1.4, FLOOR, (0.55, 1.0, 0.34), p.NEW, sides=8, rough=0.12)
    with three.placed(MID, (BACK + FRONT) / 2, 0):
        roof(three).poles(three, count=12)


def _ground(b):
    points = [(-4.6, -3.4), (-1.5, -3.75), (1.2, -3.85), (3.6, -3.2), (4.75, -1.2), (4.8, 2.6), (4.3, 3.6), (-1.5, 3.75), (-4.7, 3.5), (-4.85, 0)]
    yard.field_stones(b, points, 7, keep=[(-3.85, 1.2, 2.3), (-2.75, -2.45, 1.9), (1.0, -2.5, 1.2), (1.05, 1.3, 3.1)])


def _frame(b, beams=True):
    for n, x in enumerate(POSTS):
        for y in (FRONT, BACK):
            sticks.fork(b, x, y, H - 0.08, 0.1, turn=90, bend=0.012)
            sticks.stones(b, [(x + 0.17, y + 0.02), (x - 0.12, y - 0.12)], 0.24)
    if beams:
        for y in (FRONT, BACK):
            sticks.branch(b, (POSTS[0] - 0.35, y, H), (POSTS[2] + 0.35, y, H + 0.02), 0.085, bend=0.006, thin=0.85, sides=7, parts=4)
        for x in POSTS:
            sticks.branch(b, (x + 0.12, FRONT - 0.25, H + 0.13), (x + 0.12, BACK + 0.25, H + 0.13), 0.06, c.WOOD, bend=0.01, sides=6)


def _floor(b):
    """Split branches side by side, on three trunks. The rain runs below them."""
    r = b.rng
    for y in (0.0, 1.3, 2.55):
        b.rod((-1.95, y, 0.08), (4.05, y, 0.08), 0.075, c.BARK, sides=6, end_color=c.PALE_WOOD)
    count = 21
    for k in range(count):
        x = -1.88 + 5.86 * k / (count - 1)
        b.box(x, 1.28 + r.uniform(-0.05, 0.05), 0.145, 0.262, 2.78 + r.uniform(-0.12, 0.1), 0.055, c.PALE_WOOD if k % 3 else c.WOOD, bevel=0.0)
    b.lump(1.0, -0.42, -0.04, (1.1, 0.55, 0.17), p.FIELD_STONE, sides=8, rough=0.1)


def _screens(b):
    """Woven sticks keep the wind out at the back and at the right side."""
    sticks.woven(b, (POSTS[2] - 0.05, BACK + 0.04), (POSTS[1] + 0.1, BACK + 0.04), 0.18, 1.5, row=0.19)
    sticks.woven(b, (POSTS[1] - 0.1, BACK + 0.04), (POSTS[0] + 0.05, BACK + 0.04), 0.18, 1.35, row=0.19)
    sticks.woven(b, (POSTS[2] + 0.05, FRONT + 0.25), (POSTS[2] + 0.05, BACK - 0.1), 0.18, 1.05, row=0.19)


def _things(b, i):
    # Empty baskets wait beside the way. Garlic and herbs hang under the front beam.
    yard.basket(b, 3.55, -1.35, 0.02, 0.62)
    yard.basket(b, 4.1, -0.85, 0.02, 0.5)
    yard.basket(b, 3.0, -1.75, 0.02, 0.46, fill=c.STRAW[0])
    for k, x in enumerate((-1.4, -1.1, -0.8, 2.6, 2.95, 3.3)):
        i.rod((x, FRONT, H - 0.1), (x, FRONT, H - 0.26), 0.012, p.ROPE, sides=4)
        i.lathe(x, FRONT, H - 0.7 + (k % 2) * 0.05, [(0.02, 0), (0.09, 0.12), (0.06, 0.34), (0.02, 0.46)], [c.LEAF[k % 4], c.STRAW[0]], sides=5)
    # A pole with notches is the ladder to the roof.
    sticks.branch(b, (4.55, 0.4, 0), (4.35, 1.2, 2.5), 0.075, c.PALE_WOOD, bend=0.02, sides=6)
