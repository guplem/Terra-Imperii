"""A bridge of round stone arches, 4 m wide between the cells of a road, as the Romans built them.

It has pieces and no fixed size, because a river has any width. An arch goes from the middle of one pier to the middle of
the next one, from y = 0 to y = -6. A ramp goes from y = 0 to y = -4, and z = 0 is the floor. The game stretches the
pieces along the bridge and bends them. A pier has a sharp end on both sides, so that the river parts around it. The
forms of wood hold each arch until its last stone lies.
"""

import math

from kit import bake, palette as c, roads
from kit.settle import settle

ARCH, RAMP = 6.0, 4.0
SIDE = 2.12  # from the middle to the face of the wall
ROUND = 2.3  # the radius of the opening
RING = 0.46  # the height of the arch stones
CROWN = 0.72  # from the floor down to the top of the opening
SPRING = -CROWN - ROUND  # the height at which an arch begins
DEEP = -6.4
INSIDE = 1.72  # from the middle to a low wall
PALE = c.STONE
WARM = [c.rgb(v) for v in ("CDB891", "C2AB84", "D8C6A2", "B9A47F", "D2BE98")]
WET = [c.rgb(v) for v in ("8D8468", "978D70", "827A60")]
CORE = c.rgb("A48F6B")
PAVE = [c.rgb(v) for v in ("BDB199", "CABEA5", "AFA48F", "D3C8B0", "B7A88C")]


def build(m):
    for n in range(1, 3):
        _pier(m.piece(f"Pier{n}"))
        _ring(m.piece(f"Arch{n}"))
        _walls(m.piece(f"Wall{n}"))
        _road(m.piece(f"Road{n}"), ARCH, n)
        _low_wall(m.piece(f"Rail{n}"), ARCH)
    _form(m.piece("Form"))
    _ramp(m.piece("RampWall"))
    _road(m.piece("RampRoad"), RAMP, 3)
    _low_wall(m.piece("RampRail"), RAMP)
    _heads(m.piece("Heads"))
    m.finish = lambda: _finish(m)


def _finish(m):
    for part in m.pieces.values():
        settle(part)
    whole = bake.tree_of([m.pieces[name] for name in ("Pier1", "Arch1", "Wall1", "Road1", "Rail1")], ARCH)
    ramp = bake.tree_of([m.pieces[name] for name in ("RampWall", "RampRoad", "RampRail")])
    for name, part in m.pieces.items():
        tree = ramp if name.startswith("Ramp") else whole
        bake.paint(part, tree, tree, ground=-9.0, loop=0.0 if name.startswith("Ramp") else ARCH)


def _pier(part):
    """Courses of large blocks. The lowest ones are dark, because the river makes them wet."""
    r = part.rng
    half = (ARCH / 2 - ROUND) + 0.03
    courses, top = 7, SPRING + 0.05
    high = (top - DEEP) / courses
    for i in range(courses):
        z = DEEP + i * high
        color = WET if z < -4.4 else WARM
        out = half + 0.1 * (i == 0) + r.uniform(-0.015, 0.015)
        shape = [
            (-SIDE, -out), (SIDE, -out), (SIDE + 0.62, -out * 0.55), (SIDE + 1.12, 0), (SIDE + 0.62, out * 0.55),
            (SIDE, out), (-SIDE, out), (-SIDE - 0.62, out * 0.55), (-SIDE - 1.12, 0), (-SIDE - 0.62, -out * 0.55),
        ]  # fmt: skip
        inner = [(x * 0.992, y * 0.96) for x, y in shape]
        part.loft(
            [[(x, y, z) for x, y in shape], [(x, y, z + high - 0.05) for x, y in shape], [(x, y, z + high) for x, y in inner]],
            color, smooth=False, vary=0.06,
        )
    for side in (-1, 1):
        # The hat of stone on the sharp end leads the rain away.
        foot = [(side * (SIDE - 0.02), -half), (side * (SIDE + 0.62), -half * 0.55), (side * (SIDE + 1.16), 0), (side * (SIDE + 0.62), half * 0.55), (side * (SIDE - 0.02), half)]
        foot = foot if side > 0 else foot[::-1]
        peak = (side * (SIDE - 0.02), 0, top + 0.95)
        with part.solid():
            for a, b in zip(foot, foot[1:]):
                part.face([(*a, top), (*b, top), peak], part.pick(PALE, 0.06))


def _at(angle, radius):
    """A point of the arch: 0 is its near foot and 180 its far one."""
    turn = math.radians(angle)
    return -ARCH / 2 + math.cos(turn) * radius, SPRING + math.sin(turn) * radius


def _ring(part):
    """Wedges side by side, with a larger one in the middle. Each goes through the whole bridge, so its inside shows too."""
    count = 15
    for i in range(count):
        a, b = 180 * i / count, 180 * (i + 1) / count
        key = i == count // 2
        out = ROUND + RING + (0.12 if key else 0.0)
        face = SIDE + (0.13 if key else 0.07)
        gap = 0.35
        corners = [_at(a + gap, ROUND), _at(b - gap, ROUND), _at(b - gap, out), _at(a + gap, out)]
        shade = part.pick(PALE if i % 2 else WARM, 0.05)
        for low, high in ((-face, -0.7), (-0.7, 0.72), (0.72, face)):
            tone = part.pick([shade], 0.035)
            part.loft([[(low, y, z) for y, z in corners[::-1]], [(high, y, z) for y, z in corners[::-1]]], lambda *_: tone, smooth=False, bottom=low < -1, top=high > 1)


def _over(y):
    """The top of the arch stones at a place, or None beside them."""
    apart = abs(y + ARCH / 2)
    out = ROUND + RING * 0.6
    return SPRING + math.sqrt(out * out - apart * apart) if apart < out else None


def _course(part, z, high, length, over=None):
    """One row of blocks on both faces, cut where the arch is. Only the front of a block shows, so it has no other sides."""
    r = part.rng
    top = z + high
    for side in (-1, 1):
        y = 0.0
        while y > -length + 0.01:
            size = r.uniform(0.62, 1.05)
            size = length + y if length + y - size < 0.45 else size
            _block(part, side, y - 0.01, y - size + 0.01, z + 0.01, top - 0.01, over)
            y -= size


def _block(part, side, y0, y1, low, top, over):
    steps = 6 if over else 1
    line = [y0 + (y1 - y0) * i / steps for i in range(steps + 1)]
    feet = [(y, max(low, (over(y) if over else None) or low)) for y in line]
    kept = [(y, z) for y, z in feet if z < top - 0.04]
    if len(kept) < 2 or kept[0][0] - kept[-1][0] < 0.12:
        return
    # A straight foot needs only its two ends.
    if all(z == low for _, z in kept):
        kept = [kept[0], kept[-1]]
    shape = [*kept, (kept[-1][0], top), (kept[0][0], top)]
    middle = (sum(y for y, _ in shape) / len(shape), sum(z for _, z in shape) / len(shape))
    out = side * (SIDE + part.rng.uniform(-0.012, 0.012))
    back = [(side * (SIDE - 0.06), y, z) for y, z in shape]
    front = [(out, y + math.copysign(0.028, middle[0] - y), z + math.copysign(0.028, middle[1] - z)) for y, z in shape]
    rings = [back, front] if side < 0 else [back[::-1], front[::-1]]
    part.loft(rings, WARM if part.rng.random() < 0.7 else PALE, smooth=False, vary=0.05)


def _walls(part):
    """The wall over the arches, up to the floor. A dark core behind it closes the joints."""
    high = 0.44
    rows = 6
    for i in range(rows):
        _course(part, -0.16 - (rows - i) * high, high, ARCH, _over)
    count = 24
    for side in (-1, 1):
        x = side * (SIDE - 0.05)
        for i in range(count):
            y0, y1 = -ARCH * i / count, -ARCH * (i + 1) / count
            z0, z1 = (_over(y) or SPRING - 0.05 for y in (y0, y1))
            quad = [(x, y0, z0), (x, y0, -0.16), (x, y1, -0.16), (x, y1, z1)]
            part.face(quad if side < 0 else quad[::-1], part.pick([CORE], 0.03))
    for y in (-0.02, -ARCH + 0.02):
        # While people build, the end of the wall shows. It is full of small stones and mortar.
        quad = [(-SIDE + 0.05, y, SPRING), (SIDE - 0.05, y, SPRING), (SIDE - 0.05, y, -0.1), (-SIDE + 0.05, y, -0.1)]
        part.face(quad[::-1] if y > -1 else quad, part.pick(c.ROCK, 0.03))
    _band(part, ARCH)


def _band(part, length):
    """A line of flat stones that stands out at the height of the floor."""
    count = round(length / 1.0)
    for side in (-1, 1):
        for i in range(count):
            size = length / count
            part.box(side * (SIDE - 0.13), -(i + 0.5) * size, -0.17, 0.62, size - 0.015, 0.2, PALE, bevel=0.03, bottom=True)


def _road(part, length, n):
    """The floor of a road, a little higher in the middle."""
    count = round(length / 1.0)
    for i in range(count):
        a, b = -length * i / count, -length * (i + 1) / count
        part.face([(-INSIDE, a, -0.075), (-INSIDE, b, -0.075), (INSIDE, b, -0.075), (INSIDE, a, -0.075)], part.pick([CORE], 0.03))
    for cell in roads.stones(2 * INSIDE, 5, 6, n):
        cell = [(x, y * length / roads.LENGTH) for x, y in cell]
        x = sum(p[0] for p in cell) / len(cell)
        roads.slab(part, cell, -0.1, 0.045 * (1 - (x / INSIDE) ** 2) - 0.035 + part.rng.uniform(-0.008, 0.008), PAVE)


def _low_wall(part, length):
    """A low wall on each side, with round stones on top that many hands made smooth."""
    r = part.rng
    for side in (-1, 1):
        x = side * (INSIDE + 0.19)
        count = round(length / 1.0)
        for row in range(2):
            for i in range(count):
                size = length / count
                middle = -(i + 0.5) * size
                part.box(x, middle, 0.03 + row * 0.29, 0.32 + r.uniform(-0.015, 0.015), size - 0.02, 0.28, WARM if r.random() < 0.6 else PALE, bevel=0.0)
        count = round(length / 1.5)
        for i in range(count):
            size = length / count
            a, b = -i * size - 0.01, -(i + 1) * size + 0.01
            shape = [(-0.23, 0), (0.23, 0), (0.23, 0.09), (0.13, 0.17), (-0.13, 0.17), (-0.23, 0.09)]
            tone = part.pick(PALE, 0.05)
            part.loft([[(x + s, y, 0.61 + t) for s, t in shape] for y in (b, a)][::-1], lambda *_: tone, smooth=False, bottom=True)


def _form(part):
    """The wood below a new arch: frames that stand on the piers, and boards over them."""
    r = part.rng
    for x in (-1.75, -0.6, 0.6, 1.75):
        ends = [_at(180 * i / 8, ROUND - 0.12) for i in range(9)]
        for a, b in zip(ends, ends[1:]):
            part.beam((x, *a), (x, *b), 0.12, 0.2, c.WOOD)
        part.beam((x, *_at(0, ROUND - 0.1)), (x, *_at(180, ROUND - 0.1)), 0.14, 0.2, c.DARK_WOOD)
        for angle in (45, 90, 135):
            part.beam((x, -ARCH / 2 + math.cos(math.radians(angle)) * 0.5, SPRING), (x, *_at(angle, ROUND - 0.2)), 0.1, 0.13, c.WOOD)
    count = 22
    for i in range(count):
        y, z = _at(180 * (i + 0.5) / count, ROUND - 0.03)
        half = SIDE + r.uniform(-0.12, 0.14)
        way = math.radians(180 * (i + 0.5) / count)
        part.beam((-half, y, z), (half, y, z), 0.27, 0.05, c.PALE_WOOD, up=(0, math.cos(way), math.sin(way)))


def _ramp(part):
    """The wall at the bank goes down into the earth."""
    high = 0.44
    for i in range(5):
        _course(part, -0.16 - (5 - i) * high, high, RAMP)
    for side in (-1, 1):
        x = side * (SIDE - 0.05)
        quad = [(x, 0, -2.4), (x, 0, -0.16), (x, -RAMP, -0.16), (x, -RAMP, -2.4)]
        part.face(quad if side < 0 else quad[::-1], part.pick([CORE], 0.03))
    # The end over the water. The first arch leans on it.
    for i in range(7):
        r = part.rng
        z = -0.16 - (i + 1) * 0.75
        wide = 2 * (SIDE - 0.08 if i < 3 else SIDE) / 3
        for k in (-1, 0, 1):
            part.box(k * wide, -RAMP + 0.3, z, wide - 0.02, 0.62 + r.uniform(-0.02, 0.02), 0.735, WET if z < -4.4 else WARM, bevel=0.028)
    _band(part, RAMP)


def _heads(part):
    """Two short pillars at the bank, where the road begins."""
    for side in (-1, 1):
        x = side * (INSIDE + 0.19)
        part.box(x, 0, -0.9, 0.62, 0.62, 1.0, WARM, bevel=0.03)
        part.box(x, 0, 0.1, 0.52, 0.52, 0.78, PALE, bevel=0.03)
        part.box(x, 0, 0.88, 0.66, 0.66, 0.13, PALE, bevel=0.035, bottom=True)
        part.lathe(x, 0, 1.01, [(0.2, 0), (0.25, 0.12), (0.2, 0.27), (0.08, 0.35)], PALE, sides=10)
