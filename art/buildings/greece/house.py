"""The common home, as in Athens and Olynthus: rooms around a small court, and blank walls to the street."""

from shared import columns, goods, palette as g, plants, roofs, site, walls

X, Y0, Y1 = 4.8, -4.9, 5.0
WING, PORCH, ROOMS = -1.6, -0.5, 1.25  # the court lies on the right of WING, and in front of PORCH
H, F, LOW = 2.6, 0.1, 2.0
RISE, EAVE, OUT = 0.29, 0.32, 0.22
GATE = 1.55

BACK = roofs.Pitch((0, PORCH), 90, RISE, H + 0.05)
SIDE = roofs.Pitch((WING, 0), 180, RISE, H + 0.05)
CORNER = (WING + EAVE, PORCH - EAVE)
FAR = (-X - OUT, CORNER[1] + CORNER[0] + X + OUT)  # where the valley leaves the roof
BACK_SHAPE = [CORNER, (X + OUT, CORNER[1]), (X + OUT, Y1 + OUT), (-X - OUT, Y1 + OUT), FAR]
SIDE_SHAPE = [(CORNER[0], Y0 - OUT), CORNER, FAR, (-X - OUT, Y0 - OUT)]

TALL = [(X, PORCH), (X, Y1), (-X, Y1), (-X, Y0), (WING + 0.12, Y0)]
FENCE = [(WING + 0.12, Y0), (X, Y0), (X, PORCH)]


def build(m):
    b = m.body
    _shell(b)
    _court(b)
    _gate(m)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", GATE, Y0 - 1.0, 0)
    m.work((-1.35, 2.2, F, 180), (2.2, -2.3, 0.05, -90))
    m.beds((2.35, 3.65, F + 0.48), (3.75, 3.65, F + 0.48))
    m.marker("Store", -2.65, -2.9, F)
    _site(m.stages)
    # The court belongs on the left, where the first camera of the game looks.
    m.mirror()


def _shell(b):
    w = walls.window
    walls.run(b, TALL, H, [[w(3.6)], [w(2.3), w(7.0)], [w(2.6), w(6.9)], [w(1.6)]], cap=(True, True))
    walls.run(b, FENCE, LOW, [[walls.gap(GATE - FENCE[0][0], 1.2, LOW, F)], []], inside=walls.COURT, cap=(False, False))
    for low, high in ((FENCE[0][0], GATE - 0.75), (GATE + 0.75, X + 0.05)):
        walls.coping(b, [(low, Y0), (high, Y0)], LOW)
    walls.coping(b, [(X, Y0 + 0.44), (X, PORCH)], LOW)
    walls.worn(b, (-X, Y0), (X, Y0), 2.45, 0.9)
    walls.worn(b, (-X, Y1), (-X, Y0), 4.7, 1.0)
    with b.indoors():
        site.floor(b, -X + 0.3, Y0 + 0.3, WING, Y1 - 0.3, F, size=2.2)
        site.floor(b, WING, ROOMS, X - 0.3, Y1 - 0.3, F, size=2.2)
        walls.inner(b, (WING, Y0 + 0.361), (WING, ROOMS + 0.1), H - 0.01, [walls.door(3.25, 1.0, z=F, step=False, leaves=0)], walls.COURT)
        doors = [walls.door(3.2, 1.0, z=F, step=False, leaves=0), walls.door(6.4, 1.0, z=F, step=False, color=g.BAND)]
        walls.inner(b, (-X + 0.3, ROOMS), (X - 0.3, ROOMS), H - 0.015, doors, walls.COURT)


def _court(b):
    with b.indoors():
        site.cobbles(b, WING + 0.1, Y0 + 0.3, X - 0.3, PORCH - 0.25, 0.05, 0.72)
        b.box((WING + X) / 2 - 0.05, (PORCH + ROOMS) / 2 - 0.1, 0, X - WING - 0.4, ROOMS - PORCH + 0.35, F, g.LIMESTONE[1], bevel=0.0)
    for x in (0.55, 2.75):
        columns.post(b, x, PORCH, F, H - F - 0.17, 0.17)
    b.box((WING + X) / 2 + 0.05, PORCH, H - 0.17, X - WING - 0.2, 0.18, 0.18, g.WOOD, bevel=0.0, bottom=True)
    plants.olive(b, 3.2, -2.7, 0.03, 0.95, seed=5)
    plants.vine(b, [(0.4, PORCH - 0.14, H - 0.1), (2.7, PORCH - 0.14, H - 0.12), (4.3, PORCH - 0.14, H - 0.08)], foot=(0.3, PORCH - 0.35), leaves=9, spread=0.1)
    columns.altar(b, -0.45, -2.6, 0.05, 0.5, 0.45, 0.68, fire=False, painted=False)
    goods.jar(b, -1.2, -4.25, 0.05, 0.85)
    goods.jar(b, -0.8, -4.32, 0.05, 0.75)


def _gate(m):
    """Two posts of stone carry a small roof over the door to the street."""
    b, r = m.body, m.roof
    for side in (-1, 1):
        b.box(GATE + side * 0.69, Y0 + 0.17, 0, 0.26, 0.52, 2.26, g.LIMESTONE, bevel=0.0)
    b.box(GATE, Y0 + 0.17, 2.14, 1.75, 0.46, 0.2, g.WOOD, bevel=0.0, bottom=True)
    b.box(GATE, Y0 - 0.2, 0, 1.6, 0.6, F, g.LIMESTONE, bevel=0.04)
    b.box(GATE, Y0 + 0.2, 0, 1.15, 0.5, F, g.LIMESTONE, bevel=0.0)
    with b.placed(GATE - 0.53, Y0 + 0.36, F, turn=84):
        b.box(0.5, 0, 0, 1.0, 0.06, 1.98, g.BAND, bevel=0.0)
        for level in (0.35, 1.5):
            b.box(0.5, 0, level, 0.96, 0.1, 0.1, g.DARK_WOOD, bevel=0.0, bottom=True)
    with r.placed(GATE, Y0 + 0.17, 0, turn=90):
        roofs.gable(r, -0.35, -0.85, 0.35, 0.85, 2.34, 0.33, eave=0.15, side=0.22, wall=g.MUD_PALE, tile=(0.6, 0.9), thick=0.2, tails=0, join=1)
    site.earth(b, [(GATE - 1.4, Y0 + 0.1), (GATE - 1.6, Y0 - 1.0), (GATE, Y0 - 1.5), (GATE + 1.6, Y0 - 1.0), (GATE + 1.4, Y0 + 0.1)])
    columns.herm(b, GATE + 1.35, Y0 - 0.35)
    b.box(-3.0, Y0 - 0.3, 0, 1.5, 0.42, 0.42, g.LIMESTONE, bevel=0.04)


def _roof(r):
    tile = (0.62, 1.2)
    roofs.slope(r, BACK, BACK_SHAPE, tile, bare=(4,), tails=1.3)
    roofs.slope(r, SIDE, SIDE_SHAPE, tile, bare=(1,), tails=1.3)
    roofs.valley(r, SIDE.on(*CORNER, 0.13), SIDE.on(*FAR, 0.13))
    up = roofs.SLAB + 0.06
    roofs.ridge(r, BACK.on(-X - OUT, Y1 + OUT, up), BACK.on(X + OUT, Y1 + OUT, up), 0.14)
    roofs.ridge(r, SIDE.on(-X - OUT, Y0 - OUT, up), SIDE.on(*FAR, up), 0.14)
    roofs.upper(r, BACK, (X, PORCH + 0.02), (X, Y1), H)
    roofs.upper(r, BACK, (X, Y1), (-X, Y1), H)
    roofs.upper(r, [BACK, SIDE], (-X, Y1), (-X, Y0), H, join=max)
    roofs.upper(r, SIDE, (-X, Y0), (WING + 0.12, Y0), H)


def _rooms(i):
    walls.inner(i, (0.65, ROOMS + 0.1), (0.65, Y1 - 0.3), H - 0.02, [], walls.PLAIN, thick=0.2)
    # The hearth, and the food of the family.
    goods.hearth(i, -1.35, 3.1, F, 0.85)
    goods.shelf(i, -2.9, 4.42, F, w=1.5, h=1.35, rows=3, goods=lambda p, x, y, z, n: goods.cup(p, x, y, z, 0.24) if n % 2 else goods.vase(p, x, y, z, 0.27, "jug", sides=6), step=0.4)
    goods.table(i, -3.55, 2.85, F, 1.1, 0.6, 0.62, turn=8)
    for k in range(2):
        goods.loaf(i, -3.8 + k * 0.4, 2.85, F + 0.62, 0.27)
    goods.stool(i, -2.75, 2.35, F, turn=20)
    goods.stool(i, -3.8, 2.2, F, turn=-10)
    goods.vase(i, -0.1, 4.25, F, 0.75, "krater")
    goods.sack(i, 0.2, 1.75, F, 0.55, fill=g.GRAIN[0])
    # The bedroom.
    goods.couch(i, 2.35, 3.6, F, blanket=g.GREEN)
    goods.couch(i, 3.75, 3.6, F, blanket=g.BAND, stripe=g.CREAM)
    goods.rug(i, 3.0, 2.0, F, 1.7, 0.75)
    goods.chest(i, 1.15, 2.78, F, 0.85, turn=90)
    goods.lamp(i, 3.05, 4.35, F)
    # The work of wool, and the store.
    goods.loom(i, -3.3, 0.72, F, cloth=g.PURPLE)
    goods.stool(i, -3.2, -0.6, F, turn=10)
    goods.basket(i, -2.3, 0.35, F, 0.5, fill=g.WOOL)
    goods.pithos(i, -3.92, -3.95, F, 1.2)
    goods.pithos(i, -2.95, -4.05, F, 1.05, fill=g.GRAIN[1], lid=False)
    for k in range(3):
        goods.jar(i, -4.2, -2.7 + k * 0.42, F, 0.8, turn=90)
    goods.basket(i, -2.15, -4.2, F, 0.55, fill=g.FIGS)


def _site(parts):
    one, two, three = parts
    ring = [((-X, Y0), (X, Y0)), ((X, Y0), (X, Y1)), ((X, Y1), (-X, Y1)), ((-X, Y1), (-X, Y0))]
    rooms = [((-X + 0.3, ROOMS - 0.15), (X - 0.3, ROOMS - 0.15)), ((WING + 0.15, Y0 + 0.4), (WING + 0.15, ROOMS))]
    gate = (0, X + GATE - 0.6, X + GATE + 0.6)
    site.marked(one, -X, Y0, X, Y1)
    site.stones(one, ring, [gate])
    for part, share in ((two, 0.5), (three, 1.0)):
        site.earth(part, [(-X - 0.3, Y0 - 0.4), (X + 0.3, Y0 - 0.4), (X + 0.3, Y1 + 0.3), (-X - 0.3, Y1 + 0.3)], 0.03, soft=0)
        site.walls(part, [((-X, Y0), (WING, Y0)), ((X, PORCH), (X, Y1)), *ring[2:]], H, share)
        site.walls(part, [((WING, Y0), (X, Y0)), ((X, Y0), (X, PORCH))], LOW, share, [(0, GATE - WING - 0.6, GATE - WING + 0.6)])
        site.walls(part, rooms, H - 0.05, share, [(0, 2.7, 3.7), (0, 5.9, 6.9), (1, 2.8, 3.8)], thick=0.26)
    site.scaffold(two, (X, Y1), (-X, Y1), H * 0.5)
    site.bricks(two, 1.6, -2.6)
    for x in (0.55, 2.75):
        columns.post(three, x, PORCH, 0.03, H - 0.2)
    three.box((WING + X) / 2 + 0.05, PORCH, H - 0.17, X - WING - 0.2, 0.18, 0.18, g.WOOD, bevel=0.0, bottom=True)
    site.rafters(three, BACK, BACK_SHAPE, wall=H)
    site.rafters(three, SIDE, SIDE_SHAPE, wall=H)
