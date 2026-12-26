"""Flat roofs of beams, branches and mud. The wide eave with the ends of its beams is the sign of a Persian roof."""

import math

from kit.mesh import EARTH

from . import palette as p

BOARD, MUD = 0.09, 0.27
DENT = 0.15
UP = DENT + BOARD + MUD  # from the top of the walls to the floor of the roof
OUT = 0.42


def flat(part, x0, y0, x1, y1, z, eaves=(1, 1, 1, 1), size=1.9, step=0.62, out=OUT, color=None, trim=p.CEDAR, ceiling=True, edge=p.EAVE, wall=p.MUD):
    """A roof on walls with the height z. eaves are the sides (front, right, back, left) that hang over the wall.

    wall is the color of the strip that closes the gap between the beam ends.
    """
    front, right, back, left = (out if side else 0.0 for side in eaves)
    a0, b0, a1, b1 = x0 - left, y0 - front, x1 + right, y1 + back
    if ceiling:
        part.face([(x0, y0, z + 0.015), (x0, y1, z + 0.015), (x1, y1, z + 0.015), (x1, y0, z + 0.015)], part.pick(p.CEDAR[1]))
    _ends(part, x0, y0, x1, y1, z, eaves, step, out, wall)
    part.box((a0 + a1) / 2, (b0 + b1) / 2, z + DENT, a1 - a0, b1 - b0, BOARD, trim, bevel=0.0, bottom=True)
    low, high, soft = z + DENT + BOARD, z + UP, 0.07
    q = [k * 0.05 for k in (left, front, right, back)]
    q = [0.05 if k else 0.0 for k in q]
    cut = [soft if k else 0.0 for k in q]

    def ring(level, more):
        s = [a + b * more for a, b in zip(q, cut)]
        return [(a0 + s[0], b0 + s[1], level), (a1 - s[2], b0 + s[1], level), (a1 - s[2], b1 - s[3], level), (a0 + s[0], b1 - s[3], level)]

    shade = part.pick(edge, 0.015)
    part.loft([ring(low, 0), ring(high - soft, 0), ring(high, 1)], lambda *_: shade, smooth=False, top=False)
    s = [a + b for a, b in zip(q, cut)]
    floor(part, a0 + s[0], b0 + s[1], a1 - s[2], b1 - s[3], high, color or p.ROOF, size)


def _ends(part, x0, y0, x1, y1, z, eaves, step, out, wall):
    """The ends of the beams under the eave, and the wall between them. Without it a person sees through the house."""
    far = out - 0.1
    for side, (a, b) in enumerate((((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0)))):
        if not eaves[side]:
            continue
        length = math.dist(a, b)
        count = max(2, round(length / step))
        with part.along(a, b, z):
            part.face([(0.01, 0.01, -0.04), (length - 0.01, 0.01, -0.04), (length - 0.01, 0.01, DENT + 0.03), (0.01, 0.01, DENT + 0.03)], wall)
            for k in range(count):
                part.box(length * (k + 0.5) / count, 0.06 - far / 2, 0.0, 0.17, far + 0.12, DENT + 0.02, p.CEDAR, bevel=0.0, bottom=True)


def floor(part, x0, y0, x1, y1, z, color, size=1.9):
    """A plain floor. A grid gives the soft shadow its points."""
    nx, ny = max(1, round((x1 - x0) / size)), max(1, round((y1 - y0) / size))
    shift = {(i, j): (part.rng.uniform(-0.2, 0.2) * (0 < i < nx), part.rng.uniform(-0.2, 0.2) * (0 < j < ny)) for i in range(nx + 1) for j in range(ny + 1)}

    def at(i, j):
        dx, dy = shift[i, j]
        return (x0 + (x1 - x0) * (i + dx) / nx, y0 + (y1 - y0) * (j + dy) / ny, z)

    for i in range(nx):
        for j in range(ny):
            with part.floor_of(EARTH):
                part.face([at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)], part.pick(color, 0.035))


def crown(part, a, b, z, count=None, size=0.62, color=p.PLASTER, thick=0.24, trim=p.BLUE):
    """Battlements in steps, from a to b, on a low wall. Each has a blind slit. Only a sacred or a noble house has them."""
    length = math.dist(a, b)
    count = count or max(2, round(length / (size * 1.6)))
    with part.along(a, b, z):
        part.box(length / 2, thick / 2, 0, length, thick, 0.2, color, bevel=0.0)
        for k in range(count):
            u = size / 2 + (length - size) * k / (count - 1)
            for row, share in enumerate((1.0, 0.66, 0.32)):
                part.box(u, thick / 2, 0.19 + size * 0.3 * row, size * share, thick - 0.03 - row * 0.012, size * 0.3 + 0.01, color, bevel=0.0)
            if trim:
                part.box(u, 0.02, 0.27, 0.08, 0.05, size * 0.44, trim, bevel=0.0, bottom=True)


def awning(part, x0, y0, x1, y1, z, high=1.9, color=p.REED, cloth=None):
    """A mat of reeds on four poles, for the shade. cloth holds the colors of its stripes, when it is woven."""
    for x in (x0, x1):
        for y in (y0, y1):
            part.rod((x, y, z), (x, y, z + high), 0.05, p.CEDAR, sides=6)
    for y in (y0, y1):
        part.rod((x0 - 0.15, y, z + high), (x1 + 0.15, y, z + high), 0.045, p.CEDAR, sides=5)
    count = max(3, round((x1 - x0) / 0.36))
    for k in range(count):
        x = x0 - 0.2 + (x1 - x0 + 0.4) * (k + 0.5) / count
        part.box(x, (y0 + y1) / 2 + part.rng.uniform(-0.05, 0.05), z + high + 0.04, (x1 - x0 + 0.4) / count - 0.012, y1 - y0 + 0.5, 0.05, cloth[k % len(cloth)] if cloth else color, bevel=0.0, bottom=True)
