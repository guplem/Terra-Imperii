"""The straw roof of a farm: thick layers on two slopes, and a roll of straw that bamboo holds on the ridge."""

import math

from mathutils import Vector

from . import palette as p, tiles


def gable(part, x0, y0, x1, y1, z, rise, eave=0.7, side=0.55, layers=5, thick=0.2, wall=p.EARTH_WALL, wall_thick=0.28, cell=0.62):
    middle, half = (y0 + y1) / 2, (y1 - y0) / 2
    pitch, rng = rise / half, part.rng
    a, b = x0 - side, x1 + side
    planes = [tiles.Pitch((x0, y0), 90, pitch, z), tiles.Pitch((x1, y1), -90, pitch, z)]
    count = max(3, round((b - a) / cell))
    for plane, sign in zip(planes, (-1, 1)):
        out, v = plane.out, Vector((*plane.up, pitch)).normalized()
        u = v.cross(out)  # to the right, seen from outside
        foot = plane.on((a + b) / 2, y0 - eave if sign < 0 else y1 + eave)
        long, wide = (half + eave) * math.hypot(1, pitch), b - a
        part.face([foot + u * k * wide / 2 + v * m for k, m in ((-1, 0), (-1, long), (1, long), (1, 0))], p.OLD_THATCH[2])

        def at(s, t, h):
            return foot + u * (s - 0.5) * wide + v * t + out * h

        for n in range(layers):
            t0, t1 = long * n / layers, min(long, long * (n + 1.2) / layers)
            colors = p.OLD_THATCH + p.THATCH[:1] if n == 0 else p.THATCH
            drops = [rng.uniform(-0.05, 0.05) for _ in range(count + 1)]
            shades = [part.pick(colors, 0.035) for _ in range(count)]
            with part.solid():
                for k in range(count):
                    s0, s1, low0, low1, shade = k / count, (k + 1) / count, t0 + drops[k], t0 + drops[k + 1], shades[k]
                    part.face([at(s0, low0, thick + 0.05), at(s1, low1, thick + 0.05), at(s1, t1, thick - 0.03), at(s0, t1, thick - 0.03)], shade)
                    part.face([at(s0, low0, -0.02 if n == 0 else 0.1), at(s1, low1, -0.02 if n == 0 else 0.1), at(s1, low1, thick + 0.05), at(s0, low0, thick + 0.05)], tuple(q * 0.72 for q in shade))
                for s, flip, m in ((0, 1, 0), (1, -1, count)):
                    low = t0 + drops[m]
                    part.face([at(s, low, -0.02), at(s, low, thick + 0.05), at(s, t1, thick - 0.03), at(s, t1, -0.02)][::flip], tuple(q * 0.8 for q in shades[0 if s == 0 else -1]))
    # The roll on the ridge, three canes, and ropes over all of it.
    top = z + rise + thick * 0.8
    pieces = max(2, round((b - a) / 0.9))
    for k in range(pieces):
        m, q = a - 0.05 + (b - a + 0.1) * k / pieces, a - 0.05 + (b - a + 0.1) * (k + 1.04) / pieces
        ring = [(0.36, -0.2), (0.33, 0.06), (0.17, 0.25), (-0.17, 0.25), (-0.33, 0.06), (-0.36, -0.2)]
        shade = part.pick(p.THATCH, 0.05)
        part.loft([[(x, middle + s, top + t) for s, t in ring] for x in (m, min(q, b + 0.05))], lambda *_, shade=shade: shade, smooth=False, bottom=True, closed=True)
    for s, t in ((-0.3, 0.17), (0.3, 0.17)):
        part.rod((a - 0.12, middle + s, top + t), (b + 0.12, middle + s, top + t), 0.045, p.BAMBOO, sides=5)
    ties = max(3, round((b - a) / 1.5))
    for k in range(ties):
        x = a + 0.4 + (b - a - 0.8) * k / (ties - 1)
        over = [(-0.385, 0.05), (-0.34, 0.25), (0, 0.31), (0.34, 0.25), (0.385, 0.05)]
        part.bar([(x, middle + s, top + t) for s, t in over], (0.05, 0.06), p.OLD_THATCH[1], up=(1, 0, 0))
    if wall:
        for m, q in (((x0, y1), (x0, y0)), ((x1, y0), (x1, y1))):
            tiles.upper(part, planes, m, q, z, wall_thick, wall, tie=True)
    return planes
