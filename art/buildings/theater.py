"""A small theater: a half circle of seats that opens to a low stage with a painted wall behind it."""

import math

from kit import furniture, palette as c, props, roofs, stages, walls
from kit.mesh import STONE

CY = 0.75  # the middle of the half circle. The seats lie before it, the stage behind it
INNER, DEEP, STEP, ROWS = 2.75, 0.8, 0.34, 5  # a person climbs a step of 0.35 m at most
WALL = 7.3  # the radius of the outer wall
RING = 2.35  # its height
GATE = 0.8  # half the width of the way in
STAGE = 0.62  # the height of the boards
SY0, SY1, HOUSE = CY + 1.25, CY + 3.35, CY + 5.45  # the front of the stage, its painted wall, and the back of the house
SX, TOP = 5.6, 4.5
F = 0.02


def build(m):
    b = m.body
    _orchestra(b)
    _seats(b, ROWS)
    _way_in(b)
    _arcade(b)
    _masks(b)
    _stage(b)
    _house(m)
    _painted_wall(b)
    _interior(m.interior)
    m.marker("Door", 0, CY - WALL - 1.4, 0)
    m.work(*_actors(), *_guests())
    m.marker("Store", 3.9, HOUSE - 1.0, STAGE)
    _site(m.stages)


def _actors():
    """Three actors on the stage and a musician before it. They look to the guests."""
    y = (SY0 + SY1) / 2
    return [(0, y - 0.3, STAGE, 0), (-1.9, y, STAGE, 25), (1.9, y, STAGE, -25), (-1.75, CY + 0.2, F, 20)]


def _guests():
    """Two guests in each of the four blocks of each row. Each one looks to the middle of the stage."""
    places = []
    for row in range(ROWS):
        r = INNER + DEEP * row - 0.2  # the feet rest before the seat, on the row below
        for block, middle in enumerate((-157, -116, -64, -23)):
            for side in (-1, 1):
                # The blocks at the way in are shorter in the low rows.
                a = math.radians(middle + side * (7.5 + row * 0.35) + (-4 if block == 1 else 4 if block == 2 else 0) * (row < 2))
                x, y = math.cos(a) * r, CY + math.sin(a) * r
                places.append((x, y, F + STEP * row, math.degrees(math.atan2(-x, y - SY0 - 0.8))))
    return places


def _at(r, degrees, z):
    a = math.radians(degrees)
    return (math.cos(a) * r, CY + math.sin(a) * r, z)


def _cut(r, x):
    """The angle where the circle r meets the way in, in degrees before or after -90."""
    return math.degrees(math.asin(x / r))


# --- the seats ---------------------------------------------------------------------------------------


def _orchestra(b):
    """A round floor of colored stone, and paved ways to the gates."""
    tones = (c.MOSAIC[1], c.MOSAIC[0], c.ROSE, c.MARBLE[0])
    rings = [0.0, 0.55, 1.15, 1.9, INNER + 0.05]
    for n, (low, high) in enumerate(zip(rings, rings[1:])):
        for k in range(24):
            a, e = -180 + k * 7.5, -180 + (k + 1) * 7.5
            points = [_at(low, a, F), _at(high, a, F), _at(high, e, F), _at(low, e, F)] if n else [(0, CY, F), _at(high, a, F), _at(high, e, F)]
            with b.floor_of(STONE):
                b.face(points, b.pick(tones[n] if n < 3 or k % 2 else c.OCHRE, 0.03))
    furniture.paving(b, -7.0, CY, 7.0, SY0 + 0.05, F, 0.75, colors=[c.STONE[0], c.STONE[1], c.STONE[3]])
    furniture.paving(b, -GATE, CY - WALL - 0.55, GATE, CY - INNER, F - 0.008, 0.8, colors=[c.STONE[0], c.STONE[1]])


def _seats(part, rows, plain=False):
    """Steps of stone. The first row is marble, for the people of the council."""
    count = 12  # pieces of each side of the way in
    for row in range(rows):
        r, z = INNER + DEEP * row, F + STEP * (row + 1)
        out, lip = r + DEEP + (0.12 if row == ROWS - 1 else 0), r - 0.05  # the seat stands out over the feet before it
        # Each line is a strip from one circle to another: the top, the edge, its lower side and the front.
        strips = [((out, z), (lip, z), 1.0), ((lip, z), (lip, z - 0.1), 1.0), ((lip, z - 0.1), (r, z - 0.1), 0.9), ((r, z - 0.1), (r, z - STEP), 0.9)]
        if row == rows - 1 and rows < ROWS:  # on the building site, no outer wall hides the back
            strips.append(((out, 0), (out, z), 0.9))
        for side in (-1, 1):
            for k in range(count):
                shade = part.pick(c.MARBLE if row == 0 and not plain else c.STONE, 0.03)
                low, high = (k, k + 1) if side > 0 else (k + 1, k)
                for one, two, dark in strips:
                    points = []
                    for (radius, height), n in ((one, low), (one, high), (two, high), (two, low)):
                        turn = _cut(radius, GATE) + (90 - _cut(radius, GATE)) * n / count
                        points.append(_at(radius, -90 + side * turn, height))
                    part.face(points, tuple(v * dark for v in shade))
    # A wall closes each end of the half circle. Without it, the ground shows under the seats.
    for side in (-1, 1):
        for row in range(rows):
            low = INNER + DEEP * row - 0.05
            high = low + DEEP + (0.35 if row == ROWS - 1 else 0)
            part.box(side * (low + high) / 2, CY + 0.07, 0, high - low, 0.2, F + STEP * (row + 1) + 0.07, c.MARBLE, bevel=0.0)
    _stairs(part, rows)
    if not plain:
        _cushions(part)


def _stairs(part, rows):
    """Half steps between the blocks of seats."""
    for angle in (-137, -43):
        for row in range(rows):
            x, y, z = _at(INNER + DEEP * row - 0.22, angle, F + STEP * row)
            with part.placed(x, y, z, turn=angle + 90):
                part.box(0, 0, 0, 0.78, 0.32, STEP / 2, c.BLOCK, bevel=0.0)


def _cushions(part):
    """Colored cushions lie between the places of the guests, and a guest left a basket."""
    for row, angle, tone in ((0, -172, c.RED), (0, -120, c.RED), (0, -60, c.RED), (0, -8, c.RED), (1, -174, c.TEAL), (2, -116, c.YELLOW), (3, -9, c.RED), (3, -103, c.TEAL), (4, -64, c.YELLOW), (4, -116, c.RED), (4, -6, c.BLUE)):
        x, y, z = _at(INNER + DEEP * row + 0.3, angle, F + STEP * (row + 1))
        with part.placed(x, y, z, turn=angle + 90 + part.rng.uniform(-8, 8)):
            part.box(0, 0, 0, 0.42, 0.4, 0.09, tone, bevel=0.035)
    props.basket(part, *_at(INNER + DEEP * 4 + 0.42, -173, F + STEP * 5), 0.36)


# --- the outer wall ----------------------------------------------------------------------------------


def _way_in(b, rows=ROWS + 1):
    """Two walls hold the seats beside the way in. They rise with the rows."""
    for side in (-1, 1):
        for row in range(rows):
            low = INNER + DEEP * row
            high = low + DEEP if row < ROWS else WALL + 0.1
            tall = F + STEP * min(row + 1, ROWS) + 0.1 if row < ROWS else RING
            b.box(side * (GATE + 0.12), CY - (low + high) / 2, 0, 0.24, high - low - 0.01, tall, c.CREAM if row < ROWS else c.MARBLE, bevel=0.0)


def _bays():
    """The corners of the outer wall: six bays on each side of the way in."""
    for side in (-1, 1):
        start = _cut(WALL, GATE + 0.24)
        turns = [start + (90 - start) * n / 6 for n in range(7)]
        for n, (a, e) in enumerate(zip(turns, turns[1:])):
            low, high = (a, e) if side > 0 else (-e, -a)
            yield side, n, _at(WALL, -90 + low, 0)[:2], _at(WALL, -90 + high, 0)[:2], -90 + (low + high) / 2


def _arcade(b):
    bands = [(0.7, c.RED), (0.8, c.YELLOW), (9, c.CREAM)]
    for side, n, a, e, turn in _bays():
        length = math.dist(a, e)
        half = math.degrees(math.asin(length / 2 / WALL))
        with b.floor_of(STONE):
            b.face([_at(WALL - 0.45, turn - half, 0.012), _at(WALL + 0.4, turn - half, 0.012), _at(WALL + 0.4, turn + half, 0.012), _at(WALL - 0.45, turn + half, 0.012)], b.pick(c.STONE))
        walls.partition(b, a, e, RING, [walls.gap(length / 2, 1.05, 1.82, 0.001, arch=True)], bands, thick=0.3, step=3.0, cut=c.STONE[1])
        with b.along(a, e):
            # A dark red wall closes each arch, so nobody sees the empty space under the seats.
            b.face([(-0.05, 0.34, 0), (length + 0.05, 0.34, 0), (length + 0.05, 0.34, RING), (-0.05, 0.34, RING)], b.pick(c.RED, 0.03))
            b.face([(length + 0.05, 0.35, 1.5), (-0.05, 0.35, 1.5), (-0.05, 0.35, RING), (length + 0.05, 0.35, RING)], b.pick(c.CREAM, 0.03))
            for x in (0.0, length) if n == 5 else (0.0,) if side > 0 else (length,):
                b.box(x, -0.16, 0, 0.42, 0.3, 0.26, c.STONE, bevel=0.0)
                b.box(x, -0.14, 0.26, 0.3, 0.2, RING - 0.46, c.MARBLE, bevel=0.0)
                b.box(x, -0.16, RING - 0.22, 0.42, 0.28, 0.2, c.MARBLE, bevel=0.0, bottom=True)
            b.box(length / 2, 0.08, RING, length + 0.1, 0.62, 0.17, c.MARBLE, bevel=0.03, bottom=True)
        if n in (1, 3, 5):
            x, y, _ = _at(WALL - 0.02, turn, 0)
            if n == 3:
                props.amphora(b, x, y - 0.1, 0, 0.85)
            else:
                props.potted(b, x, y - 0.12, 0, 0.44, 1.5)
        if n % 2 == 1:
            x, y, _ = _at(WALL - 0.08, turn + 7.5 * side, 0)
            b.rod((x, y, RING + 0.15), (x, y, RING + 2.1), 0.045, c.DARK_WOOD, sides=6)
            b.lathe(x, y, RING + 2.1, [(0.07, 0), (0.07, 0.07), (0.01, 0.2)], c.YELLOW, sides=6)
            with b.placed(x, y - 0.03, 0):
                b.beam((-0.3, 0, RING + 1.98), (0.3, 0, RING + 1.98), 0.04, 0.04, c.DARK_WOOD)
                props.pennant(b, 0, -0.03, RING + 1.98, 0.5, 1.15, color=(c.RED, c.TEAL, c.RED)[n // 2])


def _masks(b):
    """The laughing and the weeping mask over the way in tell from far what this house is."""
    front = CY - WALL
    for side in (-1, 1):
        b.box(side * (GATE + 0.3), front - 0.1, 0, 0.62, 0.62, 3.0, c.MARBLE, bevel=0.04)
        b.box(side * (GATE + 0.3), front - 0.1, 0.0, 0.74, 0.74, 0.34, c.STONE, bevel=0.04)
    b.box(0, front - 0.1, 3.0, 3.1, 0.72, 0.3, c.MARBLE, bevel=0.04, bottom=True)
    b.box(0, front - 0.1, 3.3, 2.7, 0.5, 0.12, c.RED, bevel=0.0)
    for x, happy, tone in ((-0.62, True, c.YELLOW), (0.62, False, c.WHITE)):
        with b.placed(x, front - 0.12, 4.0, turn=-6 if happy else 6):
            mask(b, happy, tone, 1.0)
    b.lathe(0, front - 0.1, 3.42, [(0.16, 0), (0.1, 0.1), (0.2, 0.3), (0.04, 0.55)], c.LEAF, sides=7, smooth=False)


def mask(part, happy, tone, size):
    """A mask of a play, 1.1 m high. It looks to -y, and its middle is the origin."""
    with part.placed(0, 0, 0, scale=size):
        outline = [(0.0, -0.58), (0.26, -0.5), (0.43, -0.24), (0.5, 0.1), (0.44, 0.4), (0.24, 0.56), (0.0, 0.6), (-0.24, 0.56), (-0.44, 0.4), (-0.5, 0.1), (-0.43, -0.24), (-0.26, -0.5)]
        rings = [[(x * k, y, z * k) for x, z in outline] for y, k in ((0.1, 0.94), (-0.05, 1.0), (-0.16, 0.86), (-0.22, 0.6))]
        part.loft(rings, lambda *_: tone, bottom=True, crease={1})
        # From behind, a mask is hollow, and a piece of wood holds it.
        back = [(x * 0.76, z * 0.76) for x, z in outline]
        part.loft([[(x, y, z) for x, z in back] for y in (0.112, 0.09)], lambda *_: c.SOOT, top=False, bottom=True)
        part.beam((0, 0.14, -0.56), (0, 0.14, 0.52), 0.09, 0.06, c.WOOD, up=(0, 1, 0))
        part.beam((-0.42, 0.13, 0.1), (0.42, 0.13, 0.1), 0.08, 0.05, c.WOOD, up=(0, 1, 0))
        # The hair, the brows, the nose and the open mouth lie on the face.
        hair = c.DARK_RED if happy else c.TEAL
        for k in range(7):
            a = math.pi * (0.1 + 0.8 * k / 6)
            part.lump(math.cos(a) * 0.47, -0.02, 0.06 + math.sin(a) * 0.46, (0.25, 0.3, 0.24), hair, sides=6, small=True)
        for side in (-1, 1):
            # Happy brows go up like a bow, sad ones hang down at their ends.
            near, far = (0.33, 0.31) if happy else (0.36, 0.2)
            part.beam((side * 0.1, -0.25, near), (side * 0.36, -0.2, far), 0.07, 0.06, hair, up=(0, -1, 0))
            with part.placed(side * 0.2, -0.2, 0.13, tilt=90):
                part.lathe(0, 0, 0, [(0.09, 0), (0.085, 0.05)], c.SOOT, sides=8)
        part.beam((0, -0.24, 0.16), (0, -0.28, -0.08), 0.1, 0.1, tone, up=(0, -1, 0))
        # A play needs a loud voice, so the mouth is a wide hole: a bowl for joy, a bow for tears.
        curve = [(math.cos(a) * 0.29, math.sin(a) * 0.23) for a in (math.pi * k / 6 for k in range(7))]
        top = [(x, -0.38 + z) for x, z in curve] if not happy else [(x, -0.16 - z) for x, z in curve[::-1]]
        ring = [[(x, y, z) for x, z in top] for y in (-0.17, -0.245)]
        part.loft(ring, lambda *_: c.SOOT, smooth=False)


# --- the stage ---------------------------------------------------------------------------------------


def _stage(b):
    middle, deep = (SY0 + SY1) / 2, SY1 - SY0
    b.box(0, middle, 0, SX * 2, deep, STAGE - 0.04, c.DARK_RED, bevel=0.0)
    count, wide = 26, SX * 2 / 26
    for k in range(count):
        x = -SX + wide * (k + 0.5)
        b.face([(x - wide / 2, SY0 - 0.06, STAGE), (x + wide / 2, SY0 - 0.06, STAGE), (x + wide / 2, SY1, STAGE), (x - wide / 2, SY1, STAGE)], b.pick(c.PALE_WOOD, 0.07))
    b.box(0, SY0 - 0.02, STAGE - 0.12, SX * 2 + 0.08, 0.14, 0.112, c.WOOD, bevel=0.0, bottom=True)
    # Small painted niches along the front, and steps at both sides.
    for k in range(8):
        x = -4.55 + k * 1.3
        b.box(x, SY0 - 0.01, 0.07, 0.8, 0.06, 0.38, (c.YELLOW, c.TEAL)[k % 2], bevel=0.0, bottom=True)
    for x in (-3.25, 3.25):
        b.box(x, SY0 - 0.24, 0, 1.0, 0.36, 0.31, c.MARBLE, bevel=0.03)
    # Things of the play: an altar, a painted tree and a small ship.
    b.lathe(3.6, middle + 0.25, STAGE, [(0.32, 0), (0.24, 0.1), (0.22, 0.6), (0.32, 0.72), (0.3, 0.8)], c.MARBLE[0], sides=9)
    furniture.fire(b, 3.6, middle + 0.25, STAGE + 0.78, 0.3)
    with b.placed(-4.1, middle + 0.35, STAGE, turn=8):
        b.box(0, 0.1, 0, 1.0, 0.4, 0.1, c.DARK_WOOD, bevel=0.0)
        b.box(0, 0, 0.1, 0.16, 0.07, 0.8, c.WOOD, bevel=0.0)
        for x, z, s in ((0, 0.75, 0.85), (-0.24, 0.95, 0.55), (0.26, 1.0, 0.55), (0, 1.25, 0.6)):
            with b.placed(x, 0.02 - abs(x) * 0.12, z, tilt=90):
                b.lathe(0, 0, 0, [(s / 2, 0), (s / 2, 0.05)], c.LEAF, sides=9)


DOORS = ((-3.35, 1.05, 2.0), (0.0, 1.4, 2.35), (3.35, 1.05, 2.0))


def _house(m):
    b = m.body
    corners = walls.rectangle(-SX, SY1, SX, HOUSE)
    plaster = [(STAGE + 0.7, c.DARK_RED), (STAGE + 0.8, c.YELLOW), (9, c.OCHRE)]
    front = [walls.gap(SX + x, w, h, STAGE, arch=x == 0) for x, w, h in DOORS]
    back = [walls.window(u, 0.75, 0.8, 2.1, shutter=c.TEAL) for u in (1.8, 5.6, 9.4)]
    walls.enclosure(b, corners, TOP, [front, [], back, []], plaster, [(9, c.CREAM)], step=2.2)
    walls.plinth(b, corners, 0.3, stone=2.0, skip=[(0, 0, SX * 2)])
    walls.quoins(b, corners, TOP, (2, 3), rise=0.52, size=0.5)
    with b.indoors():
        b.box(0, (SY1 + HOUSE) / 2, 0, SX * 2 - 0.5, HOUSE - SY1 - 0.5, STAGE - 0.03, c.STONE[2], bevel=0.0)
        furniture.boards(b, -SX + 0.2, SY1 + 0.04, SX - 0.2, HOUSE - 0.2, STAGE, 0.42)
    middle, half = (SY1 + HOUSE) / 2, (HOUSE - SY1) / 2
    with m.roof.placed(0, middle, 0, turn=180):
        roofs.shed_roof(m.roof, -SX, -half, SX, half - 0.35, TOP + 0.05, 0.75, eave=0.4, side=0.3, col=0.7, row=0.95)
    # The painted wall hides the high edge of the roof. A row of cover tiles closes it.
    m.roof.box(0, SY1 + 0.16, TOP + 0.005, SX * 2 + 0.1, 0.32, 0.98, c.CREAM, bevel=0.0, bottom=True)
    m.roof.box(0, SY1 + 0.16, TOP + 0.98, SX * 2 + 0.3, 0.52, 0.15, c.MARBLE, bevel=0.03, bottom=True)
    for side in (-1, 1):
        x = side * (SX - 0.02)
        points = [(x + side * 0.02, SY1 + 0.3, TOP), (x + side * 0.02, HOUSE, TOP), (x + side * 0.02, SY1 + 0.3, TOP + 0.75)]
        m.roof.face(points if side > 0 else points[::-1], c.OCHRE)
    with m.roof.placed(0, SY1 - 0.06, TOP + 1.12):
        for x, tall in ((-SX + 0.1, 0.55), (0, 0.8), (SX - 0.1, 0.55)):
            for lean in (-40, -20, 0, 20, 40):
                with m.roof.placed(x, 0.2, 0, roll=lean):
                    m.roof.lathe(0, 0, 0, [(0.03, 0), (0.09, tall * 0.5), (0.015, tall * (1 - abs(lean) / 110))], c.YELLOW, sides=5, smooth=False)


def _painted_wall(b):
    """Two floors of columns before the wall. Pictures and statues stand between them."""
    y = SY1 - 0.3
    for x in (-5.2, -4.35, -2.35, -1.2, 1.2, 2.35, 4.35, 5.2):
        b.box(x, y + 0.06, STAGE, 0.44, 0.5, 0.32, c.STONE, bevel=0.0)
        with b.placed(0, 0, STAGE + 0.32):
            furniture.column(b, x, y, 0, 1.98, 0.13, base=c.RED, sides=7)
        b.box(x, y + 0.12, 3.24, 0.26, 0.3, 0.98, c.MARBLE, bevel=0.0)
        b.box(x, y + 0.12, 4.18, 0.36, 0.38, 0.12, c.MARBLE, bevel=0.0, bottom=True)
    # The beams break back between the pairs of columns, as on the real walls.
    for x, wide in ((-4.78, 1.4), (4.78, 1.4), (-1.78, 1.7), (1.78, 1.7)):
        b.box(x, y + 0.08, 2.92, wide, 0.52, 0.2, c.MARBLE, bevel=0.02, bottom=True)
        b.box(x, y + 0.08, 3.12, wide + 0.12, 0.6, 0.1, c.TEAL, bevel=0.0, bottom=True)
    for x in (-3.35, 3.35):
        b.box(x, SY1 - 0.06, 2.93, 1.5, 0.16, 0.18, c.MARBLE, bevel=0.0, bottom=True)
        _panel(b, x, 3.32, 1.35, 0.92, c.BLUE)
    # A small gable marks the door of the king.
    for side in (-1, 1):
        b.beam((side * 1.12, y + 0.1, 3.22), (0, y + 0.1, 3.86), 0.42, 0.14, c.MARBLE)
    b.box(0, y + 0.14, 3.13, 2.2, 0.4, 0.12, c.MARBLE, bevel=0.0, bottom=True)
    b.face([(-0.95, y + 0.02, 3.25), (0.95, y + 0.02, 3.25), (0, y + 0.02, 3.8)], c.RED)
    for x in (-4.78, -1.78, 1.78, 4.78):
        _panel(b, x, 1.2 + 0.1, 0.52, 1.5, c.TEAL)
        _panel(b, x, 3.32, 0.52, 0.82, c.RED)
        _statue(b, x, SY1 - 0.24, STAGE, c.WHITE)


def _panel(b, x, z, w, h, tone):
    b.box(x, SY1 - 0.01, z, w, 0.05, h, c.WHITE, bevel=0.0, bottom=True)
    b.box(x, SY1 - 0.035, z + 0.06, w - 0.12, 0.03, h - 0.12, tone, bevel=0.0, bottom=True)


def _statue(b, x, y, z, tone):
    b.box(x, y, z, 0.36, 0.34, 0.5, c.MARBLE, bevel=0.03)
    b.lathe(x, y, z + 0.5, [(0.17, 0), (0.14, 0.5), (0.2, 0.84), (0.06, 0.95)], tone, sides=7)
    b.beam((x - 0.15, y - 0.1, z + 1.3), (x + 0.13, y - 0.15, z + 0.72), 0.14, 0.07, c.ROSE, up=(0, -1, 0))
    b.lathe(x, y, z + 1.42, [(0.04, 0), (0.09, 0.07), (0.09, 0.16), (0.03, 0.24)], tone, sides=7)


def _interior(i):
    """Behind the stage: masks on the wall, clothes on a rod, and the things of the next play."""
    z, back = STAGE, HOUSE - 0.32
    for k, x in enumerate((-4.7, -4.1, -3.5)):
        with i.placed(x, back - 0.05, z + 1.5):
            mask(i, k != 1, (c.YELLOW, c.WHITE, c.ROSE)[k], 0.42)
    furniture.table(i, -4.1, back - 0.35, z, 1.7, 0.55, 0.75)
    for k, tone in enumerate((c.RED, c.TEAL, c.YELLOW)):
        props.jar(i, -4.7 + k * 0.5, back - 0.35, z + 0.75, 0.2, tone)
    for x in (-1.5, 1.0):
        i.box(x, back - 0.3, z, 0.08, 0.4, 1.6, c.DARK_WOOD, bevel=0.0)
    i.beam((-1.55, back - 0.3, z + 1.55), (1.05, back - 0.3, z + 1.55), 0.06, 0.06, c.WOOD)
    for k, tone in enumerate((c.RED, c.LINEN, c.BLUE, c.YELLOW, c.DARK_RED, c.TEAL, c.WHITE)):
        i.box(-1.2 + k * 0.33, back - 0.3, z + 0.45, 0.26, 0.3, 1.08, tone, bevel=0.05, taper=0.55, bottom=True)
    furniture.chest(i, 2.1, back - 0.35, z, 0.95)
    i.lathe(2.05, back - 0.36, z + 0.56, [(0.13, 0), (0.17, 0.14), (0.15, 0.14), (0.12, 0.03)], c.YELLOW, sides=9, smooth=False)
    # A crown on the chest, a painted sea and wooden swords wait for their play.
    with i.placed(3.65, back - 0.3, z):
        i.box(0, 0.06, 0, 1.4, 0.3, 0.1, c.DARK_WOOD, bevel=0.0)
        for k in range(4):
            with i.placed(-0.51 + k * 0.34, 0.03 * (k % 2), 0.38 + 0.07 * (k % 2), tilt=90):
                i.lathe(0, 0, 0, [(0.33, 0), (0.33, 0.05)], c.TEAL, sides=10, smooth=False)
                i.lathe(0, 0, 0.05, [(0.2, 0), (0.2, 0.015)], (c.BLUE, c.LINEN)[k % 2], sides=10, smooth=False)
        i.box(0, 0.06, 0.1, 1.36, 0.05, 0.3, c.TEAL, bevel=0.0)
    for k in range(2):
        with i.placed(4.75 + k * 0.22, back - 0.12, z, tilt=-9):
            i.box(0, 0, 0, 0.08, 0.04, 0.85, c.PALE_WOOD, bevel=0.0)
            i.box(0, 0, 0.62, 0.26, 0.06, 0.05, c.WOOD, bevel=0.0, bottom=True)
    furniture.stool(i, -3.0, SY1 + 0.75, z)
    props.barrel(i, 5.0, SY1 + 0.75, z, 0.7)
    furniture.lamp(i, -5.0, SY1 + 0.65, z)


# --- the building site -------------------------------------------------------------------------------


def _site(parts):
    """The half circle grows row by row, and the wall of the stage grows with it."""
    one, two, three = parts
    stages.marked(one, -WALL, CY - WALL, WALL, HOUSE)
    for r in (INNER, WALL):
        for k in range(round(r * 3)):
            angle = -180 + 180 * (k + 0.5) / round(r * 3)
            if abs(angle + 90) < _cut(r, GATE) or one.rng.random() < 0.2:
                continue
            with one.placed(*_at(r, angle, 0), turn=angle + 90):
                one.box(0, 0, 0, 0.8, 0.42, one.rng.uniform(0.2, 0.32), c.STONE, bevel=0.045, jitter=0.02)
    house = stages.Shape(walls.rectangle(-SX, SY1, SX, HOUSE), TOP, 0.8, "none", (0, SX))
    stages.first_stones(one, house)
    for part, rows, share in ((two, 3, 0.5), (three, ROWS, 1.0)):
        _seats(part, rows, plain=True)
        _way_in(part, rows)
        for _, n, a, e, _turn in _bays():
            with part.along(a, e):
                length, tall = math.dist(a, e), RING * (share if share == 1 else part.rng.uniform(0.3, 0.7))
                for x in (0.18, length - 0.18):
                    part.box(x, 0.15, 0, 0.45, 0.4, tall, c.STONE, bevel=0.0)
                if share == 1:
                    part.box(length / 2, 0.15, 1.85, length - 0.02, 0.34, RING - 1.86, c.STONE, bevel=0.0, bottom=True)
                    part.face([(0, 0.4, 0), (length, 0.4, 0), (length, 0.4, 1.85), (0, 0.4, 1.85)], c.BRICK[2])
        part.loft([[(x, y, z) for x, y in house.corners] for z in (0, STAGE - 0.03)], c.STONE[1], smooth=False)
        stages.walls(part, house, share)
        part.box(0, (SY0 + SY1) / 2 - 0.02, 0, SX * 2, SY1 - SY0 - 0.06, 0.3 if share < 1 else STAGE - 0.06, c.STONE[2], bevel=0.0)
    stages.boards(two, house.corners[1], house.corners[2], TOP * 0.5)
    for k in range(9):
        x = -SX + 0.2 + k * (SX * 2 - 0.4) / 8
        three.beam((x, SY1 + 0.1, TOP + 0.75), (x, HOUSE + 0.35, TOP), 0.1, 0.14, c.PALE_WOOD)
        three.beam((x, SY1 + 0.15, TOP), (x, SY1 + 0.15, TOP + 0.7), 0.12, 0.12, c.WOOD)
    three.beam((-SX - 0.2, SY1 + 0.15, TOP + 0.84), (SX + 0.2, SY1 + 0.15, TOP + 0.84), 0.12, 0.14, c.WOOD)
    for k in range(6):
        three.box(-SX + 1.2 + k * 1.8, SY0 + 0.7, STAGE - 0.05, 1.2, 0.3, 0.05, c.PALE_WOOD, bevel=0.0)
