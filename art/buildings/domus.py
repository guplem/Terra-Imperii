"""The town house of a rich family. All rooms open to the atrium, where rain falls into a pool."""

from kit import furniture, palette as c, props, roofs, stages, walls

X, Y, H = 7.0, 8.5, 3.4  # half the width, half the depth, and the height of the walls
HX, HY = 1.8, 3.3  # half of the hole in the roof
RUN, RISE = 2.6, 1.5  # from a wall to the ridge
AX, AY = 3.2, 4.3  # half of the atrium
F = 0.14


def build(m):
    b = m.body
    _shell(b)
    _porch(m)
    _roof(m.roof)
    # The hole in the roof and the open shops show these parts, so they stay when the game hides Interior.
    with b.indoors():
        _atrium(b)
        _inner_walls(b, m.interior)
        _shop_fronts(b)
    _rooms(m.interior)
    _shops(m.interior)
    for x in (-6.4, 6.4):
        props.cypress(b, x * 1.03, -Y - 1.2, 0, 3.4, 0.85)
    m.marker("Door", 0, -Y - 2.4, 0)
    m.work((-4.3, -6.7, F), (4.4, -6.0, F), (-5.5, 2.2, F, 90), (0, 5.5, F), (1.95, 0, F, 90))
    m.beds((-5.7, -2.2, F + 0.47, 90), (5.7, -2.2, F + 0.47, -90), (5.7, 2.2, F + 0.47, -90))
    m.marker("Store", -4.6, 6.2, F)
    stages.brick_site(m, stages.Shape(walls.rectangle(-X, -Y, X, Y), H, RISE, "none"))
    _site(m.stages[1], m.stages[2])


def _site(two, three):
    """The atrium stays open: columns first, then a ring of wood around the hole."""
    for part, tall in ((two, 1.2), (three, H - 0.2 - 0.24)):
        for x in (-HX, HX):
            for y in (-HY, HY):
                part.lathe(x, y, 0.2, [(0.3, 0), (0.3, 0.12), (0.21, 0.14), (0.19, tall)], c.MARBLE, sides=8)
    ridge, top = [(-X + RUN, -Y + RUN), (X - RUN, -Y + RUN), (X - RUN, Y - RUN), (-X + RUN, Y - RUN)], H + RISE - 0.05
    outer, hole = walls.rectangle(-X - 0.25, -Y - 0.25, X + 0.25, Y + 0.25), walls.rectangle(-HX, -HY, HX, HY)
    for n in range(4):
        k = (n + 1) % 4
        three.beam((*ridge[n], top), (*ridge[k], top), 0.14, 0.17, c.WOOD)
        three.beam((*hole[n], H - 0.12), (*hole[k], H - 0.12), 0.2, 0.2, c.WOOD)
        three.beam((*outer[n], H - 0.1), (*ridge[n], top), 0.13, 0.16, c.WOOD)
        three.beam((*ridge[n], top), (*hole[n], H + 0.02), 0.13, 0.16, c.WOOD)
        flat = n % 2 == 0  # the ridge of this side goes along x
        long = (X if flat else Y) - RUN
        count = round(long)
        for i in range(count + 1):
            u = -long + 2 * long * i / count
            side = -1 if n in (0, 3) else 1
            wide, inner = (Y, HY) if flat else (X, HX)
            place = [(side * (wide + 0.3), H - 0.12), (side * (wide - RUN), top), (side * inner, H + 0.02)]
            points = [(u, v, z) if flat else (v, u, z) for v, z in place]
            three.beam(points[0], points[1], 0.1, 0.13, c.PALE_WOOD)
            if abs(u) <= (HX if flat else HY) + 0.3:
                three.beam(points[1], points[2], 0.1, 0.13, c.PALE_WOOD)


def _shell(b):
    corners = walls.rectangle(-X, -Y, X, Y)
    plaster = [(0.95, c.RED), (1.06, c.YELLOW), (9, c.WHITE)]
    shop = walls.gap(2.75, 2.9, 2.35, 0.9)
    other = walls.gap(2 * X - 2.75, 2.9, 2.35, 0.9)
    gate = walls.door(X, 1.7, 2.6, z=F, leaves=2, trim=c.MARBLE, color=c.DARK_WOOD, step=False)
    side = [walls.window(u, 0.65, 0.7, 1.9, shutter=c.TEAL) for u in (6.2, 10.6, 14.6)]
    back = [walls.window(u, 0.8, 0.9, 1.7, shutter=c.TEAL) for u in (2.4, 7.0, 11.6)]
    walls.enclosure(b, corners, H, [[shop, gate, other], side, back, side], plaster, [(9, c.CREAM)], thick=0.35, step=2.0)
    walls.plinth(b, corners, 0.3, stone=1.9, skip=[(0, 5.9, 8.1)])
    walls.quoins(b, corners, H, (0, 1, 2, 3), rise=0.52, size=0.55, bevel=0.0)
    for i, u, z in ((1, 3.4, 1.5), (3, 8.4, 1.6), (2, 4.6, 1.4)):
        walls.bricks(b, corners[i], corners[(i + 1) % 4], u, z, rows=4, wide=4)
    _side_walls(b, corners)
    for x, cloth in ((-X + 2.75, [c.RED, c.LINEN]), (X - 2.75, [c.TEAL, c.LINEN])):
        b.box(x, -Y - 0.05, 0.84, 3.1, 0.62, 0.11, c.MARBLE, bevel=0.03, bottom=True)
        b.box(x, -Y + 0.05, 3.22, 3.3, 0.2, 0.2, c.WOOD, bevel=0.02, bottom=True)
        props.awning(b, x - 1.65, x + 1.65, -Y - 1.5, -Y - 0.03, 2.2, 2.78, cloth, stripes=8, rows=2)
        for side in (-1.55, 1.55):
            b.beam((x + side, -Y, 1.9), (x + side, -Y - 1.45, 2.16), 0.05, 0.05, c.DARK_WOOD)


def _side_walls(b, corners):
    """Flat columns, a green climber and a bench give the long walls a rhythm."""
    for i, climber in ((1, 12.6), (3, 4.4)):
        with b.along(corners[i], corners[(i + 1) % 4]):
            for u in (1.9, 4.4, 8.4, 12.6):
                b.box(u, -0.02, 0.28, 0.42, 0.14, 2.62, c.MARBLE, bevel=0.0)
                b.box(u, -0.03, 2.9, 0.58, 0.2, 0.2, c.MARBLE, bevel=0.0, bottom=True)
            b.rod((climber + 0.5, -0.12, 0), (climber + 0.7, -0.06, 2.2), 0.05, c.BARK, sides=5)
            for du, z, size in ((0.35, 0.5, 0.6), (0.75, 1.05, 0.8), (0.3, 1.5, 0.75), (1.0, 1.85, 0.8), (0.4, 2.2, 0.7), (1.3, 2.3, 0.6)):
                b.lump(climber + du, -0.06, z, (size, 0.36, size * 0.8), c.LEAF, sides=6, rough=0.22, vary=0.08, small=True)
            b.box(climber - 1.9, -0.36, 0.38, 1.5, 0.36, 0.08, c.MARBLE, bevel=0.0, bottom=True)
            for du in (-2.4, -1.4):
                b.box(climber + du, -0.36, 0, 0.14, 0.3, 0.38, c.STONE, bevel=0.0)


def _porch(m):
    """Two columns carry a small gable over the main door."""
    b, y = m.body, -Y - 1.15
    b.box(0, -Y - 0.75, 0, 3.7, 1.7, F, c.STONE, bevel=0.04)
    b.box(0, -Y - 1.75, 0, 3.2, 0.4, F * 0.5, c.STONE, bevel=0.02)
    for x in (-1.4, 1.4):
        furniture.column(b, x, y, F, 2.75, 0.2, base=c.RED, leaves=True)
        props.potted(b, x * 1.5, -Y - 0.45, 0, 0.5, 1.5)
    b.box(0, y, 2.88, 3.35, 0.36, 0.24, c.MARBLE, bevel=0.03, bottom=True)
    for x in (-1.4, 1.4):
        b.box(x, -Y - 0.5, 2.88, 0.32, 1.0, 0.24, c.MARBLE, bevel=0.0, bottom=True)
    with m.roof.placed(0, -8.62, 0, turn=-90):
        roofs.gable_roof(m.roof, -1.25, -1.65, 1.25, 1.65, 3.12, 0.92, eave=0.25, side=0.22, col=0.56, row=0.72, join=3, wall=c.RED, trim=c.MARBLE, vent=False)
    with m.roof.placed(0, y - 0.13, 3.2, tilt=90):
        m.roof.lathe(0, 0.3, 0, [(0.22, 0), (0.22, 0.05), (0.14, 0.07), (0.05, 0.1)], c.YELLOW, sides=10, smooth=False)


def _roof(r):
    """A ring of tiles: the outer slopes send the rain to the street, the inner ones to the pool."""
    pitch, eave, lip = RISE / RUN, 0.5, 0.4
    size = dict(col=0.72, row=1.0, join=3)
    ox, oy, low = X + eave, Y + eave, H - eave * pitch
    outer = [(-ox, -oy, low), (ox, -oy, low), (ox, oy, low), (-ox, oy, low)]
    for p, q in zip(outer, outer[1:] + outer[:1]):
        roofs.slope(r, p, q, RUN + eave, (RUN + eave) * pitch, hips=True, tails=1.5, **size)
    ix, iy, edge = HX - lip, HY - lip, H - lip * pitch
    # Seen from the pool, so the order is the other way round.
    inner = [(-ix, iy, edge), (ix, iy, edge), (ix, -iy, edge), (-ix, -iy, edge)]
    for p, q in zip(inner, inner[1:] + inner[:1]):
        roofs.slope(r, p, q, RUN + lip, (RUN + lip) * pitch, valleys=True, tails=0, **size)
    tx, ty, top = X - RUN, Y - RUN, H + RISE + roofs.SLAB + 0.05
    tops = [(-tx, -ty, top), (tx, -ty, top), (tx, ty, top), (-tx, ty, top)]
    for p, t, n in zip(outer, tops, tops[1:] + tops[:1]):
        roofs.ridge(r, (p[0], p[1], p[2] + roofs.SLAB + 0.05), t, step=0.95)
        roofs.ridge(r, t, n, step=1.0)


def _atrium(b):
    furniture.paving(b, -AX, -AY, AX, AY, F, 0.78, check=(c.MOSAIC[:1], [c.ROSE, c.OCHRE]), border=[c.DARK_RED])
    for x in (-HX, HX):
        for y in (-HY, HY):
            furniture.column(b, x, y, F, H - F - 0.22, 0.22, base=c.RED, sides=8)
        b.box(x, 0, H - 0.24, 0.3, HY * 2 + 0.5, 0.24, c.WOOD, bevel=0.0, bottom=True)
    for y in (-HY, HY):
        b.box(0, y, H - 0.25, HX * 2 + 0.5, 0.3, 0.24, c.WOOD, bevel=0.0, bottom=True)
    # The pool that takes the rain.
    px, py = 1.15, 2.1
    for x in (-px, px):
        b.box(x, 0, F, 0.3, py * 2 + 0.3, 0.2, c.MARBLE, bevel=0.04)
    for y in (-py, py):
        b.box(0, y, F, px * 2, 0.3, 0.2, c.MARBLE, bevel=0.04)
    for n in range(4):
        y = -1.95 + n * 0.975
        b.face([(-1, y, F + 0.09), (1, y, F + 0.09), (1, y + 0.975, F + 0.09), (-1, y + 0.975, F + 0.09)], b.pick(c.WATER, 0.03))
    b.box(0, 0.0, F, 0.5, 0.5, 0.62, c.MARBLE, bevel=0.04)
    b.lathe(0, 0, F + 0.62, [(0.1, 0), (0.09, 0.16), (0.42, 0.3), (0.45, 0.36), (0.36, 0.34)], c.MARBLE[0], sides=10, top=False)
    b.lathe(0, 0, F + 0.94, [(0.37, 0), (0.05, 0.02)], c.WATER, sides=10)


def _inner_walls(b, i):
    red = [(0.9, c.RED), (1.0, c.YELLOW), (9, c.CREAM)]
    ochre = [(0.9, c.DARK_RED), (1.0, c.WHITE), (9, c.OCHRE)]
    top = H - 0.01
    door = dict(w=1.0, h=2.2)
    # One floor under all rooms. Without it, the ground shows in the doors.
    x, y, z = X - 0.3, Y - 0.3, F - 0.015
    b.face([(-x, -y, z), (x, -y, z), (x, y, z), (-x, y, z)], c.STONE[2])
    for side in (-1, 1):
        x = AX * side
        walls.partition(b, (x, -AY), (x, AY), top, [walls.gap(1.0, **door), walls.gap(AY * 2 - 1.0, **door)], red, step=2.4)
        walls.partition(b, (1.5 * side, -Y + 0.33), (1.5 * side, -AY), top, [], ochre, step=2.4)
        walls.partition(i, (x, AY), (x, Y - 0.33), top, [walls.gap(1.1, **door)], ochre, step=2.4)
        low, high = sorted((x, (X - 0.33) * side))
        walls.partition(i, (low, 0), (high, 0), top, [], ochre, step=2.4)
        walls.partition(i, (low, AY), (high, AY), top, [], ochre, step=2.4)
        low, high = sorted((1.5 * side, (X - 0.33) * side))
        walls.partition(b, (low, -AY), (high, -AY), top, [walls.gap(0.95 if side > 0 else high - low - 0.95, **door)], red, step=2.4)
    for a, e in ((-AX, -1.5), (1.5, AX)):
        walls.partition(b, (a, AY), (e, AY), top, [], red, step=2.4)


def _rooms(i):
    x0, x1 = AX + 0.08, X - 0.34
    for side in (-1, 1):
        a, e = sorted((x0 * side, x1 * side))
        furniture.boards(i, a, -AY + 0.08, e, -0.08, F, 0.5)
        furniture.boards(i, a, 0.08, e, AY - 0.08, F, 0.5)
        furniture.paving(i, a, AY + 0.08, e, Y - 0.34, F, 0.85, colors=[c.STONE[1], c.OCHRE])
    for x, y, blanket in ((-5.7, -2.2, c.TEAL), (5.7, -2.2, c.RED), (5.7, 2.2, c.BLUE)):
        side = 1 if x > 0 else -1
        furniture.bed(i, x, y, F, turn=-90 * side, blanket=blanket, w=1.2, rich=True)
        i.box(x, y - 0.95, F, 0.45, 0.45, 0.5, c.WOOD, bevel=0.02)
        furniture.rug(i, x - side * 1.6, y, F, 0.95, 1.5, color=c.DARK_RED, inner=c.OCHRE)
    # The kitchen, on the left.
    i.box(-6.2, 2.4, F, 0.8, 2.4, 0.8, c.BRICK[1], bevel=0.0)
    i.box(-6.2, 2.4, F + 0.8, 0.88, 2.5, 0.08, c.STONE, bevel=0.03)
    furniture.fire(i, -6.2, 2.9, F + 0.88, 0.45)
    props.pot(i, -6.2, 2.1, F + 0.88, 0.34, c.BRONZE)
    props.jar(i, -6.2, 1.6, F + 0.88, 0.28)
    i.box(-4.0, 0.6, F, 0.6, 0.6, 0.6, c.PALE_WOOD, bevel=0.02)
    # The office of the father, open to the atrium.
    furniture.table(i, 0, 6.5, F, 1.8, 0.85, stone=True)
    i.box(-0.2, 6.5, F + 0.75, 0.6, 0.35, 0.02, c.LINEN, bevel=0.0)
    furniture.bench(i, 0, 7.4, F, 1.0, color=c.RED)
    furniture.shelf(i, -2.2, 7.88, F, w=1.4, h=1.5, rows=3, goods=lambda p, x, y, z: p.rod((x, y - 0.12, z + 0.06), (x, y + 0.12, z + 0.06), 0.06, c.LINEN, sides=5))
    # The dining room: three couches around a table.
    for x, y, turn in ((5.0, 7.55, 0), (6.05, 6.1, -90), (3.95, 6.1, 90)):
        with i.placed(x, y, F, turn=turn):
            i.box(0, 0, 0.1, 1.75, 0.8, 0.28, c.WOOD, bevel=0.0, bottom=True)
            i.box(0, 0, 0.38, 1.7, 0.75, 0.14, c.RED, bevel=0.024)
            i.box(-0.68, 0, 0.5, 0.3, 0.66, 0.16, c.YELLOW, bevel=0.024)
    i.lathe(5.0, 6.2, F, [(0.3, 0), (0.08, 0.08), (0.07, 0.42), (0.48, 0.46), (0.48, 0.52)], c.WOOD[1], sides=10, smooth=False)
    props.jar(i, 5.0, 6.2, F + 0.52, 0.26, c.BRONZE)
    # The store room.
    for x, y in ((-6.1, 7.6), (-5.2, 7.7)):
        props.dolium(i, x, y, F, 0.9)
    props.sack_pile(i, -4.3, 7.6, F, across=2, rows=2, size=0.8)


def _shop_fronts(b):
    """The floors and the counters that the street sees."""
    furniture.paving(b, -AX + 0.1, AY, AX - 0.1, Y - 0.34, F, 0.8, check=(c.MOSAIC[:1], [c.TEAL]), border=[c.DARK_RED])
    furniture.paving(b, -1.45, -Y + 0.3, 1.45, -AY, F, 0.7, colors=[c.STONE[0], c.STONE[1]])
    for a, e in ((-X + 0.34, -1.58), (1.58, X - 0.34)):
        furniture.paving(b, a, -Y + 0.34, e, -AY - 0.08, F, 0.95, check=([c.STONE[1]], [c.OCHRE if a < 0 else c.ROSE]))
    b.box(-4.3, -7.75, F, 3.0, 0.65, 0.78, c.DARK_RED, bevel=0.0)
    b.box(-4.3, -7.75, F + 0.78, 3.1, 0.75, 0.07, c.MARBLE, bevel=0.02)
    b.box(4.3, -7.75, F, 2.8, 0.6, 0.8, c.WOOD, bevel=0.0)


def _shops(i):
    """Two shops look to the street: hot food on the left, pots and cloth on the right."""
    for k in range(3):
        i.lathe(-5.3 + k * 1.0, -7.75, F + 0.85, [(0.25, 0), (0.25, 0.04), (0.19, 0.04), (0.17, 0.0)], c.CLAY[1], sides=8, top=False, smooth=False)
        i.lathe(-5.3 + k * 1.0, -7.75, F + 0.85, [(0.19, 0), (0.04, 0.05)], (c.GRAIN, c.FRUIT[1], c.LEAF[2], c.BREAD[1])[k], sides=9)
    for x in (-6.35, -5.9, -5.45):
        props.amphora(i, x, -4.75, F, 0.9)
    furniture.shelf(i, -4.0, -4.62, F, w=1.5, h=1.5, d=0.34, rows=3, goods=lambda p, x, y, z: props.jar(p, x, y, z, 0.27))
    furniture.table(i, -5.7, -5.9, F, 1.0, 0.7)
    furniture.stool(i, 5.4, -6.5, F)
    props.basket(i, 3.2, -4.8, F, 0.6, fill=[c.BLUE, c.RED])
    # Green and seats around the pool.
    for x, y in ((-2.8, -1.4), (2.8, 1.4)):
        props.potted(i, x, y, F, 0.55, 1.6)
    for x in (-2.75, 2.75):
        furniture.bench(i, x, 0, F, 1.7, turn=90, color=c.MARBLE)
    for x, y, z, s in ((-2.05, -6.5, 0, 0.8), (-2.05, -6.5, 0.8, 0.55), (-2.0, -7.3, 0, 0.7), (2.0, -6.5, 0, 0.7), (6.2, -6.4, 0, 0.75), (6.2, -6.4, 0.75, 0.5)):
        i.box(x, y, F + z, s, s, s, [*c.PALE_WOOD, c.WOOD[1]], bevel=0.02)
    furniture.rug(i, 4.1, -6.2, F, 2.0, 1.2, inner=c.OCHRE)
    for k, tone in enumerate((c.RED, c.TEAL, c.YELLOW, c.BLUE)):
        i.rod((3.2 + k * 0.32, -8.0, F + 0.9), (3.2 + k * 0.32, -7.5, F + 0.9), 0.12, tone, sides=7, end_color=c.LINEN)
    for k in range(3):
        props.jar(i, 4.65 + k * 0.38, -7.75, F + 0.8, 0.34, (c.TEAL, c.CLAY[0], c.RED)[k])
    furniture.shelf(i, 5.2, -4.72, F, w=1.4, h=1.5, rows=3, goods=lambda p, x, y, z: props.jar(p, x, y, z, 0.27))
