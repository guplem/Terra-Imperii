"""The home of a rich family, as in Olynthus: a deep porch (pastas) looks south over the court, and the bedrooms of the
upper floor look over the porch. The guests see only the court and the dining room (andron)."""

import math

from shared import columns, goods, palette as g, plants, roofs, site, walls

X, Y0, Y1 = 7.8, -8.2, 8.0
CX, FRONT, PORCH, BLOCK = 3.2, -4.4, 0.8, 2.7  # the court, the line of the pillars, and the front of the high rooms
H, F = 2.8, 0.12
TOP = 5.3  # the top of the walls of the upper floor
RISE, EAVE, OUT = 0.27, 0.34, 0.22
LOW = H + 0.05
PASSAGE = 1.4

SOUTH = roofs.Pitch((0, FRONT), -90, RISE, LOW)
NORTH = roofs.Pitch((0, PORCH), 90, RISE, LOW)
WEST = roofs.Pitch((-CX, 0), 180, RISE, LOW)
EAST = roofs.Pitch((CX, 0), 0, RISE, LOW)
# The corners of the hole over the court, and the places where the valleys leave the roof.
A, B = (CX - EAVE, FRONT + EAVE), (CX - EAVE, PORCH - EAVE)
A2, B2 = (A[0] + A[1] - (Y0 - OUT), Y0 - OUT), (B[0] + BLOCK - B[1], BLOCK)
SOUTH_SHAPE = [A, (-A[0], A[1]), (-A2[0], A2[1]), A2]
NORTH_SHAPE = [(-B[0], B[1]), B, B2, (-B2[0], B2[1])]
EAST_SHAPE = [B, A, A2, (X + OUT, Y0 - OUT), (X + OUT, BLOCK), B2]
WEST_SHAPE = [(-x, y) for x, y in EAST_SHAPE[::-1]]


def build(m):
    b = m.body
    _shell(b)
    _inner(b)
    _court(b)
    _street(b)
    _roof(m.roof)
    _upper(m.roof)
    _andron(m.interior)
    _kitchen(m.interior)
    _rooms(m.interior)
    m.marker("Door", 0, Y0 - 1.0, 0)
    m.work((5.3, -0.75, F, 0), (0.9, 4.95, F, 180), (1.15, -3.2, 0.13, 90), (-4.7, -1.55, F, 90), (5.75, -6.3, F, 90))
    m.beds((-6.6, 6.35, F + 0.48), (-4.2, 6.35, F + 0.48), (5.3, 6.35, F + 0.48))
    m.marker("Store", 4.7, -5.3, F)
    _site(m.stages)


def _shell(b):
    w = walls.window
    ring = walls.rectangle(-X, Y0, X, Y1)
    front = [w(2.3), walls.gap(X, 2.3, 2.45, F), w(2 * X - 2.3)]
    walls.run(b, ring, H, [front, [w(2.2), w(6.0), w(13.4)], [w(2.4), w(X), w(13.2)], [w(2.8), w(10.2)]], closed=True, step=2.8)
    for a, e, u, z in ((0, 1, 4.6, 0.95), (3, 0, 7.2, 1.3), (1, 2, 9.2, 1.0)):
        walls.worn(b, ring[a], ring[e], u, z, rows=4, wide=4)


def _inner(b):
    door = dict(z=F, step=False)
    side = X - 0.32
    with b.indoors():
        site.floor(b, -side, Y0 + 0.3, side, Y1 - 0.3, F, size=2.4)
        for s in (-1, 1):
            # The walls of the court, and the passage from the street.
            a, e = ((s * CX, FRONT + 0.121), (s * CX, PORCH + 0.1))
            walls.inner(b, a, e, H - 0.01, [walls.door(3.35 if s < 0 else 2.35, 1.1, leaves=0, **door)], walls.COURT)
            walls.inner(b, (s * PASSAGE, Y0 + 0.37), (s * PASSAGE, FRONT - 0.121), H - 0.012, [walls.gap(2.2, 1.0, 2.05, F)], walls.COURT)
            low, high = sorted((s * PASSAGE, s * side))
            walls.inner(b, (low, FRONT), (high, FRONT), H - 0.014, [walls.door(3.2, 1.0, leaves=0, **door)] if s < 0 else [], walls.COURT)
            walls.inner(b, (s * CX, Y0 + 0.34), (s * CX, FRONT - 0.121), H - 0.016, [walls.gap(1.9, 1.0, 2.05, F)] if s > 0 else [], walls.PLAIN)
        walls.inner(b, (-PASSAGE, Y0 + 1.35), (PASSAGE, Y0 + 1.35), H - 0.018, [walls.door(PASSAGE, 1.7, 2.3, leaves=2, color=g.BAND, **door)], walls.COURT)
        doors = [walls.door(u, 1.1, 2.1, leaves=1 if u != side else 0, color=g.WOOD, **door) for u in (2.6, side, 2 * side - 2.6)]
        walls.inner(b, (-side, BLOCK), (side, BLOCK), H - 0.01, doors, walls.COURT, thick=0.3)
        for s in (-1, 1):
            walls.inner(b, (s * 2.75, BLOCK + 0.1), (s * 2.75, Y1 - 0.3), H - 0.02, [], walls.PLAIN)


def _court(b):
    with b.indoors():
        site.cobbles(b, -CX + 0.12, FRONT + 0.12, CX - 0.12, PORCH - 0.25, F + 0.012, 0.8)
        b.box(0, PORCH - 0.02, F - 0.06, CX * 2 - 0.2, 0.62, 0.15, g.LIMESTONE[1], bevel=0.0)
    for x in (-CX + 0.18, -1.08, 1.08, CX - 0.18):
        columns.doric(b, x, PORCH, F + 0.06, H - F - 0.26, 0.17, fine=False, stone=g.LIMESTONE[1])
    b.box(0, PORCH, H - 0.2, CX * 2 - 0.2, 0.26, 0.21, g.WOOD, bevel=0.0, bottom=True)
    z = F + 0.012
    columns.altar(b, 0, -1.7, z, 0.72, 0.56, 0.82, painted=False)
    # The head of the cistern that keeps the rain, with its rope and jar.
    b.lathe(-2.15, -3.4, z, [(0.44, 0), (0.42, 0.55), (0.5, 0.6), (0.48, 0.72), (0.34, 0.72), (0.32, 0.3)], g.LIMESTONE[0], sides=10, smooth=False, top=False)
    b.lathe(-2.15, -3.4, z + 0.42, [(0.33, 0), (0.05, 0.01)], g.WATER, sides=10)
    goods.vase(b, -1.45, -3.75, z, 0.62, "jug")
    goods.quern(b, 2.45, -3.2, z, turn=-90)
    plants.laurel(b, 2.6, 0.0, z, 0.95)
    plants.laurel(b, -2.6, -2.35, z, 0.85)
    plants.vine(b, [(-2.75, PORCH - 0.18, H - 0.1), (0, PORCH - 0.18, H - 0.12), (2.7, PORCH - 0.18, H - 0.1)], foot=(-2.8, PORCH - 0.45), leaves=11, seed=8, spread=0.1)


def _street(b):
    """A deep doorway, a herm and a bench. The rest of the wall tells the street nothing."""
    for s in (-1, 1):
        b.box(s * 1.22, Y0 + 0.1, 0, 0.32, 0.56, 2.62, g.LIMESTONE, bevel=0.0)
        b.box(s * 1.22, Y0 + 0.1, 2.52, 0.4, 0.64, 0.12, g.LIMESTONE, bevel=0.0, bottom=True)
    b.box(0, Y0 + 0.1, 2.6, 3.0, 0.6, 0.24, g.WOOD, bevel=0.0, bottom=True)
    b.box(0, Y0 - 0.25, 0, 2.7, 0.9, F - 0.01, g.LIMESTONE, bevel=0.03)
    site.earth(b, [(-2.0, Y0 + 0.1), (-2.3, Y0 - 1.1), (0, Y0 - 1.7), (2.3, Y0 - 1.1), (2.0, Y0 + 0.1)])
    columns.herm(b, 1.95, Y0 - 0.38)
    plants.laurel(b, -1.95, Y0 - 0.42, 0, 1.1)
    b.box(-4.7, Y0 - 0.32, 0, 1.7, 0.44, 0.42, g.LIMESTONE, bevel=0.04)


def _roof(r):
    tile = (0.72, 1.15)
    for pitch, shape, bare in ((SOUTH, SOUTH_SHAPE, (1, 3)), (NORTH, NORTH_SHAPE, (1, 2, 3)), (EAST, EAST_SHAPE, (1, 4, 5)), (WEST, WEST_SHAPE, (0, 1, 4))):
        roofs.slope(r, pitch, shape, tile, bare=bare, tails=1.3)
    up = roofs.SLAB + 0.06
    for s, side in ((1, EAST), (-1, WEST)):
        for p, q in ((A, A2), (B, B2)):
            roofs.valley(r, side.on(s * p[0], p[1], 0.13), side.on(s * q[0], q[1], 0.13))
        edge = s * (X + OUT)
        roofs.ridge(r, side.on(edge, Y0 - OUT, up), side.on(edge, BLOCK - 0.02, up), 0.15, 0.95)
        roofs.ridge(r, side.on(s * A2[0], Y0 - OUT, up), side.on(edge, Y0 - OUT, up), 0.13)
        a, e = ((X, Y0), (X, BLOCK - 0.15)) if s > 0 else ((-X, BLOCK - 0.15), (-X, Y0))
        roofs.upper(r, side, a, e, H, step=2.8)
    roofs.ridge(r, SOUTH.on(-A2[0], Y0 - OUT, up), SOUTH.on(A2[0], Y0 - OUT, up), 0.15, 0.95)
    roofs.upper(r, [SOUTH, EAST], (0, Y0), (X, Y0), H, join=max)
    roofs.upper(r, [SOUTH, WEST], (-X, Y0), (0, Y0), H, join=max)


def _upper(r):
    """The upper floor. It goes away with the roof, so the rooms under it stay open."""
    ring = walls.rectangle(-X, BLOCK - 0.15, X, Y1)
    for n in range(4):
        a, e = ring[n], ring[(n + 1) % 4]
        long = abs(a[0] - e[0]) + abs(a[1] - e[1])
        count = max(2, round(long / 2.6))
        with r.along(a, e):
            for k in range(count):
                p, q = long * k / count, long * (k + 1) / count
                r.face([(p, 0, H), (q, 0, H), (q, 0, TOP), (p, 0, TOP)], r.pick(g.MUD, 0.02))
            for u in ((2.2, 5.0, 7.8, 10.6, 13.4) if n == 0 else (3.9, X, 11.7) if n == 2 else (2.7,)):
                _window(r, u, 4.15 if n == 0 else 3.9)
    r.face([(-X + 0.4, BLOCK, H + 0.02), (-X + 0.4, Y1 - 0.4, H + 0.02), (X - 0.4, Y1 - 0.4, H + 0.02), (X - 0.4, BLOCK, H + 0.02)], g.WOOD[2])
    front, back = roofs.gable(r, -X, BLOCK - 0.15, X, Y1, TOP, 0.82, eave=0.42, side=0.3, tile=(0.76, 1.1))
    # A plain leaf of clay stands on each end of the ridge.
    for s in (-1, 1):
        roofs.leaf(r, s * (X + 0.31), (BLOCK - 0.15 + Y1) / 2, TOP + 0.82 + 0.27, 0.42, turn=90 * s, color=g.TILES, back=g.COVERS[0])


def _window(r, u, z):
    r.box(u, 0.02, z, 0.72, 0.09, 0.78, g.SOOT, bevel=0.0, bottom=True)
    for x in (-0.12, 0.12):
        r.box(u + x, 0.0, z, 0.06, 0.12, 0.78, g.WOOD, bevel=0.0)
    r.box(u, 0.0, z + 0.76, 1.0, 0.2, 0.12, g.DARK_WOOD, bevel=0.0, bottom=True)
    r.box(u, 0.0, z - 0.09, 0.94, 0.24, 0.1, g.LIMESTONE, bevel=0.0, bottom=True)
    for s in (-1, 1):
        with r.placed(u + s * 0.37, -0.05, z, turn=-s * 12):
            r.box(s * 0.19, 0, 0, 0.37, 0.05, 0.76, g.BAND, bevel=0.0, bottom=True)


def _andron(i):
    """The dining room: red walls, couches on a raised edge along them, and a floor of pebbles with the meander."""
    x0, x1, y0, y1 = -X + 0.36, -CX - 0.12, Y0 + 0.36, FRONT - 0.12
    _paint(i, [((x0, y1), (x0, y0)), ((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (-3.66, y1)), ((-4.9, y1), (x0, y1))], walls.RED_ROOM)
    up = FRONT + 0.12
    _paint(i, [((x0, BLOCK - 0.15), (x0, up)), ((x0, up), (-4.9, up)), ((-3.66, up), (x1, up)), ((x1, up), (x1, -1.6))], walls.YELLOW_ROOM)
    z = F + 0.008
    i.face([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], g.LIMESTONE[2])
    edge = 0.1
    for ax, bx, ay, by in ((x0, -6.42, y0, y1), (-6.42, -4.35, y0, -6.86), (-4.35, x1, y0, -5.5)):
        i.box((ax + bx) / 2, (ay + by) / 2, z, bx - ax, by - ay, edge, g.LIMESTONE[0], bevel=0.0)
    cx, cy, w = -5.35, -5.85, 0.95
    i.face([(cx - w, cy - w, z + 0.007), (cx + w, cy - w, z + 0.007), (cx + w, cy + w, z + 0.007), (cx - w, cy + w, z + 0.007)], g.rgb("2F3A48"))
    for turn in range(4):
        with i.placed(cx, cy, z + 0.014, turn=90 * turn), i.placed(tilt=-90):
            goods.meander(i, -w + 0.08, w - 0.4, 0, -w + 0.08, 0.3)
    i.lathe(cx, cy, z + 0.014, [(0.3, 0), (0.29, 0.002)], g.PURPLE, sides=8)
    for x, y, turn, tone, trim in ((-6.95, -5.45, 0, g.PURPLE, g.YELLOW), (-5.45, -7.38, 90, g.GREEN, g.CREAM), (-3.82, -6.6, 0, g.YELLOW, g.BAND)):
        goods.couch(i, x, y, z + edge, turn=turn, blanket=tone, stripe=trim)
    for x, y in ((-6.04, -5.3), (-5.2, -6.55)):
        goods.table(i, x, y, z, 0.7, 0.4, 0.44)
        goods.cup(i, x - 0.15, y, z + 0.44, 0.2)
    # The room before it, where the wine meets the water.
    goods.vase(i, -5.6, -1.55, F, 0.95, "krater")
    goods.table(i, -7.0, -1.5, F, 0.55, 1.2, 0.72, turn=0)
    for k in range(2):
        goods.vase(i, -7.0, -1.75 + k * 0.5, F + 0.72, 0.36, ("jug", "amphora", "jug")[k])
    for k in range(2):
        goods.jar(i, -6.95 + k * 0.42, 0.35, F, 0.95)
    goods.shield(i, -CX - 0.13, 0.38, F + 1.5, turn=-90, tilt=0)


def _paint(i, lines, bands):
    """Paint on the walls of a room, 9 mm before them, up to the height of the windows."""
    for a, e in lines:
        long = math.dist(a, e)
        with i.along(a, e):
            low = F
            for top, tone in bands:
                high = min(top + F, 1.72)
                for k in range(2):
                    p, q = long * k / 2, long * (k + 1) / 2
                    i.face([(p, 0.009, low), (p, 0.009, high), (q, 0.009, high), (q, 0.009, low)], i.pick(tone, 0.02))
                low = high


def _kitchen(i):
    goods.hearth(i, 5.3, -1.75, F, 0.95)
    goods.bench(i, 7.05, -1.6, F, 1.9, 0.6, 0.78, turn=90)
    for k in range(2):
        goods.loaf(i, 7.05, -2.2 + k * 0.4, F + 0.78, 0.27)
    goods.shelf(i, 6.5, BLOCK - 0.33, F, w=1.7, h=1.5, rows=3, goods=lambda p, x, y, z, n: goods.vase(p, x, y, z, 0.27, "jug") if n % 3 == 0 else goods.cup(p, x, y, z, 0.24), step=0.55)
    goods.basket(i, 4.0, -3.75, F, 0.55, fill=g.FIGS)
    goods.sack(i, 6.9, -3.6, F, 0.62, fill=g.GRAIN[0])
    # The store, behind the small room at the door.
    for k in range(3):
        goods.pithos(i, 6.95, -7.35 + k * 1.05, F, 1.25, lid=k != 1, fill=g.OIL, bands=False)
    for k in range(2):
        goods.jar(i, 4.0 + k * 0.42, -7.55, F, 0.9)


def _rooms(i):
    # The bedrooms, and between them the room where the women make cloth.
    goods.couch(i, -6.6, 6.3, F, blanket=g.BAND, stripe=g.CREAM)
    goods.couch(i, -4.2, 6.3, F, blanket=g.GREEN)
    goods.rug(i, -5.4, 5.9, F, 0.95, 1.8)
    goods.chest(i, -6.8, 3.6, F, 0.95, turn=90)
    goods.loom(i, 0.9, 5.95, F, cloth=g.PURPLE)
    goods.loom(i, -1.3, 6.3, F, cloth=g.BAND)
    goods.chair(i, -1.2, 4.5, F, turn=180)
    goods.basket(i, 0.1, 4.55, F, 0.5, fill=g.WOOL)
    goods.couch(i, 5.3, 6.3, F, blanket=g.PURPLE, w=1.25)
    goods.rug(i, 4.0, 5.9, F, 0.9, 1.7, color=g.BAND)
    goods.chest(i, 6.95, 4.3, F, 1.0, turn=-90)
    goods.table(i, 6.8, 7.0, F, 0.7, 0.5, 0.6)
    goods.vase(i, 6.8, 7.0, F + 0.6, 0.4, "oil")


def _site(parts):
    one, two, three = parts
    ring = walls.rectangle(-X, Y0, X, Y1)
    sides = list(zip(ring, ring[1:] + ring[:1]))
    gate = (0, X - 1.15, X + 1.15)
    site.marked(one, -X, Y0, X, Y1)
    site.stones(one, sides, [gate])
    inside = [((-CX, FRONT), (-CX, PORCH)), ((CX, FRONT), (CX, PORCH)), ((-X + 0.4, BLOCK), (X - 0.4, BLOCK)), ((-X + 0.4, FRONT), (-PASSAGE, FRONT)), ((PASSAGE, FRONT), (X - 0.4, FRONT))]
    doors = [(0, 2.9, 4.1), (1, 2.0, 3.2), (2, 2.0, 3.1), (2, 6.8, 8.0), (2, 11.7, 12.8), (3, 2.5, 3.74)]
    for part, share in ((two, 0.5), (three, 1.0)):
        site.earth(part, [(-X - 0.3, Y0 - 0.4), (X + 0.3, Y0 - 0.4), (X + 0.3, Y1 + 0.3), (-X - 0.3, Y1 + 0.3)], 0.03, soft=0)
        site.walls(part, sides, H, share, [gate], wide=1.9)
        site.walls(part, inside, H - 0.05, share, doors, thick=0.26, wide=2.0)
        for x in (-1.08, 1.08):
            part.lathe(x, PORCH, 0.03, [(0.18, 0), (0.17, 1.0 if part is two else H - 0.25)], g.LIMESTONE, sides=8, smooth=False)
    site.scaffold(two, (X, Y1), (-X, Y1), H * 0.55)
    site.bricks(two, 1.4, -1.5)
    # The upper floor is a frame of wood and brick.
    high = walls.rectangle(-X, BLOCK, X, Y1)
    three.box(0, PORCH, H - 0.2, CX * 2, 0.22, 0.2, g.WOOD, bevel=0.0, bottom=True)
    with three.placed(z=H):
        site.walls(three, list(zip(high, high[1:] + high[:1])), TOP - H, 0.75, wide=2.2, socle=0.0)
    for pitch, shape in ((SOUTH, SOUTH_SHAPE), (NORTH, NORTH_SHAPE), (EAST, EAST_SHAPE), (WEST, WEST_SHAPE)):
        site.rafters(three, pitch, shape, 1.5, wall=None if pitch is NORTH else H)
