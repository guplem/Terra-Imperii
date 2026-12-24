"""The house of Apedemak, the lion god: a kiosk for the feast, a broad gate with lions, and one room with columns.

Such a kiosk stands before his temple in Naqa. The stars at the foot are our choice, after the pyramids.
"""

import math

from shared import animals, goods, ground, paint, palette as e, plants, walls
from shared.outline import cornice, rim, surface

F = 0.16
X, FRONT, BACK, H = 4.2, -0.6, 8.6, 3.9  # the room: half its width, its front, its back, its height
HALL = walls.rectangle(-X, FRONT, X, BACK)
TOWER = (1.05, 5.6, -2.1, -0.4)  # one tower: x0, x1, y0, y1. The other one is its mirror.
TALL, LEAN = 5.4, 0.06
KIOSK = (2.55, -9.6, -5.9, 2.75)  # half its width, its front, its back, its height
T = 0.45


def build(m):
    b = m.body
    ground.yard(b, [(-5.8, -1.0), (-6.0, -5.0), (-4.0, -9.8), (0, -11.0), (4.0, -9.8), (6.0, -5.0), (5.8, -1.0)], 0.024)
    for s in (-1, 1):
        _tower(b, s)
        _pictures(b, s)
        b.box(s * 1.75, -4.0, 0, 0.95, 1.3, 0.5, e.SANDSTONE, bevel=0.04)
        b.box(s * 1.75, -4.0, 0.5, 1.04, 1.38, 0.1, e.PALE_STONE, bevel=0.03, bottom=True)
        animals.lion(b, s * 1.75, -3.9, 0.6, stone=e.DARK_SANDSTONE[2])
        animals.elephant(b, s * 4.5, -3.6, 0.02, size=1.05)
    _gate(b)
    _kiosk(b, m.roof)
    _hall(m)
    _rooms(m.interior)
    for x, y in ((-6.0, 1.2), (6.1, 3.4), (-5.4, 7.9), (5.2, 8.4), (5.6, -6.4), (-5.2, -7.6)):
        plants.grass(b, x, y, 0, 0.65)
    m.marker("Door", 0, -10.7, 0)
    m.work((0, 5.75, F, 180), (0, -9.0, 0.3, 180), (-2.7, 3.3, F, -90))
    m.marker("Store", 2.7, 6.9, F)
    _site(m.stages)


# --- the gate ------------------------------------------------------------------------------------------


def _tower(part, s, tall=TALL, plain=None):
    x0, x1, y0, y1 = TOWER
    corners = walls.rectangle(*((x0, y0, x1, y1) if s > 0 else (-x1, y0, -x0, y1)))
    bands = [] if plain else [(1.0, e.HEMATITE), (1.1, e.OCHRE)]
    rim(part, corners, 0, tall, plain or e.LIME, thick=0.6, lean=LEAN, radius=0.12, step=1.7, bands=bands, wave=0.0, soft=0.02)
    if plain:
        surface(part, corners, tall - 0.02, plain, inset=LEAN * tall + 0.05, size=1.4)
        return corners
    cornice(part, corners, tall - 0.04, 0.5, 0.26, inset=LEAN * tall + 0.01, colors=[e.HEMATITE, e.WHITE, e.OCHRE, e.WHITE], step=0.44, roll=e.HEMATITE, floor=e.PALE_STONE, sunk=0.16)
    return corners


def _pictures(b, s):
    """The queen on the left and the lion god on the right, both as tall as the gate, over a row of stars."""
    x0, x1, y0, y1 = TOWER
    wide, tilt = x1 - x0, -math.degrees(math.atan(LEAN))
    with b.placed(s * (x0 + x1) / 2, y0, 0, tilt=tilt):
        paint.stars(b, -wide / 2 + 0.25, wide / 2 - 0.25, 0.52, 0.27, gap=0.85)
        if s < 0:
            paint.queen(b, 0.25, 1.35, 2.75, 1)
        else:
            paint.lion_god(b, -0.25, 1.35, 2.55, -1)
        # A bow and a small lion fill the outer half.
        x = s * 1.22
        _bow(b, x, 3.1, 1.3)
        _small_lion(b, x, 1.45, 1.15, -s)
        paint.stripe(b, -wide / 2 + 0.5, wide / 2 - 0.5, 4.92, 0.09, e.BLUE)
    # On the short side a snake with the head of a lion rises from a flower.
    with b.placed(s * x1, (y0 + y1) / 2, 0, turn=90 * s), b.placed(0, 0, 0, tilt=tilt):
        paint.snake_god(b, 0, 1.35, 2.2, -s)


def _bow(b, x, z, s):
    curve = [(math.sin(t * math.pi) * 0.3, t) for t in (i / 6 for i in range(7))]
    for (x0, z0), (x1, z1) in zip(curve, curve[1:]):
        paint.plate(b, [(x0, z0), (x0 + 0.07, z0), (x1 + 0.07, z1), (x1, z1)], x, z, s, e.HEMATITE)
    paint.plate(b, [(0, 0), (0.035, 0), (0.035, 1), (0, 1)], x, z, s, e.OCHRE, 1)
    paint.plate(b, [(-0.4, 0.47), (0.38, 0.47), (0.38, 0.53), (-0.4, 0.53)], x, z, s, e.BLUE, 2)


def _small_lion(b, x, z, s, look):
    put = lambda points, color, layer=0: paint.plate(b, points, x, z, s, color, layer, look)  # noqa: E731
    put([(-0.45, 0.32), (0.25, 0.34), (0.3, 0.66), (-0.42, 0.62)], e.OCHRE)
    for a in (-0.44, -0.24, 0.08, 0.24):
        put([(a, 0), (a + 0.12, 0), (a + 0.13, 0.36), (a, 0.36)], e.OCHRE)
    put([(0.14, 0.45), (0.45, 0.5), (0.5, 0.82), (0.3, 0.96), (0.1, 0.84)], e.HEMATITE, 1)
    put([(0.3, 0.55), (0.6, 0.58), (0.62, 0.7), (0.5, 0.84), (0.32, 0.8)], e.GOLD, 2)
    put([(-0.45, 0.5), (-0.38, 0.6), (-0.6, 0.95), (-0.66, 0.92)], e.OCHRE)


def _gate(b):
    y0, y1 = TOWER[2] + 0.3, TOWER[3] - 0.1
    y, deep = (y0 + y1) / 2, y1 - y0
    for s in (-1, 1):
        b.box(s * 1.12, y, 0, 0.62, deep, 3.0, e.PALE_STONE[2], bevel=0.0)
    b.box(0, y, 2.95, 2.9, deep + 0.03, 0.7, e.PALE_STONE[2], bevel=0.0, bottom=True)
    cornice(b, walls.rectangle(-1.42, y0 - 0.02, 1.42, y1 + 0.02), 3.62, 0.4, 0.18, colors=[e.HEMATITE, e.WHITE, e.OCHRE, e.WHITE], step=0.36, roll=e.HEMATITE, floor=e.PALE_STONE)
    paint.sun(b, 0, 3.3, 2.5, 0.24, y=y0 - 0.02)
    b.box(0, y, 0, 1.62, deep + 0.9, F - 0.02, e.PALE_STONE[1], bevel=0.02)


# --- the kiosk -----------------------------------------------------------------------------------------


def _kiosk(b, r):
    """Slim columns with low walls between them. The boat of the god rests here on the day of the feast."""
    w, y0, y1, h = KIOSK
    b.box(0, (y0 + y1) / 2, 0, w * 2 + 0.7, y1 - y0 + 0.7, 0.3, e.SANDSTONE, bevel=0.04)
    for y in (y0 - 0.55, y1 + 0.55):
        b.box(0, y, 0, 1.7, 0.5, 0.15, e.PALE_STONE, bevel=0.03)
    ys = [y0, (y0 + y1) / 2, y1]
    places = [(s * w, y) for s in (-1, 1) for y in ys] + [(s * 0.95, y) for s in (-1, 1) for y in (y0, y1)]
    for x, y in places:
        paint.column(b, x, y, 0.3, h - 0.3, 0.19, sides=8)
    screens = [((s * w, a), (s * w, c)) for s in (-1, 1) for a, c in zip(ys, ys[1:])]
    screens += [((s * 0.95, y), (s * w, y)) for s in (-1, 1) for y in (y0, y1)]
    for (ax, ay), (cx, cy) in screens:
        long = math.dist((ax, ay), (cx, cy)) - 0.3
        x, y, side = (ax + cx) / 2, (ay + cy) / 2, ax == cx
        b.box(x, y, 0.29, 0.16 if side else long, long if side else 0.16, 0.85, e.LIME, bevel=0.0)
        b.box(x, y, 1.14, 0.24 if side else long, long if side else 0.24, 0.11, e.HEMATITE, bevel=0.0, bottom=True)
        turn = 0 if not side else 90
        for flip in (0, 180):
            with b.placed(x, y, 0, turn=turn + flip), b.placed(0, -0.08, 0):
                count = max(1, round(long / 0.5))
                for k in range(count):
                    walls.diamond(b, long * ((k + 0.5) / count - 0.5), 0.72, 0.17, e.BLUE if k % 2 else e.OCHRE)
    # A light roof on beams, which the game can hide.
    for y in (y0, y1):
        r.box(0, y, h - 0.02, w * 2 + 0.5, 0.36, 0.26, e.PALE_STONE[2], bevel=0.0, bottom=True)
    for s in (-1, 1):
        r.box(s * w, (y0 + y1) / 2, h - 0.026, 0.36, y1 - y0 - 0.3, 0.26, e.PALE_STONE[2], bevel=0.0, bottom=True)
    edge = walls.rectangle(-w - 0.2, y0 - 0.2, w + 0.2, y1 + 0.2)
    cornice(r, edge, h + 0.2, 0.34, 0.2, colors=[e.BLUE, e.WHITE, e.HEMATITE, e.WHITE], step=0.36, roll=e.OCHRE, floor=e.SANDSTONE, sunk=0.14)
    # Blue and white cotton lies on it, against the sun.
    for k in range(8):
        a = -w + 0.05 + (2 * w - 0.1) * k / 8
        with r.solid():
            r.face([(a, y0 + 0.05, h + 0.67), (a + (2 * w - 0.1) / 8, y0 + 0.05, h + 0.67), (a + (2 * w - 0.1) / 8, y1 - 0.05, h + 0.67), (a, y1 - 0.05, h + 0.67)], e.COTTON[0] if k % 2 else e.BLUE)
    r.face([(-w, y0, h + 0.18), (-w, y1, h + 0.18), (w, y1, h + 0.18), (w, y0, h + 0.18)], e.DEEP_BLUE)


# --- the room of the god -------------------------------------------------------------------------------


def _hall(m):
    b, r = m.body, m.roof
    window = lambda u: walls.window(u, 0.7, 0.5, 2.55)  # noqa: E731
    gate = walls.gap(X, 1.6, 2.8, F)
    walls.enclosure(b, HALL, H, [[gate], [window(2.6), window(6.2)], [], [window(3.0), window(6.6)]], [(1.0, e.HEMATITE), (1.1, e.OCHRE), (9, e.LIME)], [(1.0, e.HEMATITE), (1.1, e.WHITE), (9, e.OCHRE)], thick=T, lean=0.03, step=1.8, radius=0.1, cut=e.SANDSTONE[1])
    for n in (1, 2, 3):
        a, c = HALL[n], HALL[(n + 1) % 4]
        long = math.dist(a, c)
        with b.along(a, c), b.placed(0, 0, 0, tilt=-1.72):
            paint.stars(b, 0.4, long - 0.4, 0.52, 0.25, gap=0.95)
            if n == 2:
                paint.lion_god(b, long / 2 + 1.5, 1.3, 1.6, -1)
                paint.queen(b, long / 2 - 1.5, 1.3, 1.65, 1)
                paint.sun(b, long / 2, 3.2, 2.4, 0.26)
            else:
                _small_lion(b, long * 0.5 - 0.1, 1.35, 1.35, 1 if n == 1 else -1)
    with b.indoors():
        surface(b, HALL, F, e.SANDSTONE, inset=T - 0.03, size=1.3)
        for x in (-1.75, 1.75):
            for y in (2.2, 5.0):
                paint.column(b, x, y, F, H - F - 0.03, 0.27)
    low, high = HALL[0], HALL[2]
    r.face([(low[0] + 0.25, low[1] + 0.25, H + 0.03), (low[0] + 0.25, high[1] - 0.25, H + 0.03), (high[0] - 0.25, high[1] - 0.25, H + 0.03), (high[0] - 0.25, low[1] + 0.25, H + 0.03)], e.DEEP_BLUE)
    rim(r, HALL, H, H + 0.3, e.LIME, inset=0.03 * H, thick=0.35, lean=0.0, radius=0.1, step=2.2, wave=0.0, soft=0.02)
    cornice(r, HALL, H + 0.2, 0.42, 0.22, inset=0.03 * H + 0.01, colors=[e.HEMATITE, e.WHITE, e.OCHRE, e.WHITE], step=0.46, roll=e.HEMATITE, floor=e.SANDSTONE, sunk=0.24)
    # Spouts in the form of lions throw the rain far from the wall.
    for s in (-1, 1):
        for y in (2.0, 5.6):
            r.box(s * (X + 0.25), y, H + 0.24, 0.6, 0.24, 0.22, e.PALE_STONE, bevel=0.0, bottom=True)
            r.box(s * (X + 0.52), y, H + 0.2, 0.26, 0.34, 0.34, e.SANDSTONE, bevel=0.05, bottom=True)


def _boat(i):
    """The boat that carries the god to his people. Lions look out from both ends."""
    with i.placed(0, (KIOSK[1] + KIOSK[2]) / 2 + 0.25, 0.3):
        for x in (-0.55, 0.55):
            i.box(x, 0, 0, 0.24, 0.5, 0.59, e.PALE_STONE, bevel=0.03)
        hull = [(-1.2, 0.98, 0.05), (-0.8, 0.62, 0.2), (0.0, 0.5, 0.28), (0.8, 0.62, 0.2), (1.2, 0.98, 0.05)]
        i.loft([[(x, -w, z + 0.2), (x, 0, z), (x, w, z + 0.2)] for x, z, w in hull], e.GOLD, closed=False, top=False, smooth=False)
        i.loft([[(x, w, z + 0.2), (x, 0, z + 0.14), (x, -w, z + 0.2)] for x, z, w in hull], e.WOOD, closed=False, top=False, smooth=False)
        i.box(0, 0, 0.7, 0.7, 0.28, 0.5, e.BLUE, bevel=0.0)
        i.box(0, 0, 1.2, 0.84, 0.42, 0.09, e.GOLD, bevel=0.024, bottom=True)
        for s in (-1, 1):
            i.box(s * 1.2, 0, 1.08, 0.24, 0.22, 0.26, e.HEMATITE, bevel=0.04, bottom=True)
            i.box(s * 1.35, 0, 1.1, 0.14, 0.14, 0.13, e.GOLD, bevel=0.024, bottom=True)


def _rooms(i):
    _boat(i)
    y = 7.35
    # The god is a lion of gold on a high seat, under a sun.
    i.box(0, y, F, 2.0, 1.3, 0.3, e.BLACK_STONE, bevel=0.04)
    i.box(0, y + 0.05, F + 0.3, 1.5, 1.05, 0.3, e.PALE_STONE, bevel=0.04)
    animals.lion(i, 0, y + 0.08, F + 0.6, size=0.95, stone=e.GOLD)
    for s in (-1, 1):
        i.box(s * 0.92, y + 0.48, F + 0.3, 0.16, 0.16, 2.2, e.HEMATITE, bevel=0.0)
    i.box(0, y + 0.48, F + 2.5, 2.2, 0.3, 0.2, e.BLUE, bevel=0.03, bottom=True)
    # Gifts: ivory, ostrich eggs, bread and beer.
    i.box(0, 5.0 - 0.1, F, 0.95, 0.6, 0.62, e.PALE_STONE, bevel=0.04)
    goods.flat_breads(i, -0.25, 4.9, F + 0.62, 4, 0.34)
    goods.cup(i, 0.05, 4.78, F + 0.62, 0.2, fill=e.HEMATITE)
    goods.jar(i, 0.3, 4.95, F + 0.62, 0.4, painted=True)
    for k in range(3):
        a = k * 0.3
        i.bar([(3.1, 5.3 + a, F), (3.34, 5.31 + a, F + 0.33), (3.54, 5.32 + a, F + 0.68), (3.68, 5.31 + a, F + 1.0), (3.74, 5.3 + a, F + 1.27)], [0.06, 0.053, 0.044, 0.028, 0.008], e.HORN)
    goods.basket(i, 2.0, 7.7, F, 0.55, fill=[e.EGG, e.WHITE], count=5)
    goods.chest(i, 3.3, 7.4, F, 0.85, turn=-90)
    for k in range(3):
        goods.jar(i, -3.35, 7.7 - k * 0.55, F, 0.8, painted=k != 1)
    # Two drums and a trumpet call the city to the feast.
    for y0 in (2.95, 3.65):
        i.lathe(-3.25, y0, F, [(0.17, 0), (0.24, 0.3), (0.21, 0.6)], lambda r, s: e.HEMATITE if s % 2 else e.OCHRE, sides=8, smooth=False)
        i.lathe(-3.25, y0, F + 0.59, [(0.23, 0), (0.22, 0.05)], e.HORN, sides=8)
    i.rod((-3.45, 1.75, F + 0.05), (-3.6, 1.8, F + 1.15), 0.025, e.GOLD, sides=6, radius_b=0.035)
    i.lathe(-3.6, 1.8, F + 1.14, [(0.035, 0), (0.11, 0.16)], e.GOLD, sides=7)
    for s in (-1, 1):
        i.lathe(s * 1.75, 6.4, F, [(0.18, 0), (0.05, 0.08), (0.045, 0.95), (0.23, 1.1)], e.GOLD, sides=8, smooth=False)
        goods.flames(i, s * 1.75, 6.4, F + 1.08, 0.25)
    goods.mat(i, 0, 2.3, F, 1.5, 3.0, border=e.BLUE)
    for k in range(2):
        goods.mat(i, 3.0, 1.2 + k * 1.5, F, 1.0, 1.1, border=e.HEMATITE)


# --- the building site ---------------------------------------------------------------------------------


def _site(parts):
    one, two, three = parts
    ground.marked(one, -5.4, -9.4, 5.4, BACK - 0.2, bricks=False)
    ground.drying(one, 0, 4.0, 8, 5, e.BRICKS)
    ground.pit(one, 3.4, -4.0)
    for k in range(6):
        one.box(-3.6 + (k % 3) * 0.7, -5.0 + (k // 3) * 0.7, 0.03, 0.62, 0.6, 0.45, e.SANDSTONE, bevel=0.03, jitter=0.03)
    w, y0, y1, h = KIOSK
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(-6.0, -10.2), (6.0, -10.2), (6.0, BACK + 0.4), (-6.0, BACK + 0.4)], 0.03)
        ground.brick_walls(part, HALL, H, share, [(0, X - 1.3, X + 1.3)], wide=1.7, thick=T, colors=e.BRICKS, lean=0.03)
        for s in (-1, 1):
            _tower(part, s, TALL * (0.45 if share < 1 else 0.96), plain=e.BRICKS[1])
        part.box(0, (y0 + y1) / 2, 0, w * 2 + 0.7, y1 - y0 + 0.7, 0.3, e.SANDSTONE, bevel=0.04)
        for s in (-1, 1):
            for y in (y0, (y0 + y1) / 2, y1):
                part.lathe(s * w, y, 0.3, [(0.27, 0), (0.2, 0.1), (0.17, (h - 0.6) * share)], e.BRICKS, sides=8, smooth=False)
    ground.stack(two, 0.2, 3.6, colors=e.BRICKS)
    ground.beams(three, HALL, H, mats=True)
    ground.ladder(three, (2.6, -3.2, 0.03), (2.6, -1.98, 2.7))
