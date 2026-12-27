"""Flat roofs where people live, and sails of cloth that make shade."""

import math

from kit.mesh import EARTH
from mathutils import Vector

from . import palette as p
from .line import inset, parapet

UP = 0.24  # from the top of the walls to the floor of the roof


def terrace(part, corners, z, high=0.5, size=1.6, color=None, thick=0.22, cap=None, out=0.03, beams=None):
    """A ceiling of cedar, a floor of lime and a parapet around it. beams is the side where the ends of the beams look out."""
    low, top = inset(corners, 0, 0.06), inset(corners, 2, 0.06)
    part.face([(low.x, low.y, z + 0.02), (low.x, top.y, z + 0.02), (top.x, top.y, z + 0.02), (top.x, low.y, z + 0.02)], part.pick(p.CEDAR))
    a, b = inset(corners, 0, thick - 0.03), inset(corners, 2, thick - 0.03)
    floor(part, a.x, a.y, b.x, b.y, z + UP, color or p.ROOF, size)
    parapet(part, corners, z, z + UP + high, thick=thick, out=out, cap=cap)
    if beams is not None:
        ends = corners[beams], corners[(beams + 1) % len(corners)]
        length = math.dist(*ends)
        count = max(2, round(length / 1.1))
        with part.along(*ends, z + 0.02):
            for k in range(count):
                part.box(length * (k + 0.5) / count, -0.06, 0, 0.13, 0.36, 0.13, p.CEDAR, bevel=0.0, bottom=True)


def floor(part, x0, y0, x1, y1, z, color, size=1.6):
    """A plain floor. A grid gives the soft shadow its points."""
    nx, ny = max(1, round((x1 - x0) / size)), max(1, round((y1 - y0) / size))
    for i in range(nx):
        for j in range(ny):
            a, b, c, d = x0 + (x1 - x0) * i / nx, x0 + (x1 - x0) * (i + 1) / nx, y0 + (y1 - y0) * j / ny, y0 + (y1 - y0) * (j + 1) / ny
            with part.floor_of(EARTH):
                part.face([(a, c, z), (b, c, z), (b, d, z), (a, d, z)], part.pick(color, 0.015))


def sail(part, corners, color=p.LINEN, trim=p.PURPLE, sag=0.22, edge=0.1, count=3):
    """An old sail as a roof for the shade. corners holds four points (x, y, z) that turn left, seen from above."""
    a, b, c, d = (Vector(q) for q in corners)
    marks = [0.0, edge, *(edge + (1 - 2 * edge) * k / (count - 1) for k in range(1, count - 1)), 1 - edge, 1.0]
    grid = []
    for t in marks:
        row = []
        for s in marks:
            point = a.lerp(b, s).lerp(d.lerp(c, s), t)
            point.z -= sag * math.sin(math.pi * s) * math.sin(math.pi * t) + sag * 0.35 * (math.sin(math.pi * s) + math.sin(math.pi * t)) * 0.5
            row.append(point)
        grid.append(row)
    last = len(marks) - 2
    tones, border = [part.pick(color, 0.02) for _ in range(last + 1)], part.pick(trim, 0.02)
    with part.solid():
        part.sheet(grid, lambda r, s: border if r in (0, last) or s in (0, last) else tones[s], thick=0.035)


def pole(part, x, y, z, height, r=0.055, color=p.CEDAR):
    part.rod((x, y, z), (x, y, z + height), r, color, sides=6)


def canopy(part, x0, y0, x1, y1, z, height=2.2, rise=0.25, color=p.LINEN, trim=p.PURPLE, poles=None, sag=0.2):
    """A sail between four poles. poles is the part that gets them, when they must stay in the open view."""
    where = poles or part
    for x in (x0, x1):
        for y, top in ((y0, height), (y1, height + rise)):
            pole(where, x, y, z, top + 0.05)
    sail(part, [(x0, y0, z + height), (x1, y0, z + height), (x1, y1, z + height + rise), (x0, y1, z + height + rise)], color, trim, sag)


def curtain(part, x0, x1, y, top, drop, color=p.PURPLE, trim=None, folds=5, deep=0.07):
    """Cloth that hangs from a pole along x. It has soft folds, and both sides show."""
    marks = [x0 + (x1 - x0) * k / (folds * 2) for k in range(folds * 2 + 1)]
    shift = [deep * (1 if k % 2 else -1) for k in range(len(marks))]
    tone = part.pick(color, 0.03)
    levels = [(0.0, 0.35), (0.86, 1.0), (1.0, 1.0)]
    with part.solid():
        for (h0, k0), (h1, k1) in zip(levels, levels[1:]):
            shade = part.pick(trim, 0.02) if trim and h0 > 0.5 else tone
            for n in range(len(marks) - 1):
                quad = [(marks[n], y + shift[n] * k1, top - drop * h1), (marks[n + 1], y + shift[n + 1] * k1, top - drop * h1), (marks[n + 1], y + shift[n + 1] * k0, top - drop * h0), (marks[n], y + shift[n] * k0, top - drop * h0)]
                side = tuple(v * (0.93 if n % 2 else 1.0) for v in shade)
                part.face(quad, side)
                part.face([(q[0], q[1] + 0.02, q[2]) for q in quad][::-1], side)
