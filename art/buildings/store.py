"""The horreum: a dry store with a raised floor, thick walls with buttresses and small holes for air."""

from kit import furniture, palette as c, props, roofs, stages, walls

X0, X1, Y0, Y1 = -4.4, 4.4, -4.2, 5.6
FLOOR, H = 0.9, 4.1


def build(m):
    b = m.body
    corners = walls.rectangle(X0, Y0, X1, Y1)
    plaster = [(FLOOR, c.STONE[2]), (FLOOR + 0.12, c.BRICK[1]), (9, c.CREAM)]
    gate = walls.Opening(4.4, 2.3, 2.75, FLOOR, "door", True, dict(leaves=2, open=78, step=False, trim=c.BRICK, color=c.WOOD))
    sides = [walls.slit(u, z=2.75, h=0.8) for u in (1.15, 3.35, 5.75, 8.05)]
    vents = [walls.gap(u, 0.5, 0.4, 0.3) for u in (2.35, 4.6, 6.95)]
    small = [walls.slit(u, z=2.75, h=0.8) for u in (1.3, 7.5)]
    walls.enclosure(b, corners, H, [[gate, *small], sides + vents, [walls.slit(u, z=2.75, h=0.8) for u in (1.6, 4.4, 7.2)], sides + vents], plaster, [(9, c.CREAM)], thick=0.38)
    walls.plinth(b, corners, 0.3, skip=[(0, 2.8, 6.0)])
    walls.quoins(b, corners, H, (0, 1, 2, 3), rise=0.5, size=0.6)
    _buttresses(b, corners)
    for i, u, z in ((0, 2.35, 1.6), (0, 6.9, 1.5), (1, 6.9, 1.5), (3, 4.65, 1.7), (3, 6.9, 2.0), (2, 3.0, 1.6)):
        walls.bricks(b, corners[i], corners[(i + 1) % 4], u, z, rows=5, wide=4)
    _platform(b)
    middle = (Y0 + Y1) / 2
    with m.roof.placed(0, middle, 0, turn=-90):
        half = (Y1 - Y0) / 2
        roofs.gable_roof(m.roof, -half, X0, half, X1, H, 2.1, col=0.56, row=0.8, side=0.45)
    with b.indoors():
        furniture.boards(b, X0 + 0.3, Y0 + 0.3, X1 - 0.3, Y1 - 0.3, FLOOR, 0.45, c.PALE_WOOD)
    _goods(m.interior)
    m.marker("Door", 0, Y0 - 2.9, 0)
    m.work((0, Y0 - 1.0, FLOOR), (0, 0.6, FLOOR, 180))
    m.marker("Store", 0, 3.4, FLOOR)
    for n, x in enumerate((-1.98, 1.98), 1):
        m.marker(f"Banner{n}", x, Y0 - 0.12, 3.8)
    # Wood and stone are too heavy for the floor. They stand beside the walls, so the site is wider than the model. The
    # rest stays dry in the bays, at the two sides of the way through the middle.
    m.marker("Corner1", -5.494, -7.518, 0)
    m.marker("Corner2", 6.271, 6.6, 0)
    m.marker("StockWood_3x1x8_posts_apart120_blocks4", 5.682, -3.048, 0, 90)
    m.marker("StockStone_3x1x4_each2_blocks4", -5.3, -3.989, 0, 90)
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
    stages.brick_site(m, stages.Shape(corners, H, 2.1, "y"))


def _buttresses(b, corners):
    for i in (1, 2, 3):
        a, e = corners[i], corners[(i + 1) % 4]
        spots = (2.25, 4.55, 6.85, 9.1) if i != 2 else (0.9, 3.0, 5.8, 7.9)
        with b.along(a, e):
            for u in spots:
                b.box(u, -0.2, 0, 0.55, 0.46, 2.35, c.STONE, bevel=0.04)
                shade = b.pick(c.TILES)
                # A sloping cap leads the rain away.
                p, q = u - 0.32, u + 0.32
                b.face([(p, -0.48, 2.33), (q, -0.48, 2.33), (q, 0.02, 2.75), (p, 0.02, 2.75)], shade)
                b.face([(p, 0.02, 2.33), (p, -0.48, 2.33), (p, 0.02, 2.75)], shade)
                b.face([(q, -0.48, 2.33), (q, 0.02, 2.33), (q, 0.02, 2.75)], shade)
                b.face([(q, -0.48, 2.33), (p, -0.48, 2.33), (p, 0.02, 2.33), (q, 0.02, 2.33)], shade)


def _platform(b):
    """The place where carts unload, with stairs and a ramp."""
    b.box(0, Y0 - 0.85, 0, 6.4, 1.75, FLOOR - 0.1, c.STONE[0], bevel=0.0)
    count = 8
    for i in range(count):
        for row in range(2):
            b.box(-3.2 + 6.4 * (i + 0.5) / count, Y0 - 0.44 - row * 0.84, FLOOR - 0.12, 6.4 / count - 0.015, 0.83, 0.12, c.STONE, bevel=0.0)
        if i not in (3, 4):
            b.box(-3.2 + 6.4 * (i + 0.5) / count, Y0 - 1.74, 0, 6.4 / count - 0.03, 0.1, FLOOR - 0.16, c.STONE, bevel=0.03)
    furniture.steps(b, 0, Y0 - 1.72, FLOOR, 1.7, 5, rise=0.18, run=0.3)
    with b.placed(3.2, Y0 - 0.95, 0):
        points = [(0, -0.6, FLOOR - 0.02), (2.4, -0.6, 0), (2.4, 0.6, 0), (0, 0.6, FLOOR - 0.02)]
        b.face(points, c.WOOD[1])
        for y, order in ((-0.6, 1), (0.6, -1)):
            b.face([(0, y, 0), (2.4, y, 0), (0, y, FLOOR - 0.02)][::order], c.DARK_WOOD[0])
        for k in range(6):
            x = 0.25 + k * 0.37
            b.box(x, 0, (FLOOR - 0.02) * (1 - x / 2.4) - 0.02, 0.07, 1.2, 0.06, c.PALE_WOOD, bevel=0.0)
    props.crate(b, -2.6, Y0 - 0.6, FLOOR, 0.75, turn=6)
    props.crate(b, -2.55, Y0 - 0.62, FLOOR + 0.62, 0.55, turn=-9)
    props.amphora(b, -1.95, Y0 - 0.4, FLOOR, 0.9)
    props.amphora(b, -1.6, Y0 - 0.62, FLOOR, 0.8)
    props.barrel(b, 2.6, Y0 - 0.45, FLOOR, 0.95)
    props.sack(b, 2.0, Y0 - 0.42, FLOOR, 0.65)
    props.sack(b, 1.72, Y0 - 0.85, FLOOR, 0.6, open_top=c.GRAIN)
    # A lifting beam over the gate.
    b.beam((0, Y0 + 0.2, 3.98), (0, Y0 - 1.15, 3.98), 0.16, 0.18, c.DARK_WOOD, bevel=0.03)
    b.beam((0, Y0 - 1.0, 2.9), (0, Y0 - 1.0, 3.9), 0.03, 0.03, c.LINEN, up=(0, 1, 0), ends=False)
    b.lathe(0, Y0 - 1.0, 2.72, [(0.03, 0), (0.1, 0.05), (0.1, 0.14), (0.03, 0.19)], c.IRON, sides=6)


def _goods(i):
    for x in (-1.75, 1.75):
        for y in (-1.6, 1.1, 3.8):
            i.box(x, y, FLOOR, 0.42, 0.42, 0.2, c.STONE, bevel=0.0)
            i.box(x, y, FLOOR + 0.2, 0.26, 0.26, H - FLOOR - 0.22, c.WOOD, bevel=0.03)
    # The bays at the sides stay free: the game puts the real goods there.
    for x, y in ((3.6, 4.1), (2.95, 4.15), (3.55, 4.8)):
        props.barrel(i, x, y, FLOOR, 1.0)
    furniture.shelf(i, 1.2, 5.0, FLOOR, w=2.6, h=1.6, d=0.45, rows=3, goods=lambda p, x, y, z: props.jar(p, x, y, z, 0.27))
    furniture.table(i, -0.2, -2.9, FLOOR, 0.9, 0.6)
    i.box(-0.2, -2.9, FLOOR + 0.75, 0.4, 0.3, 0.03, c.LINEN, bevel=0.0)
