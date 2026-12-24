"""A small school: one room, open to the street under a porch. The passers-by hear the lesson, as in a real town."""

import math

from kit import furniture, palette as c, props, roofs, stages, walls

X, Y0, Y1, H, RISE = 3.6, -1.1, 3.3, 3.55, 1.5
PORCH = -3.0  # the line of the columns
F = 0.14
SEAT = 0.32  # low, because children sit here
BENCHES = [(x, y) for y in (0.95, -0.2) for x in (-1.65, 1.65)]
HOLES = [(1.42, 1.9), (3.6, 1.3), (5.78, 1.9)]  # the middle and the width of each opening of the front
STROKES = {  # each letter is a list of lines in a box that is 1 high
    "A": [((0, 0), (0.35, 1)), ((0.35, 1), (0.7, 0)), ((0.14, 0.36), (0.56, 0.36))],
    "B": [((0, 0), (0, 1)), ((0, 1), (0.45, 0.8)), ((0.45, 0.8), (0, 0.54)), ((0, 0.54), (0.55, 0.26)), ((0.55, 0.26), (0, 0))],
    "C": [((0.6, 0.88), (0.2, 1)), ((0.2, 1), (0, 0.5)), ((0, 0.5), (0.2, 0)), ((0.2, 0), (0.6, 0.12))],
    "D": [((0, 0), (0, 1)), ((0, 1), (0.5, 0.75)), ((0.5, 0.75), (0.5, 0.25)), ((0.5, 0.25), (0, 0))],
    "L": [((0, 1), (0, 0)), ((0, 0), (0.5, 0))],
    "S": [((0.52, 0.9), (0.1, 1)), ((0.1, 1), (0.05, 0.62)), ((0.05, 0.62), (0.5, 0.38)), ((0.5, 0.38), (0.42, 0)), ((0.42, 0), (0, 0.1))],
    "V": [((0, 1), (0.33, 0)), ((0.33, 0), (0.66, 1))],
}


def build(m):
    b = m.body
    corners = walls.rectangle(-X, Y0, X, Y1)
    plaster = [(0.9, c.RED), (1.0, c.YELLOW), (9, c.CREAM)]
    # The middle opening is the way in. The other two have a low wall, so the street sees the class.
    front = [walls.gap(u, w, 2.55 if z == 0 else 1.75, z) for (u, w), z in zip(HOLES, (0.8, 0, 0.8))]
    side = [walls.window(u, 0.8, 0.95, 1.4, shutter=c.TEAL) for u in (1.3, 3.1)]
    walls.enclosure(b, corners, H, [front, side, [walls.window(1.45, 0.8, 0.8, 1.75, shutter=c.TEAL)], side], plaster, [(0.95, c.OCHRE), (1.05, c.DARK_RED), (9, c.CREAM)])
    walls.plinth(b, corners, 0.26, skip=[(0, 0, 7.2)])
    walls.quoins(b, corners, H, (0, 1, 2, 3), color=c.BRICK, rise=0.45)
    for i, u, z in ((3, 2.2, 2.6), (1, 2.2, 2.6), (2, 2.4, 1.5)):
        walls.bricks(b, corners[i], corners[(i + 1) % 4], u, z)
    roofs.gable_roof(m.roof, -X, Y0, X, Y1, H, RISE, col=0.52, row=0.7, wall=c.CREAM)
    _porch(m)
    _street(b)
    with b.indoors():
        furniture.paving(b, -X + 0.2, Y0 + 0.02, X - 0.2, Y1 - 0.2, F, 0.62, check=(c.MOSAIC[:1], [c.ROSE, c.OCHRE]), border=[c.DARK_RED])
    _class(m.interior)
    _teacher(m.interior)
    _back_wall(m.interior)
    m.marker("Door", 0, PORCH - 1.4, 0)
    # The teacher stands. The pupils sit on the benches and look to the teacher.
    teacher, feet = (0.0, 1.95), 0.3  # the feet of a person who sits are this far before the middle of the seat
    pupils = [(x + dx, y + feet) for x, y in BENCHES for dx in (-0.42, 0.42)]
    m.work((*teacher, F, 0), *((x, y, F, math.degrees(math.atan2(teacher[0] - x, y - teacher[1]))) for x, y in pupils))
    m.marker("Store", 2.7, 1.75, F)
    m.marker("StockBread_4x2x2", -2.7, -2.3, F)
    m.marker("StockWood_2x1x4_posts", 1.4, -2, F)
    m.marker("SiteWood", 2.833, -4.720, 0)
    m.marker("SiteStone", 0.183, -4.720, 0)
    _site(m, corners)


def letters(part, text, x, y, z, size, color):
    """Painted letters that stand a little out of a plane. x is the middle, and -y looks to the reader."""
    wide = sum(max(p[0] for line in STROKES[k] for p in line) + 0.32 for k in text) - 0.32
    x -= wide * size / 2
    for k in text:
        for a, e in STROKES[k]:
            part.beam((x + a[0] * size, y, z + a[1] * size), (x + e[0] * size, y, z + e[1] * size), size * 0.17, 0.03, color, up=(0, -1, 0))
        x += (max(p[0] for line in STROKES[k] for p in line) + 0.32) * size


def _porch(m):
    b, top = m.body, 2.38
    b.box(0, (PORCH + Y0) / 2 - 0.12, 0, X * 2 + 0.2, Y0 - PORCH + 0.5, F, c.STONE, bevel=0.04)
    b.box(0, PORCH - 0.52, 0, 2.6, 0.4, F * 0.5, c.STONE, bevel=0.02)
    for x in (-3.3, -1.15, 1.15, 3.3):
        furniture.column(b, x, PORCH, F, top - F, 0.17, base=c.RED)
    b.box(0, PORCH, top, X * 2 + 0.05, 0.3, 0.26, c.MARBLE, bevel=0.03, bottom=True)
    for x in (-3.3, 3.3):
        b.box(x, (PORCH + Y0) / 2 + 0.1, top, 0.26, Y0 - PORCH - 0.2, 0.22, c.WOOD, bevel=0.0, bottom=True)
    # The sign hangs under the beam, because the edge of the roof hides everything above it.
    for x in (-0.62, 0.62):
        b.box(x, PORCH - 0.02, top - 0.07, 0.05, 0.04, 0.1, c.IRON, bevel=0.0)
    b.box(0, PORCH - 0.02, top - 0.42, 1.6, 0.07, 0.36, c.DARK_WOOD, bevel=0.0, bottom=True)
    b.box(0, PORCH - 0.065, top - 0.39, 1.5, 0.03, 0.3, c.LINEN, bevel=0.0, bottom=True)
    letters(b, "LVDVS", 0, PORCH - 0.09, top - 0.35, 0.22, c.DARK_RED)
    roofs.shed_roof(m.roof, -X + 0.1, PORCH, X - 0.1, Y0 - 0.02, top + 0.28, 0.3, eave=0.34, side=0.24, col=0.52, row=0.7)


def _street(b):
    """The bust of a poet, the rolled curtains, and the things that children leave at the door."""
    with b.placed(2.25, PORCH - 0.05, F):
        b.box(0, 0, 0, 0.42, 0.42, 0.12, c.STONE, bevel=0.03)
        b.box(0, 0, 0.12, 0.3, 0.3, 0.95, c.MARBLE, bevel=0.03, taper=0.88)
        b.lathe(0, 0, 1.07, [(0.17, 0), (0.2, 0.12), (0.09, 0.2), (0.08, 0.27)], c.WHITE, sides=9)
        b.lathe(0, 0, 1.32, [(0.07, 0), (0.12, 0.08), (0.13, 0.19), (0.07, 0.29)], c.WHITE, sides=9)
        b.lump(0, -0.07, 1.23, (0.17, 0.14, 0.2), c.MARBLE, sides=6, rough=0.12)
    # The first letters stand at the street, on a white board, as the Romans wrote their public words.
    with b.placed(-2.25, PORCH - 0.62, 0, turn=-7, tilt=-9):
        for side in (-0.62, 0.62):
            b.box(side, 0.04, 0, 0.08, 0.07, 1.62, c.DARK_WOOD, bevel=0.0)
        b.box(0, 0, 0.55, 1.42, 0.06, 0.98, c.WOOD, bevel=0.0, bottom=True)
        b.box(0, -0.04, 0.63, 1.26, 0.03, 0.82, c.WHITE, bevel=0.0, bottom=True)
        letters(b, "ABC", 0, -0.065, 0.83, 0.42, c.DARK_RED)
    b.beam((-2.2, PORCH - 0.12, 0.02), (-2.2, PORCH - 0.36, 1.35), 0.06, 0.06, c.DARK_WOOD)
    for u, w in HOLES:
        x = u - X
        for k in range(3):
            b.rod((x - w / 2 + 0.02 + k * w / 3, Y0 - 0.1, 2.62), (x - w / 2 + (k + 1) * w / 3 - 0.02, Y0 - 0.1, 2.62), 0.11, [c.TEAL, c.LINEN][k % 2], sides=7)
    # A small coat on a rail.
    b.box(-3.15, Y0 - 0.03, 1.5, 0.5, 0.06, 0.08, c.WOOD, bevel=0.0, bottom=True)
    b.box(-3.15, Y0 - 0.1, 0.95, 0.34, 0.12, 0.58, c.BLUE, bevel=0.04, taper=0.5, bottom=True)
    # A hoop leans on the wall, with its stick. Two balls lie beside it.
    with b.placed(3.12, Y0 - 0.24, F + 0.02, tilt=-14):
        ring = [(math.cos(k * math.tau / 16) * 0.36, 0, 0.38 + math.sin(k * math.tau / 16) * 0.36) for k in range(16)]
        b.bar(ring, (0.05, 0.04), c.PALE_WOOD, closed=True, up=(0, 1, 0))
    b.beam((2.84, Y0 - 0.3, F + 0.01), (2.9, Y0 - 0.03, F + 0.6), 0.04, 0.04, c.WOOD)
    b.lump(2.65, Y0 - 0.45, F, (0.2, 0.2, 0.19), c.YELLOW, sides=7, rough=0.03, smooth=True)
    b.lump(2.42, Y0 - 0.28, F, (0.16, 0.16, 0.15), c.RED, sides=7, rough=0.03, smooth=True)
    props.potted(b, X + 0.35, Y0 + 0.35, 0, 0.5, 1.5)
    props.amphora(b, X + 0.3, Y0 + 1.0, 0, 0.8)
    props.bush(b, -X - 0.35, Y0 + 0.75, 0, 0.6)


def _tablet(i, x, y, z, turn, size=1.0):
    """Two boards with dark wax, open as a book."""
    with i.placed(x, y, z, turn=turn, scale=size):
        for side in (-1, 1):
            i.box(side * 0.115, 0, 0, 0.21, 0.3, 0.022, c.PALE_WOOD, bevel=0.0)
            i.box(side * 0.115, 0, 0.022, 0.15, 0.23, 0.007, c.SOOT, bevel=0.0)
        i.beam((0.3, -0.12, 0.012), (0.32, 0.12, 0.012), 0.018, 0.018, c.BRONZE)


def _scroll(part, x, y, z, along="x", size=0.34):
    dx, dy = (size / 2, 0) if along == "x" else (0, size / 2)
    part.rod((x - dx, y - dy, z + 0.05), (x + dx, y + dy, z + 0.05), 0.05, c.LINEN, sides=6, end_color=c.WOOD[0])


def _class(i):
    for n, (x, y) in enumerate(BENCHES):
        with i.placed(x, y, F, turn=(2, -2, -3, 2)[n]):
            i.box(0, 0, SEAT - 0.07, 1.75, 0.36, 0.07, c.WOOD, bevel=0.025, bottom=True)
            for side in (-1, 1):
                i.box(side * 0.7, 0, 0, 0.08, 0.28, SEAT - 0.07, c.DARK_WOOD, bevel=0.0)
        _tablet(i, x + 0.02, y + 0.01, F + SEAT, 8 - n * 6, 0.8)
        _tablet(i, x + 0.02, y + 0.47, F, 25 - n * 17, 0.8)
    _scroll(i, 1.4, 0.4, F, "y")
    _scroll(i, -2.5, -0.62, F)


def _teacher(i):
    """A step of wood with the high chair, a table with the abacus, and a box of scrolls."""
    i.box(0, 2.55, F, 1.7, 0.86, 0.16, c.WOOD, bevel=0.03)
    z = F + 0.16
    with i.placed(-0.1, 2.62, z):
        i.box(0, 0, 0, 0.62, 0.5, 0.42, c.DARK_WOOD, bevel=0.03)
        i.box(0, -0.02, 0.42, 0.56, 0.46, 0.08, c.RED, bevel=0.03)
        i.box(0, 0.25, 0.3, 0.66, 0.09, 0.95, c.DARK_WOOD, bevel=0.04, taper=0.86)
        for side in (-1, 1):
            i.box(side * 0.31, 0, 0.62, 0.07, 0.5, 0.07, c.WOOD, bevel=0.0, bottom=True)
            i.box(side * 0.31, -0.2, 0.42, 0.06, 0.06, 0.2, c.WOOD, bevel=0.0)
    furniture.table(i, 1.45, 1.95, F, 1.05, 0.62, 0.74, turn=-8, color=c.PALE_WOOD)
    # The abacus: a frame with beads on its wires. It stands so that the class can count with it.
    with i.placed(1.45, 1.98, F + 0.74, turn=-8, tilt=-12):
        for side in (-1, 1):
            i.box(side * 0.4, 0, 0, 0.06, 0.07, 0.62, c.DARK_WOOD, bevel=0.0)
        for z_ in (0.0, 0.56):
            i.box(0, 0, z_, 0.86, 0.08, 0.06, c.DARK_WOOD, bevel=0.0, bottom=True)
        for row, tone in enumerate((c.RED, c.YELLOW, c.TEAL, c.RED)):
            level = 0.13 + row * 0.12
            i.beam((-0.38, 0, level), (0.38, 0, level), 0.015, 0.015, c.BRONZE, ends=False)
            split = (4, 2, 5, 3)[row]
            for k in range(7):
                x = -0.33 + k * 0.075 + (0.16 if k >= split else 0)
                i.rod((x - 0.028, 0, level), (x + 0.028, 0, level), 0.048, tone, sides=6)
    _capsa(i, -1.35, 2.4, F)
    _tablet(i, 0.62, 2.35, z, 20)


def _capsa(i, x, y, z, size=1.0):
    """The round box in which Romans carried their scrolls."""
    with i.placed(x, y, z, scale=size):
        i.lathe(0, 0, 0, [(0.24, 0), (0.24, 0.4), (0.2, 0.4), (0.2, 0.3)], c.DARK_RED, sides=10, smooth=False)
        for level in (0.05, 0.3):
            i.lathe(0, 0, level, [(0.24, 0), (0.255, 0.01), (0.255, 0.05), (0.24, 0.06)], c.BRONZE, sides=10, top=False)
        for k in range(5):
            a = k * math.tau / 5
            i.rod((math.cos(a) * 0.11, math.sin(a) * 0.11, 0.28), (math.cos(a) * 0.13, math.sin(a) * 0.13, 0.52 + (k % 2) * 0.05), 0.05, c.LINEN, sides=6, end_color=c.WOOD[0])


def _back_wall(i):
    """A painted map of the sea, the first letters, and shelves with scrolls."""
    y = Y1 - 0.3
    with i.placed(0.0, y - 0.03, 1.72):
        i.box(0, 0, 0, 2.2, 0.06, 1.24, c.DARK_WOOD, bevel=0.0, bottom=True)
        i.box(0, -0.035, 0.07, 2.04, 0.03, 1.1, c.TEAL, bevel=0.0, bottom=True)
        # Europe with Iberia, Italy and Greece above, Africa below, and three islands.
        north = [(-1.0, 1.15), (-1.0, 0.62), (-0.86, 0.5), (-0.66, 0.56), (-0.56, 0.78), (-0.3, 0.84), (-0.14, 0.72), (0.04, 0.44), (0.12, 0.5), (0.0, 0.76), (0.14, 0.86), (0.28, 0.7), (0.36, 0.46), (0.46, 0.5), (0.48, 0.74), (0.64, 0.82), (1.0, 0.78), (1.0, 1.15)]
        south = [(-1.0, 0.09), (1.0, 0.09), (1.0, 0.42), (0.86, 0.36), (0.78, 0.26), (0.3, 0.22), (0.02, 0.2), (-0.14, 0.36), (-0.6, 0.36), (-1.0, 0.3)]
        _land(i, north, 0.062)
        _land(i, south, 0.062)
        for x, z, w, h in ((-0.32, 0.55, 0.07, 0.13), (-0.02, 0.36, 0.15, 0.08), (0.46, 0.36, 0.17, 0.05)):
            i.face([(x - w / 2, -0.062, z), (x + w / 2, -0.062, z), (x + w / 2, -0.062, z + h), (x - w / 2, -0.062, z + h)], c.GRAIN)
        i.box(-0.12, -0.06, 0.66, 0.06, 0.02, 0.06, c.RED, bevel=0.0, bottom=True)
    with i.placed(-2.3, y - 0.03, 1.62):
        i.box(0, 0, 0, 1.3, 0.06, 0.62, c.WOOD, bevel=0.0, bottom=True)
        i.box(0, -0.035, 0.07, 1.16, 0.03, 0.48, c.WHITE, bevel=0.0, bottom=True)
        letters(i, "ABC", 0, -0.06, 0.16, 0.3, c.DARK_RED)
    furniture.shelf(i, -2.4, y - 0.2, F, w=1.5, h=1.25, d=0.36, rows=3, goods=lambda p, x, y_, z: _scroll(p, x, y_, z, "y", 0.3))
    furniture.lamp(i, 3.0, 2.7, F)
    furniture.chest(i, 2.2, 2.72, F, 0.85)
    _capsa(i, -3.0, 1.7, F, 0.9)


def _land(part, points, out):
    """A coast on the map. The shape is not convex, so it is drawn as upright strips."""
    marks = sorted({p[0] for p in points})
    for a, b in zip(marks, marks[1:]):
        middle = (a + b) / 2
        cuts = []
        for p, q in zip(points, points[1:] + points[:1]):
            if min(p[0], q[0]) < middle < max(p[0], q[0]):
                at = [p[1] + (q[1] - p[1]) * (x - p[0]) / (q[0] - p[0]) for x in (a, b)]
                cuts.append(at)
        cuts.sort(key=sum)
        for low, high in zip(cuts[::2], cuts[1::2]):
            part.face([(a, -out, low[0]), (b, -out, low[1]), (b, -out, high[1]), (a, -out, high[0])], c.GRAIN)


def _site(m, corners):
    one, two, three = m.stages
    shape = stages.Shape(corners, H, RISE)
    stages.marked(one, -X, PORCH, X, Y1)
    stages.first_stones(one, shape)
    for part, share in ((two, 0.5), (three, 1.0)):
        part.box(0, (Y0 + Y1) / 2, 0, X * 2 + 0.2, Y1 - Y0 + 0.2, 0.19, c.STONE[1], bevel=0.0)
        part.box(0, (PORCH + Y0) / 2 - 0.2, 0, X * 2 + 0.1, Y0 - PORCH + 0.3, F, c.STONE, bevel=0.0)
        piers = [0.0, *(v for u, w in HOLES for v in (u - w / 2, u + w / 2)), X * 2]
        for n, (a, e) in enumerate(zip(corners, corners[1:] + corners[:1])):
            full = math.dist(a, e)
            spans = list(zip(piers[::2], piers[1::2])) if n == 0 else [(full * k / 4, full * (k + 1) / 4) for k in range(4)]
            with part.along(a, e):
                for low, high in spans:
                    _courses(part, low, high, (H - 0.19) * share * (part.rng.uniform(0.75, 1.1) if share < 1 else 1))
        for x in (-3.3, -1.15, 1.15, 3.3):
            tall = 2.24 if share == 1 else part.rng.uniform(0.5, 1.4)
            part.lathe(x, PORCH, F, [(0.24, 0), (0.24, 0.1), (0.17, 0.13), (0.15, tall)], c.MARBLE, sides=8)
    # The lintels close the openings of the front, and the wood of both roofs follows.
    for u, w in HOLES:
        three.box(u - X, Y0 + 0.16, 2.62, w + 0.04, 0.29, H - 2.63, c.WOOD, bevel=0.0, bottom=True)
    stages.frame(three, shape)
    three.beam((-X, PORCH, 2.49), (X, PORCH, 2.49), 0.24, 0.22, c.WOOD)
    for k in range(6):
        x = -X + 0.25 + k * (X * 2 - 0.5) / 5
        three.beam((x, PORCH - 0.3, 2.61), (x, Y0 + 0.02, 2.92), 0.1, 0.13, c.PALE_WOOD)
    stages.boards(two, corners[3], corners[0], H * 0.5)
    stages.goods(two, *shape.box)


def _courses(part, low, high, height, thick=0.32):
    rows = max(3, round(height / 0.5))
    for row in range(rows):
        color = c.STONE if row % 3 == 0 else c.BRICK
        part.box((low + high) / 2, thick / 2, 0.19 + row * height / rows, high - low - 0.012, thick - (row % 2) * 0.03, height / rows - 0.012, color, bevel=0.0)
