"""The clearing where a hamlet trains: trodden earth, a post, a man of straw, a rack for the spears, and a log to cut new ones."""

import math

from kit import furniture, palette as c, stages

from shared import palette as p, sticks, straw, yard

POST, MAN = (-2.0, 0.45), (2.0, 0.45)  # the two targets
AWAY = 1.85  # from a target to who strikes it with a spear
RACK = (-1.75, 2.75)  # the spears lie there, below the small roof
BENCH, TOP = (1.75, 2.85), 0.82  # the split log for the work with the wood
H = 2.1  # the beams of the roof


def build(m):
    b = m.body
    _ground(b)
    _post(b)
    _man(b)
    _rack(b)
    _frame(b)
    with m.roof.placed(*RACK, 0):
        _roof(m.roof).draw()
    _bench(b)
    _things(b, m.interior)
    m.marker("Door", 0, -4.7, 0)
    # First who practices, then who cuts the wood.
    m.work(*((x, y - AWAY, 0.02, 180) for x, y in (POST, MAN)), *((BENCH[0] + side * 0.5, BENCH[1] - 0.62, 0.02, 180) for side in (-1, 1)))
    m.marker("Store", RACK[0] + 0.2, RACK[1] - 1.05, 0.02)
    m.marker("Corner1", -4, -4, 0)
    m.marker("Corner2", 4, 4, 0)
    m.marker("StockHardenedSpear_1x4x1", *RACK, 0.785)
    m.marker("StockWood_2x1x2", 3.35, 2.3, 0, 90)
    m.marker("SiteWood_3x1x2", -2.0, -4.9, 0)
    m.marker("SiteStraw_2x1x1", 1.9, -4.9, 0)
    _site(m.stages)


def _site(parts):
    """The holes, then the posts, then all but the straw."""
    one, two, three = parts
    stages.marked(one, -2.9, -2.4, 2.9, 3.2, pile=False, earth=False)
    for x, y in (POST, MAN, *_corners()):
        yard.hole(one, x, y)
    one.rod((-0.9, -0.9, 0.13), (1.2, -0.6, 0.13), 0.13, c.BARK, sides=8, end_color=c.PALE_WOOD)
    for part in (two, three):
        _ground(part)
        _frame(part, beams=part is three)
        _post(part, wraps=False)
        _bones(part)
    straw.bundle(two, 0.2, 1.6, 0.02, 0.8)
    straw.bundle(two, -0.25, 1.25, 0.02, 0.8, turn=50)
    straw.bundle(three, 0.2, 1.6, 0.02, 0.8)
    _bench(three)
    _rack(three)


def _ground(b):
    line = [(-3.3, -2.5), (-1.6, -3.3), (0.2, -3.75), (1.9, -3.2), (3.4, -2.4), (3.65, -0.4), (3.6, 2.0), (3.1, 3.55), (0.4, 3.7), (-2.9, 3.6), (-3.65, 1.8), (-3.6, -0.6)]
    furniture.ground(b, [tuple(q) for q in furniture._soft(line)], 0.02, soft=0, floor=False)
    # Where many feet stood, no stone is left.
    keep = [(0, -3.2, 1.2), (*RACK, 1.6), (*BENCH, 1.6), (3.35, 2.3, 1.3), *((x, y - 0.8, 1.7) for x, y in (POST, MAN))]
    yard.field_stones(b, line, 7, keep=keep)


def _post(b, wraps=True):
    """A thick branch in the ground. Straw and rope protect it, and the blows left their marks on the bark."""
    x, y = POST
    sticks.fork(b, x, y, 1.72, 0.125, turn=20, bend=0.012)
    sticks.stones(b, [(x + 0.24, y - 0.08), (x - 0.2, y + 0.17), (x - 0.05, y + 0.27), (x - 0.24, y - 0.12, 0.2), (x + 0.16, y + 0.2, 0.22)], 0.3)
    if not wraps:
        return
    b.lathe(x, y, 0.78, [(0.13, 0), (0.215, 0.05), (0.235, 0.28), (0.21, 0.5), (0.13, 0.56)], p.OLD, sides=11, wobble=0.05, smooth=False)
    for z in (0.92, 1.2):
        sticks.tie(b, (x, y, z), (0, 0, 1), 0.238, turns=2)
    for dx, z in ((-0.05, 0.6), (0.06, 1.46)):
        b.beam((x + dx - 0.06, y - 0.118, z), (x + dx + 0.06, y - 0.116, z + 0.05), 0.02, 0.035, c.PALE_WOOD)
    b.lump(x + 0.1, y - 0.42, 0.015, (0.42, 0.3, 0.06), p.OLD, sides=7, small=True)


def _bones(b):
    """The pole of the man of straw, with a branch for the arms."""
    x, y = MAN
    sticks.branch(b, (x, y, -0.05), (x, y, 1.72), 0.07, bend=0.01, sides=7)
    sticks.branch(b, (x - 0.62, y, 1.27), (x + 0.6, y, 1.33), 0.04, bend=0.015, sides=6)
    sticks.stones(b, [(x + 0.2, y - 0.1), (x - 0.17, y + 0.14), (x + 0.06, y + 0.22, 0.22)], 0.27)


def _man(b):
    """Bundles of straw on two branches: a belly, two arms and a head. He is a little crooked."""
    x, y = MAN
    _bones(b)
    with b.placed(x, y, 0, roll=2.5):
        # The straw hangs out below the belt like a skirt.
        b.lathe(0, 0, 0.52, [(0.27, 0), (0.24, 0.12), (0.165, 0.33), (0.215, 0.52), (0.245, 0.74), (0.19, 0.9), (0.08, 0.95)], p.NEW, sides=12, wobble=0.07, smooth=False)
        sticks.tie(b, (0, 0, 0.86), (0, 0, 1), 0.178, turns=3)
        b.lathe(0, 0, 1.5, [(0.07, 0), (0.135, 0.06), (0.15, 0.17), (0.12, 0.28), (0.05, 0.34)], p.NEW, sides=10, wobble=0.05, smooth=False)
        sticks.tie(b, (0, 0, 1.5), (0, 0, 1), 0.085, turns=2)
        # A strip of hide shows where the heart is.
        b.bar([(-0.2, -0.13, 1.33), (-0.05, -0.245, 1.17), (0.12, -0.225, 1.0), (0.185, -0.09, 0.9)], (0.02, 0.075), p.HIDE[0], up=(0, -1, 0))
        for side in (-1, 1):
            arm = [(side * 0.17, 0, 1.3), (side * 0.36, 0, 1.31), (side * 0.52, 0, 1.31 + side * 0.012), (side * 0.66, 0, 1.31 + side * 0.012)]
            b.bar(arm, [0.085, 0.09, 0.075, 0.115], p.NEW[1], sides=8)
            sticks.tie(b, (side * 0.53, 0, 1.31 + side * 0.012), (1, 0, 0), 0.084, turns=2)
    b.lump(x - 0.15, y - 0.4, 0.015, (0.5, 0.32, 0.07), p.NEW, sides=7, small=True)


def _corners():
    return [(RACK[0] + dx, RACK[1] + dy) for dx in (-1.2, 1.2) for dy in (-0.55, 0.6)]


def _frame(b, beams=True):
    for x, y in _corners():
        sticks.fork(b, x, y, H - 0.05, 0.068, turn=90, bend=0.015)
    if beams:
        for y in (RACK[1] - 0.55, RACK[1] + 0.6):
            sticks.branch(b, (RACK[0] - 1.4, y, H), (RACK[0] + 1.4, y, H + 0.02), 0.052, bend=0.01, sides=6)


def _roof(part):
    return straw.Roof(part, 1.32, 0.72, H + 0.1, 0.72, eave=0.32, ridge=0.42, points=32, layers=3, power=0.6, sag=0.05)


def _rack(b):
    """The spears lie over two rails, away from the wet grass, so everybody sees how many there are."""
    x, y = RACK
    for side in (-0.62, 0.62):
        for dy in (-0.24, 0.24):
            sticks.branch(b, (x + side + dy * 0.2, y + dy * 1.25, -0.03), (x + side, y + dy, 0.72), 0.042, bend=0.015, sides=6, parts=2)
        b.rod((x + side, y - 0.36, 0.735), (x + side, y + 0.36, 0.735), 0.045, c.BARK, sides=7, end_color=c.PALE_WOOD)
        sticks.tie(b, (x + side, y - 0.24, 0.735), (0, 1, 0), 0.052, turns=2)


def _bench(b):
    """A split log with its flat side up."""
    x, y = BENCH
    for side in (-0.75, 0.75):
        for dy in (-1, 1):
            sticks.branch(b, (x + side * 1.08, y + dy * 0.27, -0.03), (x + side, y + dy * 0.1, TOP - 0.12), 0.05, bend=0.01, sides=6, parts=2)
    ring = [(math.cos(a) * 0.23, math.sin(a) * 0.2) for a in (math.radians(180 + 180 * k / 6) for k in range(7))]
    b.loft([[(end, y + u, TOP + w) for u, w in ring] for end in (x - 1.05, x + 1.05)], lambda _, side: c.PALE_WOOD[1] if side == 6 else c.BARK[side % len(c.BARK)], smooth=False, bottom=True)


def _things(b, i):
    # A pole of now on the log, with a dark point, a stone blade, and the chips below.
    x, y = BENCH
    b.rod((x - 0.8, y + 0.07, TOP + 0.02), (x + 0.6, y + 0.1, TOP + 0.02), 0.018, c.PALE_WOOD, sides=6)
    b.rod((x + 0.6, y + 0.1, TOP + 0.02), (x + 0.82, y + 0.104, TOP + 0.02), 0.017, c.SOOT, sides=6)
    b.lump(x - 0.15, y - 0.1, TOP, (0.17, 0.09, 0.05), p.FLINT, sides=6, small=True)
    r = b.rng
    for _ in range(12):
        with b.placed(x + r.uniform(-1.0, 1.0), y + r.uniform(-0.5, 0.35), 0.022, turn=r.uniform(0, 180)):
            b.box(0, 0, 0, 0.13, 0.05, 0.02, c.PALE_WOOD, bevel=0.0)
    # The old ashes in which the points became hard.
    fx, fy = 0.15, 2.35
    for k in range(7):
        a = math.tau * k / 7 + 0.2
        size = r.uniform(0.15, 0.21)
        b.lump(fx + math.cos(a) * 0.33, fy + math.sin(a) * 0.33, 0.0, (size, size * 0.85, size * 0.65), p.FIELD_STONE, sides=6, small=True)
    b.lump(fx, fy, 0.012, (0.48, 0.46, 0.07), c.SOOT, sides=8, small=True)
    i.lathe(RACK[0] + 1.2, RACK[1] - 0.68, 1.3, [(0.05, 0), (0.12, 0.08), (0.1, 0.22), (0.04, 0.3)], p.HIDE, sides=7)
