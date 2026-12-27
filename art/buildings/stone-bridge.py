"""A bridge of round stone arches, 4 m wide between the cells of a road, as the Romans built them.

It has pieces and no fixed size, because a river has any width. An arch goes from the middle of one pier to the middle of
the next one, from y = 0 to y = -6. A ramp goes from y = 0 to y = -4, and z = 0 is the floor. The game stretches the
pieces along the bridge and bends them. A pier has a sharp end on both sides, so that the river parts around it.

People carry each stone, so each one is a closed piece that touches no other one. `ArchStones.cs` finds a stone by the
place of its middle: change the numbers in both. `ArchStoneTests` compares them.
"""

import math
import random

from kit import bake, palette as c, roads
from kit.settle import settle

ARCH, RAMP = 6.0, 4.0
SIDE = 2.12  # from the middle to the face of the wall
DEPTH = 0.5  # of the blocks of the wall
ROUND = 2.3  # the radius of the opening
RING = 0.46  # the height of the arch stones
CROWN = 0.72  # from the floor down to the top of the opening
SPRING = -CROWN - ROUND  # the height at which an arch begins
DEEP = -6.4
INSIDE = 1.72  # from the middle to the edge of the road
RAIL = 2.1  # to the middle of a low wall, so the wheel of an ox cart stays free
WEDGES = 13
COURSES = 6  # of a pier
NOSE = 8  # courses of its sharp ends, which stand higher than the river
ROWS, HIGH, TOP = 6, 0.47, -0.16  # of the wall
GAP = 0.003
PALE = c.STONE
WARM = [c.rgb(v) for v in ("CDB891", "C2AB84", "D8C6A2", "B9A47F", "D2BE98")]
WET = [c.rgb(v) for v in ("8D8468", "978D70", "827A60")]
RUBBLE = [c.rgb(v) for v in ("A48F6B", "94805F", "B09B78")]
PAVE = [c.rgb(v) for v in ("BDB199", "CABEA5", "AFA48F", "D3C8B0", "B7A88C")]


def build(m):
    for n in range(1, 3):
        _pier(m.piece(f"Pier{n}"))
        _ring(m.piece(f"Arch{n}"))
        _walls(m.piece(f"Wall{n}"), ARCH, 0.5)
        _road(m.piece(f"Road{n}"), ARCH, n)
        _low_wall(m.piece(f"Rail{n}"), ARCH)
    _band(m.piece("Band"), ARCH)
    _fill(m.piece("Fill"), ARCH)
    # The odd rows go across the pier. Only at the banks, the wall has a straight end.
    _teeth(m.piece("Tooth"), -0.5, 0.5)
    _teeth(m.piece("FirstTooth"), 0.0, 0.5)
    _teeth(m.piece("LastTooth"), ARCH - 0.5, ARCH)
    _abutment(m.piece("Abutment"))
    _walls(m.piece("RampWall"), RAMP, 0.5, None)
    _teeth(m.pieces["RampWall"], 0.0, 0.5, None)
    _teeth(m.pieces["RampWall"], RAMP - 0.5, RAMP, None)
    _band(m.piece("RampBand"), RAMP)
    _fill(m.piece("RampFill"), RAMP)
    _road(m.piece("RampRoad"), RAMP, 3)
    _low_wall(m.piece("RampRail"), RAMP)
    _heads(m.piece("Heads"))
    _centre(m.piece("Centre"))
    _stage(m.piece("Stage"))
    _sled(m.piece("Sled"))
    m.finish = lambda: _finish(m)


def _finish(m):
    for part in m.pieces.values():
        settle(part)
    whole = bake.tree_of([m.pieces[name] for name in ("Pier1", "Arch1", "Wall1", "Tooth", "Band", "Fill", "Road1", "Rail1")], ARCH)
    ramp = bake.tree_of([m.pieces[name] for name in ("RampWall", "RampBand", "RampFill", "RampRoad", "RampRail")])
    for name, part in m.pieces.items():
        if name in ("Centre", "Stage", "Sled"):
            own = bake.tree_of([part])
            bake.paint(part, own, own, ground=-9.0)
            continue
        tree = ramp if name.startswith("Ramp") else whole
        bake.paint(part, tree, tree, ground=-9.0, loop=0.0 if name.startswith("Ramp") else ARCH)


def _pier(part):
    """Courses of blocks. The lowest ones are dark, because the river makes them wet."""
    r = part.rng
    half = (ARCH / 2 - ROUND) + 0.03
    top = SPRING + 0.05
    high = (top - DEEP) / COURSES
    for i in range(COURSES):
        z = DEEP + i * high
        color = WET if z < -4.4 else WARM
        out = half + 0.1 * (i == 0) + r.uniform(-0.012, 0.012)
        for k in range(4):
            for y0, y1 in ((-out, 0), (0, out)):
                _block(part, -SIDE + k * SIDE / 2, -SIDE + (k + 1) * SIDE / 2, y0, y1, z, z + high, color)
    for i in range(NOSE):
        z = DEEP + i * high
        color = WET if z < -4.4 else WARM
        out = half + 0.1 * (i == 0) + r.uniform(-0.012, 0.012)
        for side in (-1, 1):
            shape = _nose(side, out, 0.0)
            inner = [(x * 0.992, y * 0.97) for x, y in shape]
            low = z + GAP
            part.loft(
                [[(x, y, low) for x, y in shape], [(x, y, z + high - 0.04) for x, y in shape], [(x, y, z + high - GAP) for x, y in inner]],
                color, smooth=False, vary=0.05, bottom=True,
            )  # fmt: skip
    top = DEEP + NOSE * high
    for side in (-1, 1):
        # The hat of stone on the sharp end leads the rain away.
        foot = _nose(side, half, 0.03)
        peak = (side * (SIDE + 0.02), 0, top + 0.95)
        with part.solid():
            for a, b in zip(foot, foot[1:] + foot[:1]):
                part.face([(*a, top + GAP), (*b, top + GAP), peak], part.pick(PALE, 0.06))
            part.face([(x, y, top + GAP) for x, y in foot[::-1]], part.pick(PALE, 0.06))


def _nose(side, out, more):
    x = SIDE + GAP
    shape = [(x, -out), (SIDE + 0.62 + more, -out * 0.55), (SIDE + 1.12 + more, 0), (SIDE + 0.62 + more, out * 0.55), (x, out)]
    return shape if side > 0 else [(-x, y) for x, y in shape[::-1]]


def _block(part, x0, x1, y0, y1, z0, z1, color, edge=0.02):
    """A block with soft upper edges and a hair of air around it."""
    tone = part.pick(color, 0.05)

    def ring(z, inset):
        a, b, c0, d = x0 + GAP + inset, x1 - GAP - inset, y0 + GAP + inset, y1 - GAP - inset
        return [(a, c0, z), (b, c0, z), (b, d, z), (a, d, z)]

    part.loft([ring(z0 + GAP, 0), ring(z1 - GAP - edge, 0), ring(z1 - GAP, edge)], lambda *_: tone, smooth=False, bottom=True)


def _at(angle, radius):
    """A point of the arch: 0 is its near foot and 180 its far one."""
    turn = math.radians(angle)
    return -ARCH / 2 + math.cos(turn) * radius, SPRING + math.sin(turn) * radius


def _ring(part):
    """Wedges side by side, four stones for each, with a larger one in the middle. The soft edges draw the joints."""
    for i in range(WEDGES):
        a, b = 180 * i / WEDGES, 180 * (i + 1) / WEDGES
        key = i == WEDGES // 2
        out = ROUND + RING + (0.14 if key else 0.0)
        face = SIDE + (0.13 if key else 0.07)
        shade = part.pick(PALE if i % 2 else WARM, 0.05)

        def corners(inset):
            turn = 0.07 + math.degrees(inset / ROUND)
            low, high = ROUND + inset, out - inset
            return [_at(a + turn, low), _at(b - turn, low), _at(b - turn, high), _at(a + turn, high)][::-1]

        for low, high in ((-face, -SIDE / 2), (-SIDE / 2, 0), (0, SIDE / 2), (SIDE / 2, face)):
            tone = part.pick([shade], 0.035)
            first, last = 0.03 * (low < -SIDE), 0.03 * (high > SIDE)
            rings = [(low + GAP, first)] + [(low + 0.03, 0)] * (first > 0) + [(high - 0.03, 0)] * (last > 0) + [(high - GAP, last)]
            part.loft([[(x, y, z) for y, z in corners(inset)] for x, inset in rings], lambda *_: tone, smooth=False, bottom=True)


def _over(y):
    """The top of the arch stones at a place, or None beside them. The next arches have theirs too."""
    apart = min(abs(y + ARCH / 2 + turn * ARCH) for turn in (-1, 0, 1))
    out = ROUND + RING * 0.8
    return SPRING + math.sqrt(out * out - apart * apart) if apart < out else None


def _walls(part, length, shift, over=_over):
    """The blocks on both faces. In each second row, they begin half a block later: see `_teeth` for the ends."""
    for row in range(ROWS):
        first = shift * (row % 2)
        for i in range(round(length - 2 * first)):
            _wall_block(part, row, first + i, first + i + 1, over)


def _teeth(part, start, end, over=_over):
    for row in range(1, ROWS, 2):
        _wall_block(part, row, start, end, over)


def _wall_block(part, row, start, end, over):
    low = TOP - (ROWS - row) * HIGH
    top = low + HIGH - GAP
    low += GAP
    steps = 8 if over else 1
    start, end = start + GAP, end - GAP
    line = [-(start + (end - start) * i / steps) for i in range(steps + 1)]
    kept = [(y, z) for y, z in ((y, max(low, (over(y) if over else None) or low)) for y in line) if z < top - 0.04]
    if len(kept) < 2 or kept[0][0] - kept[-1][0] < 0.12:
        return
    if all(z == low for _, z in kept):
        kept = [kept[0], kept[-1]]
    shape = [*kept, (kept[-1][0], top), (kept[0][0], top)]
    middle = (sum(y for y, _ in shape) / len(shape), sum(z for _, z in shape) / len(shape))
    front = [(y + math.copysign(0.024, middle[0] - y), z + math.copysign(0.024, middle[1] - z)) for y, z in shape]
    for side in (-1, 1):
        out = SIDE + part.rng.uniform(-0.012, 0.012)
        rings = [[(side * x, y, z) for y, z in ring] for x, ring in ((SIDE - DEPTH, shape), (out - 0.026, shape), (out, front))]
        color = WARM if part.rng.random() < 0.7 else PALE
        part.loft(rings if side < 0 else [ring[::-1] for ring in rings], color, smooth=False, vary=0.04, bottom=True)


def _band(part, length):
    """A line of flat stones that stands out at the height of the floor."""
    for side in (-1, 1):
        for i in range(round(length)):
            part.box(side * (SIDE - 0.13), -(i + 0.5), TOP + GAP, 0.62, 1 - 0.015, 0.19, PALE, bevel=0.03, bottom=True)


def _fill(part, length):
    """Rubble and mortar between the walls. Each heap is only a thick crust, and it goes up while people pour."""
    r = part.rng
    wide, count = SIDE - DEPTH - 0.005, 4
    for i in range(round(length)):
        shape = [(-wide + 2 * wide * k / count) for k in range(count + 1)]
        y0, y1 = -i - GAP, -i - 1 + GAP
        grid = [[(x, y, -0.09 + r.uniform(-0.012, 0.0)) for x in shape] for y in (y0, (y0 + y1) / 2, y1)]
        with part.solid():
            for a, b in zip(grid, grid[1:]):
                for k in range(count):
                    part.face([a[k], b[k], b[k + 1]], part.pick(RUBBLE, 0.05))
                    part.face([a[k], b[k + 1], a[k + 1]], part.pick(RUBBLE, 0.05))
            low = [(x, y, -0.4) for x, y in ((-wide, y0), (-wide, y1), (wide, y1), (wide, y0))]
            part.face(low[::-1], part.pick(RUBBLE))
            for edge, foot in ((grid[0], (low[0], low[3])), (grid[2][::-1], (low[2], low[1]))):
                part.face([foot[0], foot[1], *edge[::-1]], part.pick(RUBBLE))
            for side, (a, b) in ((0, (low[1], low[0])), (-1, (low[3], low[2]))):
                line = [row[side] for row in grid]
                part.face([a, b, *line] if side == 0 else [a, b, *line[::-1]], part.pick(RUBBLE))


def _road(part, length, n):
    """The floor of a road, a little higher in the middle. Five stones lie side by side in each metre."""
    for cell in _paving(round(length), n):
        x, y = (sum(p[k] for p in cell) / len(cell) for k in (0, 1))
        high = 0.045 * (1 - (x / INSIDE) ** 2) - 0.035 + part.rng.uniform(-0.008, 0.008)

        def ring(inset, z):
            near = [(p, max(0.2, 1 - inset / math.dist(p, (x, y)))) for p in cell]
            return [(x + (p[0] - x) * k, y + (p[1] - y) * k, z) for p, k in near]

        shade = part.pick(PAVE, 0.05)
        part.loft([ring(0.02, -0.085), ring(0.045, high)], lambda *_: shade, smooth=False, bottom=True)


def _paving(rows, n):
    """Each stone is the space around one point. The points stay near their places, so that the game can count them."""
    chance = random.Random(n)
    wide = 2 * INSIDE / 5
    points = {
        (i, j): ((i + 0.5 + (0.2 if j % 2 else -0.2) + chance.uniform(-0.17, 0.17)) * wide - INSIDE, -(j + 0.5 + chance.uniform(-0.16, 0.16)))
        for j in range(rows)
        for i in range(5)
    }
    for (i, j), (x, y) in points.items():
        cell = [(-INSIDE, max(y - 1.5, -rows)), (INSIDE, max(y - 1.5, -rows)), (INSIDE, min(y + 1.5, 0)), (-INSIDE, min(y + 1.5, 0))]
        for (k, m), (px, py) in points.items():
            if (k, m) != (i, j) and abs(m - j) < 3:
                cell = roads._cut(cell, px - x, py - y, (px * px + py * py - x * x - y * y) / 2)
        yield cell


def _low_wall(part, length):
    """A low wall on each side, with round stones on top that many hands made smooth."""
    r = part.rng
    for side in (-1, 1):
        x = side * RAIL
        for row in range(2):
            for i in range(round(length)):
                part.box(x, -(i + 0.5), 0.035 + row * 0.29, 0.32 + r.uniform(-0.015, 0.015), 1 - 0.02, 0.284, WARM if r.random() < 0.6 else PALE, bevel=0.0, bottom=True)
        count = round(length / 1.5)
        for i in range(count):
            size = length / count
            a, b = -i * size - 0.01, -(i + 1) * size + 0.01
            shape = [(-0.23, 0), (0.23, 0), (0.23, 0.09), (0.13, 0.17), (-0.13, 0.17), (-0.23, 0.09)]
            tone = part.pick(PALE, 0.05)
            part.loft([[(x + s, y, 0.615 + t) for s, t in shape] for y in (b, a)][::-1], lambda *_: tone, smooth=False, bottom=True)


def _abutment(part):
    """The end of the bank, at y = 0. The first arch stands on it, and the ramp leans on its upper part."""
    top = SPRING + 0.05
    high = (top - DEEP) / COURSES
    for i in range(COURSES):
        z = DEEP + i * high
        for k in range(4):
            _block(part, -SIDE + k * SIDE / 2, -SIDE + (k + 1) * SIDE / 2, -0.73, 0.4, z, z + high, WET if z < -4.4 else WARM)
    wide = SIDE - DEPTH - 0.01
    for row in range(ROWS):
        low = TOP - (ROWS - row) * HIGH
        for k in range(4):
            _block(part, -wide + k * wide / 2, -wide + (k + 1) * wide / 2, 0.02, 0.42, low, low + HIGH - 0.1 * (row == ROWS - 1), WARM)


def _heads(part):
    """Two short pillars at the bank, where the road begins."""
    for side in (-1, 1):
        x = side * (RAIL + 0.14)
        part.box(x, 0, -0.9, 0.62, 0.62, 0.995, WARM, bevel=0.03, bottom=True)
        part.box(x, 0, 0.1, 0.52, 0.52, 0.775, PALE, bevel=0.03, bottom=True)
        part.box(x, 0, 0.88, 0.66, 0.66, 0.13, PALE, bevel=0.035, bottom=True)
        part.lathe(x, 0, 1.012, [(0.2, 0), (0.25, 0.12), (0.2, 0.27), (0.08, 0.35)], PALE, sides=10, bottom=True)


def _centre(part):
    """A quarter of the wood below a new arch: two frames with boards over them. Four of them stand side by side."""
    r = part.rng
    for x in (-0.38, 0.38):
        path = [(x, *_at(180 * i / 12, ROUND - 0.15)) for i in range(13)]
        part.bar(path, (0.1, 0.18), c.WOOD, up=(1, 0, 0), sides=4)
        part.beam((x, *_at(0, ROUND - 0.06)), (x, *_at(180, ROUND - 0.06)), 0.12, 0.18, c.DARK_WOOD)
        for angle in (45, 90, 135):
            part.beam((x, -ARCH / 2 + math.cos(math.radians(angle)) * 0.5, SPRING), (x, *_at(angle, ROUND - 0.2)), 0.09, 0.12, c.WOOD)
    count = 20
    for i in range(count):
        way = math.radians(180 * (i + 0.5) / count)
        y, z = _at(180 * (i + 0.5) / count, ROUND - 0.035)
        half = SIDE / 4 - r.uniform(0.01, 0.05)
        part.beam((-half, y, z), (half, y, z), 0.3, 0.045, c.PALE_WOOD, up=(0, math.cos(way), math.sin(way)))


STAGE = 13.0


def _stage(part):
    """The floor of the builders over the water: logs of 5 m and 8 m with boards. z = 0 is its lower side."""
    r = part.rng
    for i, x in enumerate((-0.8, -0.27, 0.27, 0.8)):
        joint = 8 if i in (0, 3) else STAGE - 8
        for start, end in ((0, joint), (joint, STAGE)):
            part.rod((x, -start - 0.01, 0.075), (x, -end + 0.01, 0.075), 0.072 + 0.004 * (i % 2), c.DARK_WOOD, sides=7, end_color=c.PALE_WOOD)
    count = 48
    for i in range(count):
        size = STAGE / count
        with part.placed(r.uniform(-0.03, 0.03), -(i + 0.5) * size, 0.153, turn=r.uniform(-0.6, 0.6)):
            part.box(0, 0, 0, 2.0 + r.uniform(-0.05, 0.05), size - 0.02, 0.045, c.PALE_WOOD if r.random() < 0.3 else c.WOOD, bevel=0.0, bottom=True)


SLED = 3.6


def _sled(part):
    """Two runners with boards across. Its front is at y = -SLED, and it turns up there."""
    r = part.rng
    for x in (-0.36, 0.36):
        path = [(x, 0, 0.05), (x, -SLED * 0.5, 0.05), (x, -SLED + 0.45, 0.05), (x, -SLED + 0.15, 0.1), (x, -SLED, 0.24)]
        part.bar(path, 0.05, c.DARK_WOOD, sides=6)
    for i in range(6):
        part.box(0, -0.2 - i * 0.56, 0.1, 0.95 + r.uniform(-0.03, 0.03), 0.22, 0.05, c.WOOD, bevel=0.0, bottom=True)
