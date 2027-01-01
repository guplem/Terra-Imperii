"""The estate farm: a long house, a barn and a wing for the tools around a yard, with a tower for the doves."""

from kit import carts, furniture, joinery, palette as c, props, roofs, stages, walls

HOUSE = (-3.3, 1.7, 6.4, 5.5, 3.1, 1.35)  # x0, y0, x1, y1, height, rise of the roof
BARN = (2.4, -4.7, 6.4, 1.7, 3.0, 1.3)
WING = (-6.4, -4.7, -2.9, 1.7, 2.6, 1.15)
TOWER = (-6.4, 1.7, -3.3, 5.5, 5.3, 1.05)
TILE = dict(col=0.8, row=1.25, join=2)


def _corners(block):
    return walls.rectangle(*block[:4])


def build(m):
    b = m.body
    furniture.ground(b, [(-6.7, -5.4), (0, -6.0), (6.7, -5.4), (6.9, 0), (6.7, 5.8), (0, 6.0), (-6.7, 5.8), (-6.9, 0)], 0.02)
    _house(m)
    _barn(m)
    _wing(m)
    _tower(m)
    _yard(b)
    with b.indoors():
        x0, y0, x1, y1 = HOUSE[:4]
        furniture.boards(b, x0 + 0.2, y0 + 0.2, x1 - 0.2, y1 - 0.2, 0.12, 0.45)
        for x0, y0, x1, y1 in (BARN[:4], WING[:4]):
            furniture.ground(b, walls.rectangle(x0 + 0.28, y0 + 0.02, x1 - 0.28, y1 - 0.28), 0.06, color=c.STRAW[1], soft=0, rings=4)
    _kitchen(m.interior)
    _hay(m.interior)
    _tools(m.interior)
    m.marker("Door", 0.1, -5.6, 0)
    m.work((-0.6, -2.2, 0.02, -90), (4.3, -2.4, 0.06, 0), (-4.4, -1.4, 0.06, 0), (0.4, 2.9, 0.12, 180))
    m.marker("Store", 4.3, 0.2, 0.06)
    m.marker("SiteWood_5x1x3", 3.4, -7.0, 0)
    m.marker("SiteBricks_4x2x3", 0.4, -6.9, 0)
    m.marker("StockGrain_7x2x2_each4", 3.45, -1.5, 0.06, 90)
    m.marker("StockStoneFieldTools_1x1x4", -5.3, 0.9, 0.06)
    m.marker("StockWoodFieldTools_1x1x4", -5.3, 0.3, 0.06)
    # The goods of iron.
    m.marker("StockMetalFieldTools_1x1x4", -4.59, 0.86, 0.06, 90)
    shapes = [stages.Shape(_corners(HOUSE), HOUSE[4], HOUSE[5], door=(0, 3.1)), stages.Shape(_corners(BARN), BARN[4], BARN[5], "y"), stages.Shape(_corners(WING), WING[4], WING[5], "y")]
    stages.brick_site(m, *shapes, scaffold=((0, 0), (1, 1)))


def _dress(b, block, which, plaster=None, color=None):
    corners = _corners(block)
    walls.quoins(b, corners, block[4], which, color=color or c.BRICK, rise=0.62, size=0.5, bevel=0.0)
    return corners


def _house(m):
    b = m.body
    x0, y0, x1, y1, high, rise = HOUSE
    red = dict(shutter=c.TEAL)
    front = [walls.window(1.7, 0.8, 0.95, 1.25, **red), walls.door(3.1, 1.2, 2.15, color=c.TEAL)]
    back = [walls.window(u, 0.75, 0.8, 1.4, **red) for u in (1.6, 7.4)]
    walls.enclosure(b, _corners(HOUSE), high, [front, [walls.window(1.9, 0.75, 0.8, 1.4, **red)], back, []], [(0.95, c.RED), (9, c.CREAM)], [(9, c.CREAM)], step=2.4)
    walls.plinth(b, _corners(HOUSE), 0.28, stone=1.9, skip=[(0, 2.3, 3.9), (0, 5.0, 9.7), (3, 0, 9)])
    corners = _dress(b, HOUSE, (1, 2))
    for i, u, z in ((0, 4.9, 2.1), (2, 4.4, 1.9)):
        walls.bricks(b, corners[i], corners[(i + 1) % 4], u, z)
    roofs.gable_roof(m.roof, x0 + 0.02, y0, x1, y1, high, rise, wall=c.CREAM, **TILE)
    # A long roof on columns before the house gives shade.
    for x in (-2.55, -0.9, 1.9):
        furniture.column(b, x, y0 - 1.45, 0.03, h=2.15, r=0.13, color=c.CREAM, base=c.RED, sides=6)
    b.beam((-2.85, y0 - 1.45, 2.27), (2.3, y0 - 1.45, 2.27), 0.16, 0.17, c.WOOD, bevel=0.02)
    roofs.shed_roof(m.roof, -2.75, y0 - 1.45, 2.3, y0, 2.36, 0.5, eave=0.3, side=0.05, col=0.7, row=0.9)
    furniture.paving(b, -2.75, y0 - 1.6, 2.3, y0, 0.03, 0.9)


def _barn(m):
    b = m.body
    x0, y0, x1, y1, high, rise = BARN
    gate = walls.gap((x1 - x0) / 2, 2.4, 2.55, 0.0, arch=True)
    right = [walls.slit(u, z=1.9) for u in (1.4, 3.2, 5.0)]
    walls.enclosure(b, _corners(BARN), high, [[gate], right, [], []], [(1.3, c.BRICK[0]), (9, c.OCHRE)], [(9, c.OCHRE)], thick=0.32, step=2.4)
    walls.plinth(b, _corners(BARN), 0.3, stone=1.9, skip=[(0, 0.6, 3.4), (2, 0, 9), (3, 0, 9)])
    corners = _dress(b, BARN, (0, 1), color=c.STONE)
    with b.along(corners[0], corners[1]):
        joinery.voussoirs(b, gate, c.BRICK, count=11, size=0.28)
    with m.roof.placed((x0 + x1) / 2, (y0 + y1) / 2, 0, turn=-90):
        half, wide = (y1 - y0) / 2, (x1 - x0) / 2
        roofs.gable_roof(m.roof, -half - 0.6, -wide, half, wide, high, rise, wall=c.OCHRE, eave=0.38, **TILE)


def _wing(m):
    b = m.body
    x0, y0, x1, y1, high, rise = WING
    right = [walls.gap(1.6, 1.3, 2.05, 0.0), walls.window(4.0, 0.75, 0.75, 1.25, shutter=c.TEAL)]
    walls.enclosure(b, _corners(WING), high, [[walls.window((x1 - x0) / 2, 0.8, 0.8, 1.25, shutter=c.TEAL)], right, [], [walls.slit(u, z=1.7) for u in (1.6, 3.4)]], [(0.95, c.RED), (9, c.CREAM)], [(9, c.CREAM)], step=2.4)
    walls.plinth(b, _corners(WING), 0.28, stone=1.9, skip=[(1, 0.7, 2.5), (2, 0, 9)])
    corners = _dress(b, WING, (0, 1))
    walls.bricks(b, corners[0], corners[1], 0.95, 2.0)
    walls.bricks(b, corners[3], corners[0], 4.6, 1.2)
    with m.roof.placed((x0 + x1) / 2, (y0 + y1) / 2, 0, turn=-90):
        half, wide = (y1 - y0) / 2, (x1 - x0) / 2
        roofs.gable_roof(m.roof, -half, -wide, half, wide, high, rise, wall=c.CREAM, eave=0.34, **TILE)


def _tower(m):
    """Doves live under its roof, and their dung makes a field rich."""
    b = m.body
    x0, y0, x1, y1, high, rise = TOWER
    walls.enclosure(b, _corners(TOWER), high, [[], [], [walls.slit(1.5, z=2.0)], [walls.slit(1.9, z=2.0)]], [(0.95, c.RED), (3.55, c.CREAM), (9, c.BRICK[1])], [(9, c.CREAM)], step=2.4)
    walls.plinth(b, _corners(TOWER), 0.28, stone=1.9, skip=[(0, 0, 9), (1, 0, 9)])
    corners = _dress(b, TOWER, (0, 1, 2, 3))
    for i in range(4):
        a, e = corners[i], corners[(i + 1) % 4]
        with b.along(a, e):
            wide = x1 - x0 if i % 2 == 0 else y1 - y0
            b.box(wide / 2, -0.05, 3.5, wide + 0.1, 0.12, 0.12, c.STONE, bevel=0.0)
            for row in range(2):
                for k in range(4):
                    u = wide / 2 + (k - 1.5) * 0.5
                    b.box(u, -0.01, 4.02 + row * 0.5, 0.2, 0.04, 0.24, c.SOOT, bevel=0.0)
                b.box(wide / 2, -0.08, 3.92 + row * 0.5, 2.1, 0.16, 0.05, c.WOOD, bevel=0.0)
    roofs.hip_roof(m.roof, x0, y0, x1, y1, high, rise, eave=0.4, col=0.7, row=0.85)


def _yard(b):
    with b.placed(0.5, -3.3, 0.02, turn=68):
        carts.cart(b)
    # A low wall closes the yard to the way.
    for x0, x1 in ((-2.7, -1.25), (1.45, 2.3)):
        b.box((x0 + x1) / 2, -4.75, 0, x1 - x0, 0.3, 0.95, c.CREAM, bevel=0.0)
        b.box((x0 + x1) / 2, -4.75, 0.95, x1 - x0 + 0.06, 0.42, 0.12, c.TILES, bevel=0.03)
    for x in (-1.2, 1.4):
        b.box(x, -4.75, 0, 0.42, 0.42, 1.7, c.BRICK, bevel=0.0)
        b.box(x, -4.75, 1.7, 0.56, 0.56, 0.14, c.TILES, bevel=0.03)
    for x, y, size in ((-2.45, 1.25, 0.85), (-2.1, 1.35, 0.75)):
        props.amphora(b, x, y, 0.03, size)
    furniture.bench(b, 1.45, 1.3, 0.03, w=1.0)
    props.potted(b, 2.0, -0.35, 0.02, 0.45)
    props.log_pile(b, -6.72, -2.0, 0, length=1.8, across=3, rows=3, radius=0.11)
    props.cypress(b, 6.75, -5.2, 0, tall=3.4, wide=0.8)
    props.bush(b, -5.2, -5.15, 0, 0.6)
    props.bush(b, -4.1, -5.2, 0, 0.5)
    props.barrel(b, 2.05, -4.2, 0.02, 0.85)


def _kitchen(i):
    """The people of the farm cook and eat here at noon."""
    x0, y0, x1, y1 = HOUSE[:4]
    walls.partition(i, (2.4, y0 + 0.28), (2.4, y1 - 0.28), HOUSE[4] - 0.01, [walls.gap(1.6, 1.0, 2.1, 0.12)], [(9, c.CREAM)], step=2.4)
    i.box(-2.1, 4.8, 0.12, 1.7, 0.75, 0.75, c.STONE[1], bevel=0.04)
    i.box(-2.1, 4.8, 0.87, 1.8, 0.85, 0.08, c.BRICK[1], bevel=0.03)
    furniture.fire(i, -2.4, 4.8, 0.95, 0.42)
    props.pot(i, -1.7, 4.8, 0.95, 0.34, c.IRON)
    furniture.table(i, 1.0, 4.25, 0.12, 1.9, 0.8, color=c.PALE_WOOD)
    furniture.bench(i, 1.0, 4.95, 0.12, 1.7)
    furniture.bench(i, 1.0, 3.62, 0.12, 1.7)
    props.loaf(i, 0.6, 4.25, 0.87, 0.3)
    props.basket(i, 1.3, 4.25, 0.87, 0.36)
    # Large jars for oil and wine stand in the cool room.
    for x, y in ((3.3, 4.85), (4.2, 4.85), (5.1, 4.85), (6.0, 4.85), (3.3, 2.4)):
        props.dolium(i, x - 0.1, y, 0.12, 0.85)
    furniture.shelf(i, 5.2, 2.15, 0.12, w=1.7, h=1.6, rows=3, turn=180, goods=lambda p, x, y, z: props.jar(p, x, y, z, 0.27))


def _hay(i):
    """Hay at the back of the barn, and the grain of the game beside the way."""
    i.lump(5.35, 0.75, 0.05, (1.5, 1.4, 1.5), c.STRAW, sides=11, rough=0.12)
    i.lump(3.3, 1.05, 0.05, (1.2, 0.7, 0.8), c.STRAW, sides=9, rough=0.12)
    with i.placed(5.55, -3.2, 0.06, turn=80):
        i.beam((-0.2, 0, 0.12), (1.7, 0, 0.6), 0.09, 0.1, c.WOOD)
        i.beam((-0.55, 0, 0.08), (0.45, 0, 0.05), 0.12, 0.11, c.DARK_WOOD)
        i.beam((-0.45, 0, 0.1), (-0.85, 0, 0.95), 0.07, 0.07, c.PALE_WOOD)


def _tools(i):
    """The wing keeps the tools of the field, and the hand mill for the food of the hens."""
    for k, kind in enumerate(("hoe", "rake", "shovel")):
        props.tool(i, -6.02, -1.5 + k * 0.4, 0.06, kind, turn=90, tilt=8, length=1.45)
    furniture.table(i, -4.7, -3.95, 0.06, 1.6, 0.65)
    props.basket(i, -5.1, -3.95, 0.82, 0.4, fill=c.GRAIN)
    props.basket(i, -4.4, -3.95, 0.82, 0.36, fill=c.FRUIT[3])
    for x, y in ((-5.85, -3.0), (-5.8, -2.35)):
        props.sack(i, x, y, 0.06, 0.62, open_top=c.GRAIN)
