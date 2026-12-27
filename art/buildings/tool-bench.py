"""The tool bench of a village: a split log on legs under a lean-to of straw, with stone and branches to work."""

import math

from kit import furniture, palette as c, props, stages

# The roof rises to the front, so the player looks under it at the bench.
FRONT, BACK = -0.3, 2.2
HIGH, LOW = 2.6, 2.08  # a flat slope, so a player still sees the straw from above
X0, X1 = -1.5, 1.2  # the posts
Y0, Y1 = 0.12, 1.8

BENCH_X, BENCH_Y, TOP = -0.25, 0.4, 0.85
FLINT = [c.rgb(code) for code in ("77706A", "8A8178", "635C58", "A69B8C")]


def build(m):
    b, i = m.body, m.interior
    _ground(b)
    _posts(b)
    _roof(m.roof)
    _bench(b, i)
    _chopping_block(b)
    _flint(b, -2.15, 0.65)
    _knapping(b)
    _branches(b)
    _rack(b)
    _boards_for_tools(b)
    _back(b)
    m.marker("Door", 0.0, -2.9, 0)
    m.work((BENCH_X, -0.22, 0.02, 180))
    m.marker("Store", 1.67, -1.68, 0.07)
    # Each tool lies along the depth, so the five piles fit side by side.
    for n, tool in enumerate(("StoneAxe", "StonePick", "WoodSpade", "WoodFieldTools", "StoneFieldTools")):
        m.marker(f"Stock{tool}_1x1x4", 0.79 + n * 0.44, -1.68, 0.07, 90)
    m.marker("StockWood_3x1x2", -1.72, -2.12, 0.02)
    m.marker("StockWoodSpear_1x1x4", 1.35, -2.4, 0.02)
    m.marker("StockStoneSpear_1x1x4", 1.35, -2.55, 0.02)
    m.marker("StockStone_2x1x1", -1.9, -1.18, 0.02)
    m.marker("SiteWood_3x1x2", 1.5, -3.9, 0)
    m.marker("SiteStraw_2x1x2", -1.5, -3.9, 0)
    _site(m.stages)


def _site(parts):
    """First the marks and the holes, then the posts and the log, then the poles of the roof."""
    one, two, three = parts
    stages.marked(one, X0, -0.1, X1, Y1, pile=False)
    for x in (X0, X1):
        for y in (Y0, Y1):
            one.lathe(x, y, 0.02, [(0.27, 0), (0.21, 0.09), (0.12, 0.09), (0.1, 0.02)], c.EARTH[0], sides=8, smooth=False)
    one.rod((-1.1, 0.7, 0.16), (0.9, 0.95, 0.16), 0.16, c.BARK, sides=8, end_color=c.PALE_WOOD)
    for part in (two, three):
        _ground(part)
        _posts(part, beams=part is three)
    # The log waits on the ground for its legs.
    with two.placed(0, -0.05, 0.3 - TOP):
        _log(two)
    for k in range(3):
        two.lump(-0.9 + k * 0.7, 1.45, 0, (0.55, 0.9, 0.3), c.STRAW, sides=8, rough=0.12)
    _log(three)
    _legs(three)
    _rafters(three)


def _ground(b):
    points = [(-2.45, -2.6), (-0.9, -2.82), (1.3, -2.68), (2.7, -2.45), (2.9, -1.1), (2.82, 0.8), (2.55, 2.35), (0.5, 2.8), (-1.6, 2.68), (-2.75, 2.45), (-2.88, 0.6), (-2.85, -1.6)]
    # A round edge, but own pebbles: the usual ones fall anywhere, also under the tools.
    furniture.ground(b, [tuple(p) for p in furniture._soft(points)], 0.02, soft=0, floor=False)
    for x, y in ((-2.45, -0.9), (-2.3, -1.65), (-1.05, -2.6), (-0.7, -1.9), (0.3, -2.55), (2.55, -0.6), (2.5, 2.0), (-0.3, 2.45), (-2.55, 0.15), (0.45, -0.75)):
        b.lump(x, y, 0, (0.14, 0.12, 0.08), c.STONE, sides=5, small=True)


def _z(y):
    """The height of the underside of the roof."""
    return HIGH + (LOW - HIGH) * (y - FRONT) / (BACK - FRONT)


def _posts(b, beams=True):
    """Rough trunks. A fork at the top of each one holds the beam."""
    for x in (X0, X1):
        for y in (Y0, Y1):
            top = _z(y) - 0.14
            lean = b.rng.uniform(-0.025, 0.025)
            b.bar([(x, y, 0), (x + lean, y, top * 0.5), (x, y, top)], [(0.1, 0.1), (0.085, 0.085), (0.075, 0.075)], c.BARK, sides=7)
            for side in (-1, 1):
                b.rod((x, y, top - 0.08), (x, y + side * 0.11, top + 0.09), 0.035, c.BARK, sides=5, end_color=c.PALE_WOOD)
            # A ring of stones keeps the foot of the post.
            for k in range(3):
                a = k * 2.1 + x + y
                b.lump(x + math.cos(a) * 0.13, y + math.sin(a) * 0.13, 0, (0.17, 0.17, 0.12), c.STONE, sides=5, small=True)
    if beams:
        for y in (Y0, Y1):
            z = _z(y) - 0.1
            b.rod((X0 - 0.22, y, z), (X1 + 0.22, y, z + 0.015), 0.065, c.WOOD, sides=7, end_color=c.PALE_WOOD)


def _rafters(part):
    for x in (X0 + 0.05, -0.62, 0.3, X1 - 0.05):
        part.rod((x, FRONT - 0.04, _z(FRONT - 0.04) - 0.035), (x + 0.03, BACK + 0.02, _z(BACK) - 0.035), 0.045, c.PALE_WOOD, sides=5)


def _roof(part):
    """One slope of straw in rows. The rows at the front lie on the rows behind them, so rain runs to the back."""
    _rafters(part)
    r = part.rng
    rows, steps = 5, 30
    left, right = X0 - 0.3, X1 + 0.3
    length = BACK - FRONT
    for row in range(rows):
        upper = BACK - length * min(rows, row + 1.3) / rows
        lower = BACK - length * row / rows
        rings, shades = [], [part.pick(c.THATCH, 0.07) for _ in range(steps)]
        for n in range(steps + 1):
            x = left + (right - left) * n / steps
            # Every second point goes further, so the edge looks like ends of straw.
            end = lower + (0.11 if n % 2 else -0.02) + r.uniform(-0.04, 0.05)
            x += r.uniform(-0.025, 0.025) if 0 < n < steps else r.uniform(-0.07, 0.07)
            thick = 0.17 + r.uniform(-0.035, 0.035)
            band = end - 0.17
            rings.append([
                (x, upper, _z(upper) + 0.005),
                (x, end, _z(end)),
                (x, end - 0.02, _z(end) + thick * 0.8),
                (x, band, _z(band) + thick),
                (x, upper, _z(upper) + 0.07),
            ])

        def paint(n, side, shades=shades):
            tone = (0.55, 0.66, 0.8, 1.0, 0.8)[side % 5]
            return tuple(v * tone for v in shades[min(n, len(shades) - 1)])

        part.loft(rings, paint, smooth=False, bottom=True, vary=0.02)
    # Bound sheaves close the high edge.
    count = 6
    wide = (right - left + 0.06) / count
    for k in range(count):
        a = left - 0.03 + k * wide
        y, z = FRONT + 0.06 + r.uniform(-0.02, 0.02), HIGH + 0.085 + r.uniform(-0.015, 0.015)
        part.bar([(a, y, z - 0.012), (a + wide * 0.18, y, z), (a + wide * 0.82, y, z), (a + wide, y, z - 0.012)], [(0.065, 0.065), (0.115, 0.115), (0.11, 0.11), (0.065, 0.065)], (c.STRAW[1], c.THATCH[1], c.THATCH[0])[k % 3], sides=7)
    # Two poles keep the straw down in the wind. Cords tie them.
    for y in (0.45, 1.6):
        z = _z(y) + 0.2
        part.bar([(left - 0.12, y, z), (BENCH_X, y + 0.05, z + 0.02), (right + 0.12, y - 0.03, z)], (0.042, 0.042), c.WOOD[2], sides=5)
        for x in (left + 0.28, BENCH_X, right - 0.28):
            part.bar([(x, y + 0.02 + math.cos(a) * 0.055, z + math.sin(a) * 0.055) for a in (math.tau * k / 6 for k in range(6))], (0.02, 0.02), c.DARK_WOOD, sides=4, closed=True, up=(1, 0, 0))


def _log(part):
    """Half of a thick trunk. The split side is up and makes a flat top."""
    r = part.rng
    rings = []
    for n, x in enumerate((-0.98, -0.6, 0.0, 0.55, 0.98)):
        radius = 0.31 + r.uniform(-0.015, 0.015)
        x += BENCH_X
        rings.append([(x, BENCH_Y + math.cos(a) * radius, TOP + math.sin(a) * radius * 0.9) for a in (math.pi * (1 + k / 6) for k in range(7))])
    wood, bark = part.pick(c.PALE_WOOD, 0.02), part.pick(c.BARK, 0.02)
    part.loft(rings, lambda n, side: wood if side == 6 else bark, smooth=False, top=False, vary=0.05)
    for ring, way in ((rings[-1], 1), (rings[0], -1)):
        part.face(ring[::way], c.WOOD[1])
        middle = (ring[0][0] + way * 0.006, BENCH_Y, TOP - 0.11)
        heart = [tuple(mid + (p - mid) * 0.55 for p, mid in zip(point, middle)) for point in ring]
        heart = [(middle[0], p[1], p[2]) for p in heart]
        part.face(heart[::way], c.PALE_WOOD[1])


def _legs(part):
    for x in (-0.7, 0.7):
        for side in (-1, 1):
            part.rod((BENCH_X + x * 1.12, BENCH_Y + side * 0.3, 0), (BENCH_X + x, BENCH_Y + side * 0.11, TOP - 0.2), 0.085, c.BARK, sides=7, radius_b=0.075)


def _bench(b, i):
    _log(b)
    _legs(b)
    # The piece of now: a branch that becomes a handle, held by two pegs.
    b.bar([(BENCH_X - 0.55, BENCH_Y - 0.08, TOP + 0.04), (BENCH_X - 0.05, BENCH_Y - 0.11, TOP + 0.042), (BENCH_X + 0.45, BENCH_Y - 0.06, TOP + 0.04)], [(0.035, 0.035), (0.036, 0.036), (0.028, 0.028)], c.PALE_WOOD[1], sides=6)
    b.rod((BENCH_X - 0.55, BENCH_Y - 0.08, TOP + 0.04), (BENCH_X - 0.72, BENCH_Y - 0.075, TOP + 0.04), 0.038, c.BARK, sides=6, end_color=c.PALE_WOOD)
    for x in (-0.38, 0.28):
        for dy in (-0.16, -0.01):
            i.rod((BENCH_X + x, BENCH_Y + dy, TOP - 0.02), (BENCH_X + x, BENCH_Y + dy, TOP + 0.09), 0.022, c.DARK_WOOD, sides=5)
    # A hammer stone, sharp flakes, a coil of cord and a strip of hide.
    b.lump(BENCH_X + 0.66, BENCH_Y - 0.02, TOP - 0.005, (0.19, 0.16, 0.13), FLINT[1], sides=7, rough=0.1)
    for x, y, size in ((0.5, 0.12, 0.11), (0.38, 0.15, 0.08), (0.62, 0.17, 0.07), (-0.72, 0.1, 0.09)):
        b.lump(BENCH_X + x, BENCH_Y + y, TOP - 0.005, (size, size * 0.6, 0.035), FLINT[2], sides=4, rough=0.3, small=True)
    for k, size in enumerate((0.11, 0.08)):
        _coil(i, BENCH_X - 0.42, BENCH_Y + 0.11, TOP + 0.015 + k * 0.025, size)
    i.box(BENCH_X + 0.05, BENCH_Y + 0.13, TOP, 0.42, 0.14, 0.012, c.rgb("A9774F"), bevel=0.0)
    for k in range(14):
        x, y = BENCH_X + b.rng.uniform(-0.6, 0.6), BENCH_Y + b.rng.uniform(-0.5, 0.25)
        _chip(i, x, y, 0.022, 0.8)


def _coil(part, x, y, z, size):
    part.bar([(x + math.cos(a) * size, y + math.sin(a) * size, z) for a in (math.tau * k / 9 for k in range(9))], (0.018, 0.018), c.STRAW[1], sides=5, closed=True)


def _chip(part, x, y, z, scale=1.0):
    r = part.rng
    with part.placed(x, y, z, turn=r.uniform(0, 180), tilt=r.uniform(-9, 9), scale=scale):
        part.box(0, 0, 0, r.uniform(0.09, 0.19), r.uniform(0.045, 0.08), 0.022, c.PALE_WOOD, bevel=0.0)


def _chopping_block(b):
    x, y = -1.95, -0.32
    b.rod((x, y, 0), (x, y, 0.52), 0.3, c.BARK, sides=10, end_color=c.PALE_WOOD, radius_b=0.26)
    # The marks of many cuts in the top.
    for dx, dy, turn in ((-0.08, 0.06, 20), (0.05, 0.1, -35), (0.09, -0.03, 10), (-0.1, -0.09, 55)):
        with b.placed(x + dx, y + dy, 0.522, turn=turn):
            b.box(0, 0, 0, 0.13, 0.018, 0.005, c.DARK_WOOD, bevel=0.0)
    # A branch that waits for the next cut, and a wedge of stone.
    b.bar([(x - 0.66, y - 0.16, 0.03), (x - 0.27, y - 0.05, 0.53), (x - 0.02, y + 0.02, 0.73)], [(0.035, 0.035), (0.032, 0.032), (0.026, 0.026)], c.BARK, sides=6)
    b.lump(x + 0.08, y - 0.14, 0.52, (0.17, 0.09, 0.09), FLINT[0], sides=5, rough=0.2)
    # The chips fall around the block and pile up beside it.
    b.lump(-1.42, -0.2, 0, (0.66, 0.6, 0.17), c.PALE_WOOD[2], sides=9, rough=0.22)
    r = b.rng
    for _ in range(46):
        a, d = r.uniform(0, math.tau), r.uniform(0.0, 0.62) ** 1.0
        px, py = -1.45 + math.cos(a) * d, -0.22 + math.sin(a) * d * 0.8
        height = 0.025 + max(0.0, 0.14 * (1 - (d / 0.33) ** 2))
        _chip(b, px, py, height)


def _flint(b, x, y):
    """Raw stones in a heap: dark flint and pale field stones."""
    for dx, dy, dz, size in ((0, 0, 0, 0.4), (0.33, 0.1, 0, 0.3), (-0.3, 0.14, 0, 0.32), (0.08, 0.34, 0, 0.34), (0.06, -0.3, 0, 0.25), (0.14, 0.12, 0.2, 0.28), (-0.1, 0.15, 0.19, 0.25), (0.02, 0.1, 0.37, 0.19)):
        b.lump(x + dx, y + dy, dz, (size, size * 0.85, size * 0.72), FLINT[b.rng.randrange(4)], sides=6, rough=0.26)
    for dx, dy in ((0.45, -0.22), (0.52, -0.02), (-0.2, -0.3), (0.3, -0.36)):
        b.lump(x + dx, y + dy, 0.01, (0.13, 0.11, 0.07), c.STONE, sides=5, small=True)


def _knapping(b):
    """A seat and a hide on the ground, where somebody strikes sharp edges from flint."""
    x, y = 1.72, 0.78
    b.rod((x, y, 0), (x, y, 0.36), 0.19, c.BARK, sides=8, end_color=c.PALE_WOOD, radius_b=0.17)
    hide = [(-0.4, -0.3), (-0.08, -0.37), (0.38, -0.27), (0.31, 0.02), (0.41, 0.26), (0.0, 0.22), (-0.37, 0.29), (-0.3, 0.0)]
    b.face([(x - 0.06 + dx, y - 0.62 + dy, 0.032) for dx, dy in hide], c.rgb("8E6241"))
    b.lump(x - 0.12, y - 0.6, 0.032, (0.27, 0.23, 0.16), FLINT[3], sides=7, rough=0.12)
    b.lump(x - 0.1, y - 0.6, 0.18, (0.13, 0.1, 0.08), FLINT[2], sides=5, rough=0.25)
    r = b.rng
    for _ in range(12):
        size = r.uniform(0.05, 0.12)
        b.lump(x + r.uniform(-0.36, 0.24), y - 0.62 + r.uniform(-0.24, 0.2), 0.032, (size, size * 0.55, 0.03), FLINT[r.randrange(4)], sides=4, rough=0.3, small=True)


def _branches(b):
    """Straight branches for handles lean on a rail, so they dry and do not bend."""
    x = -2.45
    for y in (1.3, 2.4):
        b.rod((x, y, 0), (x, y, 1.02), 0.055, c.BARK, sides=6)
        for side in (-1, 1):
            b.rod((x, y, 0.96), (x + side * 0.09, y, 1.17), 0.032, c.BARK, sides=5, end_color=c.PALE_WOOD)
    b.rod((x, 1.12, 1.07), (x, 2.58, 1.07), 0.042, c.WOOD, sides=6, end_color=c.PALE_WOOD)
    r = b.rng
    for k in range(9):
        y = 1.42 + k * 0.11 + r.uniform(-0.025, 0.025)
        foot, reach = r.uniform(0.38, 0.52), r.uniform(1.3, 1.45)
        way = -foot / 1.07
        points = [(x + foot + 0.04, y, 0.02), (x + 0.07 + foot * 0.45 + r.uniform(-0.025, 0.025), y + r.uniform(-0.03, 0.03), 0.6), (x + 0.07 + way * (reach - 1.07), y + r.uniform(-0.05, 0.05), reach)]
        b.bar(points, [(0.03, 0.03), (0.028, 0.028), (0.02, 0.02)], c.PALE_WOOD if k % 3 == 1 else c.BARK, sides=5)


def _rack(b):
    """A rail with pegs for what is ready: here only cord, bast and a hide wait."""
    x = 2.45
    for y in (-0.35, 1.45):
        b.bar([(x, y, 0), (x + 0.02, y, 0.75), (x, y, 1.45)], [(0.065, 0.065), (0.055, 0.055), (0.05, 0.05)], c.BARK, sides=6)
    for z in (0.78, 1.32):
        b.rod((x - 0.03, -0.5, z), (x - 0.03, 1.6, z + 0.015), 0.042, c.WOOD, sides=6, end_color=c.PALE_WOOD)
    for y in (-0.15, 0.2, 0.55, 0.9, 1.25):
        b.rod((x - 0.03, y, 1.32), (x - 0.24, y, 1.38), 0.022, c.PALE_WOOD, sides=5)
    for y in (-0.15, 0.2):
        for size in (0.13, 0.105):
            b.bar([(x - 0.17 - (0.13 - size), y + math.cos(a) * size * 0.75, 1.36 - size + math.sin(a) * size) for a in (math.tau * k / 8 for k in range(8))], (0.017, 0.017), c.STRAW[1], sides=4, closed=True, up=(1, 0, 0))
    b.lathe(x - 0.18, 0.9, 0.9, [(0.03, 0), (0.1, 0.1), (0.055, 0.34), (0.025, 0.47)], c.STRAW[2], sides=6)
    hide = c.rgb("A9774F")
    b.sheet([[(x - 0.1, 0.42 + k * 0.22 + (0.04 if row else 0) * (k - 1), 1.36 - row * 0.34 - (0.06 if row == 2 and k == 1 else 0)) for k in range(3)] for row in range(3)], hide)
    props.basket(b, x - 0.1, 0.45, 0.02, 0.5, fill=FLINT[1], count=6)


def _boards_for_tools(b):
    """Rough planks keep the ready tools off the wet ground."""
    for x in (0.75, 2.6):
        b.rod((x, -2.36, 0.028), (x, -1.0, 0.028), 0.036, c.BARK, sides=6, end_color=c.PALE_WOOD)
    for n in range(4):
        y = -2.17 + n * 0.325
        b.box(1.67 + b.rng.uniform(-0.05, 0.05), y, 0.012, 2.3, 0.305, 0.052, c.WOOD, bevel=0.012)


def _back(b):
    """A pot of water for the cord, and green at the back."""
    props.pot(b, 0.95, 1.45, 0.02, 0.5, fill=c.WATER)
    # Long branches lean on a rail between the back posts.
    b.rod((X0 - 0.12, Y1, 1.0), (X1 + 0.12, Y1, 1.0), 0.04, c.WOOD, sides=6, end_color=c.PALE_WOOD)
    for k in range(4):
        x = -1.05 + k * 0.18
        b.rod((x, 1.5, 0.02), (x + 0.02 + k * 0.012, 1.99 + k * 0.006, 1.45 + k * 0.02), 0.03, c.PALE_WOOD if k == 2 else c.BARK, sides=5, end_color=c.PALE_WOOD)
    props.bush(b, 1.95, 2.15, 0, 0.62)
    props.bush(b, -1.45, 2.4, 0, 0.45)
