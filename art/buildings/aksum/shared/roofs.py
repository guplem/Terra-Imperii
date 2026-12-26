"""Flat roofs: beams, an edge of flat gray stones, and beaten earth on top."""

import math

from kit.mesh import EARTH

from . import palette as p, walls

WOOD, EDGE, RISE = 0.13, 0.08, 0.13
UP = WOOD + EDGE + RISE - 0.05  # from the top of the walls to the floor of the roof


def flat(part, rooms, corners, z, heads=0.62, out=0.26, color=None, spouts=(), ceiling=True, slab=0.8):
    """A roof on walls with the height z. rooms are rectangles that fill the outline `corners`.

    spouts holds (side, place) of the pipes for the rain.
    """
    for x0, y0, x1, y1 in rooms if ceiling else ():
        part.face([(x0, y0, z + 0.02), (x0, y1, z + 0.02), (x1, y1, z + 0.02), (x1, y0, z + 0.02)], part.pick(p.BEAM[1]))
    for i in range(len(corners)):
        a, b = corners[i], corners[(i + 1) % len(corners)]
        length = math.dist(a, b)
        with part.along(a, b, z):
            part.box(length / 2, 0.06, 0, length + 0.05, 0.2, WOOD, p.BEAM, bevel=0.0, bottom=True)
            count = max(2, round(length / heads))
            for k in range(count if heads else 0):
                walls.head(part, length * (k + 0.5) / count, WOOD / 2 - 0.02, 0.16, 0.2)
            pieces = max(1, round((length + out) / slab))
            marks = [-out * 0.9 + (length + out * 1.8) * (k + (part.rng.uniform(-0.2, 0.2) if 0 < k < pieces else 0)) / pieces for k in range(pieces + 1)]
            for s, t in zip(marks, marks[1:]):
                far = out + part.rng.uniform(-0.035, 0.035)
                part.box((s + t) / 2, 0.14 - far / 2, WOOD, t - s - 0.012, far + 0.28, EDGE + part.rng.uniform(-0.01, 0.012), p.SLATE, bevel=0.0, bottom=True)
            soft = [(-0.07, -0.07, WOOD + EDGE - 0.02), (length + 0.07, -0.07, WOOD + EDGE - 0.02), (length, 0, UP), (0, 0, UP)]
            part.face(soft, part.pick(color or p.ROOF, 0.02))
        for side, u in spouts:
            if side == i:
                with part.along(a, b, z):
                    part.box(u, -0.32, WOOD + 0.07, 0.2, 0.86, 0.05, p.WOOD, bevel=0.0, bottom=True)
                    for s in (-1, 1):
                        part.box(u + s * 0.09, -0.32, WOOD + 0.12, 0.05, 0.86, 0.09, p.WOOD, bevel=0.0)
    for x0, y0, x1, y1 in rooms:
        floor(part, x0, y0, x1, y1, z + UP, color or p.ROOF)


def floor(part, x0, y0, x1, y1, z, color, size=1.7):
    """A plain floor. A grid gives the soft shadow its points."""
    nx, ny = max(1, round((x1 - x0) / size)), max(1, round((y1 - y0) / size))
    shift = {(i, j): (part.rng.uniform(-0.22, 0.22) * (0 < i < nx), part.rng.uniform(-0.22, 0.22) * (0 < j < ny)) for i in range(nx + 1) for j in range(ny + 1)}

    def at(i, j):
        dx, dy = shift[i, j]
        return (x0 + (x1 - x0) * (i + dx) / nx, y0 + (y1 - y0) * (j + dy) / ny, z)

    for i in range(nx):
        for j in range(ny):
            with part.floor_of(EARTH):
                part.face([at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)], part.pick(color, 0.03))


def lean(part, x0, y0, x1, y1, z0, z1, rows=4, cell=0.3, poles=True):
    """A roof of straw that falls from the back (y1, z1) to the front (y0, z0), in thick rows. It lies on round poles."""
    length = math.hypot(y1 - y0, z1 - z0)
    angle = math.degrees(math.atan2(z1 - z0, y1 - y0))
    with part.placed((x0 + x1) / 2, y0, z0, tilt=angle):
        wide = x1 - x0
        if poles:
            count = max(2, round(wide / 0.9))
            for k in range(count + 1):
                x = (k / count - 0.5) * (wide - 0.3)
                part.rod((x, -0.12, -0.07), (x, length, -0.07), 0.05, p.STICKS, sides=5, end_color=p.PALE_WOOD[0])
        # One dark face under the whole roof, so no light shows between the bundles.
        half = wide / 2 + 0.025
        part.face([(-half, length + 0.03, -0.02), (half, length + 0.03, -0.02), (half, 0.0, -0.02), (-half, 0.0, -0.02)], p.OLD_THATCH[2])
        count = max(4, round(wide / cell))
        for row in range(rows):
            _straw_row(part, wide, length * row / rows, length * (row + 1) / rows, count, row, rows)


def _straw_row(part, wide, a, b, count, row, rows):
    """One thick layer of straw. Its lower edge is round and ragged, and its color moves softly from old to fresh."""
    wide += 0.05 * (row % 2)  # the ends of two layers never lie in one plane
    r, spin = part.rng, part.rng.uniform(0, 6)
    falls = [r.uniform(-0.12, 0.05) for _ in range(count + 1)]
    tones = []
    for k in range(count):
        age = 0.5 - 0.36 * row / rows + 0.2 * math.sin(k * 0.55 + spin)
        light = r.uniform(0.925, 1.04)
        tones.append(tuple((u + (v - u) * max(0.0, age)) * light for u, v in zip(p.THATCH[0], p.OLD_THATCH[0])))

    def line(y, z, share):
        return [((k / count - 0.5) * wide, y + falls[k] * share, z) for k in range(count + 1)]

    rings = [line(a - 0.02 if row else a - 0.08, -0.02, 0.6), line(a - 0.1, 0.075, 1.0), line(a + 0.03, 0.135, 0.5), line(b + 0.03, 0.05, 0.0)]
    if row == 0:  # the lowest edge hangs free, so a person sees its under side
        part.loft([line(0.0, -0.02, 0.0), rings[0]], p.OLD_THATCH[2], smooth=False, closed=False, top=False)
    part.loft(rings, lambda n, s: tuple(v * (0.7, 0.92, 1.0)[min(n, 2)] for v in tones[s]), closed=False, top=False, crease={1})
    for k, flip in ((0, 1), (-1, -1)):  # the cut straw at the two ends
        part.face([*(ring[k] for ring in rings), (rings[0][k][0], b + 0.03, -0.02)][::flip], tuple(v * 0.8 for v in p.OLD_THATCH[0]))
    if row == rows - 1:
        part.face([rings[3][0], rings[3][-1], (wide / 2, b + 0.03, -0.02), (-wide / 2, b + 0.03, -0.02)], p.OLD_THATCH[1])
