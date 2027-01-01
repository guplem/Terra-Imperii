"""The first home: a hut of wood, clay and straw, like the hut of Romulus on the Palatine hill."""

import math

from kit import furniture, joinery, palette as c, props, roofs, stages, walls

W, D, H, CUT = 2.5, 2.0, 2.22, 0.7


def build(m):
    corners = [
        (-W + CUT, -D), (W - CUT, -D), (W, -D + CUT), (W, D - CUT),
        (W - CUT, D), (-W + CUT, D), (-W, D - CUT), (-W, -D + CUT),
    ]  # fmt: skip
    clay = [(0.45, c.EARTH[2]), (9, c.DAUB)]
    door = walls.gap(W - CUT, 1.1, 2.0, 0.05)
    small = dict(shutter=c.PALE_WOOD, sill=False)
    holes = [[door], [], [walls.window(1.3, 0.6, 0.55, 1.1, **small)], [], [], [], [walls.window(1.3, 0.6, 0.55, 1.1, **small)]]
    walls.enclosure(m.body, corners, H, holes, clay, [(9, c.OCHRE)], thick=0.22, step=0.75, cut=c.DARK_WOOD[1])
    _timber(m.body, corners, door)
    roofs.thatch_roof(m.roof, -W, -D, W, D, H + 0.1, 1.95, eave=0.5, layers=6, points=44, ridge_part=0.42)
    _yard(m.body)
    with m.body.indoors():
        furniture.ground(m.body, [(x * 0.97, y * 0.97) for x, y in corners], 0.045, soft=0, rings=2)
    _room(m.interior)
    m.marker("Door", 0, -D - 0.9, 0)
    m.work((0.0, -0.95, 0.05, 180), (-2.1, -D - 1.75, 0, 180))
    m.beds((-1.55, 0.45, 0.19), (1.55, 0.45, 0.19))
    m.marker("Store", 0.0, 1.05, 0.05)
    m.marker("Corner1", -3.692, -4.384, 0)  # the wood stands in the free strip at the left
    m.marker("Corner2", 3.24, 2.548, 0)
    m.marker("Mat1", 0, -0.85, 0.05, 90)
    m.marker("Seat1", -0.9, -1.35, 0.05, 148.5)
    m.marker("Seat2", 1.05, -1.3, 0.05, 217.2)
    m.marker("StockWood_2x1x4_posts_each3", -3.3, -0.918, 0, 90)
    m.marker("StockBread_1x1x2_each12", -1.55, -1.15, 0.05)
    m.marker("StockGrain_1x1x1_each7", -0.8, 1.38, 0.05)
    m.marker("StockBerries_1x1x1_each7", 0.62, 0.68, 0.05)
    m.marker("StockGreens_1x1x1_each7", -0.55, 0.68, 0.05)
    _site(m.stages, corners)


def _site(parts, corners):
    """First the holes for the posts, then woven walls, then the poles of the roof."""
    one, two, three = parts
    stages.marked(one, -W, -D, W, D)
    for x, y in corners:
        one.lathe(x, y, 0.02, [(0.3, 0), (0.24, 0.1), (0.14, 0.1), (0.12, 0.02)], c.EARTH[0], sides=8, smooth=False)
    props.log_pile(one, 0.9, 0.9, 0.03, length=2.2, across=5, rows=1, radius=0.09, turn=80, stakes=False)
    for part, share in ((two, 0.5), (three, 1.0)):
        furniture.ground(part, corners, 0.03, soft=1)
        _posts(part, corners)
        _woven(part, corners, share)
    for x in (-0.55, 0.55):
        for part in (two, three):
            part.box(x + 0.05 * (x > 0) - 0.05 * (x < 0), -D, 0, 0.13, 0.15, 2.05, c.DARK_WOOD, bevel=0.0)
    stages.goods(two, -W, -D, W, D)
    # The poles meet at the ridge, and rings of thin sticks hold them.
    length = W * 0.42
    three.rod((-length - 0.2, 0, H + 1.98), (length + 0.2, 0, H + 1.98), 0.07, c.WOOD, sides=6)
    feet = [(x * 1.12, y * 1.15, H - 0.12) for x, y in corners] + [(-1.0, D * 1.15, H - 0.12), (1.0, D * 1.15, H - 0.12), (-0.6, -D * 1.15, H - 0.12), (0.6, -D * 1.15, H - 0.12)]
    for x, y, z in feet:
        three.rod((x, y, z), (max(-length, min(length, x * 0.6)), 0, H + 1.98), 0.05, c.PALE_WOOD, sides=5)
    for t in (0.02, 0.3, 0.6):
        ring = []
        for x, y in corners:
            top = max(-length, min(length, x * 0.6))
            ring.append((x * 1.12 + (top - x * 1.12) * t, y * 1.15 * (1 - t), H - 0.05 + 2.1 * t))
        three.bar(ring, (0.05, 0.05), c.STRAW, closed=True, up=(0, 0, 1))


def _woven(part, corners, share):
    """Sticks that go in front of one thin pole and behind the next."""
    for n, (a, b) in enumerate(zip(corners, corners[1:] + corners[:1])):
        length = math.dist(a, b)
        spans = [(0, length / 2 - 0.6), (length / 2 + 0.6, length)] if n == 0 else [(0, length)]
        with part.along(a, b):
            for low, high in spans:
                count = max(1, round((high - low) / 0.6))
                for i in range(1, count):
                    x = low + (high - low) * i / count
                    part.box(x, 0, 0, 0.05, 0.05, H * share + 0.12, c.WOOD, bevel=0.0)
                rows = round(H * share / 0.17)
                for row in range(rows):
                    side = 0.045 if row % 2 else -0.045
                    part.beam((low, side, 0.12 + row * 0.17), (high, -side, 0.12 + row * 0.17), 0.045, 0.12, c.PALE_WOOD if row % 3 else c.STRAW, ends=False)


def _posts(b, corners):
    for x, y in corners:
        # The head stands clear of the wall and has its color, so it reads as one beam when the roof is open.
        b.rod((x * 1.005, y * 1.005, 0), (x * 0.985, y * 0.985, H + 0.045), 0.1, c.DARK_WOOD, sides=6, end_color=c.DARK_WOOD[1])


def _timber(b, corners, door):
    _posts(b, corners)
    with b.placed(-W + CUT, -D, 0):
        joinery.frame(b, door, 0.22, c.DARK_WOOD, wide=0.15, out=0.08)
    # A leaning screen of woven sticks is the door.
    with b.placed(0.62, -D - 0.12, 0.03, turn=12, tilt=7):
        for i in range(6):
            b.box(0.08 + i * 0.17, 0, 0, 0.05, 0.05, 1.75, c.WOOD, bevel=0.0)
        for i in range(7):
            b.box(0.5, -0.03 if i % 2 else 0.03, 0.14 + i * 0.24, 1.02, 0.04, 0.12, c.STRAW, bevel=0.0, bottom=True)
    # The clay fell off here, and the sticks of the wall show.
    for a, b_, u, z in ((corners[7], corners[0], 0.5, 0.5), (corners[2], corners[3], 0.35, 0.35), (corners[4], corners[5], 2.4, 0.8), (corners[0], corners[1], 3.1, 1.2)):
        with b.along(a, b_):
            for row in range(5):
                wide = (0.34, 0.5, 0.56, 0.44, 0.26)[row]
                b.box(u + b.rng.uniform(-0.04, 0.04), 0.0, z + row * 0.085, wide, 0.045, 0.06, c.PALE_WOOD, bevel=0.0, bottom=True)
    for i in range(16):
        x, y = _around(i / 16)
        if abs(x) > 0.9 or y > 0:
            b.lump(x, y, -0.03, (0.42, 0.34, 0.26), c.STONE, sides=5)


def _around(t):
    """A point outside of the walls, for t from 0 to 1."""
    long, short = 2 * W, 2 * D
    s = t * 2 * (long + short)
    for start, way, size in (((-W, -D), (1, 0), long), ((W, -D), (0, 1), short), ((W, D), (-1, 0), long), ((-W, D), (0, -1), short)):
        if s <= size:
            x, y = start[0] + way[0] * s, start[1] + way[1] * s
            return x * (0.95 if abs(y) == D else 1.03), y * (0.93 if abs(x) == W else 1.04)
        s -= size
    return -W, -D


def _yard(b):
    furniture.ground(b, [(-1.0, -D), (-2.9, -3.0), (-2.7, -4.2), (-0.8, -4.4), (1.2, -4.2), (2.6, -3.2), (1.0, -D)], 0.025)
    props.amphora(b, 1.95, -2.35, 0, 0.75)
    props.pot(b, 2.4, -2.15, 0, 0.42)
    b.rod((-2.1, -3.0, 0), (-2.1, -3.0, 0.5), 0.24, c.BARK, sides=8, end_color=c.PALE_WOOD)
    with b.placed(-2.1, -3.0, 0.42, turn=30, tilt=-38):
        b.beam((0, 0, 0), (0, 0, 0.75), 0.045, 0.045, c.PALE_WOOD, up=(0, 1, 0))
        b.box(0.05, 0, 0.0, 0.22, 0.05, 0.16, c.IRON, bevel=0.0, bottom=True)
    # The left side stays free: the game puts the wood for the fire there.
    # Fish and herbs dry on a rack.
    for y in (-1.1, 0.7):
        b.rod((3.15, y, 0), (3.15, y, 1.45), 0.045, c.WOOD, sides=5)
    b.rod((3.15, -1.3, 1.4), (3.15, 0.9, 1.4), 0.035, c.PALE_WOOD, sides=5)
    for i in range(6):
        y = -0.9 + i * 0.28
        b.lathe(3.15, y, 0.93 + b.rng.uniform(0, 0.08), [(0.02, 0), (0.09, 0.12), (0.06, 0.36), (0.02, 0.44)], [c.LEAF[i % 4], c.STRAW[0]], sides=5)


def _room(i):
    furniture.hearth(i, 0, 0.05, 0.05, 0.42, stones=8)
    for x in (-0.5, 0.5):
        i.rod((x, 0.05, 0), (x, 0.05, 1.1), 0.03, c.WOOD, sides=5)
    i.rod((-0.62, 0.05, 1.07), (0.62, 0.05, 1.07), 0.028, c.WOOD, sides=5)
    i.lathe(0, 0.05, 0.52, [(0.08, 0), (0.2, 0.1), (0.2, 0.22), (0.23, 0.26)], c.IRON, sides=8, bottom=True)
    furniture.straw_bed(i, -1.55, 0.35, 0.04, blanket=c.RED)
    furniture.straw_bed(i, 1.55, 0.35, 0.04, blanket=c.TEAL)
    # The heads of the sleepers lie at both sides of the shelf, so only the grain stands beside it.
    furniture.shelf(i, 0.36, 1.58, 0.04, w=1.3, h=1.3, d=0.3, rows=3, goods=lambda p, x, y, z: props.jar(p, x, y, z, 0.27))
    props.basket(i, 1.8, -1.15, 0.04, 0.42)
    # The place at the left of the shelf and the corner beside the door stay free: the game puts the grain and the bread there.
    furniture.stool(i, 1.05, -1.3, 0.04)
    furniture.stool(i, -0.9, -1.35, 0.04)
    for k in range(4):
        i.lathe(1.35 + k * 0.17, -1.5 + k * 0.14, 1.35, [(0.02, 0), (0.08, 0.1), (0.05, 0.32), (0.02, 0.4)], [c.LEAF[k], c.STRAW[0]], sides=5)
    i.rod((1.2, -1.62, 1.76), (2.0, -0.98, 1.76), 0.025, c.WOOD, sides=5)
