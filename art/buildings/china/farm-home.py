"""The home of a farmer: walls of beaten earth under straw, a hall between two side rooms, and a court with a pigsty."""

from kit import furniture

from shared import goods, palette as p, plants, straw, walls
from shared.hall import Hall, ground, site, terrace

F = 0.15
HALL = Hall(8.4, 4.8, 2.35, 1.9, z=F, y=2.0, eave=0.7, side=0.55, bays=3)
X, Y = 5.0, -4.7  # the walls of the court
STY = (1.75, -4.55, 4.85, -2.05)


def build(m):
    b = m.body
    ground(b, [(-X, Y + 0.1), (0, Y - 0.5), (X, Y + 0.1), (X + 0.4, 0), (X, 4.7), (0, 5.2), (-X, 4.7), (-X - 0.4, 0)], 0.02)
    terrace(b, -4.55, -0.85, 4.55, 4.75, F)
    b.box(0, -1.05, 0, 1.7, 0.42, 0.08, p.STONE, bevel=0.02)
    _house(b)
    _court(b)
    _pigsty(b)
    with HALL.at(m.roof):
        straw.gable(m.roof, -4.2, -2.4, 4.2, 2.4, HALL.h, HALL.rise, cell=0.75)
    _rooms(m.interior)
    m.marker("Door", -0.2, Y - 1.0, 0)
    m.work((2.45, 0.95, F, 90), (0.05, 1.5, F, 180), (-2.85, -3.1, 0.02, -90))
    m.beds((-3.2, 3.05, F + 0.35), (-2.95, 0.42, F + 0.35, 90))
    m.marker("Store", 1.95, 3.2, F)
    _site(m)


def _house(b):
    with HALL.at(b):
        holes = [[walls.lattice(1.35, 0.85, 0.7, 1.15, 4, p.WOOD), walls.door(4.2, 1.25, 2.0), walls.lattice(7.05, 0.85, 0.7, 1.15, 4, p.WOOD)], [], [], []]
        walls.house(b, HALL.corners, HALL.h, holes, walls.layers(HALL.h, step=0.46), walls.EARTH_ROOM, step=1.4)
        for x in (-1.4, 1.4):
            walls.inner(b, (x, -2.13), (x, 2.13), HALL.h - 0.01, [walls.gap(2.15, 1.0, 2.0)], walls.EARTH_ROOM)
        with b.indoors():
            furniture.paving(b, -3.95, -2.15, 3.95, 2.15, 0.006, 1.5, colors=p.GROUND, made=furniture.EARTH)
    # A pole under the eave dries beans and herbs. Two hooks of wood hold it.
    for x in (-3.9, -1.5):
        b.beam((x, -0.38, 2.12), (x, -0.86, 2.24), 0.06, 0.07, p.WOOD)
    b.rod((-4.0, -0.8, 2.28), (-1.4, -0.8, 2.28), 0.03, p.BAMBOO, sides=5)
    for k in range(5):
        b.lathe(-3.7 + k * 0.5, -0.8, 1.86, [(0.02, 0), (0.09, 0.12), (0.05, 0.42)], (p.MILLET, p.LEAF, p.MILLET, p.RED, p.LEAF)[k], sides=5, bottom=True)


def _court(b):
    walls.yard(b, [(-1.0, Y), (-X, Y), (-X, 1.0)][::-1], 1.15, 0.28, walls.layers(1.15, step=0.4), 2.0, straw=True)
    walls.yard(b, [(0.75, Y), (X, Y), (X, 1.0)], 1.15, 0.28, walls.layers(1.15, step=0.4), 2.0, straw=True)
    for x in (-0.95, 0.7):
        b.box(x, Y, 0, 0.2, 0.36, 1.75, p.WOOD, bevel=0.03)
    # The gate leans open on the wall inside.
    with b.placed(-0.98, Y + 0.24, 0.05, turn=100):
        for k in range(4):
            b.box(0.18 + k * 0.33, 0, 0, 0.3, 0.05, 1.15, p.WOOD, bevel=0.0, bottom=True)
        for z in (0.22, 0.85):
            b.box(0.68, -0.05, z, 1.3, 0.05, 0.1, p.DARK_WOOD, bevel=0.0, bottom=True)
    # The hand mill, the grain that dries on a mat, and the tools at the wall.
    goods.quern(b, -3.75, -3.1, 0.02, turn=90, r=0.36)
    goods.mat(b, -3.0, -1.55, 0.02, 1.7, 1.0, turn=4)
    b.lump(-3.0, -1.55, 0.03, (1.25, 0.7, 0.12), p.MILLET, sides=9, rough=0.12, small=True)
    goods.tool(b, 1.95, -0.62, F, "hoe", turn=4, tilt=9, length=1.5)
    goods.tool(b, 2.3, -0.62, F, "fork", turn=-3, tilt=9, length=1.3)
    goods.jar(b, 3.75, -0.62, F, 0.62, lid=True)
    goods.jar(b, 3.2, -0.6, F, 0.45)
    plants.hen(b, -1.3, -2.6, 0.02, 200)
    plants.hen(b, -1.9, -2.15, 0.02, 160, p.HEN[1])
    plants.hen(b, 0.9, -1.75, 0.02, 20, p.HEN[2])


def _pigsty(b):
    """It stands apart from the house, because no source proves that the two were joined."""
    x0, y0, x1, y1 = STY
    ground(b, [(x0, y0), (x1 - 0.1, y0), (x1 - 0.1, y1), (x0, y1)], 0.035, soft=0, color=p.EARTH_FOOT)
    walls.yard(b, [(x0, Y + 0.15), (x0, y1), (x1, y1)], 0.75, 0.22, walls.layers(0.75, step=0.4), 2.0, straw=True, caps=(False, False))
    # A small straw roof on four posts keeps the sun away.
    posts = [(3.3, -4.35), (4.65, -4.35), (3.3, -2.75), (4.65, -2.75)]
    for x, y in posts:
        b.rod((x, y, 0), (x, y, 1.75 if y > -3 else 1.45), 0.06, p.WOOD, sides=6)
    for y, z in ((-4.35, 1.45), (-2.75, 1.75)):
        b.beam((3.1, y, z), (4.85, y, z), 0.09, 0.09, p.WOOD)
    for n in range(3):
        for k in range(4):
            y, z = -4.75 + n * 0.72, 1.43 + n * 0.135
            x = 2.95 + k * 0.52
            b.beam((x + 0.26, y, z), (x + 0.26, y + 0.95, z + 0.18), 0.53, 0.13, p.THATCH if n else p.OLD_THATCH)
    plants.pig(b, 2.75, -3.25, 0.035, 200, 0.95)
    plants.pig(b, 4.05, -3.55, 0.035, 60, 0.6, seed=4)
    b.box(2.35, -4.2, 0.035, 0.85, 0.36, 0.26, p.STONE, bevel=0.03)
    b.box(2.35, -4.2, 0.295, 0.7, 0.22, 0.012, p.MILLET[2], bevel=0.0)


def _rooms(i):
    # The stove stands in the right room, with its mouth to the back wall.
    places, top = goods.stove(i, 3.45, 1.0, F, length=1.8, deep=0.8, turn=-90, pots=2, chimney=0.7)
    goods.steamer(i, 3.45, 1.0 - places[0], top + F, 2, 0.32)
    goods.pot(i, 3.45, 1.0 - places[1], top + F, p.MILLET[1])
    goods.jar(i, 3.6, 3.65, F, 0.75, lid=True)
    goods.vat(i, 2.75, 3.75, F, 0.32, 0.55, fill=p.WATER)
    goods.basket(i, 1.95, 3.75, F, 0.5, fill=p.LEAF)
    goods.shelf(i, 2.2, -0.05, F, 1.3, 1.1, 0.34, 2, lambda q, x, y, z, n: goods.bowl(q, x, y, z, 0.24) if n % 2 else goods.jar(q, x, y, z, 0.24), 0.36, turn=180)
    # The hall: mats around a low table, and the shelf of the ancestors.
    goods.mat(i, 0, 2.35, F + 0.006, 2.1, 1.35)
    goods.low_table(i, 0, 2.45, F, 1.0, 0.5, 0.28)
    for x, tone in ((-0.28, p.LACQUER), (0.05, p.POT[0]), (0.32, p.LACQUER)):
        goods.bowl(i, x, 2.45, F + 0.28, 0.19, tone, p.MILLET[1])
    goods.table(i, -0.35, 3.85, F, 1.2, 0.4, 0.7, color=p.DARK_WOOD)
    goods.vase(i, -0.7, 3.85, F + 0.7, 0.34, p.GLAZE)
    goods.lamp(i, -0.1, 3.85, F + 0.7, 0.22)
    goods.sack(i, 1.0, 3.9, F, 0.58, fill=p.MILLET[0])
    # Two beds, a chest and a lamp.
    goods.bed(i, -3.2, 3.05, F, cover=p.BLUE_GREEN)
    goods.bed(i, -2.95, 0.42, F, turn=90, cover=p.YELLOW)
    goods.chest(i, -2.0, 3.8, F, 0.8, color=p.WOOD)


def _site(m):
    w, d = 4.2, 2.4
    a = [(HALL, (-w, -d), (-0.7, -d)), (HALL, (0.7, -d), (w, -d)), (HALL, (w, -d), (w, d)), (HALL, (w, d), (-w, d)), (HALL, (-w, d), (-w, -d))]
    site(m, [HALL], a, 1.7, tiled=False, yards=[((-X, -1.0), (-X, Y), 1.0), ((X, Y), (X, -1.0), 1.0)], base=(-X, Y, X, 4.5))
    # Bundles of straw wait for the roof.
    for k in range(4):
        m.stages[2].rod((2.2 + k * 0.42, -3.6, 0.2), (2.3 + k * 0.42, -2.3, 0.2), 0.19, p.THATCH, sides=7)
