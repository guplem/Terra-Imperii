"""The villa of an official, as in Amarna: a walled garden with a pool, and a high hall in the middle of the house."""

from shared import columns, goods, ground, palette as e, plants, roofs, silo, walls
from shared.outline import cornice, rim, surface

X, FRONT, BACK = 6.7, -8.6, 8.4
WALL = 0.3  # the front of the house
H, F = 2.85, 0.12
T = walls.THICK
HOUSE = walls.rectangle(-X, WALL, X, BACK)
YARD = walls.rectangle(-X, FRONT, X, WALL + 0.35)
HALL = walls.rectangle(-2.75, WALL + 0.45, 2.75, 5.5)
GATE = (X - 0.85, X + 0.85)
PORCH = -1.75
POOL = (-3.7, -4.3)


def build(m):
    b = m.body
    _shell(b)
    _garden(b)
    _kitchen(m)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", 0, FRONT - 1.1, 0)
    m.work((4.65, -4.62, 0.03, 107), (-0.2, 4.35, F, 0), (4.4, 2.2, F, 90), (1.85, -5.7, 0.03, 90))
    m.beds((-5.0, 2.9, F + 0.36), (-5.0, 6.8, F + 0.36, 90), (0.0, 7.4, F + 0.36, -90))
    m.marker("Store", 4.4, 6.0, F)
    m.marker("Seat1", -1.95, 3.1, F, 90)
    m.marker("Seat2", 1.95, 3.1, F, -90)
    m.marker("Seat3", -0.2, 4.85, F + 0.2)
    m.marker("Smoke", 5.6, -4.3, 2.4)  # the people cook in the garden, under a mat
    m.marker("StockWood_2x1x4_posts_each3", 4.943, -9.324, 0)  # inside the wall of the garden
    m.marker("StockBread_1x1x2_each12", 4.06, 6.02, F)
    m.marker("StockGrain_1x1x1_each7", 4.79, 6.02, F)
    m.marker("StockBerries_1x1x1_each7", 3.35, 6.02, F)
    m.marker("StockGreens_1x1x1_each7", 2.15, 6.3, F)
    m.marker("StockPot_1x1x1", 2.72, 6.35, F)
    m.marker("StockMeat_1x1x1_each7", 3.15, 6.6, F)
    _site(m.stages)


def _shell(b):
    skirt = [(0.7, e.MUD_DARK), (0.84, e.LIME), (9, e.MUD_PALE)]
    front = [walls.window(1.7, bars=2), walls.window(3.9, bars=2), walls.door(X, 1.35, 2.25, F, leaf=None)]
    side = [walls.window(u, bars=2) for u in (1.6, 6.2)]
    back = [walls.window(u, bars=2) for u in (2.0, 6.7, 11.4)]
    inside = [(0.95, e.MUD_PALE), (1.05, e.BLUE), (9, e.LIME)]
    walls.enclosure(b, HOUSE, H, [front, side, back, side], skirt, inside, step=1.6)
    walls.worn(b, HOUSE[1], HOUSE[2], 2.9, 1.2, rows=5, wide=4)
    walls.worn(b, HOUSE[3], HOUSE[0], 5.0, 1.0, rows=4, wide=3)
    gap = [(0, GATE[0], GATE[1]), (2, 0.3, 2 * X - 0.3)]
    rim(b, YARD, 0, 2.05, e.MUD, thick=0.34, gaps=gap, bands=[(0.5, e.MUD_DARK), (1.9, e.MUD)], step=1.9, cap=e.LIME, soft=0.12)
    _gate(b)
    _stairs(b)
    with b.indoors():
        surface(b, HOUSE, F, e.FLOOR, inset=T - 0.02, size=2.0)
        door = dict(w=1.1, h=2.15)
        for x in (-2.55, 2.55):
            walls.partition(b, (x, WALL + T - 0.04), (x, BACK - T + 0.04), H - 0.01, [walls.gap(1.6, **door), walls.gap(5.75, **door)], inside, step=2.2)
        for x0, x1, holes in ((-X + T - 0.04, -2.6, []), (-2.5, 2.5, [walls.gap(4.2, **door)]), (2.6, X - T + 0.04, [])):
            walls.partition(b, (x0, 5.25), (x1, 5.25), H - 0.02, holes, inside, step=2.2)
        for x in (-1.25, 1.25):
            for y in (2.15, 4.0):
                columns.palm_column(b, x, y, F, H - F, 0.17, sides=6)


def _gate(b):
    """Two strong posts and a painted beam: the gate of a rich man."""
    y = FRONT + 0.2
    for x in (-1.15, 1.15):
        b.box(x, y, 0, 0.62, 0.62, 2.55, e.LIME, bevel=0.03, taper=0.93)
        b.box(x, y - 0.27, 0.9, 0.3, 0.1, 1.2, e.BLUE, bevel=0.0, bottom=True)
        b.box(x, y - 0.29, 1.3, 0.2, 0.1, 0.4, e.GOLD, bevel=0.0, bottom=True)
    b.box(0, y, 2.5, 2.95, 0.6, 0.36, e.LIME, bevel=0.0, bottom=True)
    cornice(b, walls.rectangle(-1.4, y - 0.26, 1.4, y + 0.26), 2.86, 0.34, 0.2, colors=e.PAINTS, step=0.24)
    columns.text(b, -1.3, 1.3, 2.54, 0.27, first=1, y=y - 0.3)
    for side in (-1, 1):
        with b.placed(side * 0.83, y + 0.12, 0.03, turn=90 + side * 6):
            b.box(0.4, 0, 0, 0.8, 0.07, 2.3, e.RED, bevel=0.0)
            for level in (0.45, 1.7):
                b.box(0.4, 0, level, 0.76, 0.13, 0.12, e.WOOD, bevel=0.0, bottom=True)


def _stairs(b):
    """The stair climbs along the front of the house to the roof."""
    ground.stair(b, 2.45, WALL - 0.36, 0, 1.0, H + roofs.UP, 13)


def _garden(b):
    ground.yard(b, [(-X + 0.2, FRONT + 0.3), (X - 0.2, FRONT + 0.3), (X - 0.2, WALL), (-X + 0.2, WALL)], 0.03, color=e.FLOOR, soft=0)
    ground.yard(b, [(-1.6, FRONT + 0.2), (-1.8, FRONT - 1.3), (0, FRONT - 1.7), (1.8, FRONT - 1.3), (1.6, FRONT + 0.2)], 0.025)
    # Flat stones lead from the gate to the porch.
    for i in range(5):
        b.box(b.rng.uniform(-0.08, 0.08), FRONT + 0.95 + i * 1.06, 0, 1.25, 0.86, 0.075, e.LIMESTONE, bevel=0.024, jitter=0.03)
    # The pool with its lotus and papyrus.
    px, py = POOL
    b.face([(px - 1.5, py - 1.05, 0.12), (px + 1.5, py - 1.05, 0.12), (px + 1.5, py + 1.05, 0.12), (px - 1.5, py + 1.05, 0.12)], b.pick(e.WATER, 0.02))
    for side in (-1, 1):
        b.box(px + side * 1.6, py, 0, 0.34, 2.6, 0.26, e.LIMESTONE, bevel=0.05)
        b.box(px, py + side * 1.15, 0, 2.9, 0.3, 0.25, e.LIMESTONE, bevel=0.05)
    plants.lotus(b, px - 0.6, py - 0.35, 0.12, 0.34)
    plants.lotus(b, px + 0.75, py + 0.25, 0.12, 0.28)
    plants.papyrus(b, px - 1.05, py + 0.65, 0.1, 1.35, stalks=6)
    plants.sycamore(b, -4.55, -6.6, 0, 1.08)
    plants.palm(b, -5.8, -1.7, 0, 4.6, (0.35, -0.3), seed=4)
    plants.bed_of_greens(b, -3.6, -1.55, 0, 2.6, 1.1, rows=4, kinds=[e.FROND, e.PAPYRUS])
    for x in (-1.0, 1.0):
        plants.papyrus(b, x * 1.65, FRONT + 0.95, 0.0, 1.2, stalks=4, spread=0.2)
    # The porch: a step and four painted columns.
    b.box(0, (PORCH + WALL) / 2 - 0.1, 0, 4.3, WALL - PORCH + 0.65, F, e.LIMESTONE[0], bevel=0.04)
    for x in (-1.8, -0.75, 0.75, 1.8):
        columns.papyrus(b, x, PORCH, F, 2.45, 0.15, sides=8)
    b.box(-2.75, WALL - 0.12, 0.0, 1.2, 0.5, 0.42, e.LIME, bevel=0.04)


def _kitchen(m):
    """The people cook in the garden, under a mat, because the smoke stays out of the house."""
    b = m.body
    goods.oven(b, 5.6, -4.3, 0.03, 0.95, turn=-90, fire=True)
    goods.quern(b, 2.7, -5.7, 0.03, turn=90)
    goods.table(b, 4.2, -3.9, 0.03, 1.3, 0.6, 0.55)
    for k in range(3):
        goods.cone_loaf(b, 3.8 + k * 0.22, -3.85 + (k % 2) * 0.12, 0.58, 0.26)
    goods.bowl(b, 4.6, -3.95, 0.58, 0.28, fill=e.GRAIN[1])
    roofs.shade(m.roof, 3.0, -6.1, 6.2, -3.3, 0.02, height=2.2, posts=False)
    for x in (3.1, 6.1):
        for y in (-5.98, -3.42):
            b.rod((x, y, 0), (x, y, 2.2 + (0.12 if y > -4 else 0)), 0.055, e.PALM_WOOD, sides=6)
    silo.base(b, 5.2, -7.25, 0.85, 1.35, turn=-110, sides=10)
    silo.dome(m.roof, 5.2, -7.25, 0.85, 1.35, 0.85, sides=10)
    silo.grain(m.interior, 5.2, -7.25, 0.85, 1.05)
    goods.jar(b, 3.0, -7.9, 0.03, 0.9, painted=True)


def _roof(r):
    roofs.flat_roof(r, HOUSE, H, color=e.MUD_PALE, gaps=[(0, 11.7, 12.75)], step=1.9)
    z = H + roofs.UP
    # The hall is higher than the rooms around it, and its light comes through small windows under the roof.
    rim(r, HALL, z - 0.05, z + 1.12, e.LIME, thick=0.3, bands=[(z + 0.28, e.MUD_DARK)], step=1.6, wave=0.0, soft=0.02)
    cornice(r, HALL, z + 1.06, 0.36, 0.2, inset=0.09, colors=e.PAINTS, step=0.36, roll=e.YELLOW, floor=e.ROOF)
    for n in range(4):
        a, b = HALL[n], HALL[(n + 1) % 4]
        long = abs(a[0] - b[0]) + abs(a[1] - b[1])
        with r.along(a, b, z):
            for k in range(3):
                u = long * (k + 0.5) / 3
                with r.placed(u, 0, 0.42, tilt=-4.3):
                    columns.plate(r, [(-0.36, 0), (0.36, 0), (0.36, 0.46), (-0.36, 0.46)], 0, 0.03, 0, 1, e.BLACK)
                    for j in range(4):
                        x = -0.27 + j * 0.18
                        columns.plate(r, [(x - 0.035, 0), (x + 0.035, 0), (x + 0.035, 0.46), (x - 0.035, 0.46)], 0, 0.015, 0, 1, e.LIMESTONE[0])
    # The porch has a light roof with a painted edge.
    low = walls.rectangle(-2.15, PORCH - 0.32, 2.15, WALL + 0.12)
    r.box(0, (low[0][1] + low[2][1]) / 2, 2.56, 4.3, low[2][1] - low[0][1], 0.2, e.LIME, bevel=0.0, bottom=True)
    cornice(r, walls.rectangle(-2.12, PORCH - 0.29, 2.12, WALL + 0.02), 2.75, 0.3, 0.16, colors=e.PAINTS, step=0.34, floor=e.ROOF)
    roofs.shade(r, -6.1, 5.0, -3.4, 7.6, z, height=1.75)
    goods.rug(r, -4.8, 6.2, z, 1.8, 1.4)
    goods.jar(r, -3.8, 7.2, z, 0.65, painted=True)
    goods.stool(r, -5.5, 5.6, z, turn=40)
    roofs.wind_catcher(r, 4.6, 6.3, z, size=1.25)
    goods.rug(r, 4.6, 2.4, z, 1.7, 1.2, turn=-5, border=e.MAT[1])
    for i in range(10):
        r.lump(4.05 + (i % 5) * 0.28, 2.2 + (i // 5) * 0.35, z + 0.02, (0.25, 0.2, 0.09), e.DRIED, sides=6, smooth=True, small=True)
    goods.basket(r, -4.9, 2.0, z, 0.55)


def _rooms(i):
    # The hall: the seat of the master on a low stage, a mat, and stools for the guests.
    i.box(-0.2, 4.9, F, 1.9, 0.6, 0.2, e.LIME, bevel=0.03)
    goods.stool(i, -0.2, 4.85, F + 0.2, seat=e.RED)
    goods.rug(i, 0, 3.1, F, 1.7, 1.5)
    for x, turn in ((-1.95, 60), (1.95, -60)):
        goods.stool(i, x, 3.1, F, turn=turn)
    goods.offering(i, -1.9, 4.75, F, 0.85)
    goods.jar(i, 2.05, 1.05, F, 0.95, painted=True)
    # The bedrooms.
    goods.bed(i, -5.0, 2.9, F, blanket=e.BLUE)
    goods.chest(i, -3.6, 4.7, F, 0.95)
    goods.rug(i, -3.95, 2.5, F, 0.9, 1.6)
    goods.bed(i, -5.0, 6.75, F, turn=90, blanket=e.GREEN)
    goods.chest(i, -5.6, 5.75, F, 0.9, turn=180, paint=e.RED)
    goods.bed(i, 0.0, 7.4, F, turn=-90, blanket=e.RED, w=1.05)
    goods.rug(i, 0.0, 6.25, F, 1.6, 0.95, border=e.BLUE)
    goods.chest(i, -1.8, 7.65, F, 0.85)
    # The study of a scribe, on the right.
    goods.rug(i, 4.4, 2.3, F, 1.6, 1.3, border=e.BLUE)
    goods.table(i, 5.35, 2.3, F, 0.6, 1.0, 0.42)
    for k in range(3):
        goods.scroll(i, 5.35, 2.05 + k * 0.2, F + 0.42, 0.34, turn=8 * k)
    goods.shelf(i, 4.4, 4.92, F, w=1.7, h=1.4, rows=3, goods=lambda p, x, y, z, n: goods.scroll(p, x, y, z, 0.26, turn=90))
    # The store room.
    for k in range(5):
        goods.seal(i, 5.9 - (k % 2) * 0.55, 5.75 + k * 0.36, F, 0.85)
    goods.basket(i, 3.25, 7.6, F, 0.6, fill=e.GRAIN)
    goods.cloth(i, 4.2, 7.5, F, 0.6, 0.45, layers=5, colors=[e.LINEN[0], e.BLUE, e.LINEN[1]])


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, FRONT, X, BACK)
    ground.drying(one, 2.6, -5.0, 6, 5)
    door = [(0, X - 0.75, X + 0.75)]
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(-X - 0.4, FRONT - 0.5), (X + 0.4, FRONT - 0.5), (X + 0.4, BACK + 0.4), (-X - 0.4, BACK + 0.4)], 0.03)
        ground.brick_walls(part, HOUSE, H, share, door, wide=1.9, rest=(0, 10.3))
        ground.brick_walls(part, YARD, 1.9, share, [(0, *GATE), (2, 0.0, 2 * X)], thick=0.34, wide=1.9)
        for x in (-1.8, -0.75, 0.75, 1.8):
            part.lathe(x, PORCH, 0.03, [(0.24, 0), (0.24, 0.12), (0.14, 0.14), (0.13, 1.0 if part is two else 2.4)], e.LIMESTONE, sides=8, smooth=False)
    ground.heaps(two, 0, 4.0)
    ground.heaps(two, -3.4, -4.4)
    ground.beams(three, HOUSE, H)
    ground.stair(three, 2.45, WALL - 0.36, 0, 1.0, H, 13)
    ground.pit(three, 3.6, -5.4)
