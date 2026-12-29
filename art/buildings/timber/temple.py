"""The first temple: columns of oak, a roof of long boards, and a low base of stones as the field gave them. Under the paint it is a rich house of timber."""

import math

from kit import furniture, palette as c, props, walls

from craft import frame
from craft.frame import Room
from shared import palette as p, sticks, yard

BASE = 0.54
W, FRONT, BACK = 3.75, -2.75, 4.2  # half the width of the base, and its two ends
CELL = Room(-2.85, -0.55, 2.85, 3.85, 2.95, [[walls.gap(2.85, 1.6, 2.45, 0.02)], [], [], []], bays=1.5, foot=BASE)
POSTS = [(x, FRONT + 0.5) for x in (-3.2, -1.15, 1.15, 3.2)]
TOP, RISE = BASE + CELL.height, 1.65
F = BASE + 0.02


def build(m):
    b = m.body
    _base(b, ready=True)
    CELL.draw(b)
    _floor(b)
    _columns(b)
    _door(b)
    _roof(m.roof)
    _altar(b)
    _laurel(b)
    _god(m.interior)
    m.marker("Door", 0, FRONT - 2.2, 0)
    for n, x in enumerate((-1.75, 1.75), 1):
        m.marker(f"Banner{n}", x, CELL.y0 - 0.2, BASE + 2.55)
    m.work(
        (-3.05, -4.05, 0, 90), (0, 1.5, F, 180),
        (-1.15, 1.45, F, 180), (1.15, 1.45, F, 180), (-1.05, 0.35, F, 180), (1.05, 0.35, F, 180),
        (-0.75, -1.45, F, 180), (0.75, -1.45, F, 180), (-2.25, -1.45, F, 180), (2.25, -1.45, F, 180),
        (1.35, -4.15, 0, 180), (2.35, -4.0, 0, 180),
    )
    m.marker("Store", 1.9, 2.4, F)
    m.marker("SiteWood_5x1x4", 3.1, -6.0, 0)
    m.marker("SiteStone_4x2x2", 0.2, -6.0, 0)
    m.marker("SiteClay_2x2x1", -2.6, -6.0, 0)
    _site(m.stages)


def _base(b, share=1.0, ready=False):
    """Round stones from the field, each with its own size. The earth between them carries the floor."""
    high, r = BASE * share, b.rng
    b.box(0, (FRONT + BACK) / 2, 0, W * 2 - 0.36, BACK - FRONT - 0.36, high - 0.03, p.WET, bevel=0.0)
    corners = walls.rectangle(-W, FRONT, W, BACK)
    for a, e in zip(corners, corners[1:] + corners[:1]):
        length = math.dist(a, e)
        with b.along(a, e):
            for row in range(2 if share == 1 else 1):
                u = -0.1
                while u < length - 0.25:
                    wide = r.uniform(0.6, 1.15) * (1 - 0.15 * row)
                    tall = r.uniform(0.3, 0.42) if row == 0 else high - 0.24 + r.uniform(-0.04, 0.03)
                    b.lump(u + wide / 2, 0.2 + row * 0.05, -0.05 if row == 0 else 0.22, (wide * 1.12, 0.52, tall), p.FIELD_STONE, sides=6, rough=0.13, small=True)
                    u += wide
    # Two wide steps lead up: halves of a trunk between two stones.
    for tall, y in ((BASE * 0.67, FRONT - 0.2), (BASE * 0.34, FRONT - 0.6)):
        b.box(0, y, 0, 3.0, 0.42, tall, c.WOOD, bevel=0.05 if ready else 0.0)
        for side in (-1, 1):
            b.lump(side * 1.72, y, -0.05, (0.5, 0.5, tall + 0.1), p.FIELD_STONE, sides=7, rough=0.13, small=True)


def _floor(b):
    furniture.boards(b, -W + 0.42, FRONT + 0.42, W - 0.42, CELL.y0 - 0.02, F, 0.36, c.PALE_WOOD)
    with b.indoors():
        furniture.boards(b, CELL.x0 + 0.24, CELL.y0 - 0.02, CELL.x1 - 0.24, CELL.y1 - 0.24, F, 0.36, c.WOOD)


def _columns(b, tall=1.0):
    """Whole trunks of oak, painted red below."""
    high = CELL.height * tall
    for x, y in POSTS:
        b.lump(x, y, BASE - 0.1, (0.72, 0.68, 0.24), p.FIELD_STONE, sides=8, rough=0.1, small=True)
        rows = [(0.19, 0.1), (0.185, high * 0.4), (0.185, high * 0.4), (0.16, high - 0.2)]
        b.lathe(x, y, BASE, rows, lambda ring, _s: p.OCHRE_RED if ring < 2 else c.WOOD[1], sides=10, top=tall < 1)
        if tall == 1:
            b.box(x, y, BASE + high - 0.21, 0.48, 0.42, 0.12, p.OCHRE_RED, bevel=0.03, bottom=True, taper=1.15)


def _beams(part):
    """The columns carry one long beam, and two more go back to the room."""
    y = POSTS[0][1]
    part.beam((-3.55, y, TOP + 0.01), (3.55, y, TOP + 0.01), 0.34, 0.24, c.WOOD, bevel=0.03)
    for x in (-3.2, 3.2):
        part.beam((x, y + 0.1, TOP + 0.02), (x, BACK + 0.05, TOP + 0.02), 0.24, 0.24, c.WOOD, bevel=0.02)


def _door(b):
    """A painted frame. The two leaves stand open inside."""
    y = CELL.y0
    for side in (-1, 1):
        b.box(side * 0.93, y - 0.02, F, 0.24, 0.24, 2.5, p.OCHRE_RED, bevel=0.03)
        with b.placed(side * 0.86, y + 0.34, F + 0.03, turn=90 - side * 82):
            for k in range(3):
                b.box(0.12 + k * 0.25, 0, 0, 0.24, 0.06, 2.3, c.DARK_WOOD, bevel=0.0, bottom=True)
            for z in (0.4, 1.8):
                b.box(0.37, 0, z, 0.72, 0.11, 0.1, c.WOOD, bevel=0.0, bottom=True)
    b.box(0, y - 0.03, F + 2.45, 2.4, 0.3, 0.24, p.OCHRE_RED, bevel=0.03, bottom=True)


def _roof(r):
    """Long boards of oak from the ridge to the edge, in two rows. The gable looks to the front."""
    _beams(r)
    y0, y1, half, eave = POSTS[0][1] - 0.25, BACK + 0.15, 3.55, 0.4
    z, pitch = TOP + 0.13, RISE / half
    for side in (-1, 1):
        r.face([(side * q, y, z + RISE - q * pitch - 0.02) for q, y in ([(0, y0), (half + eave, y0), (half + eave, y1), (0, y1)] if side < 0 else [(0, y1), (half + eave, y1), (half + eave, y0), (0, y0)])], c.DARK_WOOD[0])
        rows, count = 2, 21
        step = (half + eave) / rows
        for row in range(rows):
            for k in range(count):
                wide = (y1 - y0) / count
                far = half + eave - row * step
                y = y0 + (k + 0.5) * wide + (wide * 0.25 if row % 2 else -wide * 0.25) * (0 < k < count - 1)
                down, up = far + 0.05 + r.rng.uniform(-0.09, 0.06), far - step - 0.16
                a = (side * down, y, z + RISE - down * pitch + 0.085)
                e = (side * up, y, z + RISE - up * pitch + 0.03)
                r.beam(a, e, wide - 0.015, 0.045, (p.GRAY, c.WOOD, p.OLD, c.PALE_WOOD)[(row * 5 + k * 3) % 4], up=(0, 0, 1))
        for y in (y0 - 0.02, y1 + 0.02):
            r.beam((side * (half + eave + 0.08), y, z - eave * pitch - 0.05), (0, y, z + RISE + 0.03), 0.1, 0.3, c.DARK_WOOD, up=(0, 0, 1))
    r.beam((0, y0 - 0.15, z + RISE + 0.16), (0, y1 + 0.15, z + RISE + 0.16), 0.3, 0.16, c.DARK_WOOD, bevel=0.04)
    # Upright boards close both ends.
    for y, look in ((y0 + 0.22, -1), (y1 - 0.12, 1)):
        for k in range(16):
            x = -half + (k + 0.5) * half / 8
            tall = RISE - (abs(x) + half / 16) * pitch
            if tall > 0.08:
                r.box(x, y, z, half / 8 - 0.012, 0.07, tall, c.PALE_WOOD, bevel=0.0)
    _signs(r, y0 + 0.17, z)
    # Two horns of wood where the boards cross, as on the oldest houses.
    for y in (y0 - 0.06, y1 + 0.06):
        for side in (-1, 1):
            r.beam((side * -0.12, y, z + RISE + 0.1), (side * 0.36, y, z + RISE + 0.62), 0.08, 0.14, p.OCHRE_RED, up=(0, 1, 0))


def _signs(r, y, z):
    """A painted sun between two waves."""
    with r.placed(0, y, z + 0.62, tilt=90):
        r.lathe(0, 0, 0, [(0.4, 0), (0.4, 0.07), (0.3, 0.09), (0.28, 0.03)], c.YELLOW, sides=14, smooth=False)
        r.lathe(0, 0, 0.02, [(0.2, 0), (0.16, 0.07), (0.05, 0.09)], p.OCHRE_RED, sides=9)
    for side in (-1, 1):
        for k in range(3):
            size = 0.2 - k * 0.045
            with r.placed(side * (0.75 + k * 0.52), y, z + 0.24, tilt=90):
                r.lathe(0, 0, 0, [(size, 0), (size, 0.05), (size * 0.55, 0.06), (size * 0.5, 0.02)], (p.LIME, c.TEAL, p.LIME)[k], sides=9, smooth=False)


def _altar(b):
    """A flat stone on others, with the fire for the gifts."""
    x, y = -2.05, -4.05
    for dx, dy in ((-0.32, -0.12), (0.32, 0.1), (0.02, 0.18)):
        b.lump(x + dx, y + dy, -0.03, (0.55, 0.5, 0.75), p.FIELD_STONE, sides=7, rough=0.1, small=True)
    b.lump(x, y, 0.64, (1.25, 0.9, 0.2), p.FIELD_STONE[2], sides=10, rough=0.06, small=True)
    furniture.fire(b, x, y, 0.82, 0.42)
    yard.basket(b, -1.15, -3.85, 0, 0.45, fill=c.FRUIT[0])


def _laurel(b):
    """A laurel at each side of the steps."""
    r = b.rng
    for x in (-3.3, 3.35):
        y = -3.35 if x > 0 else -3.2
        sticks.branch(b, (x, y, -0.05), (x + 0.04, y, 1.2), 0.07, bend=0.02)
        for u, v, z, size in ((0, 0.02, 0.85, 0.8), (0.2, -0.12, 1.15, 0.55), (-0.18, 0.05, 1.2, 0.55), (0.02, 0, 1.5, 0.5)):
            b.lump(x + u, y + v, z, (size, size, size * 0.9), c.LEAF, sides=8, rough=0.2)
        for k in range(3):
            with b.placed(x + r.uniform(-0.25, 0.25), y - 0.4, 1.0 + k * 0.17, turn=r.uniform(-20, 20)):
                b.box(0, 0, -0.32, 0.055, 0.02, 0.32, (c.RED, p.LIME, c.YELLOW)[k], bevel=0.0, bottom=True)


def _god(i):
    """The old figure of oak has a house now. It is larger, and it has a cloak of wool."""
    y = 3.0
    i.box(0, y, F, 1.7, 1.0, 0.3, c.WOOD, bevel=0.04)
    i.box(0, y - 0.05, F + 0.3, 1.1, 0.75, 0.28, p.OCHRE_RED, bevel=0.04)
    with i.placed(0, y, F + 0.57):
        i.lathe(0, 0, 0, [(0.26, 0), (0.25, 0.5), (0.28, 0.85), (0.17, 1.0), (0.2, 1.1), (0.21, 1.3), (0.16, 1.45), (0.05, 1.52)], c.WOOD[2], sides=10, wobble=0.02)
        i.lathe(0, 0.03, 0.02, [(0.36, 0), (0.33, 0.45), (0.33, 0.8), (0.2, 0.98)], c.RED, sides=11, top=False)
        i.box(0, -0.2, 1.31, 0.055, 0.07, 0.17, c.PALE_WOOD, bevel=0.0, bottom=True)
        i.box(0, -0.2, 1.47, 0.25, 0.06, 0.04, c.DARK_WOOD, bevel=0.0, bottom=True)
        for s in (-1, 1):
            i.box(s * 0.072, -0.19, 1.41, 0.05, 0.04, 0.03, p.LIME, bevel=0.0, bottom=True)
        i.bar([(math.cos(a) * 0.2, math.sin(a) * 0.2, 1.57) for a in (math.tau * k / 9 for k in range(9))], [0.04, 0.055, 0.045] * 3, c.LEAF[1], sides=5, closed=True)
    # Gifts lie on a low table, and jars with oil stand behind.
    furniture.table(i, 0, 2.1, F, 1.1, 0.5, 0.62, color=c.PALE_WOOD)
    yard.basket(i, -0.28, 2.1, F + 0.62, 0.32, fill=c.FRUIT[1])
    for k in range(3):
        props.loaf(i, 0.12 + k * 0.17, 2.1 + 0.05 * (k % 2), F + 0.62, 0.2)
    for x, y in ((-2.1, 3.2), (-1.75, 3.35), (2.15, 3.25)):
        props.amphora(i, x, y, F, 0.75)
    for x in (-1.0, 1.0):
        furniture.lamp(i, x, 2.75, F)


def _site(parts):
    """First the base, then the trunks, then the walls and the wood of the roof."""
    one, two, three = parts
    _base(one, 0.5)
    for part in (two, three):
        _base(part)
    _columns(two)
    CELL.timber(two, beams=False)
    frame.woven(two, CELL)
    CELL.mud(three, plain=True)
    CELL.timber(three)
    _columns(three)
    _beams(three)
    y0, y1, half = POSTS[0][1], BACK, 3.55
    for k in range(6):
        y = y0 + (y1 - y0) * k / 5
        for side in (-1, 1):
            three.beam((side * (half + 0.3), y, TOP + 0.08 - 0.3 * RISE / half), (0, y, TOP + RISE + 0.08), 0.12, 0.15, c.PALE_WOOD)
    three.beam((0, y0 - 0.2, TOP + RISE + 0.1), (0, y1 + 0.2, TOP + RISE + 0.1), 0.16, 0.16, c.WOOD)
