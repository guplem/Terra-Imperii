"""The quarry: a cut rock with steps, a crane, blocks on a sledge and a shed for the tools."""

import math

from kit import furniture, palette as c, props, roofs, stages

SHED = (-5.2, -2.2, -2.6, -0.3)
CRANE = (1.5, -0.35, 4.7)
CUTTERS = ((-1.2, 1.15, 0.02, 180), (1.6, 0.85, 0.02, 180))


def build(m):
    b = m.body
    _ground(b)
    _rock(b)
    _crane(b)
    _blocks(b)
    _shed(m)
    m.marker("Door", 0.2, -4.6, 0)
    m.work(*CUTTERS, (3.9, -2.6, 0.02, 90), (-0.6, -2.15, 0.02, 180), (-4.1, -1.55, 0.02))
    m.marker("Store", 1.7, -3.2, 0.02)
    # Another people digs small stones here. A Roman quarry gives blocks. No city uses both places.
    m.marker("StockStone_3x2x2", 0.2, -3.25, 0.02)
    m.marker("StockBlock_3x2x2", 0.2, -3.25, 0.02)
    m.marker("StockStonePick_1x1x4", -2.4, -3.3, 0.02)
    m.marker("SiteStone_2x1x2", -3.2, -5.3, 0)
    # The goods of iron.
    m.marker("StockMetalPick_1x1x4", -2.44, -3.72, 0.02)
    _site(m.stages)


def _site(parts):
    """The rock is there from the start. The shed and then the crane rise in front of it."""
    one, two, three = parts
    x0, x1, y0, y1 = SHED
    for part in parts:
        _ground(part)
        _rock(part, cut=part is three)
    stages.marked(one, -4.6, -3.2, 4.4, 1.0, earth=False)
    _posts(two)
    for y in (-2.0, -1.6):
        two.rod((-0.9, y, 0.12), (3.9, y + 0.3, 0.12), 0.1, c.WOOD, sides=6, end_color=c.PALE_WOOD)
    props.plank_pile(two, 3.6, -3.1, 0.02, length=2.2, rows=3, turn=80)
    _posts(three)
    _beams(three)
    _legs(three)
    for t in (0.1, 0.5, 0.9):
        three.beam((x0 - 0.2, y0 + (y1 - y0) * t, 2.3 + 0.55 * t), (x1 + 0.2, y0 + (y1 - y0) * t, 2.3 + 0.55 * t), 0.08, 0.08, c.PALE_WOOD)


def _ground(b):
    furniture.ground(b, [(-5.6, -3.6), (-1.0, -4.7), (4.2, -4.4), (5.9, -1.5), (5.8, 3.0), (3, 5.0), (-3, 5.0), (-5.9, 2.6), (-6.0, -1.0)], 0.02, color=c.ROCK[2], own=True)


def _rock(b, cut=True):
    """Benches of cut stone. The wild top of the hill has rough rocks and grass."""
    with b.seeded(6):
        tops = _benches(b)
    if cut:
        # A block that is half free: wooden wedges in a cut line.
        low, high, front, top = min(tops[1:-1], key=lambda t: abs((t[0] + t[1]) / 2 + 1))
        for k in range(5):
            b.box(low + (high - low) * (k + 0.7) / 5.4, front + 0.3, top - 0.03, 0.11, 0.1, 0.2, c.PALE_WOOD, bevel=0.0)


def _benches(b):
    r, tops = b.rng, []
    benches = ((-4.9, 1.75, 1.15, 0), (-4.4, 2.75, 1.05, 1.1), (-3.6, 3.7, 1.0, 2.1))
    for n, (x, front, tall, z) in enumerate(benches):
        right = (4.9, 4.4, 2.9)[n]
        while x < right:
            w = r.uniform(1.05, 1.75)
            back = 5.0
            inset = r.uniform(-0.12, 0.22) if r.random() < 0.75 else 0.6
            depth = back - front - inset
            high = tall * r.uniform(0.93, 1.06)
            b.box(x + w / 2, front + inset + depth / 2, z, w - 0.03, depth, high, c.ROCK, bevel=0.07, jitter=0.045)
            if n == 0:
                tops.append((x, x + w, front + inset, high))
            for k in range(3):
                # Lines of the chisel on the fresh face.
                b.box(x + w * (0.25 + 0.25 * k), front + inset - 0.012, z + tall * 0.2, 0.05, 0.05, tall * 0.55, c.ROCK[3], bevel=0.0)
            x += w
    for x, y, z, s in ((-4.7, 4.3, 0.9, 1.9), (4.6, 4.2, 0.8, 2.1), (3.5, 4.5, 2.0, 1.6), (-3.6, 4.6, 2.0, 1.7), (-1.5, 4.7, 3.0, 1.6), (1.4, 4.75, 3.0, 1.9), (5.3, 2.7, 0, 1.5), (-5.4, 2.6, 0, 1.4)):
        b.lump(x, y, z, (s, s * 0.85, s * 0.72), c.ROCK, sides=7, rough=0.2)
    for x, y, z, s in ((-2.6, 4.75, 3.1, 0.7), (0.3, 4.7, 3.1, 0.8), (4.2, 3.6, 2.15, 0.6), (-4.7, 3.4, 2.1, 0.6), (5.6, 3.6, 0, 0.8), (-5.8, 3.4, 0, 0.8)):
        props.bush(b, x, y, z, s)
    return tops


def _legs(b):
    top = CRANE
    for x in (0.35, 2.65):
        b.beam((x, 0.75, 0), (top[0] + (x - 1.5) * 0.12, top[1], top[2]), 0.19, 0.19, c.WOOD, bevel=0.03, up=(1, 0, 0))
        b.box(x, 0.75, 0, 0.5, 0.5, 0.16, c.STONE, bevel=0.03)
    for t in (0.3, 0.62):
        half = 1.15 * (1 - t) + 0.14 * t
        y, z = 0.75 + (top[1] - 0.75) * t, top[2] * t
        b.beam((1.5 - half - 0.12, y, z), (1.5 + half + 0.12, y, z), 0.12, 0.13, c.WOOD)
    b.beam((1.12, top[1], top[2]), (1.88, top[1], top[2]), 0.2, 0.2, c.DARK_WOOD, bevel=0.03)


def _crane(b):
    """Two long legs, a rope with a block, and a wheel to pull it."""
    _legs(b)
    top = CRANE
    b.beam((1.5, top[1] + 0.05, top[2]), (1.55, 3.4, 3.1), 0.035, 0.035, c.LINEN, ends=False)
    b.rod((1.38, top[1] - 0.12, 4.42), (1.62, top[1] - 0.12, 4.42), 0.15, c.PALE_WOOD, sides=8)
    for x in (-0.03, 0.05):
        b.beam((1.5 + x, top[1] - 0.2, 2.0), (1.5 + x, top[1] - 0.2, 4.4), 0.028, 0.028, c.LINEN, up=(0, 1, 0), ends=False)
    with b.placed(1.5, top[1] - 0.2, 1.12, turn=14):
        b.box(0, 0, 0, 0.95, 0.68, 0.62, c.BLOCK, bevel=0.045)
        b.face([(-0.43, 0.3, 0), (0.43, 0.3, 0), (0.43, -0.3, 0), (-0.43, -0.3, 0)], c.STONE[2])
        for x in (-0.25, 0.25):
            b.box(x, 0, -0.012, 0.05, 0.71, 0.65, c.LINEN, bevel=0.0, bottom=True)
        for side in (-1, 1):
            b.beam((side * 0.25, 0, 0.63), (0, 0, 0.95), 0.035, 0.035, c.LINEN)
    # The wheel of the winch stands beside the legs.
    with b.placed(3.35, 0.45, 1.0):
        rim = 0.92
        for side in (-0.2, 0.2):
            b.bar([(side, *_spoke(k, rim)) for k in range(12)], (0.08, 0.09), c.WOOD, closed=True, up=(1, 0, 0))
            for k in range(0, 12, 3):
                b.beam((side, 0, 0), (side, *_spoke(k, rim)), 0.06, 0.06, c.WOOD, up=(1, 0, 0), ends=False)
        for k in range(12):
            b.beam((-0.22, *_spoke(k, rim - 0.04)), (0.22, *_spoke(k, rim - 0.04)), 0.09, 0.05, c.PALE_WOOD)
        b.rod((-0.95, 0, 0), (0.45, 0, 0), 0.09, c.DARK_WOOD, sides=6)
        b.rod((-0.85, 0, 0), (-0.45, 0, 0), 0.14, c.LINEN, sides=8)
        for side in (-0.38, 0.38):
            b.beam((side, -0.6, -1.0), (side, 0, 0.12), 0.1, 0.1, c.WOOD, up=(1, 0, 0))
            b.beam((side, 0.6, -1.0), (side, 0, 0.12), 0.1, 0.1, c.WOOD, up=(1, 0, 0))


def _spoke(k, size):
    return (math.cos(k * math.tau / 12) * size, math.sin(k * math.tau / 12) * size)


def _blocks(b):
    # The sledge on rollers.
    with b.placed(3.0, -2.6, 0.02, turn=12):
        for k in range(4):
            b.rod((-0.62, -0.95 + k * 0.62, 0.09), (0.62, -0.95 + k * 0.62, 0.09), 0.09, c.PALE_WOOD, sides=7)
        for x in (-0.42, 0.42):
            b.beam((x, -1.35, 0.27), (x, 1.2, 0.27), 0.14, 0.17, c.WOOD, bevel=0.03)
        for y in (-0.8, 0, 0.8):
            b.box(0, y, 0.35, 1.05, 0.16, 0.07, c.WOOD, bevel=0.0)
        b.box(0, 0.05, 0.42, 0.86, 1.5, 0.72, c.BLOCK, bevel=0.05)
        b.beam((-0.42, -1.3, 0.3), (0, -2.0, 0.12), 0.035, 0.035, c.LINEN)
        b.beam((0.42, -1.3, 0.3), (0, -2.0, 0.12), 0.035, 0.035, c.LINEN)
    # The front stays free: the game puts the real blocks there.
    with b.placed(4.7, 0.5, 0.02, turn=80):
        b.box(0, 0, 0, 1.05, 0.75, 0.61, c.BLOCK, bevel=0.045, jitter=0.012)
    r = b.rng
    for _ in range(16):
        s = r.uniform(0.14, 0.42)
        x, y = r.uniform(-4.4, 4.6), r.uniform(0.7, 1.7)
        # The people who cut the rock keep the ground at their feet free.
        if min(math.dist((x, y), place[:2]) for place in CUTTERS) > 0.8:
            b.lump(x, y, 0, (s, s, s * 0.7), c.ROCK, sides=5)


def _posts(b):
    x0, x1, y0, y1 = SHED
    for x in (x0, x1):
        furniture.post(b, x, y0, 0, 2.15, 0.16)
        furniture.post(b, x, y1, 0, 2.7, 0.16)


def _beams(b):
    x0, x1, y0, y1 = SHED
    for y, z in ((y0, 2.16), (y1, 2.7)):
        b.beam((x0 - 0.2, y, z), (x1 + 0.2, y, z), 0.14, 0.15, c.WOOD, bevel=0.03)


def _shed(m, mason=True):
    x0, x1, y0, y1 = SHED
    b, i = m.body, m.interior
    _posts(b)
    _beams(b)
    for k in range(9):
        b.box(x0 + (x1 - x0) * (k + 0.5) / 9, y1 + 0.1, 0.05, (x1 - x0) / 9 - 0.025, 0.06, 2.4 + b.rng.uniform(-0.12, 0.1), c.WOOD, bevel=0.0)
    roofs.board_roof(m.roof, x0, y0, x1, y1, 2.26, 0.55, eave=0.5, side=0.3, board=0.36, color=c.PALE_WOOD)
    furniture.table(b, -4.2, -0.85, 0.02, 1.7, 0.65, 0.85)
    for k in range(4):
        i.box(-4.8 + k * 0.28, -0.85, 0.87, 0.05, 0.3, 0.04, c.IRON, bevel=0.0)
    for k, kind in enumerate(("pick", "pick", "hammer", "shovel")):
        props.tool(i, -3.05 + k * 0.28, -0.55, 0.02, kind, tilt=8, length=1.3)
    if mason:
        _mason(b, i)
    props.basket(i, -4.85, -1.9, 0.02, 0.6, fill=c.ROCK)
    props.amphora(i, -4.9, -1.35, 0.02, 0.75)


def _mason(b, i):
    # A mason cuts a column drum.
    b.lathe(-3.0, -1.85, 0.02, [(0.42, 0), (0.42, 0.62), (0.38, 0.66)], c.BLOCK[0], sides=12)
    i.box(-2.95, -1.9, 0.69, 0.3, 0.1, 0.09, c.WOOD, bevel=0.02)
    furniture.stool(i, -2.6, -1.25, 0.02)
