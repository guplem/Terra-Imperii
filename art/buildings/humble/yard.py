"""The yard: open ground with a low fence for logs, stones, clay, blocks and bricks. Only the straw has a roof, because rain spoils it."""

import math

from kit import furniture, palette as c, stages

from shared import palette as p, sticks, straw, yard

X, FRONT, BACK = 5.5, -4.35, 4.6  # the fence
GATE = 1.45  # half of the opening at the front
STRAW = (4.05, 0.55)  # the middle of the small roof
H = 1.98
LIFT = (-2.35, -1.55)  # three poles with a rope lift a block


def build(m):
    b = m.body
    _ground(b)
    _fence(b)
    _posts(b)
    with m.roof.placed(*STRAW, 0, turn=90):
        roof = _roof(m.roof)
        roof.draw()
        roof.ropes((50, 130, 230, 310))
    _lift(b)
    _things(b, m.interior)
    m.marker("Door", 0.0, -5.6, 0)
    m.work((0.35, -1.6, 0.02, 180), (0.6, 0.6, 0.02, 180))
    m.marker("Store", 0.2, 0.2, 0.02)
    m.marker("Corner1", -6, -5, 0)
    m.marker("Corner2", 6, 5, 0)
    m.marker("StockWood_7x1x8_posts_apart120_blocks3", -4.25, 3.1, 0)
    m.marker("StockStone_5x3x2_each7_staggered", 3.25, 3.4, 0)
    m.marker("StockBlock_4x4x5_blocks2", -4.45, -2.85, 0, 90)
    m.marker("StockStraw_2x3x5_each5", *STRAW, 0.13, 90)
    m.marker("StockBricks_3x2x5_each5", -4.5, 0.95, 0)
    m.marker("StockClay_4x2x2_each10", 3.65, -2.75, 0)
    m.marker("SiteWood_3x1x2", 2.9, -6.0, 0)
    # The goods of iron.
    m.marker("StockOre_1x1x2_each75", 2.85, 2.00, 0.00, 90)
    m.marker("StockCharcoal_1x1x2_each75", 2.10, 2.00, 0.00, 90)
    m.marker("StockMetal_1x1x1_each150", 3.45, 2.30, 0.00)
    _site(m.stages)


def _site(parts):
    """The marks and the holes, then the posts of the fence, then its rails and the poles of the small roof."""
    one, two, three = parts
    stages.marked(one, -X, FRONT, X, BACK, pile=False, earth=False)
    for x, y in _stakes():
        yard.hole(one, x, y, 0.18)
    for x, y in _corners():
        yard.hole(one, x, y)
    for part in (two, three):
        _ground(part)
        _posts(part, beams=part is three)
        _fence(part, rails=part is three)
    straw.bundle(two, 0.4, 1.2, 0.02, 0.8)
    straw.bundle(two, -0.1, 0.9, 0.02, 0.8, turn=50)
    with three.placed(*STRAW, 0, turn=90):
        _roof(three).poles(three, count=8)


def _roof(part):
    return straw.Roof(part, 1.32, 0.78, H + 0.08, 0.85, eave=0.36, ridge=0.5, points=34, layers=3, power=0.5, sag=0.06)


def _ground(b):
    line = [(-5.6, -4.3), (-2.0, -4.55), (0.0, -4.95), (2.0, -4.55), (5.6, -4.3), (5.8, 0.0), (5.6, 4.6), (0.0, 4.8), (-5.6, 4.6), (-5.8, 0.0)]
    furniture.ground(b, [tuple(q) for q in furniture._soft(line)], 0.02, soft=0, floor=False)
    keep = [(0, -3.4, 1.7), (0.3, -0.6, 1.7), (-4.3, 3.1, 1.9), (-1.6, 3.1, 1.9), (0.0, 3.1, 1.9), (3.2, 3.4, 2.2), (-4.4, -1.8, 2.5), (-4.5, 0.95, 1.2), (*STRAW, 1.7), (3.6, -2.7, 1.8), (*LIFT, 1.2)]
    yard.field_stones(b, line, 6, keep=keep)


def _stakes():
    """The posts of the fence, all around but not in the gate."""
    front = [(side * x, FRONT) for side in (-1, 1) for x in (GATE, 3.45)]
    sides = [(side * X, FRONT + (BACK - FRONT) * k / 4) for side in (-1, 1) for k in range(5)]
    return [*front, *sides, *((-X + 2 * X * k / 5, BACK) for k in range(1, 5))]


def _fence(b, rails=True):
    """Two bent rails between short posts. A person looks over it, and a sheep stays outside."""
    r = b.rng
    for x, y in _stakes():
        wide = abs(x) == GATE
        sticks.branch(b, (x, y, -0.05), (x + r.uniform(-0.03, 0.03), y, (1.42 if wide else 1.05) + r.uniform(-0.05, 0.06)), 0.085 if wide else 0.062, bend=0.012, sides=7)
        if wide:
            sticks.stones(b, [(x + 0.17, y + 0.05), (x - 0.14, y - 0.12), (x - 0.02, y + 0.19)], 0.24)
    if not rails:
        return
    runs = [[(-GATE, FRONT), (-3.45, FRONT), (-X, FRONT)], [(GATE, FRONT), (3.45, FRONT), (X, FRONT)]]
    runs += [[(side * X, FRONT + (BACK - FRONT) * k / 4) for k in range(5)] for side in (-1, 1)]
    runs.append([(-X + 2 * X * k / 5, BACK) for k in range(6)])
    for n, run in enumerate(runs):
        for (ax, ay), (ex, ey) in zip(run, run[1:]):
            along = (ex - ax, ey - ay)
            long = math.hypot(*along)
            ux, uy = along[0] / long, along[1] / long
            for z in (0.42, 0.84):
                off = 0.075 if n in (0, 1) else -0.075
                sticks.branch(b, (ax - ux * 0.16, ay - uy * 0.16 + off * abs(ux), z + r.uniform(-0.05, 0.05)), (ex + ux * 0.16, ey + uy * 0.16 + off * abs(ux), z + r.uniform(-0.05, 0.05)), 0.042, c.WOOD, bend=0.014, sides=6)


def _corners():
    return [(STRAW[0] + dx, STRAW[1] + dy) for dx in (-0.78, 0.78) for dy in (-1.32, 1.32)]


def _posts(b, beams=True):
    """Four forked posts carry the straw roof. A raft of branches keeps what lies below it off the ground."""
    x, y = STRAW
    for px, py in _corners():
        sticks.fork(b, px, py, H - 0.05, 0.065, turn=0, bend=0.012)
    if not beams:
        return
    for dx in (-0.78, 0.78):
        sticks.branch(b, (x + dx, y - 1.6, H), (x + dx, y + 1.6, H + 0.02), 0.05, bend=0.008, sides=6)
    for k in range(9):
        b.rod((x - 0.62, y - 1.14 + k * 0.285, 0.065), (x + 0.62, y - 1.14 + k * 0.285, 0.065), 0.055, c.BARK, sides=6, end_color=c.PALE_WOOD)


def _lift(b):
    """Three long poles, tied at the top. A rope hangs down with a loop for a heavy stone."""
    x, y = LIFT
    top = 3.35
    for k in range(3):
        a = math.tau * k / 3 + 0.5
        sticks.branch(b, (x + math.cos(a) * 1.0, y + math.sin(a) * 1.0, -0.04), (x - math.cos(a) * 0.12, y - math.sin(a) * 0.12, top + 0.25), 0.07, c.PALE_WOOD if k else c.WOOD, bend=0.012, sides=7)
    sticks.tie(b, (x, y, top - 0.05), (0, 0, 1), 0.14, turns=4)
    b.rod((x, y, 1.25), (x, y, top - 0.1), 0.02, p.ROPE, sides=5)
    b.bar([(x + math.sin(a) * 0.12, y, 1.14 + math.cos(a) * 0.12) for a in (math.tau * k / 9 for k in range(9))], 0.024, p.ROPE, sides=5, closed=True)


def _things(b, i):
    # Who brings a log cuts its branches off here. A bed of two poles and wicker carries what is too heavy for one person.
    yard.block(b, 1.75, -0.65, 0.44, 0.24)
    yard.axe(b, 1.77, -0.65, 0.4)
    for side in (-0.22, 0.22):
        sticks.branch(b, (-0.95, 1.35 + side, 0.09), (1.15, 1.38 + side, 0.09), 0.035, c.PALE_WOOD, bend=0.008, sides=6)
    for k in range(7):
        b.rod((-0.42 + k * 0.17, 1.12, 0.14), (-0.42 + k * 0.17, 1.62, 0.14), 0.026, c.STRAW, sides=5)
    r = b.rng
    for _ in range(9):
        with b.placed(1.75 + r.uniform(-0.6, 0.6), -0.65 + r.uniform(-0.55, 0.55), 0.022, turn=r.uniform(0, 180)):
            b.box(0, 0, 0, 0.13, 0.05, 0.02, c.PALE_WOOD, bevel=0.0)
    yard.basket(i, 1.95, -3.65, 0.02, 0.52)
    yard.basket(i, 2.0, -3.1, 0.02, 0.44)
