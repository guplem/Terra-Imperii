"""Mulberry trees, pines, bamboo and the animals of a farm."""

import math

from . import palette as p


def mulberry(part, x, y, z=0.0, size=1.0, picked=False, seed=1):
    """A low tree that people cut each year, so its branches start at one thick head."""
    with part.placed(x, y, z, scale=size), part.seeded(seed):
        r = part.rng
        part.lathe(0, 0, 0, [(0.2, 0), (0.12, 0.2), (0.11, 0.8), (0.19, 1.0)], p.BARK, sides=6)
        for k in range(5):
            a = k * math.tau / 5 + r.uniform(-0.2, 0.2)
            q = (math.cos(a) * 0.62, math.sin(a) * 0.62, 1.7 + r.uniform(-0.1, 0.15))
            part.rod((math.cos(a) * 0.08, math.sin(a) * 0.08, 0.93), q, 0.05, p.BARK, sides=5, radius_b=0.03)
            if not picked or k % 2:
                part.lump(q[0], q[1], q[2] - 0.32, (0.85, 0.85, 0.7), p.LEAF, sides=6, rough=0.2, vary=0.07, small=True)
        part.lump(0, 0, 1.6, (0.95, 0.95, 0.8), p.LEAF, sides=7, rough=0.18, vary=0.07)


def pine(part, x, y, z=0.0, size=1.0, seed=3):
    """An old pine of the mountain: a bent trunk and flat clouds of needles."""
    with part.placed(x, y, z, scale=size), part.seeded(seed):
        line = [(0, 0, -0.08), (0, 0, 0.02), (0.12, 0.03, 0.5), (0.14, 0.05, 1.0), (0.02, 0.03, 1.5), (-0.08, 0, 2.0), (0.06, 0.02, 2.5), (0.2, 0.05, 3.0), (0.12, 0, 3.7)]
        part.bar(line, [0.18, 0.18, 0.155, 0.14, 0.125, 0.11, 0.09, 0.075, 0.045], p.BARK)
        for (ox, oy, oz), (cx, cy, cz), wide in (((-0.02, 0, 1.75), (-1.05, 0.1, 2.05), 1.5), ((0.1, 0, 2.5), (1.1, -0.15, 2.7), 1.5), ((0.0, 0, 2.3), (0.15, 0.95, 2.65), 1.3), ((0.2, 0, 3.0), (-0.65, -0.3, 3.3), 1.35), ((0.12, 0, 3.6), (0.12, 0, 3.65), 1.6)):
            part.rod((ox, oy, oz), (cx, cy, cz), 0.055, p.BARK, sides=5)
            part.lump(cx, cy, cz - 0.14, (wide, wide * 0.9, 0.56), p.PINE, sides=8, rough=0.16, vary=0.06, small=True)


def bamboo(part, x, y, z=0.0, count=7, tall=3.6, wide=0.7, seed=5):
    """A clump of canes with thin leaves that hang in fans."""
    with part.placed(x, y, z), part.seeded(seed):
        r = part.rng
        for k in range(count):
            a, d = k * 2.4, wide * 0.5 * math.sqrt(k / count)
            bx, by, h = math.cos(a) * d, math.sin(a) * d, tall * r.uniform(0.72, 1.0)
            lean = 0.17 * h
            foot, top = (bx, by, 0), (bx + math.cos(a) * lean, by + math.sin(a) * lean, h)
            part.rod(foot, top, 0.042, p.GREEN_BAMBOO, sides=5, radius_b=0.022)
            for n, t in enumerate((0.42, 0.58, 0.72, 0.86, 1.0)):
                q = [m + (e - m) * t for m, e in zip(foot, top)]
                for j in range(4):
                    _blade(part, q, k * 1.7 + n * 0.9 + j * math.tau / 4 + r.uniform(-0.3, 0.3), r.uniform(0.42, 0.62), r.uniform(-0.75, -0.1) if t < 1 else 0.1)


def _blade(part, q, turn, long, drop):
    """One long leaf, seen from both sides."""
    ax, ay, w = math.cos(turn), math.sin(turn), 0.085
    tip = (q[0] + ax * long, q[1] + ay * long, q[2] + drop * long)
    mid = (q[0] + ax * long * 0.45, q[1] + ay * long * 0.45, q[2] + 0.07)
    points = [tuple(q), (mid[0] + ay * w, mid[1] - ax * w, mid[2]), tip, (mid[0] - ay * w, mid[1] + ax * w, mid[2])]
    shade = part.pick(p.LEAF, 0.08)
    with part.solid():
        part.face(points, shade)
        part.face([(v[0], v[1], v[2] - 0.012) for v in points[::-1]], tuple(v * 0.85 for v in shade))


def bush(part, x, y, z=0.0, size=0.7, color=None):
    for k in range(3):
        a, d = k * 2.1 + 0.4, size * (0.32 if k else 0.0)
        part.lump(x + math.cos(a) * d, y + math.sin(a) * d, z, (size * (0.7 if k else 1), size * (0.7 if k else 1), size * (0.6 if k else 0.85)), color or p.LEAF, sides=6, rough=0.18, vary=0.08, small=True)


def rock(part, x, y, z, size, sides=7, color=None):
    part.lump(x, y, z, size, color or p.ROCK, sides=sides, rough=0.2, vary=0.06)


def pig(part, x, y, z, turn=0.0, size=1.0, seed=2):
    """A black pig with a long back. It looks to +x."""
    with part.placed(x, y, z, turn=turn, scale=size), part.seeded(seed):
        shade = part.pick(p.PIG)
        rings = []
        for u, r, h in ((-0.5, 0.1, 0.46), (-0.4, 0.21, 0.44), (0.0, 0.25, 0.42), (0.3, 0.21, 0.45), (0.5, 0.14, 0.42), (0.68, 0.075, 0.36), (0.72, 0.07, 0.35)):
            rings.append([(u, math.cos(k * math.tau / 8) * r, h + math.sin(k * math.tau / 8) * r * 1.05) for k in range(8)])
        part.loft([ring for ring in rings], lambda *_: shade, bottom=True)
        for u in (-0.32, 0.27):
            for side in (-0.12, 0.12):
                part.box(u, side, 0, 0.09, 0.09, 0.32, shade, bevel=0.0)
        for side in (-1, 1):
            part.beam((0.47, side * 0.1, 0.52), (0.56, side * 0.17, 0.58), 0.1, 0.03, p.PIG[1])
        part.rod((-0.5, 0, 0.5), (-0.6, 0.03, 0.42), 0.018, shade, sides=4)


def hen(part, x, y, z, turn=0.0, color=None):
    """It looks to +x."""
    with part.placed(x, y, z, turn=turn):
        shade = part.pick(color or p.HEN)
        part.lump(0, 0, 0.09, (0.3, 0.19, 0.2), shade, sides=7, rough=0.04, small=True)
        part.beam((0.08, 0, 0.2), (0.15, 0, 0.35), 0.07, 0.08, shade, up=(0, 1, 0))
        part.box(0.16, 0, 0.32, 0.09, 0.07, 0.08, shade, bevel=0.0, bottom=True)
        part.box(0.16, 0, 0.395, 0.07, 0.025, 0.045, p.RED[1], bevel=0.0)
        part.box(0.22, 0, 0.34, 0.05, 0.03, 0.03, p.YELLOW, bevel=0.0, bottom=True)
        part.beam((-0.12, 0, 0.2), (-0.23, 0, 0.36), 0.05, 0.1, shade, up=(0, 1, 0))
        for side in (-0.04, 0.04):
            part.box(0.01, side, 0, 0.02, 0.02, 0.12, p.YELLOW, bevel=0.0)
