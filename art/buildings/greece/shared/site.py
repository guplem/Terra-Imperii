"""The ground of a court, and the three steps of a Greek building site: stone first, then brick, then the wood of the roof."""

import math

from kit import furniture, stages
from kit.mesh import EARTH, STONE

from . import palette as g
from .roofs import lines


def earth(part, points, z=0.02, soft=1, color=None, rings=1):
    furniture.ground(part, points, z, color=color or g.EARTH, rings=rings, soft=soft)


def cobbles(part, x0, y0, x1, y1, z, size=0.62, colors=None):
    """Uneven flat stones that fit together."""
    nx, ny = max(1, round((x1 - x0) / size)), max(1, round((y1 - y0) / size))
    r = part.rng
    at = {(i, j): (x0 + (x1 - x0) * i / nx + (r.uniform(-0.13, 0.13) * size * 1.4 if 0 < i < nx else 0), y0 + (y1 - y0) * j / ny + (r.uniform(-0.13, 0.13) * size * 1.4 if 0 < j < ny else 0), z) for i in range(nx + 1) for j in range(ny + 1)}
    for i in range(nx):
        for j in range(ny):
            with part.floor_of(STONE):
                part.face([at[i, j], at[i + 1, j], at[i + 1, j + 1], at[i, j + 1]], part.pick(colors or g.COBBLE, 0.05))


def floor(part, x0, y0, x1, y1, z, color=None, size=1.6):
    """A floor of beaten clay."""
    furniture.paving(part, x0, y0, x1, y1, z, size, colors=color or g.EARTH[:2], made=EARTH)


def marked(part, x0, y0, x1, y1, pile=True):
    stages.marked(part, x0, y0, x1, y1, pile=pile)


def stones(part, lines_, doors=()):
    """The first blocks of the base. lines_ holds (from, to), doors holds (line, from, to)."""
    for n, (a, b) in enumerate(lines_):
        length = math.dist(a, b)
        count = max(1, round(length / 1.0))
        with part.along(a, b):
            for k in range(count):
                u = (k + 0.5) * length / count
                if any(m == n and low < u < high for m, low, high in doors) or part.rng.random() < 0.2:
                    continue
                part.box(u, 0.18, 0, length / count - 0.04, 0.38, part.rng.uniform(0.26, 0.42), g.LIMESTONE, bevel=0.03, jitter=0.015)


def walls(part, lines_, height, share=1.0, doors=(), thick=0.36, wide=1.5, socle=0.6, z=0.0):
    """Stone at the foot and rows of brick over it. With share under 1 the walls end in steps."""
    for n, (a, b) in enumerate(lines_):
        length = math.dist(a, b)
        spans, at = [], 0.0
        for _n, low, high in sorted(d for d in doors if d[0] == n):
            spans.append((at, low))
            at = high
        spans.append((at, length))
        with part.along(a, b, z):
            for low, high in spans:
                if high - low < 0.15:
                    continue
                count = max(1, round((high - low) / wide))
                step = (high - low) / count
                for i in range(count):
                    tall = height * (share * part.rng.uniform(0.75, 1.12) if share < 1 else 1.0)
                    x = low + (i + 0.5) * step
                    part.box(x, thick / 2, 0, step - 0.012, thick + 0.03, min(socle, tall), g.LIMESTONE, bevel=0.0)
                    rows = max(1, round((tall - socle) / 0.52))
                    for row in range(rows if tall > socle + 0.1 else 0):
                        part.box(x, thick / 2 + (row % 2) * 0.012, socle + (tall - socle) * row / rows, step - 0.012, thick - 0.03, (tall - socle) / rows - 0.01, g.BRICKS, bevel=0.0)


def rafters(part, pitch, shape, step=1.1, battens=2, wall=None):
    """The wood of a roof before its tiles, on the same plane as the roof.

    wall is the height of the walls so far. Short posts stand on them and carry the high end.
    """
    points = [pitch.flat(*p) for p in shape]

    def at(u, v, lift):
        p = pitch.at + pitch.along * u + pitch.up * v
        return pitch.on(p.x, p.y, lift)

    for (u, low), high in lines(points, step, 0.2):
        part.beam(at(u, low, -0.05), at(u, high, -0.05), 0.11, 0.14, g.PALE_WOOD)
        head = at(u, high - 0.4, -0.12)
        if wall and head.z - wall > 0.2:
            part.box(head.x, head.y, wall - 0.02, 0.12, 0.12, head.z - wall + 0.02, g.WOOD, bevel=0.0)
    turned = [(v, -u) for u, v in points]
    count = lines(turned, max(0.5, (max(p[1] for p in points) - min(p[1] for p in points)) / battens), 0.3)
    for (v, low), high in count:
        part.beam(at(-low, v, 0.045), at(-high, v, 0.045), 0.09, 0.07, g.WOOD)


def bricks(part, x, y, z=0.03, turn=0.0):
    """Bricks in a stack beside a heap of clay."""
    with part.placed(x, y, z, turn=turn):
        for i in range(3):
            for row in range(3 - (i == 2)):
                part.box(i * 0.46, 0, row * 0.15, 0.42, 0.42, 0.14, g.BRICKS, bevel=0.0, jitter=0.01)
        part.lump(-0.7, 0.1, 0, (0.9, 0.8, 0.34), g.WET_CLAY[0], sides=8, rough=0.1)


scaffold = stages.boards
