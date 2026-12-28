"""A small temple: a high base with stairs, painted columns, a carved gable and a god in the room."""

import math

from kit import furniture, palette as c, props, roofs, stages, walls

W, FRONT, BACK = 3.7, -5.4, 5.4  # half the width, and the two ends of the base
BASE, TOP = 1.5, 6.0
CELL = (-3.0, -1.2, 3.0, 4.9)


def build(m):
    b = m.body
    _base(b)
    _fires(b)
    corners = walls.rectangle(*CELL)
    plaster = [(0.85, c.RED), (0.95, c.YELLOW), (9, c.WHITE)]
    gate = walls.Opening(3.0, 1.7, 2.9, 0.02, "door", False, dict(leaves=2, open=82, step=False, trim=c.MARBLE, color=c.DARK_WOOD))
    with b.placed(0, 0, BASE):
        walls.enclosure(b, corners, TOP - BASE - 0.55, [[gate], [walls.slit(3.1, z=2.9)], [], [walls.slit(3.0, z=2.9)]], plaster, [(1.1, c.RED), (1.2, c.YELLOW), (9, c.WHITE)], thick=0.35)
        # Flat columns on the walls continue the rhythm of the front.
        for i, count in ((1, 4), (2, 4), (3, 4)):
            a, e = corners[i], corners[(i + 1) % 4]
            with b.along(a, e):
                for k in range(count):
                    u = 0.24 + (math.dist(a, e) - 0.48) * k / (count - 1)
                    b.box(u, -0.03, 0, 0.44, 0.16, 0.22, c.MARBLE, bevel=0.0)
                    b.box(u, -0.02, 0.22, 0.34, 0.12, 3.3, c.MARBLE, bevel=0.0)
                    b.box(u, -0.04, 3.52, 0.48, 0.18, 0.43, c.MARBLE, bevel=0.0, taper=1.25, bottom=True)
        height = TOP - BASE - 0.55
        for x in (-3.05, -1.05, 1.05, 3.05):
            furniture.column(b, x, FRONT + 1.85, 0, height, 0.27, base=c.RED, sides=12, leaves=True)
        for x in (-3.05, 3.05):
            furniture.column(b, x, FRONT + 3.75 - 0.5, 0, height, 0.27, base=c.RED, sides=12, leaves=True)
    _roof(m)
    _altar(b)
    with b.indoors():
        x0, y0, x1, y1 = CELL
        furniture.paving(b, x0 + 0.3, y0 + 0.3, x1 - 0.3, y1 - 0.3, BASE + 0.02, 0.6, check=(c.MOSAIC[:1], [c.ROSE]), border=[c.DARK_RED])
    _cell(m.interior)
    m.marker("Door", 0, FRONT - 2.6, 0)
    # They hang on the wall beside the door, because the beam over the columns goes away with the roof.
    for n, x in enumerate((-1.95, 1.95), 1):
        m.marker(f"Banner{n}", x, CELL[1] - 0.13, BASE + 3.3)
    # People pray at the altar outside, before the god, and between the columns.
    floor = BASE + 0.02
    m.work(
        (-3.15, FRONT - 2.55, 0, 90), (0, 1.4, floor, 180), (-2.0, FRONT - 1.6, 0, 0),
        (-1.0, 1.4, floor, 180), (1.0, 1.4, floor, 180), (0.95, -2.3, floor, 180), (-0.95, -2.3, floor, 180),
        (-1.4, 0.2, floor, 180), (1.4, 0.2, floor, 180),
        # The way to the god stays free, so the others stand at its sides.
        (-2.2, -2.75, floor, 180), (2.2, -2.75, floor, 180), (-1.95, 2.45, floor, 180), (1.95, 2.45, floor, 180),
        (1.5, FRONT - 1.6, 0, 180), (2.7, FRONT - 1.7, 0, 180), (2.1, FRONT - 2.6, 0, 180),
    )
    m.marker("Store", 2.3, 3.0, BASE + 0.02)
    _site(m.stages)


def _site(parts):
    """First the ditch, then the high base with the feet of the columns, then columns, walls and wood."""
    one, two, three = parts
    stages.marked(one, -W, FRONT, W, BACK)
    stages.first_stones(one, stages.Shape(walls.rectangle(-W, FRONT + 1.2, W, BACK), 1, 1))
    height = TOP - BASE - 0.55
    for part, tall in ((two, 0.75), (three, height)):
        _base(part)
        for x, y in [(x, FRONT + 1.85) for x in (-3.05, -1.05, 1.05, 3.05)] + [(-3.05, FRONT + 3.25), (3.05, FRONT + 3.25)]:
            part.lathe(x, y, BASE, [(0.38, 0), (0.38, 0.16), (0.28, 0.24), (0.27, tall * 0.5), (0.24, tall - 0.3), (0.36, tall)] if tall > 1 else [(0.38, 0), (0.38, 0.16), (0.28, 0.24), (0.28, tall)], c.MARBLE, sides=10)
    with two.placed(0, 0, BASE):
        stages.goods(two, *CELL)
    for x, y in ((-1.9, -2.4), (0.2, -2.3), (1.9, -2.5)):
        two.lathe(x, y, BASE, [(0.3, 0), (0.3, 0.55)], c.MARBLE, sides=10, smooth=False)
    stages.boards(two, (W, FRONT + 1.2), (W, BACK), 2.0)
    cell = stages.Shape(walls.rectangle(*CELL), height, 1.7, "none", (0, None))
    with three.placed(0, 0, BASE):
        stages.walls(three, cell, 1.0)
    for x in (-3.05, 3.05):
        three.beam((x, FRONT + 1.5, TOP - 0.42), (x, BACK - 0.4, TOP - 0.42), 0.5, 0.26, c.MARBLE)
    three.beam((-3.3, FRONT + 1.85, TOP - 0.42), (3.3, FRONT + 1.85, TOP - 0.41), 0.5, 0.26, c.MARBLE)
    stages.frame(three, stages.Shape(walls.rectangle(-3.35, FRONT + 1.5, 3.35, BACK - 0.4), TOP - 0.2, 1.85, "y"))


def _base(b):
    """The podium: a foot, a wall of large stones and a rim."""
    middle, depth = (FRONT + 1.2 + BACK) / 2, BACK - FRONT - 1.2
    b.box(0, middle, 0, W * 2 + 0.3, depth + 0.3, 0.26, c.STONE[1], bevel=0.06)
    b.box(0, middle, 0.2, W * 2 - 0.1, depth - 0.1, BASE - 0.38, c.STONE[2], bevel=0.0)
    corners = walls.rectangle(-W + 0.05, FRONT + 1.25, W - 0.05, BACK - 0.05)
    for i in range(1, 4):
        a, e = corners[i], corners[(i + 1) % 4]
        length = math.dist(a, e)
        with b.along(a, e):
            for row in range(2):
                count = round(length / 1.25)
                for k in range(count + row):
                    low = max(0, (k - row * 0.5) * length / count)
                    high = min(length, (k + 1 - row * 0.5) * length / count)
                    b.box((low + high) / 2, 0.0, 0.27 + row * 0.5, high - low - 0.035, 0.09, 0.475, c.STONE, bevel=0.0)
    b.box(0, middle, BASE - 0.2, W * 2 + 0.26, depth + 0.26, 0.2, c.MARBLE, bevel=0.05, bottom=True)
    # The stairs lie between two low walls with fire bowls.
    furniture.steps(b, 0, FRONT + 1.2, BASE, 4.9, 8, rise=0.1875, run=0.3, color=c.MARBLE)
    for x in (-3.05, 3.05):
        b.box(x, FRONT + 0.1, 0, 1.15, 2.3, BASE - 0.25, c.STONE, bevel=0.0)
        b.box(x, FRONT + 0.1, BASE - 0.25, 1.32, 2.45, 0.2, c.MARBLE, bevel=0.05, bottom=True)


def _fires(b):
    for x in (-3.05, 3.05):
        b.lathe(x, FRONT - 0.45, BASE - 0.05, [(0.24, 0), (0.1, 0.1), (0.08, 0.5), (0.36, 0.72), (0.4, 0.8), (0.33, 0.8), (0.2, 0.72)], c.BRONZE, sides=10, crease={4, 5})
        furniture.fire(b, x, FRONT - 0.45, BASE + 0.62, 0.42)
        props.cypress(b, x * 1.42, FRONT + 0.4, 0, 3.6, 0.9)


def _roof(m):
    r = m.roof
    front, back = FRONT + 1.35, BACK - 0.3
    y, depth = (front + back) / 2, back - front
    z = TOP - 0.55
    # The beam over the columns: marble, a painted band and small teeth.
    for x in (-3.05, 3.05):
        r.box(x, y, z, 0.62, depth, 0.26, c.MARBLE, bevel=0.0, bottom=True)
        r.box(x, y, z + 0.26, 0.56, depth - 0.05, 0.24, c.TEAL, bevel=0.0)
    for end in (front + 0.31, back - 0.31):
        r.box(0, end, z, 6.7, 0.62, 0.26, c.MARBLE, bevel=0.0, bottom=True)
        r.box(0, end, z + 0.26, 6.65, 0.56, 0.24, c.TEAL, bevel=0.0)
    for k in range(9):
        x = -3.0 + k * 0.75
        r.box(x, front + 0.03, z + 0.3, 0.2, 0.07, 0.16, c.YELLOW, bevel=0.0)
    for side in (-1, 1):
        for k in range(12):
            r.box(side * 3.35, front + 0.5 + k * (depth - 1) / 11, z + 0.3, 0.07, 0.2, 0.16, c.YELLOW, bevel=0.0)
    r.box(0, y, z + 0.5, 7.1, depth + 0.4, 0.16, c.MARBLE, bevel=0.04, bottom=True)
    top, rise, half = z + 0.66, 1.75, 3.4
    with r.placed(0, y, 0, turn=-90):
        roofs.gable_roof(r, -depth / 2, -half, depth / 2, half, top, rise, eave=0.3, side=0.32, col=0.54, row=0.76, wall=c.RED, trim=c.MARBLE, vent=False)
    # The carved gable: a wreath between two waves, a rim, and gold leaves on the corners.
    with r.placed(0, front - 0.02, top):
        with r.placed(0, -0.02, 0.62, tilt=90):
            r.lathe(0, 0, 0, [(0.48, 0), (0.48, 0.08), (0.36, 0.1), (0.34, 0.03)], c.YELLOW, sides=14, smooth=False)
            r.lathe(0, 0, 0.03, [(0.2, 0), (0.17, 0.09), (0.05, 0.12)], c.BRONZE, sides=8)
        for side in (-1, 1):
            for k in range(3):
                x = side * (0.8 + k * 0.52)
                r.lathe(x, 0.0, 0.1, [(0.02, 0), (0.19 - k * 0.03, 0.12), (0.15 - k * 0.03, 0.36 - k * 0.07), (0.02, 0.56 - k * 0.11)], c.YELLOW, sides=5, smooth=False)
    ridge_z = top + rise + 0.2
    for x, z_, s in ((0, ridge_z, 1.0), (-3.6, top + 0.02, 0.7), (3.6, top + 0.02, 0.7)):
        with r.placed(x, front - 0.22, z_, scale=s):
            r.box(0, 0, 0, 0.36, 0.26, 0.14, c.MARBLE, bevel=0.0)
            for lean, tall in ((-48, 0.42), (-24, 0.56), (0, 0.68), (24, 0.56), (48, 0.42)):
                with r.placed(0, 0, 0.1, roll=lean):
                    r.lathe(0, 0, 0, [(0.03, 0), (0.09, tall * 0.55), (0.015, tall)], c.YELLOW, sides=5, smooth=False)


def _altar(b):
    y = FRONT - 2.55
    b.box(-1.9, y, 0, 1.3, 1.0, 0.18, c.STONE, bevel=0.04)
    b.box(-1.9, y, 0.18, 0.95, 0.68, 0.72, c.MARBLE, bevel=0.03)
    b.box(-1.9, y, 0.9, 1.15, 0.86, 0.14, c.MARBLE, bevel=0.04, bottom=True)
    furniture.fire(b, -1.9, y, 1.03, 0.45)
    b.box(-1.9, y - 0.35, 0.42, 0.5, 0.05, 0.2, c.YELLOW, bevel=0.0, bottom=True)
    props.basket(b, -1.0, y + 0.1, 0, 0.5)


def _cell(i):
    z = BASE + 0.02
    furniture.rug(i, 0, 1.4, z, 1.3, 3.2)
    # The god: a painted statue with a bronze spear, on a high base.
    i.box(0, 3.75, z, 1.9, 1.35, 0.25, c.STONE, bevel=0.04)
    i.box(0, 3.75, z + 0.25, 1.35, 1.0, 0.8, c.MARBLE, bevel=0.05)
    i.box(0, 3.22, z + 0.5, 0.8, 0.05, 0.3, c.YELLOW, bevel=0.0)
    with i.placed(0, 3.75, z + 1.05):
        i.lathe(0, 0, 0, [(0.4, 0), (0.33, 0.35), (0.3, 0.8), (0.24, 1.05), (0.36, 1.42), (0.3, 1.58), (0.11, 1.66), (0.1, 1.74)], c.WHITE, sides=10)
        i.lathe(0, 0, 1.7, [(0.1, 0), (0.17, 0.1), (0.18, 0.24), (0.1, 0.38)], c.ROSE, sides=9)
        i.lathe(0, 0.02, 1.9, [(0.2, 0), (0.2, 0.06), (0.1, 0.24)], c.YELLOW, sides=9, smooth=False)
        i.beam((-0.33, 0, 1.45), (-0.62, -0.2, 1.05), 0.13, 0.13, c.ROSE)
        i.beam((-0.62, -0.2, 1.05), (-0.62, -0.25, 1.5), 0.11, 0.11, c.ROSE)
        i.beam((0.33, 0, 1.45), (0.5, -0.3, 1.05), 0.13, 0.13, c.ROSE)
        i.rod((-0.62, -0.28, 0), (-0.62, -0.28, 2.35), 0.03, c.BRONZE, sides=6)
        i.lathe(-0.62, -0.28, 2.35, [(0.07, 0), (0.01, 0.28)], c.YELLOW, sides=4)
        i.box(0.16, -0.18, 0.75, 0.4, 0.42, 0.55, c.RED, bevel=0.1, taper=0.7)
    for x in (-1.7, 1.7):
        furniture.column(i, x, 3.4, z, 3.2, 0.17, base=c.DARK_RED, sides=8)
        furniture.lamp(i, x * 0.68, 2.6, z)
        furniture.bench(i, x * 1.33, 0.9, z, 1.6, turn=90, color=c.MARBLE)
    furniture.table(i, 0, 2.3, z, 1.2, 0.6, 0.8, stone=True)
    props.pot(i, -0.3, 2.3, z + 0.8, 0.25, c.BRONZE)
    props.basket(i, 0.25, 2.3, z + 0.8, 0.38)
    for y in (3.9, 4.3):
        props.amphora(i, 2.35, y, z, 0.85)
    furniture.chest(i, -2.2, 4.1, z, 0.9, turn=90)
