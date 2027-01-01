"""The house of a worker, as in Deir el-Medina: a room for guests, a room to live in, and a stair to the flat roof."""

from shared import columns, goods, ground, palette as e, roofs, walls
from shared.outline import surface

X0, X1, Y0, Y1, H = -3.1, 2.1, -3.3, 3.3, 2.65
F = 0.08  # the floor
T = walls.THICK
CORNERS = walls.rectangle(X0, Y0, X1, Y1)
DOOR = 3.35  # from the left corner


def build(m):
    b = m.body
    white = [(0.55, e.MUD_DARK), (0.66, e.LIME), (9, e.MUD)]
    holes = [
        [walls.window(1.35), walls.door(DOOR, 1.05, 2.0, F)],
        [walls.window(5.6)],
        [walls.window(1.5), walls.window(3.8)],
        [walls.window(1.6), walls.window(4.9)],
    ]
    walls.enclosure(b, CORNERS, H, holes, white, [(0.9, e.MUD_PALE), (0.98, e.RED), (9, e.LIME)])
    walls.worn(b, CORNERS[0], CORNERS[1], 2.35, 1.0, rows=4, wide=3)
    walls.worn(b, CORNERS[3], CORNERS[0], 3.2, 1.3, rows=5, wide=3)
    ground.stair(b, X1 + 0.42, -2.75, 90, 1.1, H + roofs.UP, 12)
    with b.indoors():
        surface(b, CORNERS, F, e.FLOOR, inset=T - 0.02)
        walls.partition(b, (X0 + T - 0.04, -0.75), (X1 - T + 0.04, -0.75), H - 0.01, [walls.gap(3.0, 1.05, 2.05)], [(0.9, e.MUD_PALE), (0.98, e.RED), (9, e.LIME)])
        columns.palm_column(b, -0.38, 1.05, F, H - F, 0.13)
    _front(b)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", X0 + DOOR, Y0 - 1.1, 0)
    m.work((0.95, 1.5, F, 180), (-2.05, -4.0, 0, 0))
    m.beds((-2.1, 1.85, F + 0.36), (-1.05, 1.85, F + 0.36))
    m.marker("Store", 1.05, 0.05, F)
    m.marker("Mat1", -0.7, -1.95, 0.1)
    m.marker("Seat1", -1.45, -2.35, F, 135)
    m.marker("Seat2", 1.25, -1.5, F, -90)
    m.marker("Smoke", 0.95, 2.1, 3.7)  # over the hood for the wind, which is above the oven
    m.marker("StockWood_2x1x4_posts_each3", 3.063, -3.976, 0)  # beside the door
    m.marker("StockBread_1x1x2_each12", 0.12, 0.23, F)
    m.marker("StockGrain_1x1x1_each7", -0.16, 1.82, F)
    m.marker("StockBerries_1x1x1_each7", -0.45, 0.5, F)
    m.marker("StockGreens_1x1x1_each7", -1.15, 0.05, F)
    m.marker("StockPot_1x1x1", -1.2, 0.6, F)
    m.marker("StockMeat_1x1x1_each7", 0.15, 0.9, F)
    _site(m.stages)


def _front(b):
    ground.yard(b, [(-3.6, Y0 + 0.3), (-3.7, -4.5), (-1.0, -5.0), (1.8, -4.8), (3.4, -4.0), (3.3, Y0 + 0.4)])
    # A bench of mud stands in the shade of the wall, and the family sits there in the evening.
    b.box(-1.9, Y0 - 0.2, 0, 1.75, 0.5, 0.42, e.MUD_PALE, bevel=0.06)
    goods.rug(b, -1.9, Y0 - 0.22, 0.42, 1.2, 0.36, border=e.BLUE)
    goods.quern(b, -2.05, -4.75, 0.02)
    goods.basket(b, -2.75, -4.35, 0.02, 0.42, fill=e.GRAIN)
    goods.jar(b, 1.25, Y0 - 0.35, 0.0, 0.85, painted=True)
    goods.jar(b, 1.72, Y0 - 0.3, 0.0, 0.7)
    goods.fan_palm(b, X0 - 0.3, -1.4, 0, turn=-90)
    goods.jar(b, X0 - 0.3, 0.6, 0, 0.75)
    # Under the stair, wood and dry leaves for the oven.
    for i in range(5):
        b.rod((3.25 + (i % 3) * 0.12, -0.7 + i * 0.03, 0.08 + (i // 3) * 0.13), (3.27 + (i % 3) * 0.12, 0.65, 0.08 + (i // 3) * 0.13), 0.065, e.PALM_WOOD, sides=5, end_color=e.REED[0])


def _roof(r):
    roofs.flat_roof(r, CORNERS, H, gaps=[(1, 2.95, 3.95)])
    z = H + roofs.UP
    roofs.shade(r, X0 + 0.5, 0.75, -0.35, Y1 - 0.5, z, height=1.65)
    goods.rug(r, -1.95, 1.8, z, 1.0, 1.7, border=e.BLUE)
    r.box(-1.95, 2.42, z + 0.03, 0.4, 0.2, 0.12, e.LINEN, bevel=0.03)
    goods.jar(r, -0.75, 2.45, z, 0.6, painted=True)
    roofs.wind_catcher(r, 0.95, 2.1, z, size=0.95)
    # Dates and fish dry in the sun.
    goods.rug(r, -1.7, -1.75, z, 1.5, 1.1, turn=4, border=e.MAT[1])
    for i in range(12):
        r.lump(-2.2 + (i % 4) * 0.32, -2.05 + (i // 4) * 0.3, z + 0.02, (0.25, 0.2, 0.09), e.DRIED, sides=6, smooth=True, small=True)
    goods.basket(r, -0.35, -2.2, z, 0.45)
    goods.jar(r, 1.2, -2.4, z, 0.65)
    r.rod((0.4, -0.65, z), (0.4, -0.65, z + 1.25), 0.04, e.PALM_WOOD, sides=5)
    r.rod((-0.9, -0.65, z), (-0.9, -0.65, z + 1.25), 0.04, e.PALM_WOOD, sides=5)
    r.rod((-1.05, -0.65, z + 1.2), (0.55, -0.65, z + 1.2), 0.03, e.PALM_WOOD, sides=5)
    for x, tone in ((-0.55, e.LINEN[0]), (0.05, e.BLUE)):
        r.box(x, -0.65, z + 0.42, 0.5, 0.07, 0.83, tone, bevel=0.0, bottom=True)


def _rooms(i):
    # The first room: the altar of the house, and seats for guests.
    i.box(-2.15, -1.35, F, 0.95, 0.8, 0.62, e.LIME, bevel=0.04)
    i.box(-2.15, -1.2, F + 0.62, 0.7, 0.5, 0.75, e.LIME, bevel=0.03)
    i.box(-2.15, -1.44, F + 0.7, 0.4, 0.06, 0.55, e.DEEP_BLUE, bevel=0.0)
    i.box(-2.15, -1.48, F + 0.72, 0.13, 0.06, 0.4, e.GOLD, bevel=0.0)
    goods.bowl(i, -2.45, -1.62, F + 0.62, 0.2, fill=e.EMBER)
    goods.rug(i, -0.9, -1.95, F, 1.25, 1.0)
    goods.stool(i, -1.45, -2.35, F, turn=20)
    goods.stool(i, 1.25, -1.5, F, turn=-70)
    # The living room.
    goods.bed(i, -2.1, 1.85, F, blanket=e.BLUE)
    goods.bed(i, -1.05, 1.85, F, blanket=e.RED, w=0.8)
    goods.chest(i, -2.0, 0.0, F, 0.85, turn=180)
    goods.table(i, -0.45, -0.05, F, 0.62, 0.45, 0.42)
    goods.cone_loaf(i, -0.6, -0.05, F + 0.42, 0.24)
    goods.bowl(i, -0.3, -0.05, F + 0.42, 0.22, fill=e.DATES[0])
    # The kitchen, in the corner with the stair behind it.
    goods.oven(i, 1.1, 2.35, F, 0.82, fire=True)
    goods.shelf(i, 0.15, 2.68, F, w=0.9, h=1.2, rows=3, goods=lambda p, x, y, z, n: goods.bowl(p, x, y, z, 0.24) if n % 2 else goods.jar(p, x, y, z, 0.27, stand=False, sides=6))
    for k, y in enumerate((-0.35, 0.95)):
        goods.jar(i, 1.42, y, F, 0.8 - k * 0.1, painted=k == 0)


def _site(parts):
    one, two, three = parts
    ground.marked(one, X0, Y0, X1 + 0.9, Y1)
    door = [(0, DOOR - 0.6, DOOR + 0.6)]
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(X0 - 0.5, Y0 - 0.6), (X1 + 1.2, Y0 - 0.6), (X1 + 1.2, Y1 + 0.5), (X0 - 0.5, Y1 + 0.5)], 0.03)
        ground.brick_walls(part, CORNERS, H, share, door, rest=(3, 2.0))
    ground.stair(two, X1 + 0.42, -2.75, 90, 1.1, 1.2, 5)
    ground.stair(three, X1 + 0.42, -2.75, 90, 1.1, H, 11)
    ground.heaps(two, -0.6, 0.6)
    ground.beams(three, CORNERS, H)
