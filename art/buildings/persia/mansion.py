"""The garden mansion: a porch of four high columns with bulls between two towers, a hall that rises over the rooms, and water at its feet."""

from shared import columns, goods, ground, paint, palette as p, plants, roofs, walls

X, Y0, Y1 = 8.6, -3.4, 6.8
IN = 4.7  # from the middle to the towers and to the rooms at the sides
H, F = 3.2, 0.24
PORCH, TOWER, HALL = 4.35, 4.75, 5.15
BACK = 4.4  # the wall behind the hall
CORNERS = [(-X, Y0), (-IN, Y0), (-IN, 0), (IN, 0), (IN, Y0), (X, Y0), (X, Y1), (-X, Y1)]
FRONT = [(x, Y0 + 0.45) for x in (-3.75, -1.35, 1.35, 3.75)]
PAINTED = [(0.95, p.RED), (1.05, p.CREAM), (9, p.PLASTER)]
INNER = [(x, y) for x in (-1.9, 1.9) for y in (1.5, 3.2)]


def build(m):
    b = m.body
    b.box(0, (Y0 + 0.1) / 2 - 0.35, 0, 2 * IN + 0.02, -Y0 + 0.7, F - 0.012, p.PALE_STONE, bevel=0.03)
    tower = [walls.window(1.3), walls.window(2.6)]
    side = [walls.window(u) for u in (1.8, 8.4)]
    walls.enclosure(b, CORNERS, H, [tower, [], [walls.window(1.4), walls.door(IN, 1.7, 2.6, F, leaves=2, sign=7, step=False), walls.window(8.0)], [], tower, side, [walls.window(u) for u in (2.0, 6.0, 11.2, 15.2)], side], outside=p.PLASTER, foot=p.RED, inside=PAINTED, step=2.4)
    _porch(b)
    with b.indoors():
        roofs.floor(b, -X + 0.35, 0.35, X - 0.35, Y1 - 0.35, F, p.RED_FLOOR, 2.2)
        for s in (-1, 1):
            a, c = sorted((s * (IN + 0.35), s * (X - 0.35)))
            roofs.floor(b, a, Y0 + 0.35, c, 0.34, F, p.RED_FLOOR, 2.2)
        _inner_walls(b)
    for x, y in FRONT:
        columns.column(b, x, y, F, PORCH - F, 0.19, rich=True)
    for x, y in INNER:
        columns.column(b, x, y, F, HALL - F, 0.15, painted=columns.PAINT, rows=11)
    _garden(b)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", 0, Y0 - 1.6, 0)
    m.work((6.5, -1.75, F, 90), (0, 2.3, F, 0), (-6.3, -1.4, F, 0), (0.0, 5.3, F, -90), (-3.0, -5.2, 0.02, 180))
    m.beds((-7.55, 5.4, F + 0.47), (7.55, 5.4, F + 0.47), (-7.45, 1.3, F + 0.47, 90))
    m.marker("Store", 3.3, 5.5, F)
    _site(m.stages)


def _porch(b):
    """The wall behind the columns: a red foot and two rows of lozenges."""
    for x0, x1 in ((-IN + 0.02, -1.35), (1.35, IN - 0.02)):
        b.box((x0 + x1) / 2, -0.01, F, x1 - x0, 0.06, 0.95, p.RED, bevel=0.0)
        paint.lozenges(b, x0, x1, -0.02, F + 0.95, 0.2, size=0.42)
        paint.lozenges(b, x0, x1, -0.02, H - 0.24, 0.22, size=0.42)
    for s in (-1, 1):
        a, c = sorted((s * IN, s * X))
        paint.lozenges(b, a + 0.06, c - 0.06, Y0 - 0.01, 0.42, 0.24, size=0.44)


def _inner_walls(b):
    top, run = H - 0.012, dict(step=2.4, bands=PAINTED)
    door = dict(w=1.05, h=2.1, z=F)
    for s in (-1, 1):
        walls.partition(b, (s * IN, 0.3), (s * IN, Y1 - 0.3), top, [walls.gap(1.9, **door)], **run)
        a, c = sorted((s * IN, s * (X - 0.3)))
        walls.partition(b, (a, 0.15), (c, 0.15), top, [walls.gap(1.2 if s > 0 else c - a - 1.2, **door)], **run)
        walls.partition(b, (a, 3.5), (c, 3.5), top, [walls.gap(1.0 if s > 0 else c - a - 1.0, **door)], **run)
    walls.partition(b, (-IN, BACK), (IN, BACK), top, [walls.gap(IN - 1.0, **door), walls.gap(IN + 3.2, **door)], **run)
    walls.partition(b, (1.2, BACK), (1.2, Y1 - 0.3), top, **run)


def _garden(b):
    y = -5.65
    ground.yard(b, [(-X, Y0 + 0.3), (-X, -6.7), (X, -6.7), (X, Y0 + 0.3)], soft=1)
    ground.paving(b, -1.1, -6.6, 1.1, Y0 - 0.65, 0.05)
    b.box(0, Y0 - 0.55, 0, 3.4, 0.42, F / 2, p.PALE_STONE, bevel=0.03)
    for s in (-1, 1):
        ground.channel(b, *sorted(((s * 1.3, y), (s * 4.55, y))))
        ground.basin(b, s * 5.3, y, 0, 1.5, 1.5, 0.3)
        ground.channel(b, *sorted(((s * 6.05, y), (s * 8.4, y))))
        for x in (3.2, 7.4):
            plants.bed(b, s * x, y + 1.0, 0.02, 1.9 if x > 5 else 2.3, 0.6, rows=3, step=0.6, flowers=True)
        plants.cypress(b, s * 8.05, -6.5, 0, 4.4, 0.95, sides=7)
        plants.cypress(b, s * 6.7, -6.55, 0, 3.8, 0.85, sides=7)
        plants.fruit_tree(b, s * 3.1, -6.5, 0.02, 1.0)
    ground.slab(b, 0, y, 0, 2.4, 0.8, 0.13)


def _roof(r):
    plain = dict(w=0.5, h=0.6, z=0.42, bars=1)
    for s in (-1, 1):
        a, c = sorted((s * IN, s * X))
        roofs.flat(r, a, 0, c, Y1, H, (0, s > 0, 1, s < 0), step=0.85, wall=p.PLASTER)
        box = walls.rectangle(a, Y0, c, 0)
        walls.upper(r, box, H, TOWER - H, [[walls.window(1.3, **plain), walls.window(2.6, **plain)]], color=p.PLASTER)
        roofs.flat(r, a, Y0, c, 0, TOWER, (1, 1, 1, 1), step=0.8, wall=p.PLASTER)
        paint.band(r, a + 0.25, c - 0.25, Y0 - 0.02, H + 0.02, 0.32, 6)
    roofs.flat(r, -IN, BACK, IN, Y1, H, (0, 0, 1, 0), step=0.85, wall=p.PLASTER)
    wide = dict(plain, w=0.9, z=0.95)
    hall = walls.rectangle(-IN, 0, IN, BACK)
    walls.upper(r, hall, H, HALL - H, [[], [walls.window(2.2, **wide)], [walls.window(u, **wide) for u in (2.4, 7.0)], [walls.window(2.2, **wide)]], color=p.PLASTER)
    roofs.flat(r, -IN, 0, IN, BACK, HALL, step=0.85, wall=p.PLASTER)
    # The porch: a beam on the backs of the bulls, and a painted board on it.
    columns.beam(r, (-IN + 0.02, FRONT[0][1]), (IN - 0.02, FRONT[0][1]), PORCH, 0.34, 0.24)
    roofs.flat(r, -IN + 0.01, Y0 + 0.2, IN - 0.01, 0.0, PORCH + 0.24, (1, 0, 0, 0), wall=p.CEDAR[1])
    top = H + roofs.UP
    goods.rug(r, -6.5, 4.6, top, 1.7, 2.6, signs=3)
    for y in (3.6, 5.6):
        r.rod((-7.2, y, top + 0.12), (-5.8, y, top + 0.12), 0.12, p.BLUE, sides=8, end_color=p.YELLOW)
    roofs.awning(r, 5.5, 2.9, 7.9, 5.6, top, 1.75, cloth=(p.BLUE, p.CREAM))
    goods.rug(r, 6.7, 4.2, top, 1.6, 2.2, color=p.BLUE, inner=p.RED, signs=2)
    goods.table(r, 6.7, 4.2, top + 0.02, 0.9, 0.6, 0.4)
    goods.bowl(r, 6.7, 4.2, top + 0.42, 0.34, fill=p.POMEGRANATE[0])


def _rooms(i):
    # The hall: two couches look at each other over a long rug.
    goods.rug(i, 0, 2.5, F, 2.6, 3.2, signs=3)
    for s in (-1, 1):
        goods.couch(i, s * 3.6, 2.9, F, turn=-s * 90, cloth=p.RED if s < 0 else p.BLUE)
        goods.table(i, s * 2.75, 2.9, F, 0.5, 0.9, 0.45)
    goods.lamp(i, 0, 3.95, F, 1.2)
    goods.horn(i, 2.75, 2.75, F + 0.45, 0.3, turn=90)
    goods.bowl(i, -2.75, 3.0, F + 0.45, 0.34, fill=p.GRAPE[0], color=p.SILVER)
    goods.chest(i, -3.6, 0.8, F, 0.9, turn=180)
    # Left: the writer in the tower, a guest, and a room to sleep.
    goods.table(i, -6.3, -2.3, F, 1.4, 0.6)
    for k in range(4):
        goods.tablet(i, -6.75 + k * 0.28, -2.3, F + 0.7, turn=k * 9)
    goods.tablets(i, -8.0, -1.7, F, turn=90, w=1.5)
    goods.bed(i, -7.3, 1.3, F, turn=90, blanket=p.GREEN, length=1.7)
    goods.rug(i, -6.6, 2.5, F, 1.9, 0.9)
    goods.bed(i, -7.55, 5.2, F, blanket=p.BLUE)
    goods.rug(i, -6.1, 5.0, F, 1.1, 1.8, color=p.BLUE, inner=p.RED, signs=2)
    goods.chest(i, -5.6, 6.12, F, 0.9)
    # Right: the kitchen in the tower, the room for wool, and a room to sleep.
    goods.oven(i, 7.5, -1.75, F, 0.95, turn=-90, burns=True)
    goods.table(i, 5.7, -2.7, F, 1.1, 0.55)
    for k in range(3):
        goods.loaf(i, 5.35 + k * 0.34, -2.7, F + 0.7, 0.28, kind=k)
    goods.jar(i, 7.75, -0.55, F, 0.8)
    goods.shelf(i, 8.0, 1.9, F, 1.7, 1.4, turn=-90, goods=lambda q, x, y, z, n: q.box(x, y, z, 0.3, 0.26, 0.2, p.WOOL[n % 5], bevel=0.03))
    goods.basket(i, 6.6, 0.8, F, 0.55, fill=p.WOOL, count=6)
    goods.bed(i, 7.55, 5.2, F, blanket=p.RED)
    goods.rug(i, 6.2, 5.0, F, 1.1, 1.8, signs=2)
    # Behind the hall: a quiet room with fruit, and the store for the wine.
    goods.couch(i, -2.4, 6.0, F, length=1.9)
    goods.rug(i, -2.4, 5.2, F, 1.9, 0.8, color=p.GREEN, inner=p.CREAM)
    for k in range(3):
        goods.jar(i, 1.75 + k * 0.78, 6.05, F, 0.95)
    goods.sack(i, 4.15, 5.2, F, 0.6, open_top=p.GRAIN[0])


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, -6.0, X, Y1, [*FRONT, *INNER], 0.19, bricks=(-7.4, 0.6), pile=(5.6, 4.4), pit=(6.4, -0.6))
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, ground.around(-X, -6.0, X, Y1, 0.4), 0.02, soft=1)
        ground.inside(part, -X, 0, X, Y1)
        ground.brick_walls(part, CORNERS, H, share, [(2, IN - 0.95, IN + 0.95)], bay=2.4, row=0.62)
        for s in (-1, 1):
            ground.brick_walls(part, [(s * IN, 2.7), (s * IN, Y1 - 0.4)], H, share, closed=False, thick=0.28, bay=2.4, row=0.7)
        ground.brick_walls(part, [(IN - 0.3, BACK), (-2.0, BACK)], H, share, closed=False, thick=0.28, bay=2.4, row=0.7)
        ground.channel(part, (-8.2, -5.65), (8.2, -5.65), 0.02, block=2.4)
    for x, y in [*FRONT, *INNER]:
        columns.base(two, x, y, 0.03, 0.17)
    for x, y in FRONT:
        columns.column(three, x, y, 0.03, PORCH, 0.17, sides=8)
    ground.scaffold(two, (X, Y0), (X, Y1), 1.5)
    ground.heaps(two, 0.2, -1.6)
    ground.beams(three, -X, 0.2, -IN, Y1, H, step=1.3)
    ground.beams(three, IN, 0.2, X, Y1, H, step=1.3)
    columns.beam(three, (-IN, FRONT[0][1]), (IN, FRONT[0][1]), PORCH + 0.03, 0.3, 0.22)
