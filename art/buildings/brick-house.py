"""A home of brick and plaster for two families: a kitchen, a bedroom and a porch with a vine."""

from kit import furniture, joinery, palette as c, props, roofs, stages, walls

X0, X1, Y0, Y1, H = -3.7, 3.7, -2.3, 2.7, 2.85
RISE = 1.55


def build(m):
    b = m.body
    corners = walls.rectangle(X0, Y0, X1, Y1)
    plaster = [(0.95, c.ROSE), (9, c.CREAM)]
    front = [walls.door(1.75, color=c.TEAL), walls.window(5.45, 0.95, 1.0, 1.2)]
    right = [walls.window(1.4, 0.7, 0.85, 1.3), walls.window(3.6, 0.7, 0.85, 1.3)]
    back = [walls.window(2.0, 0.8, 0.85, 1.3)]
    walls.enclosure(b, corners, H, [front, right, back, [walls.window(2.6, 0.7, 0.85, 1.3)]], plaster, [(0.8, c.RED), (9, c.CREAM)])
    walls.plinth(b, corners, 0.26, stone=1.15, skip=[(0, 1.0, 2.5)])
    walls.quoins(b, corners, H, (0, 1, 2, 3), color=c.BRICK, rise=0.52, bevel=0.0)
    for i, u, z in ((0, 4.2, 1.75), (1, 2.5, 0.7), (3, 4.2, 1.9), (2, 3.7, 1.4)):
        walls.bricks(b, corners[i], corners[(i + 1) % 4], u, z, rows=3)
    roofs.gable_roof(m.roof, X0, Y0, X1, Y1, H, RISE, col=0.6, row=0.8, eave=0.42, side=0.36, join=2)
    _porch(m)
    _yard(b)
    with b.indoors():
        furniture.boards(b, X0 + 0.2, Y0 + 0.2, X1 - 0.2, Y1 - 0.2, 0.12, 0.4)
    _rooms(m.interior)
    m.marker("Door", X0 + 1.75, Y0 - 1.0, 0)
    m.work((-2.6, 1.27, 0.12, 180), (-1.3, -1.4, 0.12, 180), (2.0, Y0 - 1.15, 0, 0))
    m.beds((1.25, 1.45, 0.59), (2.78, 1.45, 0.59), (2.4, -1.53, 0.59, 90))
    m.marker("Store", -0.6, 1.5)
    m.marker("Mat1", 2.15, 0.1, 0.14, 90)
    m.marker("Mat2", 2.15, -0.55, 0.14, 90)
    for n, x in enumerate((-2.9, -2.3, -1.7)):
        m.marker(f"Seat{2 * n + 1}", x, -0.68, 0.12, 180)
        m.marker(f"Seat{2 * n + 2}", x, 0.68, 0.12)
    m.marker("Smoke", -2.35, 1.7, 3.5)  # the fire is at one side of the kitchen
    m.marker("SiteBricks", -2.4, -4.85, 0)
    m.marker("StockWood_2x1x4_posts_each3", 4.312, 0.226, 0, 90)
    m.marker("StockBread_1x1x2_each16", -0.17, 1.1, 0.12)
    m.marker("StockGrain_1x1x1_each10", -0.17, -0.1, 0.12)
    m.marker("StockBerries_1x1x1_each10", -0.2, 0.5, 0.12)
    m.marker("StockGreens_1x1x1_each10", -0.9, 0.5, 0.12)
    m.marker("StockPot_1x1x1", -1.12, 1.54, 0.12)
    m.marker("StockMeat_1x1x1_each10", -0.6, -0.45, 0.12)
    stages.brick_site(m, stages.Shape(corners, H, RISE, door=(0, 1.75)))


def _porch(m):
    """A small roof over the door, on two wooden posts."""
    b, y = m.body, Y0 - 1.45
    for x in (X0 + 0.15, X0 + 3.2):
        furniture.post(b, x, y, 0, 2.12, 0.15, brace=0.42)
    b.beam((X0 - 0.15, y, 2.19), (X0 + 3.5, y, 2.19), 0.16, 0.17, c.WOOD, bevel=0.03)
    for x in (X0 + 0.15, X0 + 3.2):
        b.beam((x, y, 2.2), (x, Y0 + 0.1, 2.62), 0.11, 0.13, c.WOOD)
    roofs.shed_roof(m.roof, X0, y, X0 + 3.35, Y0, 2.28, 0.42, eave=0.3, side=0.18, col=0.57, row=0.6)
    furniture.paving(b, X0 - 0.1, y - 0.15, X0 + 3.5, Y0, 0.03, 0.85)


def _yard(b):
    furniture.bench(b, 1.75, Y0 - 0.38, 0, w=1.5)
    props.potted(b, 3.3, Y0 - 0.5, 0, 0.5)
    props.potted(b, 0.35, Y0 - 0.45, 0, 0.42)
    props.amphora(b, -0.35, Y0 - 0.3, 0.03, 0.8)


def _rooms(i):
    walls.partition(i, (0.35, Y0 + 0.28), (0.35, Y1 - 0.28), H, [walls.gap(1.2, 0.95, 2.05, 0.12)], [(0.8, c.RED), (9, c.CREAM)])
    # The kitchen: a stone cooking block with a fire on it.
    i.box(-2.35, 2.05, 0.12, 1.9, 0.75, 0.78, c.BRICK[1], bevel=0.04)
    i.box(-2.35, 2.03, 0.9, 2.0, 0.85, 0.08, c.STONE, bevel=0.03)
    i.box(-2.7, 1.68, 0.12, 0.6, 0.05, 0.5, c.SOOT, bevel=0.0)
    furniture.fire(i, -2.75, 2.0, 0.98, 0.42)
    props.pot(i, -1.95, 2.05, 0.98, 0.32)
    props.pot(i, -1.6, 2.1, 0.98, 0.22, c.IRON)
    furniture.table(i, -2.3, 0.0, 0.12, 2.0, 0.8, color=c.PALE_WOOD)
    furniture.bench(i, -2.3, 0.68, 0.12, 1.85)
    furniture.bench(i, -2.3, -0.68, 0.12, 1.85)
    for x in (-2.85, -2.05):
        props.loaf(i, x, 0.05, 0.87, 0.3)
    props.pot(i, -1.6, 0.12, 0.87, 0.22)
    furniture.shelf(i, -0.45, 2.22, 0.12, w=1.0, h=1.7, rows=4, goods=lambda p, x, y, z: props.jar(p, x, y, z, 0.27))
    props.dolium(i, -0.1, -1.5, 0.12, 0.8)
    props.sack(i, -3.1, -1.55, 0.12, 0.6, open_top=c.GRAIN)
    # The bedroom.
    furniture.rug(i, 2.15, -0.2, 0.12, 1.9, 1.3)
    furniture.bed(i, 1.25, 1.4, 0.12, blanket=c.TEAL)
    furniture.bed(i, 2.78, 1.4, 0.12, blanket=c.RED)
    furniture.bed(i, 2.4, -1.53, 0.12, turn=90, blanket=c.OCHRE)
    furniture.lamp(i, 2.02, 2.15, 0.12)
