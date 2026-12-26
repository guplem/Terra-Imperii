"""The stable: a long open shed of field stones and boards under one slope of straw.

The left bay holds a donkey and the right bay two oxen. The game draws the animals. They walk straight out of the front,
so nothing stands in their bays or before them, except the manger and the hay rack at the back wall. The middle bay holds
the straw, and the harness hangs on its wall.

The site is 10 m by 6 m, and zero is its middle. `Corner1` and `Corner2` keep the model at its true size, because the
rules put the animals at places in metres.
"""

import math

from kit import furniture, lamps, palette as c, props, stages
from kit.mesh import EARTH

W, D = 5.0, 3.0  # half of the site
SIDE = 4.66  # the middle of each side wall
FRONT, WALL = -2.6, 2.66  # the line of the posts and the middle of the back wall
POSTS = (-4.6, -1.6, 1.25, 4.6)
PARTS = (POSTS[1], POSTS[2])  # the partitions between the bays
END = -0.8  # where a partition ends
BAYS = ((-4.47, -1.68), (1.33, 4.47))
MIDDLE = (PARTS[0] + PARTS[1]) / 2
FOOT = 0.93  # the top of the stones
STONE_DARK = [c.rgb(code) for code in ("A99880", "B5A289", "9C8B74")]
STRAW_OLD = [c.rgb(code) for code in ("BE9A58", "C8A662", "B08C4E")]


def build(m):
    b, i = m.body, m.interior
    _ground(b)
    _walls(b)
    _frame(b)
    _partitions(b)
    for low, high in BAYS:
        _stall(b, low, high)
    _roof(m.roof)
    _store(b)
    _harness(i)
    # The torch is high on a post, so it stays out of the way of the animals.
    with m.porch.placed(PARTS[1], FRONT - 0.09, 0):
        m.porch.light(*lamps.torch(m.porch, 2.47), way=(0, -1, 0))
    m.marker("Door", 0.0, -D, 0)
    m.work((0.45, 0.85, 0.02, 180))
    m.marker("Store", MIDDLE - 0.35, 0.9, 0.02, 180)
    m.marker("StockStraw_2x1x4", MIDDLE, 2.17, 0.09)
    # The work fills the whole site, so its goods wait before it, beside the door.
    m.marker("SiteWood", 3.3, -3.9, 0)
    m.marker("SiteStone", -1.5, -3.9, 0)
    m.marker("SiteStraw_2x1x2", -4.1, -3.9, 0)
    m.marker("Corner1", -W, -D, 0)
    m.marker("Corner2", W, D, 0)
    _site(m.stages)


def _z(y):
    """The height of the underside of the straw. It falls to the back."""
    return 2.81 + (2.17 - 2.81) * (y - FRONT) / (WALL - FRONT)


def _ground(b):
    points = [(-4.9, -2.75), (-2.4, -2.95), (0, -2.9), (2.7, -2.96), (4.9, -2.72), (4.95, 0.2), (4.9, 2.86), (1.6, 2.97), (-2.2, 2.94), (-4.9, 2.85), (-4.96, 0.1)]
    furniture.ground(b, points, 0.02, rings=2, soft=0, floor=False)


# --- the walls ---------------------------------------------------------------------------------------


def _stone(part, x0, x1, deep, z0, z1, color):
    """A rough field stone along x, around y = 0. Its two faces and its top show, and no corner is exact."""
    r = part.rng
    d = deep / 2 + r.uniform(-0.022, 0.022)
    lx, rx = r.uniform(0.01, 0.08), r.uniform(0.01, 0.08)
    lz, rz = z1 - r.uniform(0.0, 0.05), z1 - r.uniform(0.0, 0.05)
    shade = part.pick(color, 0.07)
    with part.solid():
        for side in (-1, 1):
            face = [(x0, side * d, z0), (x1, side * d, z0), (x1 - rx, side * (d - 0.035), rz), (x0 + lx, side * (d - 0.035), lz)]
            part.face(face if side < 0 else face[::-1], shade)
        part.face([(x0 + lx, -d + 0.035, lz), (x1 - rx, -d + 0.035, rz), (x1 - rx, d - 0.035, rz), (x0 + lx, d - 0.035, lz)], shade)


def _courses(part, length, rows=3, first=0.0):
    """Field stones in mud along x from 0 to length. The mud shows in the joints, a little behind the stones."""
    r = part.rng
    tall = FOOT / 3
    part.box(length / 2, 0, 0, length - 0.02, 0.22, tall * rows - 0.06, c.DAUB, bevel=0.0)
    for row in range(rows):
        u = 0.0
        while u < length - 0.05:
            wide = r.uniform(0.54, 1.18) * (0.55 if u == 0 and (row + first) % 2 else 1.0)
            end = length if length - (u + wide) < 0.34 else u + wide
            _stone(part, u + 0.014, end - 0.014, 0.31, row * tall, (row + 1) * tall - 0.01 + (r.uniform(-0.07, 0.05) if row < rows - 1 else 0), r.choice((c.ROCK, c.ROCK, c.STONE, STONE_DARK)))
            u = end


def _boards(part, length, top, wide=0.43):
    """Upright boards on the stones. Every second board stands a little proud. `top` gives the height of the wall."""
    r = part.rng
    count = round(length / wide)
    step = length / count
    low = FOOT - 0.04
    for k in range(count):
        u0, u1 = k * step, (k + 1) * step
        h0, h1 = top(u0) - r.uniform(0.0, 0.02), top(u1) - r.uniform(0.0, 0.02)
        proud = k % 2 == 0
        d = 0.062 if proud else 0.04
        shade = part.pick(c.PALE_WOOD[2] if r.random() < 0.16 else c.WOOD, 0.1)
        with part.solid():
            for side in (-1, 1):
                face = [(u0, side * d, low), (u1, side * d, low), (u1, side * d, h1), (u0, side * d, h0)]
                part.face(face if side < 0 else face[::-1], shade)
            if proud:
                part.face([(u0, d, low), (u0, -d, low), (u0, -d, h0), (u0, d, h0)], shade)
                part.face([(u1, -d, low), (u1, d, low), (u1, d, h1), (u1, -d, h1)], shade)


def _runs():
    """The back wall and the two side walls: their ends, and the height of their boards."""
    back = ((-SIDE - 0.15, WALL), (SIDE + 0.15, WALL))
    yield *back, lambda u: _z(WALL) - 0.14
    for x in (-SIDE, SIDE):
        start, end = WALL - 0.15, FRONT + 0.1
        yield (x, start), (x, end), lambda u, start=start: _z(start - u) - 0.12


def _walls(b):
    for n, (a, e, top) in enumerate(_runs()):
        length = math.dist(a, e)
        with b.along(a, e):
            _courses(b, length, first=n)
            _boards(b, length, top)
            # A rail on the outer and the inner face holds the boards.
            for y in (-0.085, 0.085):
                b.beam((0.02, y, FOOT + 0.04), (length - 0.02, y, FOOT + 0.04), 0.06, 0.11, c.DARK_WOOD, ends=False)


# --- the wood ----------------------------------------------------------------------------------------


def _frame(b, beams=True):
    """Round posts on flat stones at the front, and the beams that carry the roof."""
    r = b.rng
    top = _z(FRONT) - 0.11
    for x in POSTS:
        lean = r.uniform(-0.012, 0.012)
        b.bar([(x, FRONT, 0.05), (x + lean, FRONT, top * 0.5), (x, FRONT, top)], [(0.105, 0.105), (0.092, 0.092), (0.084, 0.084)], c.BARK, sides=6)
        b.lump(x, FRONT, 0, (0.34, 0.34, 0.15), c.STONE, sides=6, rough=0.1, small=True)
        if beams:
            for side in (-1, 1):
                if abs(x + side * 0.5) < W - 0.3:
                    b.beam((x, FRONT, top - 0.42), (x + side * 0.42, FRONT, top - 0.01), 0.08, 0.08, c.WOOD, ends=False)
    if beams:
        b.rod((-4.88, FRONT, top + 0.02), (4.88, FRONT, top + 0.035), 0.09, c.WOOD, sides=7, end_color=c.PALE_WOOD)
        b.rod((-4.88, WALL, _z(WALL) - 0.11), (4.88, WALL, _z(WALL) - 0.105), 0.075, c.WOOD, sides=6, end_color=c.PALE_WOOD)


def _partitions(b):
    """Two low walls of boards. They stop before the front, so a person can pass."""
    r = b.rng
    for x in PARTS:
        for k, z in enumerate((0.3, 0.66, 1.02)):
            y = END - 0.08 - r.uniform(0, 0.06)
            b.beam((x, y, z + r.uniform(-0.012, 0.012)), (x, WALL - 0.12, z), 0.065, 0.27, c.PALE_WOOD if k == 2 else c.WOOD)
        for y, high in ((END, 1.3), (0.9, 1.24)):
            for side in ((0,) if y == END else (-0.07,)):
                b.rod((x + side, y, 0), (x + side, y, high), 0.065 if y == END else 0.04, c.BARK, sides=6, end_color=c.PALE_WOOD)


# --- the stalls --------------------------------------------------------------------------------------


def _stall(b, low, high):
    """A manger on two stones, a rack with hay over it, and straw to lie on."""
    r = b.rng
    middle, long = (low + high) / 2, high - low - 0.12
    for x in (low + 0.35, high - 0.35):
        b.box(x, 2.27, 0, 0.3, 0.4, 0.26, c.STONE, bevel=0.0, jitter=0.02)
    b.box(middle, 2.27, 0.25, long, 0.42, 0.07, c.WOOD[2], bevel=0.0, bottom=True)
    b.beam((middle - long / 2, 2.06, 0.45), (middle + long / 2, 2.06, 0.45), 0.075, 0.28, c.PALE_WOOD)
    b.beam((middle - long / 2, 2.47, 0.47), (middle + long / 2, 2.47, 0.47), 0.06, 0.32, c.WOOD)
    for x in (middle - long / 2, middle + long / 2):
        b.box(x, 2.27, 0.25, 0.09, 0.48, 0.38, c.WOOD, bevel=0.0)
    for k in range(3):
        x = middle - long / 2 + (k + 0.5) * long / 3 + r.uniform(-0.08, 0.08)
        b.lump(x, 2.27, 0.32, (long / 3 + 0.12, 0.36, 0.28), c.STRAW, sides=5, rough=0.24, small=True)

    # The rack leans out of the wall, over the heads of the animals.
    for y, z in ((2.44, 1.27), (2.17, 1.74)):
        b.rod((low + 0.04, y, z), (high - 0.04, y, z), 0.04, c.WOOD, sides=5, end_color=c.PALE_WOOD)
    slats = round(long / 0.36)
    for k in range(slats + 1):
        x = low + 0.16 + k * (high - low - 0.32) / slats
        b.beam((x, 2.44, 1.27), (x + r.uniform(-0.015, 0.015), 2.17, 1.76), 0.035, 0.035, c.PALE_WOOD, ends=False)
    for x in (low + 0.1, high - 0.1):
        b.beam((x, 2.56, 1.76), (x, 2.17, 1.74), 0.05, 0.05, c.DARK_WOOD, ends=False)
    for k in range(3):
        x = low + (k + 0.5) * (high - low) / 3 + r.uniform(-0.07, 0.07)
        b.lump(x, 2.37, 1.36 + r.uniform(-0.02, 0.04), ((high - low) / 3 + 0.14, 0.34, 0.6 + r.uniform(-0.08, 0.06)), c.STRAW, sides=6, rough=0.34, small=True)
    # Stalks hang out between the slats.
    for k in range(7):
        x = low + 0.25 + (k + r.uniform(0.1, 0.9)) * (high - low - 0.5) / 7
        top, end = (x, 2.27, 1.5), (x + r.uniform(-0.2, 0.2), 2.13 + r.uniform(-0.03, 0.05), r.uniform(1.17, 1.34))
        b.face([(top[0] - 0.035, top[1], top[2]), end, (top[0] + 0.035, top[1], top[2])], b.pick(c.STRAW, 0.08))

    _bed(b, low, high, middle)


def _bed(b, low, high, middle):
    """Straw on the ground, with a ragged edge. It is flat, so a hoof goes through no thing."""
    r = b.rng
    half = (high - low) / 2
    # An old layer that the animals trod, then fresher straw in the middle of it.
    for z, color, grow, cy, deep in ((0.032, STRAW_OLD[0], 1.0, 0.55, 1.42), (0.045, c.STRAW[1], 0.74, 0.75, 1.02)):
        points = []
        for k in range(18):
            a = math.tau * k / 18
            reach = (1.08 if k % 2 else 0.88) * r.uniform(0.9, 1.08)
            x = middle + max(-1, min(1, math.cos(a) * 1.25 * reach)) * half * grow * 0.97
            y = cy + max(-1, min(1, math.sin(a) * 1.25 * reach)) * deep
            points.append((x, min(y, 1.98), z))
        with b.floor_of(EARTH):
            b.face(points, b.pick(color, 0.03))
    # Loose stalks, also a few that the animals carried to the front.
    for n in range(int(half * 11)):
        x, y = r.uniform(low + 0.22, high - 0.22), r.uniform(-1.3 if n % 5 == 0 else -0.75, 1.75)
        a = r.uniform(0, math.pi)
        dx, dy = math.cos(a) * 0.17, math.sin(a) * 0.17
        z = 0.052 + r.uniform(0, 0.006)
        b.face([(x - dx, y - dy, z), (x + dy * 0.2, y - dx * 0.2, z + 0.006), (x + dx, y + dy, z)], b.pick(c.STRAW[2] if n % 3 else STRAW_OLD[2], 0.06))


# --- the roof ----------------------------------------------------------------------------------------


def _rafters(part):
    for x in (-4.66, -3.1, -1.6, -0.17, 1.25, 2.9, 4.66):
        part.rod((x, FRONT - 0.2, _z(FRONT - 0.2) - 0.045), (x, WALL + 0.2, _z(WALL + 0.2) - 0.045), 0.05, c.PALE_WOOD, sides=5)


def _roof(part):
    """One slope of straw in rows. Each row lies on the row behind it, so the rain runs to the back."""
    _rafters(part)
    r = part.rng
    front, back = FRONT - 0.3, WALL + 0.2
    rows, steps = 4, 18
    length = back - front
    for row in range(rows):
        upper = back - length * min(rows, row + 1.3) / rows
        lower = back - length * row / rows
        rings, shades = [], [part.pick(c.THATCH[0] if row % 2 else c.THATCH[2], 0.035) for _ in range(steps)]
        for n in range(steps + 1):
            # The joints of one row do not meet those of the next one.
            x = -4.91 + 9.82 * (n + (0.45 if row % 2 and 0 < n < steps else 0)) / steps
            # Every second point goes further, so the edge looks like ends of straw.
            end = lower + (0.1 if n % 2 else -0.06) + r.uniform(-0.07, 0.08)
            x += r.uniform(-0.14, 0.14) if 0 < n < steps else r.uniform(-0.06, 0.06)
            thick = 0.19 + r.uniform(-0.07, 0.06)
            band = end - 0.2
            rings.append([
                (x, upper, _z(upper) + 0.005),
                (x, end, _z(end)),
                (x, end - 0.02, _z(end) + thick * 0.8),
                (x, band, _z(band) + thick),
                (x, upper, _z(upper) + 0.07),
            ])

        def paint(n, side, shades=shades):
            shade = shades[min(n, len(shades) - 1)]
            # The room sees the underside: a warm brown, else it looks grey in its shadow.
            if side % 5 == 0:
                return tuple(v * k for v, k in zip(shade, (0.86, 0.68, 0.52)))
            return tuple(v * (0.58, 0.74, 1.0, 0.8)[side % 5 - 1] for v in shade)

        part.loft(rings, paint, smooth=False, bottom=True, vary=0.02)
    # Bound sheaves close the high edge.
    count = 7
    wide = 9.88 / count
    for k in range(count):
        a = -4.94 + k * wide
        y, z = front + 0.09 + r.uniform(-0.02, 0.02), _z(front) + 0.1 + r.uniform(-0.015, 0.015)
        part.bar([(a, y, z - 0.015), (a + wide * 0.5, y, z + 0.015), (a + wide, y, z - 0.015)], [(0.08, 0.08), (0.14, 0.13), (0.08, 0.08)], (c.STRAW[1], c.THATCH[1], c.THATCH[0])[k % 3], sides=6)
    # Two poles keep the straw down in the wind.
    for y in (-1.25, 1.35):
        z = _z(y) + 0.23
        part.bar([(-4.97, y, z), (-1.7, y + 0.07, z + 0.015), (1.6, y - 0.05, z + 0.01), (4.97, y + 0.02, z)], (0.052, 0.052), c.WOOD[2], sides=4)


# --- the middle bay ----------------------------------------------------------------------------------


def _store(b):
    """Two planks keep the straw off the wet ground."""
    for y in (2.06, 2.29):
        b.box(MIDDLE, y, 0.0, 2.34, 0.19, 0.08, c.WOOD[2], bevel=0.0)


def _harness(i):
    """What a carter needs: a yoke, ropes, a fork and a bucket. The yoke and the ropes hang over the straw."""
    wall = WALL - 0.17
    # The yoke: a long bar with two hollows for the necks, and a bow of bent wood under each one.
    x, z = MIDDLE - 0.34, 1.8
    for dx in (-0.55, 0.55):
        i.beam((x + dx, wall + 0.05, z - 0.07), (x + dx, wall - 0.16, z - 0.06), 0.05, 0.05, c.DARK_WOOD, ends=False)
    path = [(-0.74, 0.07), (-0.52, -0.02), (-0.33, 0.1), (0.0, -0.01), (0.33, 0.1), (0.52, -0.02), (0.74, 0.07)]
    i.bar([(x + dx, wall - 0.08, z + dz) for dx, dz in path], (0.075, 0.065), c.PALE_WOOD[1], sides=5, up=(0, 1, 0))
    for side in (-0.33, 0.33):
        i.bar([(x + side + math.cos(a) * 0.16, wall - 0.08, z + 0.05 + math.sin(a) * 0.27) for a in (math.pi * (1 + k / 4) for k in range(5))], (0.028, 0.028), c.PALE_WOOD[0], sides=3, up=(0, 1, 0))
    # Coils of rope on pegs.
    for k, (x, z, size) in enumerate(((MIDDLE + 0.7, 1.73, 0.19), (MIDDLE + 1.08, 1.69, 0.15))):
        i.beam((x, wall + 0.05, z + size), (x, wall - 0.1, z + size + 0.01), 0.04, 0.04, c.DARK_WOOD, ends=False)
        i.bar([(x + math.cos(a) * size, wall - 0.05, z + math.sin(a) * size * 1.15) for a in (math.tau * n / 7 for n in range(7))], (0.042, 0.042), c.SACK[k], sides=3, closed=True, up=(0, 1, 0))
    # A wooden fork with three tines, cut from one branch.
    foot, neck = (1.02, 1.62, 0.02), (1.12, 2.3, 1.2)
    i.bar([foot, ((foot[0] + neck[0]) / 2 + 0.015, 1.96, 0.6), neck], (0.027, 0.027), c.PALE_WOOD, sides=5)
    for dx in (-0.12, 0.0, 0.12):
        i.bar([neck, (neck[0] + dx * 0.8, 2.36, 1.36), (neck[0] + dx, 2.43, 1.62)], [(0.026, 0.026), (0.022, 0.022), (0.01, 0.01)], c.PALE_WOOD[1], sides=3)
    # A red blanket for the donkey hangs over the low wall.
    x, top = PARTS[0], 1.17
    fold = [(x - 0.075, top - 0.52), (x - 0.055, top + 0.015), (x + 0.055, top + 0.015), (x + 0.085, top - 0.4)]
    i.sheet([[(px, y, z) for px, z in fold] for y in (0.62, 0.02)], lambda _row, col: c.OCHRE if col == 1 else c.RED, thick=0.016)
    # A bucket of staves with a hoop, empty.
    x, y = PARTS[0] + 0.24, 1.5
    i.lathe(x, y, 0.02, [(0.13, 0), (0.17, 0.29)], c.WOOD[1], sides=7, top=False, smooth=False)
    i.lathe(x, y, 0.21, [(0.16, 0), (0.04, 0.004)], c.SOOT, sides=7)
    i.lathe(x, y, 0.19, [(0.165, 0), (0.17, 0.05)], c.IRON, sides=7, top=False)
    i.bar([(x + a, y, 0.02 + up) for a, up in ((-0.17, 0.27), (0, 0.43), (0.17, 0.27))], (0.014, 0.014), c.IRON, sides=3, up=(0, 1, 0), ends=False)


# --- the building site -------------------------------------------------------------------------------


def _site(parts):
    """First the marks and the holes, then the posts and low stones, then the walls and the wood of the roof."""
    one, two, three = parts
    stages.marked(one, -SIDE, FRONT, SIDE, WALL - 0.3, pile=False, earth=False)
    _ground(one)
    for x in POSTS:
        one.lathe(x, FRONT, 0.02, [(0.27, 0), (0.2, 0.09), (0.12, 0.09), (0.1, 0.02)], c.EARTH[0], sides=7, smooth=False)
    # The posts lie ready, and a first heap of field stones waits.
    for k in range(4):
        one.rod((-3.4 + k * 0.08, -0.9 + k * 0.27, 0.13), (-0.7 + k * 0.08, -0.75 + k * 0.27, 0.13), 0.095, c.BARK, sides=6, end_color=c.PALE_WOOD)
    for k in range(9):
        one.lump(2.1 + (k % 4) * 0.36 + (k // 4) * 0.17, -0.1 + (k // 4) * 0.3, (k // 4) * 0.19, (0.42, 0.36, 0.27), c.STONE, sides=6, small=True)

    _ground(two)
    _frame(two, beams=False)
    for n, (a, e, _top) in enumerate(_runs()):
        with two.along(a, e):
            _courses(two, math.dist(a, e) * (1.0 if n == 0 else 0.62), rows=2, first=n)
    # Boards for the upper walls lean on the stones.
    for k in range(5):
        x = -3.5 + k * 0.19
        two.beam((x, 1.95 - (k % 2) * 0.04, 0.02), (x + 0.02, WALL - 0.17, 1.15), 0.15, 0.05, c.PALE_WOOD)

    _ground(three)
    _frame(three)
    for n, (a, e, _top) in enumerate(_runs()):
        with three.along(a, e):
            _courses(three, math.dist(a, e), first=n)
    _rafters(three)
