"""The warehouse: a high hall between two aisles, with walls of brick, small windows for the air and a long platform."""

from kit import furniture, palette as c, props, roofs, stages, walls

X0, X1, Y0, Y1 = -4.9, 4.9, -5.1, 7.4
FLOOR, H = 0.9, 3.9  # the floor is dry, and the walls of the aisles end here
AISLE = 2.35  # the hall goes from -AISLE to AISLE
LOW, HIGH, RISE = 4.85, 6.1, 1.25  # the roof of the aisles meets the wall of the hall, and the hall carries its own roof
BAND = [(FLOOR + 1.25, c.BRICK[0]), (FLOOR + 1.4, c.STONE[1]), (9, c.CREAM)]


def build(m):
    b = m.body
    corners = walls.rectangle(X0, Y0, X1, Y1)
    middle = -X0
    gate = walls.Opening(middle, 2.5, 2.7, FLOOR, "door", True, dict(leaves=2, open=78, step=False, trim=c.BRICK, color=c.WOOD))
    front = [walls.slit(1.35, z=2.6, h=0.75), gate, walls.slit(X1 - X0 - 1.35, z=2.6, h=0.75)]
    side = [walls.slit(u, z=2.6, h=0.75) for u in (1.25, 3.75, 6.25, 8.75, 11.25)]
    walls.enclosure(b, corners, H, [front, side, [walls.slit(u, z=2.6, h=0.75) for u in (1.6, middle, 8.2)], side], BAND, [(9, c.CREAM)], thick=0.4)
    walls.plinth(b, corners, 0.3, skip=[(0, 1.6, 8.2)])
    walls.quoins(b, corners, H, (0, 1, 2, 3), color=c.BRICK, rise=0.5, size=0.6, bevel=0.0)
    for i, u, z in ((0, 2.6, 2.7), (0, 7.5, 2.5), (1, 5.0, 2.7), (3, 2.5, 2.8), (3, 7.5, 2.6), (2, 3.2, 2.7)):
        walls.bricks(b, corners[i], corners[(i + 1) % 4], u, z, rows=4, wide=4)
    _buttresses(b, corners)
    _platform(b)
    _roof(m.roof)
    with b.indoors():
        furniture.boards(b, X0 + 0.3, Y0 + 0.3, X1 - 0.3, Y1 - 0.3, FLOOR, 0.5, c.PALE_WOOD)
    _rooms(m.interior)
    m.marker("Door", 0, Y0 - 3.0, 0)
    m.work((0, Y0 - 1.0, FLOOR), (0, 0.9, FLOOR, 180))
    m.marker("Store", 0, 4.6, FLOOR)
    # The goods of iron.
    m.marker("StockOre_1x1x2_each70", -5.86, -4.24, 0.00, 90)
    m.marker("StockCharcoal_1x1x1_each140", -4.04, -2.59, 0.00, 90)
    m.marker("StockMetal_1x1x3_each47", -5.19, -2.59, 0.00, 90)
    m.marker("StockMetalAxe_1x1x6_each3", 3.88, -4.40, 0.90)
    m.marker("StockMetalPick_1x1x6_each3", 3.88, -3.41, 0.02, 90)
    m.marker("StockMetalSpade_1x1x6_each3", 3.06, -1.76, 0.90, 90)
    m.marker("StockMetalFieldTools_1x1x6_each3", 3.88, -1.27, 0.90)
    for n, x in enumerate((-2.05, 2.05), 1):
        m.marker(f"Banner{n}", x, Y0 - 0.12, 3.75)
    _places(m)
    stages.brick_site(m, stages.Shape(corners, H, RISE, "y"))


def _places(m):
    # Wood, stone and bricks are too heavy for the floor, so they stand beside the walls. The rest is dry in the aisles.
    m.marker("Corner1", -6.35, -8.6, 0)
    m.marker("Corner2", 6.85, 8.6, 0)
    m.marker("StockWood_3x1x8_posts_apart120_each2_blocks4", 6.2, -2.6, 0, 90)
    m.marker("StockStone_3x1x4_each4_blocks4", -5.8, -2.6, 0, 90)
    m.marker("StockBricks_4x2x5_each2_blocks2", -1.1, 8.05, 0)
    m.marker("StockBlock_3x2x5_each3_blocks2", 3.1, 8.05, 0)
    m.marker("StockGrain_8x3x2_each5", -3.65, 4.6, FLOOR, 90)
    m.marker("StockFlour_8x3x2_each5", -3.65, 0.1, FLOOR, 90)
    m.marker("StockStraw_1x4x6_each7", -3.8, -3.55, FLOOR)
    m.marker("StockClay_2x1x2_each10", -2.55, -3.9, FLOOR, 90)
    m.marker("StockPot_2x1x2_each5", -2.6, -2.65, FLOOR, 90)
    m.marker("StockBread_5x2x3", 3.65, 5.0, FLOOR, 90)
    m.marker("StockWool_3x2x3_each10", 3.7, 2.1, FLOOR, 90)
    m.marker("StockClothes_3x2x3_each10", 3.7, 0.2, FLOOR, 90)
    for n, tool in enumerate(("StoneAxe", "StonePick", "WoodSpade", "WoodFieldTools", "StoneFieldTools")):
        m.marker(f"Stock{tool}_1x1x16", 3.85, -4.0 + n * 0.55, FLOOR)
    m.marker("StockBerries_1x1x3", 2.65, -4.2, FLOOR)
    m.marker("StockGreens_1x1x3", 2.65, -3.45, FLOOR)
    m.marker("StockMeat_1x1x3", 2.65, -2.7, FLOOR)
    m.marker("StockWoodSpear_1x4x4", 1.5, 2.8, FLOOR, 90)
    m.marker("StockStoneSpear_1x4x4", 1.5, 5.1, FLOOR, 90)


def _roof(roof):
    """The hall stands over its aisles, so its own small windows let the air out."""
    long, middle = Y1 - Y0, (Y0 + Y1) / 2
    wide = (X1 - X0) / 2 - AISLE
    for turn, x in ((-90, X0 + wide / 2), (90, X1 - wide / 2)):
        with roof.placed(x, middle, 0, turn=turn):
            roofs.shed_roof(roof, -long / 2, -wide / 2, long / 2, wide / 2 - 0.02, H, LOW - H, eave=0.45, side=0.35, col=0.62, row=0.85)
    with roof.placed(0, middle, 0, turn=-90):
        roofs.gable_roof(roof, -long / 2, -AISLE, long / 2, AISLE, HIGH, RISE, col=0.62, row=0.85, side=0.4, eave=0.3)
    for x in (-AISLE, AISLE):
        side = 1 if x > 0 else -1
        roof.box(x - side * 0.15, middle, H + 0.1, 0.3, long, HIGH - H - 0.1, c.CREAM, bevel=0.0)
        for k in range(5):
            y = Y0 + 1.25 + k * 2.5
            roof.box(x + side * 0.02, y, LOW + 0.42, 0.05, 0.62, 0.4, c.SOOT, bevel=0.0)
            roof.box(x + side * 0.05, y, LOW + 0.32, 0.12, 0.8, 0.08, c.BRICK, bevel=0.0)
    # The walls at the two ends, from the aisles up to the roof of the hall.
    for y, out in ((Y0, 1), (Y1, -1)):
        roof.box(0, y + out * 0.155, H, 2 * AISLE + 0.02, 0.33, HIGH - H, c.CREAM, bevel=0.0)
        for s in (-1, 1):
            points = [(s * AISLE, H), (s * X1, H), (s * AISLE, LOW)]
            rings = [[(px, y + d, z) for px, z in points] for d in (0.0, out * 0.32)]
            roof.loft(rings if s * out < 0 else rings[::-1], c.CREAM, smooth=False, bottom=True)
    for x in (-1.35, 0, 1.35):
        roof.box(x, Y0, LOW + 0.05, 0.42, 0.05, 0.75, c.SOOT, bevel=0.0)
        roof.box(x, Y0 - 0.03, LOW - 0.05, 0.6, 0.12, 0.09, c.BRICK, bevel=0.0)
        roof.box(x, Y0 - 0.03, LOW + 0.8, 0.6, 0.1, 0.12, c.BRICK, bevel=0.0)
    # A row of brick closes the joint between the walls and what stands on them.
    for y, out in ((Y0, -1), (Y1, 1)):
        roof.box(0, y + out * 0.02, H - 0.09, X1 - X0 - 0.1, 0.1, 0.2, c.BRICK, bevel=0.0)


def _buttresses(b, corners):
    for i in (1, 3):
        with b.along(corners[i], corners[(i + 1) % 4]):
            for u in (2.5, 5.0, 7.5, 10.0):
                b.box(u, -0.2, 0, 0.6, 0.46, 2.6, c.BRICK, bevel=0.0)
                p, q, shade = u - 0.36, u + 0.36, b.pick(c.TILES)
                # A sloping cap leads the rain away.
                b.face([(p, -0.5, 2.58), (q, -0.5, 2.58), (q, 0.02, 3.0), (p, 0.02, 3.0)], shade)
                b.face([(p, 0.02, 2.58), (p, -0.5, 2.58), (p, 0.02, 3.0)], shade)
                b.face([(q, -0.5, 2.58), (q, 0.02, 2.58), (q, 0.02, 3.0)], shade)
                b.face([(q, -0.5, 2.58), (p, -0.5, 2.58), (p, 0.02, 2.58), (q, 0.02, 2.58)], shade)


def _platform(b):
    """A long place of brick for the loads, with stairs and a ramp for the carts."""
    half, deep = 4.1, 1.8
    b.box(0, Y0 - 0.1 - deep / 2, 0, 2 * half, deep, FLOOR - 0.1, c.BRICK[2], bevel=0.0)
    count = 10
    for i in range(count):
        for row in range(2):
            b.box(-half + 2 * half * (i + 0.5) / count, Y0 - 0.5 - row * 0.87, FLOOR - 0.12, 2 * half / count - 0.015, 0.86, 0.12, c.STONE, bevel=0.0)
    for x in (-half + 0.2, -1.4, 1.4, half - 0.2):
        b.box(x, Y0 - 0.1 - deep, 0, 0.4, 0.14, FLOOR - 0.13, c.STONE, bevel=0.0)
    furniture.steps(b, 0, Y0 - 0.1 - deep, FLOOR, 2.2, 5, rise=0.18, run=0.3)
    with b.placed(half, Y0 - 1.0, 0):
        b.face([(0, -0.65, FLOOR - 0.02), (2.4, -0.65, 0), (2.4, 0.65, 0), (0, 0.65, FLOOR - 0.02)], c.WOOD[1])
        for y, order in ((-0.65, 1), (0.65, -1)):
            b.face([(0, y, 0), (2.4, y, 0), (0, y, FLOOR - 0.02)][::order], c.DARK_WOOD[0])
        for k in range(6):
            x = 0.25 + k * 0.37
            b.box(x, 0, (FLOOR - 0.02) * (1 - x / 2.4) - 0.02, 0.07, 1.3, 0.06, c.PALE_WOOD, bevel=0.0)
    props.crate(b, -3.4, Y0 - 0.6, FLOOR, 0.75, turn=6)
    props.crate(b, -3.35, Y0 - 0.62, FLOOR + 0.62, 0.55, turn=-9)
    for x, y, size in ((-2.7, -0.42, 0.9), (-2.35, -0.72, 0.8), (-2.95, -0.95, 0.8)):
        props.amphora(b, x, Y0 + y, FLOOR, size)
    props.barrel(b, 3.4, Y0 - 0.5, FLOOR, 0.95)
    props.sack(b, 2.75, Y0 - 0.45, FLOOR, 0.65)
    props.sack(b, 2.45, Y0 - 0.9, FLOOR, 0.6, open_top=c.GRAIN)


def _rooms(i):
    for x in (-AISLE, AISLE):
        for y in (-1.75, 1.15, 4.05):
            i.box(x, y, FLOOR, 0.46, 0.46, 0.22, c.STONE, bevel=0.0)
            i.box(x, y, FLOOR + 0.22, 0.32, 0.32, H - FLOOR - 0.24, c.BRICK, bevel=0.0)
    # The aisles stay free: the game puts the real goods there.
    for x, y in ((-1.75, 6.5), (-1.0, 6.65), (-0.3, 6.6)):
        props.dolium(i, x, y, FLOOR, 0.75)
    furniture.shelf(i, 1.35, 6.8, FLOOR, w=1.7, h=1.7, d=0.42, rows=3, goods=lambda p, x, y, z: props.jar(p, x, y, z, 0.27))
    furniture.table(i, 0.2, -3.9, FLOOR, 1.0, 0.6)
    i.box(0.2, -3.9, FLOOR + 0.75, 0.45, 0.32, 0.03, c.LINEN, bevel=0.0)
