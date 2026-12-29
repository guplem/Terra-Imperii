"""A yard where citizens learn to fight: posts to hit, wooden swords, heavy shields, and water in the shade."""

import math

from kit import furniture, palette as c, props, roofs, stages

X, Y = 6.4, 5.4  # half of the yard
SHED = (-5.2, 2.55, 1.6, 4.85)  # the roof at the back
POSTS = [(-4.5, -2.7), (-4.5, 0.1), (4.7, 0.7), (4.7, -2.2)]
ARM = (3.6, 3.5)  # the post with the arm that turns
RING = (0.0, -1.45, 2.05)  # where two people fight
HORSE = (-2.75, 1.6)  # the wooden horse
BENCH = (-3.55, -4.37)  # the table where people make spears, shields and slings
OLD_SPEARS = (2.88, 4.6)  # the simple spears that came from a clearing
GATE = 1.35
SAND = c.rgb("D9BD8A")


def build(m):
    b = m.body
    _ground(b)
    _fence(b)
    _gate(b)
    for n, (x, y) in enumerate(POSTS):
        _post(b, x, y, n)
    _turning_arm(b)
    _ring(b)
    _horse(b)
    _target(b)
    _workbench(b)
    for side in (-0.6, 0.6):  # two poles keep the simple spears off the ground
        b.rod((OLD_SPEARS[0] + side, OLD_SPEARS[1] - 0.45, 0.045), (OLD_SPEARS[0] + side, OLD_SPEARS[1] + 0.45, 0.045), 0.04, c.WOOD, sides=6, end_color=c.PALE_WOOD[1])
    for x, y, size in ((-5.95, -1.3, 0.6), (5.9, 4.85, 0.75), (5.2, 5.0, 0.5)):
        props.bush(b, x, y, 0, size)
    _shed(m)
    _under_the_roof(m.interior)
    m.marker("Door", 0, -Y - 1.4, 0)
    # A fighter stands before each post, to the middle of the yard.
    m.work(
        (0.0, 1.35, 0.03, 0),  # the trainer looks over the ring to the gate
        (-3.55, -2.7, 0.03, -90), (-3.55, 0.1, 0.03, -90), (3.75, 0.7, 0.03, 90), (3.75, -2.2, 0.03, 90),
        (2.45, 2.95, 0.03, 166),
        (-0.8, -1.45, 0.03, 90), (0.8, -1.45, 0.03, -90),
        (HORSE[0], HORSE[1] - 0.85, 0.03, 180), (1.9, -4.45, 0.03, 90),
        *((x, BENCH[1] + 0.62, 0.03, 0) for x in (-4.7, -3.95, -3.2, -2.45)),  # who makes the arms
    )  # fmt: skip
    m.marker("Store", 0.1, 2.15, 0.03)
    for n, side in enumerate((-1, 1), 1):
        m.marker(f"Banner{n}", side * (GATE + 0.05), -Y - 0.28, 2.6)
    m.marker("StockSpear_1x6x1_blocks2", -4.0, 3.35, 0.05)  # a shaft rolls away from the top of another one, so they lie side by side
    m.marker("StockHardenedSpear_1x4x2", *OLD_SPEARS, 0.09)
    m.marker("StockShield_1x1x12", -0.4, 3.12, 0.05)
    m.marker("StockSword_1x1x12", 0.5, 2.95, 0.05)
    m.marker("StockSling_1x1x12", 0.35, 3.4, 0.05)
    m.marker("StockWood_1x2x2", BENCH[0] - 0.45, -5.0, 0.03)
    m.marker("StockWool_2x1x2", BENCH[0] + 1.2, -5.0, 0.03)
    _site(m.stages)


# --- the yard ----------------------------------------------------------------------------------------


def _ground(b):
    b.yard([(-X, -Y, 0), (X, -Y, 0), (X, Y, 0), (-X, Y, 0)])
    furniture.ground(b, [(-1.3, -Y - 1.0), (1.3, -Y - 1.0), (1.45, -Y + 0.3), (-1.45, -Y + 0.3)], 0.028, color=SAND, rings=2, soft=0, floor=False)


def _fence(b):
    """Upright boards of uneven height, held by two rails. It is low, so the street can watch."""
    corners = [(-X, -Y), (X, -Y), (X, Y), (-X, Y)]
    for n, (a, e) in enumerate(zip(corners, corners[1:] + corners[:1])):
        length = math.dist(a, e)
        spans = [(0.0, X - GATE), (X + GATE, length)] if n == 0 else [(0.0, length)]
        with b.along(a, e):
            for low, high in spans:
                count = round((high - low) / 0.36)
                for k in range(count):
                    u = low + (high - low) * (k + 0.5) / count
                    b.box(u, 0, 0, 0.29, 0.07, b.rng.uniform(1.0, 1.2), c.WOOD, bevel=0.0, taper=0.82)
                for z in (0.32, 0.8):
                    b.box((low + high) / 2, 0.07, z, high - low, 0.07, 0.11, c.DARK_WOOD, bevel=0.0, bottom=True)
                strong = max(1, round((high - low) / 3.2))
                for k in range(strong + 1):
                    if n == 0 or 0 < k:
                        b.box(low + (high - low) * k / strong, 0.03, 0, 0.2, 0.2, 1.36, c.DARK_WOOD, bevel=0.03, taper=0.85)


def _gate(b):
    """Two strong posts carry a beam with a large shield and two crossed swords."""
    y = -Y
    for side in (-1, 1):
        x = side * (GATE + 0.05)
        b.box(x, y, 0, 0.56, 0.56, 0.4, c.STONE, bevel=0.05)
        b.box(x, y, 0.38, 0.32, 0.32, 2.75, c.DARK_WOOD, bevel=0.03)
        b.beam((x, y, 2.35), (x - side * 0.6, y, 2.93), 0.14, 0.14, c.WOOD)
    b.box(0, y, 2.92, GATE * 2 + 1.1, 0.36, 0.28, c.WOOD, bevel=0.04, bottom=True)
    for side in (-1, 1):
        with b.placed(0, y - 0.24, 3.42, roll=side * 52):
            _sword(b, 0, 0, -0.75, 1.55, blade=c.IRON)
    with b.placed(0, y - 0.32, 2.9):
        shield(b, c.RED, 1.05)


def _sword(part, x, y, z, length, blade=c.PALE_WOOD[1]):
    """A short sword that points up from its handle at z."""
    k = length / 0.85
    part.box(x, y, z, 0.05 * k, 0.05 * k, 0.17 * k, c.DARK_WOOD, bevel=0.0, bottom=True)
    part.box(x, y, z + 0.16 * k, 0.2 * k, 0.07 * k, 0.045 * k, c.WOOD, bevel=0.0, bottom=True)
    part.box(x, y, z + 0.2 * k, 0.085 * k, 0.03 * k, 0.5 * k, blade, bevel=0.0, bottom=True)
    part.box(x, y, z + 0.7 * k, 0.085 * k, 0.03 * k, 0.15 * k, blade, bevel=0.0, taper=0.15)


def shield(part, tone, size=1.0, trim=c.YELLOW):
    """The long, bent shield of the legion, 1.05 m high. It stands on z = 0, and its front looks to -y."""
    with part.placed(scale=size):
        count, wide, tall, thick = 6, 0.33, 1.05, 0.045
        front = [(math.sin(a) * wide * 1.12, -math.cos(a) * 0.3 + 0.18) for a in (math.radians(-62 + 124 * k / count) for k in range(count + 1))]
        back = [(x * 0.96, y + thick) for x, y in front]
        edge = front + back[::-1]
        part.loft([[(x, y, z) for x, y in edge] for z in (0, 0.07, tall - 0.07, tall)], lambda r, _: trim if r in (0, 2) else tone, smooth=False, top=False, bottom=False)
        for z, flip in ((0, -1), (tall, 1)):
            for k in range(count):
                part.face([(*front[k], z), (*front[k + 1], z), (*back[k + 1], z), (*back[k], z)][::flip], trim)
        with part.placed(0, -0.1, tall / 2, tilt=90):
            part.lathe(0, 0, 0, [(0.13, 0), (0.12, 0.05), (0.05, 0.1)], c.BRONZE, sides=8)
        for z in (0.2, 0.72):
            part.box(0, -0.125, z, 0.045, 0.02, 0.15, trim, bevel=0.0, bottom=True)
        for side in (-1, 1):
            part.beam((side * 0.13, -0.105, 0.53), (side * 0.23, -0.055, 0.53), 0.05, 0.025, trim, up=(0, -1, 0))


def _post(b, x, y, n):
    """The post of the recruits. Ropes and straw protect it, and its marks show the head and the belly."""
    way = -1 if x > 0 else 1  # the fighter stands on this side
    b.lump(x, y, 0, (0.95, 0.9, 0.2), c.STONE, sides=8, rough=0.12)
    b.rod((x, y, 0), (x, y, 1.82), 0.14, c.WOOD, sides=8, end_color=c.PALE_WOOD[1])
    b.lathe(x, y, 0.72, [(0.15, 0), (0.24, 0.05), (0.25, 0.5), (0.15, 0.56)], c.STRAW, sides=9, wobble=0.04, smooth=False)
    for z in (0.82, 1.12):
        b.lathe(x, y, z, [(0.25, 0), (0.272, 0.01), (0.272, 0.05), (0.25, 0.06)], c.DARK_WOOD, sides=9, top=False)
    if n % 2 == 0:
        # An arm and an old shield, so the fighter learns to look for the free place.
        b.beam((x, y - 0.55, 1.36), (x, y + 0.55, 1.36), 0.09, 0.09, c.DARK_WOOD)
        b.beam((x, y, 1.05), (x + way * 0.36, y + 0.42 * way, 1.05), 0.06, 0.06, c.DARK_WOOD)
        with b.placed(x + way * 0.3, y + 0.42 * way, 0.62, turn=90 * way):
            shield(b, (c.TEAL, c.BLUE)[n // 2], 0.78)
    b.lathe(x, y, 1.5, [(0.145, 0), (0.17, 0.01), (0.17, 0.16), (0.145, 0.17)], c.RED, sides=8, top=False)
    b.lump(x + way * 0.42, y - 0.4, 0.02, (0.35, 0.28, 0.06), c.STRAW, sides=6, small=True)


def _turning_arm(b):
    """Who hits the shield too slowly gets the sack in the back."""
    x, y = ARM
    b.lump(x, y, 0, (1.0, 0.95, 0.24), c.STONE, sides=8, rough=0.12)
    b.rod((x, y, 0), (x, y, 1.95), 0.12, c.DARK_WOOD, sides=8)
    b.lathe(x, y, 1.62, [(0.13, 0), (0.19, 0.02), (0.19, 0.1), (0.13, 0.12)], c.IRON, sides=8, top=False)
    with b.placed(x, y, 0, turn=-32):
        b.beam((-1.15, 0, 1.8), (1.2, 0, 1.8), 0.11, 0.12, c.WOOD)
        with b.placed(-1.0, -0.12, 0.72):
            shield(b, c.RED, 0.95)
        b.rod((1.08, 0, 1.4), (1.08, 0, 1.76), 0.02, c.LINEN, sides=5)
        b.lathe(1.08, 0, 0.92, [(0.1, 0), (0.2, 0.1), (0.19, 0.32), (0.06, 0.46), (0.09, 0.52)], c.SACK, sides=8)


def _ring(b):
    """A ring of white stones. Two people fight in it, and the others watch."""
    x, y, r = RING
    for k in range(22):
        a = k * math.tau / 22 + b.rng.uniform(-0.04, 0.04)
        b.lump(x + math.cos(a) * r, y + math.sin(a) * r, 0.0, (0.3, 0.24, 0.17), c.MARBLE, sides=6, small=True)
    points = [(x + math.cos(k * math.tau / 16) * (r - 0.3), y + math.sin(k * math.tau / 16) * (r - 0.3)) for k in range(16)]
    furniture.ground(b, points, 0.028, color=tuple(v * 0.93 for v in SAND), rings=2, soft=0)


def _horse(b):
    """A wooden horse. Recruits jump on it from both sides, first with empty hands and later with weapons."""
    with b.placed(*HORSE, 0, turn=4):
        b.rod((-0.62, 0, 0.98), (0.62, 0, 0.98), 0.25, c.WOOD, sides=9, end_color=c.PALE_WOOD[1])
        for x in (-0.45, 0.45):
            for y in (-1, 1):
                b.beam((x, y * 0.12, 0.88), (x * 1.25, y * 0.32, 0), 0.11, 0.11, c.DARK_WOOD, up=(1, 0, 0))
        b.beam((-0.55, 0, 1.05), (-0.92, 0, 1.55), 0.17, 0.3, c.WOOD, bevel=0.03)
        b.beam((-0.8, 0, 1.56), (-1.24, 0, 1.4), 0.16, 0.2, c.WOOD, bevel=0.03)
        for y in (-0.05, 0.05):
            b.beam((-0.84, y, 1.6), (-0.82, y, 1.76), 0.04, 0.05, c.DARK_WOOD)
        b.beam((-0.5, 0, 1.24), (-0.8, 0, 1.66), 0.05, 0.14, c.DARK_WOOD)
        b.beam((0.6, 0, 1.05), (0.8, 0, 0.55), 0.09, 0.09, c.DARK_WOOD)
        rings = [[(x, math.cos(a) * 0.275, 0.98 + math.sin(a) * 0.275) for a in (math.radians(-20 + 220 * k / 7) for k in range(8))] for x in (-0.28, 0.3)]
        b.loft(rings, lambda *_: c.RED, smooth=False, top=False, closed=False)


def _workbench(b):
    """A rough table with the work of now: two shafts, a shield with no color yet, and a mallet. The shavings lie below."""
    x, y = BENCH
    furniture.table(b, x, y, 0.02, w=2.9, d=0.66, h=0.8, color=c.PALE_WOOD[0])
    top = 0.82
    for dy, turn in ((0.14, 1.5), (0.2, -1.0)):
        with b.placed(x - 0.2, y + dy, top + 0.022, turn=turn):
            b.rod((-0.95, 0, 0), (0.95, 0, 0), 0.02, c.PALE_WOOD, sides=6)
    with b.placed(x + 1.1, y - 0.06, top + 0.02, tilt=90, scale=0.6):
        b.box(0, 0, -0.3, 0.7, 0.05, 0.62, c.PALE_WOOD[1], bevel=0.0)
        b.box(0, -0.04, -0.3, 0.07, 0.03, 0.62, c.WOOD, bevel=0.0)
    b.rod((x - 1.2, y + 0.02, top + 0.05), (x - 0.92, y + 0.06, top + 0.05), 0.018, c.WOOD, sides=5)
    b.box(x - 1.24, y + 0.015, top, 0.1, 0.16, 0.1, c.DARK_WOOD, bevel=0.01, bottom=True)
    for dx, dy in ((-1.0, 0.1), (-0.3, -0.05), (0.5, 0.12), (1.1, -0.1)):
        b.lump(x + dx, y + dy, 0.02, (0.34, 0.26, 0.05), c.PALE_WOOD[1], sides=6, small=True)


def _target(b):
    """A round target of straw for the throwing spears."""
    with b.placed(5.55, -4.4, 0, turn=-90, tilt=-10):
        for side in (-0.42, 0.42):
            b.box(side, 0.12, 0, 0.09, 0.08, 1.75, c.DARK_WOOD, bevel=0.0)
        with b.placed(0, 0.08, 1.12, tilt=90):
            for r, z, tone in ((0.62, 0.0, c.STRAW[1]), (0.42, 0.16, c.LINEN), (0.2, 0.175, c.RED)):
                b.lathe(0, 0, z, [(r, 0), (r, 0.16 if z == 0 else 0.015)], tone, sides=14, smooth=False)
        for x, z, lean in ((-0.18, 1.3, 0.1), (0.26, 0.98, 0.16)):
            b.rod((x, -0.08, z), (x * 1.3, -1.05, z + lean), 0.022, c.PALE_WOOD, sides=5)


# --- the roof with water -----------------------------------------------------------------------------


def _shed(m):
    b, (x0, y0, x1, y1) = m.body, SHED
    count = 3
    for k in range(count + 1):
        x = x0 + (x1 - x0) * k / count
        furniture.post(b, x, y0, 0, 2.3, 0.17, brace=0.0)
        furniture.post(b, x, y1, 0, 2.98, 0.17, stone=True)
        for side in (-1, 1):
            if 0 <= k + side <= count:
                b.beam((x, y0, 1.8), (x + side * 0.48, y0, 2.27), 0.1, 0.1, c.WOOD)
    b.beam((x0 - 0.25, y0, 2.38), (x1 + 0.25, y0, 2.38), 0.18, 0.18, c.DARK_WOOD)
    b.beam((x0 - 0.25, y1, 3.05), (x1 + 0.25, y1, 3.05), 0.18, 0.18, c.DARK_WOOD)
    # A wall of boards at the back keeps the wind out. The shields hang on it.
    count = 18
    for k in range(count):
        x = x0 + 0.1 + (x1 - x0 - 0.2) * (k + 0.5) / count
        b.box(x, y1 - 0.02, 0.1, (x1 - x0 - 0.2) / count - 0.015, 0.06, 2.1 + b.rng.uniform(-0.04, 0.04), c.PALE_WOOD, bevel=0.0)
    for z in (0.5, 1.75):
        b.box((x0 + x1) / 2, y1 - 0.08, z, x1 - x0 - 0.2, 0.06, 0.12, c.WOOD, bevel=0.0, bottom=True)
    furniture.paving(b, x0 - 0.1, y0 - 0.15, x1 + 0.1, y1 - 0.06, 0.034, 0.7, colors=[c.STONE[0], c.STONE[1], c.STONE[3]])
    roofs.shed_roof(m.roof, x0, y0, x1, y1, 2.48, 0.67, eave=0.45, side=0.35, col=0.52, row=0.7)


def _under_the_roof(i):
    z, back = 0.034, SHED[3] - 0.14
    # The rack with wooden swords. They are heavier than real ones.
    with i.placed(-0.55, back - 0.25, z):
        for side in (-0.95, 0.95):
            i.box(side, 0, 0, 0.09, 0.42, 1.15, c.DARK_WOOD, bevel=0.0)
        for level in (0.32, 0.98):
            i.box(0, -0.05, level, 1.95, 0.24, 0.07, c.WOOD, bevel=0.0, bottom=True)
        for k in range(7):
            with i.placed(-0.75 + k * 0.25, -0.12, 0.38, tilt=-5):
                _sword(i, 0, -0.08, 0, 0.95)
    for k, tone in enumerate((c.RED, c.TEAL, c.RED, c.YELLOW)):
        with i.placed(-4.72 + k * 0.78, back - 0.04, 1.02, scale=0.82):
            shield(i, tone, 1.0, trim=c.DARK_RED if tone is c.YELLOW else c.YELLOW)
    # The water.
    props.barrel(i, 1.1, 4.3, z, 0.95)
    i.lathe(1.1, 4.3, z + 0.92, [(0.25, 0.034), (0.05, 0.045)], c.WATER, sides=9)
    i.beam((1.1, 4.22, z + 0.98), (1.32, 4.0, z + 1.18), 0.04, 0.04, c.PALE_WOOD)
    props.amphora(i, 1.2, 3.55, z, 0.85)
    props.pot(i, 0.75, 4.55, z, 0.34, fill=c.WATER)
    # Two helmets on a chest, and a padded coat with its helmet on a stand.
    furniture.chest(i, -4.6, 4.35, z, 0.95)
    for dx in (-0.2, 0.22):
        i.lathe(-4.6 + dx, 4.35, z + 0.56, [(0.17, 0), (0.17, 0.05), (0.14, 0.17), (0.05, 0.24)], c.BRONZE, sides=9)
    with i.placed(-1.9, 4.4, z):
        i.beam((0, 0, 0), (0, 0, 1.45), 0.07, 0.07, c.DARK_WOOD, up=(0, 1, 0))
        i.box(0, 0, 0.85, 0.46, 0.26, 0.55, c.OCHRE, bevel=0.06, bottom=True)
        i.box(0, 0, 0, 0.45, 0.45, 0.06, c.DARK_WOOD, bevel=0.0)
        i.lathe(0, 0, 1.45, [(0.16, 0), (0.17, 0.06), (0.13, 0.2), (0.03, 0.27)], c.BRONZE, sides=9)


# --- the building site -------------------------------------------------------------------------------


def _site(parts):
    """Stakes, then the posts of the fence, then the fence and the wood of the roof."""
    one, two, three = parts
    x0, y0, x1, y1 = SHED
    stages.marked(one, -X, -Y, X, Y)
    for x, y in [*POSTS, ARM]:  # the holes, each with its earth beside it
        one.lathe(x, y, 0.03, [(0.3, 0), (0.28, 0.03)], c.SOOT, sides=9)
        one.lump(x + 0.62, y + 0.2, 0, (0.75, 0.65, 0.3), c.EARTH[1], sides=7, rough=0.12)
    for part in (two, three):
        _ground(part)
        for x, y in (*POSTS, ARM):
            part.rod((x, y, 0), (x, y, 1.82), 0.14, c.WOOD, sides=8, end_color=c.PALE_WOOD[1])
        for k in range(4):
            x = x0 + (x1 - x0) * k / 3
            furniture.post(part, x, y0, 0, 2.3, 0.17)
            furniture.post(part, x, y1, 0, 2.98, 0.17)
        for side in (-1, 1):
            part.box(side * (GATE + 0.05), -Y, 0, 0.56, 0.56, 0.4, c.STONE, bevel=0.05)
            part.box(side * (GATE + 0.05), -Y, 0.38, 0.32, 0.32, 2.75, c.DARK_WOOD, bevel=0.03)
    for k in range(5):
        for side in (-1, 1):
            two.box(side * X, -Y + k * Y / 2, 0, 0.2, 0.2, 1.3, c.DARK_WOOD, bevel=0.03, taper=0.85)
            if abs(-X + k * X / 2) > GATE or side > 0:
                two.box(-X + k * X / 2, side * Y, 0, 0.2, 0.2, 1.3, c.DARK_WOOD, bevel=0.03, taper=0.85)
    props.plank_pile(two, -1.0, -1.2, 0.02, rows=4, turn=8)
    props.log_pile(two, 1.8, 0.4, 0.02, length=2.0, across=4, rows=2, radius=0.12, turn=70)
    furniture.ladder(two, (-0.67, 1.6, 0.02), (-0.67, 2.47, 2.3))
    _fence(three)
    three.box(0, -Y, 2.92, GATE * 2 + 1.1, 0.36, 0.28, c.WOOD, bevel=0.04, bottom=True)
    three.beam((x0 - 0.25, y0, 2.38), (x1 + 0.25, y0, 2.38), 0.18, 0.18, c.DARK_WOOD)
    three.beam((x0 - 0.25, y1, 3.05), (x1 + 0.25, y1, 3.05), 0.18, 0.18, c.DARK_WOOD)
    for k in range(9):
        x = x0 - 0.15 + k * (x1 - x0 + 0.3) / 8
        three.beam((x, y0 - 0.4, 2.42), (x, y1 + 0.2, 3.24), 0.1, 0.13, c.PALE_WOOD)
