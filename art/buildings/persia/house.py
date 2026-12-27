"""The common home: three rooms of mud brick around a yard, with a deep porch, an oven and a fig tree."""

from shared import columns, goods, ground, palette as p, plants, roofs, walls

H, F = 2.7, 0.14
X, Y0, Y1 = 4.0, -4.1, 4.4
IN, BACK = 1.0, 0.5  # the corner of the yard
CORNERS = [(-X, BACK), (IN, BACK), (IN, Y0), (X, Y0), (X, Y1), (-X, Y1)]
PORCH = -1.45
YARD = -4.25


def build(m):
    b = m.body
    main = [walls.window(0.95), walls.door(2.55)]
    walls.enclosure(b, CORNERS, H, [main, [walls.door(2.6)], [walls.window(1.5)], [walls.window(2.2), walls.window(6.4)], [walls.window(1.6), walls.window(5.6)], [walls.window(2.0)]])
    with b.indoors():
        roofs.floor(b, -X + 0.35, BACK + 0.35, X - 0.35, Y1 - 0.35, F, p.EARTH)
        roofs.floor(b, IN + 0.35, Y0 + 0.35, X - 0.35, BACK + 0.34, F, p.EARTH)
        walls.partition(b, (IN + 0.3, BACK + 0.15), (X - 0.3, BACK + 0.15), H - 0.012)
        walls.partition(b, (IN, BACK + 0.3), (IN, Y1 - 0.3), H - 0.012, [walls.gap(1.0, 1.05, 2.05, F)])
    _yard(b)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", -1.95, YARD - 1.0, 0)
    m.work((-2.95, -2.05, 0.02, 0), (-2.35, 2.5, F, -90))
    m.beds((1.95, 3.2, F + 0.47), (3.1, 3.2, F + 0.47))
    m.marker("Store", 2.2, -2.5, F)
    _site(m.stages)


def _yard(b):
    ground.yard(b, [(-X, BACK), (-X, YARD), (-2.9, YARD - 0.9), (-1.0, YARD - 0.9), (IN, YARD), (IN, BACK)], soft=1)
    walls.yard_wall(b, [(-X + 0.17, BACK + 0.02), (-X + 0.17, YARD), (-2.75, YARD)], 1.55)
    walls.yard_wall(b, [(-1.15, YARD), (IN + 0.02, YARD)], 1.55)
    for x in (-2.85, -1.05):  # the posts of the gate
        b.box(x, YARD, 0, 0.44, 0.5, 1.85, p.MUD_PALE, bevel=0.04)
    for x in (-3.55, -0.05):
        columns.column(b, x, PORCH, 0.02, 2.2, 0.095, sides=8)
    b.box(-1.5, BACK - 0.95, 0, 4.7, 1.85, 0.09, p.MUD_PALE, bevel=0.03)
    b.box(-3.0, BACK - 0.3, 0.09, 1.7, 0.44, 0.38, p.MUD, bevel=0.05)  # the bench of the porch
    goods.oven(b, -2.95, -3.1, 0.02, 0.95, turn=40, burns=True)
    plants.fruit_tree(b, 0.18, -3.2, 0.02, 0.7, fruit=p.FIG, tall=2.0, count=6)
    goods.jar(b, 0.6, -0.85, 0.09, 0.8)
    goods.jar(b, 0.62, -0.25, 0.09, 0.7, color=p.CLAY)
    goods.basket(b, -2.05, -3.45, 0.02, 0.45, fill=p.BREAD, count=4)
    goods.pot(b, -3.45, BACK - 0.3, 0.47, 0.28)


def _roof(r):
    roofs.flat(r, -X, BACK, IN, Y1, H, (1, 0, 1, 1))
    roofs.flat(r, IN, BACK, X, Y1, H, (0, 1, 1, 0))
    roofs.flat(r, IN, Y0, X, BACK, H - 0.02, (1, 1, 0, 1))
    # The porch has a lighter roof of reeds under the eave.
    columns.beam(r, (-X + 0.05, PORCH), (IN - 0.1, PORCH), 2.215, 0.2, 0.17)
    for k in range(7):
        x = -3.75 + k * 0.74
        r.beam((x, PORCH - 0.35, 2.45), (x, BACK + 0.02, 2.55), 0.1, 0.1, p.CEDAR)
    for k in range(6):
        y = PORCH - 0.3 + k * 0.355
        r.box(-1.52, y + 0.05, 2.512 + k * 0.018, 4.8, 0.36, 0.09, p.REED, bevel=0.0, bottom=True)
    top = H + roofs.UP
    # On summer nights the family sleeps on the roof, under a striped cloth.
    roofs.awning(r, -3.3, 1.9, -1.2, 3.5, top, 1.5, cloth=(p.RED, p.CREAM))
    goods.rug(r, -2.2, 2.7, top, 1.3, 1.9, turn=90, signs=1)
    r.box(2.5, -2.6, top - 0.02, 1.9, 1.4, 0.05, p.REED, bevel=0.0)
    for k in range(12):
        r.lump(1.9 + (k % 4) * 0.4, -3.0 + (k // 4) * 0.4, top + 0.025, (0.28, 0.28, 0.11), p.FIG if k % 4 < 2 else p.QUINCE, sides=5, small=True)
    goods.pot(r, 3.3, 3.5, top, 0.45)
    goods.pot(r, 2.75, 3.7, top, 0.36, color=p.PALE_CLAY)


def _rooms(i):
    goods.table(i, -3.05, 2.5, F, 0.75, 1.3, 0.62)
    for k in range(3):
        goods.loaf(i, -3.05, 2.1 + k * 0.36, F + 0.62, 0.28, kind=k)
    goods.rug(i, -1.2, 2.75, F, 1.2, 1.7, signs=2)
    goods.stool(i, -0.2, 3.2, F, turn=75, seat=p.BLUE)
    goods.shelf(i, -1.6, 3.83, F, 1.5, 1.35, goods=lambda q, x, y, z, n: goods.pot(q, x, y, z, 0.25, color=None if n % 3 else p.PALE_CLAY))
    goods.jar(i, -3.3, 3.65, F, 0.8)
    for x, tone in ((1.95, p.BLUE), (3.1, p.RED)):
        goods.bed(i, x, 3.0, F, blanket=tone, w=0.88, length=1.8)
    goods.chest(i, 3.0, 1.15, F, 0.8, turn=180)
    # The store: grain, dried fruit and the tools of the field.
    for k, y in enumerate((-3.3, -2.6)):
        goods.jar(i, 3.2, y, F, 1.0, seal=k == 0)
    goods.sack(i, 3.15, -1.75, F, 0.62, open_top=p.GRAIN[0])
    goods.sack(i, 3.2, -1.05, F, 0.6)
    goods.shelf(i, 2.4, 0.13, F, 1.4, 1.25, goods=lambda q, x, y, z, n: goods.pot(q, x, y, z, 0.24, color=p.PALE_CLAY if n % 2 else None))
    goods.basket(i, 1.75, -3.4, F, 0.5, fill=p.QUINCE)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, Y0, X, Y1, [(-3.55, PORCH), (-0.05, PORCH)], 0.095)
    doors = [(0, 2.0, 3.1), (1, 2.05, 3.15)]
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, ground.around(-X, Y0, X, Y1, 0.3), 0.02)
        ground.inside(part, -X, BACK, X, Y1)
        ground.inside(part, IN, Y0, X, BACK + 0.2)
        ground.brick_walls(part, CORNERS, H, share, doors)
        ground.brick_walls(part, [(IN, BACK), (X - 0.4, BACK)], H, share, closed=False, thick=0.3)
    for x in (-3.55, -0.05):
        columns.column(three, x, PORCH, 0.03, 2.2, 0.095, sides=8)
        columns.base(two, x, PORCH, 0.03, 0.095)
    ground.scaffold(two, (X, Y0), (X, Y1), 1.4)
    ground.heaps(two, -2.2, -2.8)
    ground.beams(three, -X, BACK, IN, Y1, H)
    ground.beams(three, IN, Y0, X, BACK, H, share=0)
