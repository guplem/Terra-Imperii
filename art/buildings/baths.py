"""Small public baths of a town. A guest goes from the changing room to the cold, the warm and the hot room."""

import math

from kit import furniture, palette as c, props, roofs, stages, walls

X, Y, H = 4.1, 4.4, 3.4  # half the width, half the depth, and the height of the walls
F = 0.14
PORCH = -5.75
SEAT = 0.34
RIM, WATER = 0.58, 0.5  # the edge and the water of a pool, over the floor
OVEN_Y = 2.2
DOOR = 2.05  # from the left corner
PINK = [c.rgb(v) for v in ("DDB295", "D6A88A", "E2BBA0")]  # lime with crushed brick, which keeps water out


def build(m):
    b = m.body
    _shell(b)
    _porch(m)
    _fountain(b)
    _furnace(b)
    _roof(m.roof)
    with b.indoors():
        _floors(b)
        _pools(b)
    _changing(m.interior)
    _cold(m.interior)
    _warm(m.interior)
    _hot(m.interior)
    m.marker("Door", -X + DOOR, PORCH - 1.2, 0)
    under = F - 0.1  # the feet of the guests in a pool, so that the water comes to the hips of who sits
    m.work(
        # The people who work here: at the fire, at the clothes, and with the oil.
        (-4.85, 0.35, 0, 180), (-0.75, -1.2, F, -60), (1.32, 2.75, F, -90),
        # The guests: two change, three are in the cold pool, two rest in the warm room, three are in the hot pool.
        (-2.9, -2.45, F, -90), (-2.9, -1.4, F, -90),
        (1.25, -3.4, under, 180), (2.25, -3.4, under, 180), (3.1, -2.95, under, -90),
        (3.0, 3.57, F, 0), (1.9, 3.57, F, 0),
        (-3.15, 3.2, under, 70), (-3.15, 2.2, under, 90), (-3.15, 1.25, under, 110),
    )  # fmt: skip
    m.marker("Store", -5.0, -0.6, 0)
    _site(m)


# --- outside -----------------------------------------------------------------------------------------


def _shell(b):
    corners = walls.rectangle(-X, -Y, X, Y)
    plaster = [(0.95, c.RED), (1.06, c.WHITE), (1.2, c.TEAL), (9, c.CREAM)]

    def light(u, w=0.7):
        return walls.window(u, w, 0.75, 2.12, arch=True, shutter=None, trim=c.BRICK)

    front = [walls.door(DOOR, 1.25, 2.25, z=F, step=False, trim=c.MARBLE, color=c.DARK_WOOD), light(5.2), light(7.1)]
    walls.enclosure(b, corners, H, [front, [light(1.5), light(3.0), light(5.7), light(7.3)], [light(2.05, 0.9), light(6.1)], [light(6.6)]], plaster, [(1.3, PINK[0]), (1.4, c.DARK_RED), (9, c.WHITE)])
    walls.plinth(b, corners, 0.28, stone=1.4, skip=[(0, DOOR - 0.7, DOOR + 0.7), (3, 1.0, 3.4)])
    walls.quoins(b, corners, H, (0, 1, 2, 3), rise=0.52, size=0.5)
    for i, u, z in ((1, 4.4, 1.6), (2, 4.1, 1.5), (3, 7.8, 1.4)):
        walls.bricks(b, corners[i], corners[(i + 1) % 4], u, z)


def _porch(m):
    b, x, top = m.body, -X + DOOR, 2.72
    b.box(x, (PORCH - Y) / 2, 0, 3.7, -Y - PORCH + 0.6, F, c.STONE, bevel=0.04)
    for side in (-1.45, 1.45):
        furniture.column(b, x + side, PORCH, F, top - F, 0.19, base=c.RED, sides=12, leaves=True)
        b.box(x + side, (PORCH - Y) / 2 + 0.1, top, 0.28, -Y - PORCH - 0.2, 0.24, c.MARBLE, bevel=0.0, bottom=True)
    b.box(x, PORCH, top, 3.3, 0.34, 0.25, c.MARBLE, bevel=0.03, bottom=True)
    length = -Y - PORCH + 0.2
    with m.roof.placed(x, PORCH - 0.12 + length / 2, 0, turn=-90):
        roofs.gable_roof(m.roof, -length / 2, -1.6, length / 2 - 0.12, 1.6, top + 0.24, 0.72, eave=0.18, side=0.12, col=0.5, row=0.62, join=3, wall=c.TEAL, trim=c.MARBLE, vent=False)
    _dolphin(m.roof, x, PORCH - 0.16, top + 0.36)


def _dolphin(r, x, y, z):
    """The sign of the house: a dolphin that jumps over a wave."""
    # The nose, the brow, the thick back and the thin tail. Each point has its height and its width.
    body = [(-0.6, 0.06, 0.02), (-0.47, 0.11, 0.045), (-0.39, 0.17, 0.105), (-0.2, 0.25, 0.135), (0.04, 0.26, 0.125), (0.27, 0.17, 0.08), (0.43, 0.05, 0.035)]
    r.bar([(x + a, y, z + up) for a, up, _ in body], [size for *_, size in body], c.YELLOW, sides=8)
    fins = [
        [(-0.14, 0.36), (0.08, 0.35), (0.06, 0.5)],  # on the back
        [(-0.2, 0.16), (-0.05, 0.17), (-0.1, -0.03)],  # under the breast
        [(0.4, 0.07), (0.62, 0.1), (0.5, 0.01), (0.5, -0.09)],  # the tail
    ]
    for fin in fins:
        middle = [sum(p[k] for p in fin) / len(fin) for k in (0, 1)]
        ring = sorted(fin, key=lambda p: math.atan2(p[1] - middle[1], p[0] - middle[0]))
        r.loft([[(x + a, y + d, z + e) for a, e in ring] for d in (0.03, -0.03)], lambda *_: c.BRONZE, smooth=False, bottom=True)
    with r.placed(x - 0.36, y - 0.09, z + 0.2, tilt=90):
        r.lathe(0, 0, 0, [(0.026, 0), (0.024, 0.03)], c.SOOT, sides=6)


def _fountain(b):
    """Water for the street: a bronze mouth in a painted niche, and a stone basin."""
    x = 2.05
    b.box(x, -Y - 0.02, 0.28, 1.5, 0.18, 1.55, c.MARBLE, bevel=0.03)
    b.box(x, -Y - 0.1, 0.5, 1.12, 0.06, 1.15, c.TEAL, bevel=0.0)
    b.box(x, -Y - 0.06, 1.83, 1.75, 0.3, 0.14, c.MARBLE, bevel=0.03, bottom=True)
    with b.placed(x, -Y - 0.12, 1.3, tilt=90):
        b.lathe(0, 0, 0, [(0.2, 0), (0.18, 0.07), (0.07, 0.13)], c.BRONZE, sides=10)
    b.beam((x, -Y - 0.24, 1.26), (x, -Y - 0.5, 0.52), 0.06, 0.05, c.WATER)
    for side in (-1, 1):
        b.box(x + side * 0.72, -Y - 0.56, 0, 0.16, 0.94, 0.62, c.STONE, bevel=0.03)
    b.box(x, -Y - 0.98, 0, 1.6, 0.16, 0.64, c.STONE, bevel=0.03)
    b.box(x, -Y - 0.52, 0, 1.3, 0.78, 0.5, c.WATER, bevel=0.0)
    props.amphora(b, x + 1.15, -Y - 0.45, 0, 0.8)
    props.amphora(b, x + 1.4, -Y - 0.8, 0, 0.65)
    props.potted(b, 0.45, -Y - 0.5, 0, 0.5, 1.6)


def _furnace(b):
    """The fire outside of the hot room. It heats the water in two bronze tanks and the air under the floor."""
    x, y = -X - 0.6, OVEN_Y
    front = y - 1.05
    for side in (-0.42, 0.42):
        b.box(x + side, y, 0, 0.36, 2.1, 0.8, c.BRICK[1], bevel=0.0)
    b.box(x, y + 0.35, 0, 0.5, 1.4, 0.8, c.SOOT, bevel=0.0)
    b.box(x, y, 0.8, 1.2, 2.14, 0.3, c.BRICK[2], bevel=0.0, bottom=True)
    b.box(x, y, 1.1, 1.3, 2.26, 0.12, c.STONE, bevel=0.03, bottom=True)
    furniture.fire(b, x, front + 0.32, 0.02, 0.46)
    b.box(x, front + 0.62, 0.02, 0.4, 0.06, 0.55, c.EMBER, bevel=0.0)
    for dy, tall in ((-0.55, 0.95), (0.45, 1.15)):
        b.lathe(x, y + dy, 1.22, [(0.42, 0), (0.42, tall), (0.36, tall + 0.1), (0.1, tall + 0.2), (0.08, tall + 0.28)], c.BRONZE, sides=11, crease={1})
        for level in (0.12, tall - 0.12):
            b.lathe(x, y + dy, 1.22 + level, [(0.42, 0), (0.445, 0.01), (0.445, 0.06), (0.42, 0.07)], c.DARK_RED, sides=11, top=False)
        b.rod((x + 0.3, y + dy, 1.42), (-X + 0.05, y + dy, 1.42), 0.06, c.BRONZE, sides=6)
    # The chimney stands against the wall, behind the tanks.
    b.box(-X - 0.35, y + 1.4, 0, 0.72, 0.72, 5.0, c.CREAM, bevel=0.04, taper=0.84)
    b.box(-X - 0.35, y + 1.4, 5.0, 0.76, 0.76, 0.12, c.BRICK, bevel=0.03, bottom=True)
    b.box(-X - 0.35, y + 1.4, 5.12, 0.42, 0.42, 0.05, c.SOOT, bevel=0.0)
    props.log_pile(b, -X - 0.75, -1.8, 0, length=1.15, across=6, rows=4, radius=0.11, turn=90)
    props.log_pile(b, -X - 0.55, -3.3, 0, length=0.8, across=5, rows=3, radius=0.1, turn=90)
    props.tool(b, -X - 0.16, 0.45, 0, "shovel", turn=90, tilt=-8, length=1.5)
    props.basket(b, -X - 0.42, 0.15, 0, 0.5, fill=[c.SOOT, c.BARK[0]])


def _roof(r):
    """A dome with a hole over the cold room, a vault over the hot room, and tiles over the other two."""
    z = H + 0.2
    for x, y, w, d in ((0, -Y, X * 2 + 0.24, 0.5), (0, Y, X * 2 + 0.24, 0.5), (-X, 0, 0.5, Y * 2 - 0.26), (X, 0, 0.5, Y * 2 - 0.26)):
        r.box(x * (1 - 0.13 / X), y * (1 - 0.13 / Y), H + 0.005, w, d, 0.2, c.MARBLE, bevel=0.0, bottom=True)
    with r.placed(-X / 2 - 0.1, 0, 0, turn=-90):
        roofs.gable_roof(r, 0.42, -X / 2 + 0.1, Y, X / 2 - 0.2, z + 0.05, 1.15, eave=0.3, side=0.3, col=0.52, row=0.68, wall=c.CREAM, vent=False)
    roofs.gable_roof(r, 0.3, 0.42, X, Y, z + 0.05, 1.05, eave=0.3, side=0.3, col=0.52, row=0.68, wall=c.CREAM)
    _dome(r, X / 2, -Y / 2, z)
    _vault(r, -X / 2, Y / 2, z)


def _dome(r, x, y, z):
    r.box(x, y, z - 0.18, X + 0.1, Y + 0.1, 0.62, c.CREAM, bevel=0.0, bottom=True)
    r.box(x, y, z + 0.44, X + 0.3, Y + 0.3, 0.16, c.MARBLE, bevel=0.04, bottom=True)
    base = z + 0.6
    profile = [(1.98, 0), (1.98, 0.26), (1.84, 0.27), (1.84, 0.5), (1.68, 0.51), (1.5, 0.86), (1.2, 1.2), (0.82, 1.44), (0.5, 1.53)]
    r.lathe(x, y, base, profile, PINK[0], sides=18, top=False, crease={1, 2, 3, 4})
    # Light falls through the hole. Its ring is of bronze.
    r.lathe(x, y, base + 1.5, [(0.54, 0), (0.54, 0.12), (0.4, 0.12), (0.4, -0.1)], c.BRONZE, sides=18, smooth=False, top=False)
    r.lathe(x, y, base + 1.4, [(0.5, 0), (0.5, 0.012)], c.SOOT, sides=18)


def _vault(r, x, y, z):
    """Half of a cylinder along x, with stone ribs and a round window at each end."""
    r.box(x, y, z - 0.18, X + 0.1, Y + 0.1, 0.5, c.CREAM, bevel=0.0, bottom=True)
    r.box(x, y, z + 0.32, X + 0.3, Y + 0.3, 0.14, c.MARBLE, bevel=0.04, bottom=True)
    base, wide, rise, count = z + 0.46, Y / 2 - 0.1, 1.6, 12

    def arch(at, out):
        angles = [math.pi * k / count for k in range(count + 1)]
        return [(at, y - math.cos(a) * (wide + out), base + math.sin(a) * (rise + out)) for a in angles]

    low, high = x - X / 2 + 0.12, x + X / 2 - 0.12
    shades = [r.pick(PINK, 0.03) for _ in range(count)]
    r.loft([arch(high, 0), arch(x, 0), arch(low, 0)], lambda _, s: shades[s], top=False, closed=False)
    for at in (low + 0.1, x, high - 0.1):
        with r.solid():
            a, e, up_a, up_e = arch(at - 0.16, 0), arch(at + 0.16, 0), arch(at - 0.16, 0.09), arch(at + 0.16, 0.09)
            shade = r.pick(c.MARBLE)
            for k in range(count):
                r.face([up_a[k], up_e[k], up_e[k + 1], up_a[k + 1]], shade)
                r.face([a[k], up_a[k], up_a[k + 1], a[k + 1]], shade)
                r.face([up_e[k], e[k], e[k + 1], up_e[k + 1]], shade)
    for at, side in ((low, -1), (high, 1)):
        points = arch(at, 0)
        for p, q in zip(points, points[1:]):
            quad = [(at, p[1], base), (at, q[1], base), q, p]
            quad = [v for i, v in enumerate(quad) if math.dist(v, quad[i - 1]) > 1e-4]
            r.face(quad if side > 0 else quad[::-1], c.CREAM)
        with r.placed(at + side * 0.02, y, base + 0.78, turn=90 * side, tilt=90):
            r.lathe(0, 0, 0, [(0.44, 0), (0.44, 0.06), (0.32, 0.06), (0.32, 0.0)], c.BRICK, sides=12, smooth=False, top=False)
            r.lathe(0, 0, -0.03, [(0.34, 0), (0.34, 0.045)], c.SOOT, sides=12)


# --- inside ------------------------------------------------------------------------------------------


def _floors(b):
    x, y, top = X - 0.26, Y - 0.26, H - 0.01
    b.face([(-x, -y, F - 0.015), (x, -y, F - 0.015), (x, y, F - 0.015), (-x, y, F - 0.015)], c.STONE[2])
    door = dict(w=1.0, h=2.2)
    bands = [(1.3, PINK[0]), (1.4, c.DARK_RED), (9, c.WHITE)]
    walls.partition(b, (0, -Y + 0.28), (0, 0), top, [walls.gap(3.25, **door)], bands, step=1.8)
    walls.partition(b, (0, 0), (0, Y - 0.28), top, [walls.gap(0.95, **door)], bands, step=1.8)
    walls.partition(b, (-X + 0.28, 0), (0, 0), top, [], bands, step=1.8)
    walls.partition(b, (0, 0), (X - 0.28, 0), top, [walls.gap(1.0, **door)], bands, step=1.8)
    furniture.paving(b, -x, -y, -0.09, -0.09, F, 0.62, check=(c.MOSAIC[:1], [c.OCHRE]), border=[c.DARK_RED])
    furniture.paving(b, 0.09, -y, x, -0.09, F, 0.62, check=(c.MOSAIC[:1], [c.TEAL]), border=[c.MOSAIC[3]])
    furniture.paving(b, 0.09, 0.09, x, y, F, 0.62, check=(c.MOSAIC[:1], [c.ROSE]), border=[c.MOSAIC[3]])
    furniture.paving(b, -x, 0.09, -0.09, y, F, 0.62, check=(c.MOSAIC[:1], [c.MOSAIC[1]]), border=[c.DARK_RED])


def _pools(b):
    # The cold pool lies in the front corner, the hot one along the wall of the furnace.
    _pool(b, 0.75, -4.1, 3.8, -2.35, c.WATER, step=(2.2, -2.2, 1.3, 0.34))
    _pool(b, -3.8, 0.75, -2.3, 3.75, tuple(v * k for v, k in zip(c.WATER, (1.18, 1.08, 1.04))), step=(-2.15, 2.2, 0.34, 1.3))


def _pool(b, x0, y0, x1, y1, water, step):
    """A pool over the floor: a marble rim, water, and a step to climb in."""
    wide = 0.24
    for y in (y0 + wide / 2, y1 - wide / 2):
        b.box((x0 + x1) / 2, y, F, x1 - x0, wide, RIM, c.MARBLE, bevel=0.04)
    for x in (x0 + wide / 2, x1 - wide / 2):
        b.box(x, (y0 + y1) / 2, F, wide, y1 - y0 - wide * 2, RIM - 0.008, c.MARBLE, bevel=0.04)
    a, e, z = (x0 + 0.2, x1 - 0.2), (y0 + 0.2, y1 - 0.2), F + WATER
    nx, ny = max(2, round((a[1] - a[0]) / 0.6)), max(2, round((e[1] - e[0]) / 0.6))
    for i in range(nx):
        for j in range(ny):
            u, v = [a[0] + (a[1] - a[0]) * (i + k) / nx for k in (0, 1)], [e[0] + (e[1] - e[0]) * (j + k) / ny for k in (0, 1)]
            b.face([(u[0], v[0], z), (u[1], v[0], z), (u[1], v[1], z), (u[0], v[1], z)], b.pick(water, 0.045))
    b.box(step[0], step[1], F, step[2], step[3], 0.25, c.MARBLE, bevel=0.03)


def _folded(part, x, y, z):
    """Clothes, or a towel."""
    tall = 0.0
    for tone in part.rng.sample([c.RED, c.LINEN, c.BLUE, c.YELLOW, c.TEAL, c.WHITE], 2):
        part.box(x, y, z + tall, 0.24, 0.22, 0.08, tone, bevel=0.0)
        tall += 0.08


def _seat(i, x, y, length, turn):
    """A stone bench along a wall."""
    with i.placed(x, y, F, turn=turn):
        i.box(0, 0, SEAT - 0.08, length, 0.42, 0.08, c.MARBLE, bevel=0.025, bottom=True)
        for k in (-0.42, 0, 0.42):
            i.box(k * length, 0.02, 0, 0.16, 0.34, SEAT - 0.08, c.STONE, bevel=0.0)


def _changing(i):
    """Each guest has an own box for the clothes, over the bench."""
    _seat(i, -X + 0.53, -2.2, 3.2, 90)
    with i.placed(-X + 0.3, -2.2, 1.25, turn=90):
        for level in (0, 0.42, 0.84):
            i.box(0, -0.17, level, 3.2, 0.34, 0.05, c.WOOD, bevel=0.0, bottom=True)
        for k in range(8):
            x = -1.58 + k * 3.16 / 7
            i.box(x, -0.17, 0.05, 0.05, 0.32, 0.79, c.DARK_WOOD, bevel=0.0)
            if k < 7:
                for level in (0.05, 0.47):
                    if (k * 3 + (level > 0.1) * 2) % 5:
                        _folded(i, x + 0.226, -0.17, level)
    for k, y in enumerate((-3.4, -2.2, -1.15)):
        for side in (-0.07, 0.07):  # sandals wait before the bench
            i.box(-X + 1.0, y + side, F, 0.24, 0.09, 0.05, (c.WOOD, c.DARK_WOOD, c.RED)[k], bevel=0.0)
    furniture.table(i, -1.0, -0.5, F, 1.3, 0.55, 0.8, color=c.PALE_WOOD)
    for k in range(3):
        _folded(i, -1.42 + k * 0.4, -0.5, F + 0.8)
    furniture.rug(i, -2.05, -2.2, F, 1.0, 2.2, color=c.DARK_RED, inner=c.OCHRE)
    props.potted(i, -0.5, -3.75, F, 0.45, 1.5)


def _cold(i):
    # A small god of the sea pours water into the pool.
    with i.placed(3.45, -3.75, F + RIM):
        i.box(0, 0, -0.2, 0.42, 0.42, 0.42, c.MARBLE, bevel=0.03)
        i.lathe(0, 0, 0.22, [(0.13, 0), (0.12, 0.3), (0.17, 0.52), (0.06, 0.62)], c.WHITE, sides=8)
        i.lathe(0, 0, 0.83, [(0.05, 0), (0.1, 0.07), (0.1, 0.17), (0.04, 0.25)], c.WHITE, sides=8)
        i.beam((-0.12, 0, 0.66), (-0.34, 0.1, 0.5), 0.07, 0.07, c.WHITE)
        i.lathe(-0.36, 0.12, 0.42, [(0.05, 0), (0.1, 0.1), (0.06, 0.18)], c.BRONZE, sides=7)
        i.beam((-0.4, 0.14, 0.44), (-0.5, 0.2, -0.08), 0.05, 0.05, c.WHITE)
    _seat(i, X - 0.53, -1.15, 1.5, -90)
    _folded(i, X - 0.52, -0.85, F + SEAT)
    props.potted(i, 0.42, -1.85, F, 0.42, 1.5)


def _warm(i):
    _seat(i, 2.45, Y - 0.53, 2.5, 0)
    _folded(i, 1.5, Y - 0.53, F + SEAT)
    # The brazier warms the air, and the table is for the oil.
    with i.placed(2.75, 2.1, F):
        for sx in (-0.3, 0.3):
            for sy in (-0.2, 0.2):
                i.box(sx, sy, 0, 0.07, 0.07, 0.4, c.BRONZE, bevel=0.0)
        i.box(0, 0, 0.36, 0.8, 0.58, 0.16, c.BRONZE, bevel=0.03, bottom=True)
        i.box(0, 0, 0.5, 0.66, 0.44, 0.05, c.SOOT, bevel=0.0)
        for k in range(6):
            i.lump(-0.22 + (k % 3) * 0.22, -0.1 + (k // 3) * 0.2, 0.54, (0.18, 0.16, 0.1), [c.EMBER, c.SOOT, c.RED][k % 3], sides=5, small=True)
    with i.placed(0.62, 2.75, F, turn=90):
        i.box(0, 0, 0, 1.6, 0.55, 0.62, c.STONE, bevel=0.03)
        i.box(0, 0, 0.62, 1.75, 0.68, 0.08, c.LINEN, bevel=0.025)
        i.box(0.62, 0, 0.7, 0.32, 0.5, 0.1, c.RED, bevel=0.04)
    furniture.shelf(i, 3.55, 0.95, F, w=1.0, h=1.2, d=0.34, rows=3, turn=-90, goods=lambda p, x, y, z: props.jar(p, x, y, z, 0.24, [c.BRONZE, c.TEAL, *c.CLAY]))
    furniture.lamp(i, 3.5, 3.0, F)


def _hot(i):
    # The basin with cool water for the face stands on one foot.
    x, y = -0.85, 3.25
    i.lathe(x, y, F, [(0.3, 0), (0.28, 0.1), (0.13, 0.16), (0.12, 0.6), (0.52, 0.78), (0.58, 0.88), (0.5, 0.88), (0.44, 0.8)], c.MARBLE[0], sides=12, top=False)
    i.lathe(x, y, F + 0.81, [(0.48, 0), (0.05, 0.012)], c.WATER, sides=12)
    # Hot water runs from the tanks through two bronze mouths.
    for dy in (-0.55, 0.45):
        i.rod((-X + 0.28, OVEN_Y + dy, 1.05), (-X + 0.46, OVEN_Y + dy, 1.05), 0.1, c.BRONZE, sides=8)
        i.beam((-X + 0.44, OVEN_Y + dy, 1.0), (-X + 0.56, OVEN_Y + dy, F + WATER - 0.02), 0.06, 0.05, c.WHITE)
    _seat(i, -1.35, 0.31, 1.6, 180)
    _folded(i, -1.85, 0.31, F + SEAT)
    for k in range(2):
        props.pot(i, -1.9 + k * 0.42, 3.8, F, 0.34, c.BRONZE, fill=c.WATER)
    furniture.lamp(i, -0.45, 2.3, F)


# --- the building site -------------------------------------------------------------------------------


def _site(m):
    shape = stages.Shape(walls.rectangle(-X, -Y, X, Y), H, 1.6, "none", (0, DOOR))
    stages.brick_site(m, shape, scaffold=((0, 3),))
    two, three = m.stages[1:]
    for part, tall, high in ((two, 0.9, 0.9), (three, 2.55, H - 0.2)):
        part.box(-X + DOOR, (PORCH - Y) / 2, 0, 3.6, -Y - PORCH + 0.5, F, c.STONE, bevel=0.0)
        for side in (-1.45, 1.45):
            part.lathe(-X + DOOR + side, PORCH, F, [(0.27, 0), (0.27, 0.12), (0.19, 0.15), (0.17, tall)], c.MARBLE, sides=8)
        for a, e in (((0, -Y + 0.3), (0, Y - 0.3)), ((-X + 0.3, 0), (X - 0.3, 0))):
            part.beam((*a, 0.2 + high / 2), (*e, 0.2 + high / 2), 0.2, high, c.BRICK)
    # Wood carries the dome and the vault until the lime is hard. It stands on a ring and on a long beam.
    ring = [(X / 2 + math.cos(k * math.pi / 5) * 1.85, -Y / 2 + math.sin(k * math.pi / 5) * 1.85, H + 0.06) for k in range(10)]
    three.bar(ring, (0.16, 0.14), c.WOOD, closed=True, up=(0, 0, 1))
    three.beam((-X + 0.1, 0.12, H + 0.06), (0, 0.12, H + 0.06), 0.34, 0.12, c.WOOD)
    for k in range(5):
        a = k * math.pi / 5
        dx, dy = math.cos(a), math.sin(a)
        rib = [(X / 2 + dx * 1.85 * math.cos(t), -Y / 2 + dy * 1.85 * math.cos(t), H + 0.1 + 1.95 * math.sin(t)) for t in (math.pi * n / 8 for n in range(9))]
        three.bar(rib, (0.12, 0.1), c.PALE_WOOD, up=(-dy, dx, 0))
    for n in range(4):
        x = -X + 0.35 + n * (X - 0.7) / 3
        rib = [(x, Y / 2 - math.cos(t) * 2.0, H + 0.1 + 1.7 * math.sin(t)) for t in (math.pi * k / 8 for k in range(9))]
        three.bar(rib, (0.12, 0.1), c.PALE_WOOD, up=(1, 0, 0))
    for t in (0.2, 0.5, 0.8):
        a = math.pi * t
        three.beam((-X + 0.1, Y / 2 - math.cos(a) * 2.0, H + 0.2 + 1.7 * math.sin(a)), (-0.1, Y / 2 - math.cos(a) * 2.0, H + 0.2 + 1.7 * math.sin(a)), 0.1, 0.08, c.WOOD)
    with three.placed(-X / 2, -Y / 2, 0, turn=90):
        stages.trusses(three, -Y / 2, -X / 2, Y / 2 - 0.2, X / 2, H, 1.15)
    stages.trusses(three, 0.2, 0.2, X, Y, H, 1.05)
