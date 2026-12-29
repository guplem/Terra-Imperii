"""Wool and what a loom makes of it."""

import math

from kit import palette as c

DYES = [c.RED, c.TEAL, c.YELLOW, c.LINEN, c.BLUE, c.rgb("8E5A6B")]
WOOL = [c.rgb("F1E8D4"), c.rgb("E6D9BE"), c.rgb("F7F0E0")]


def hang(part, x, y, top, wide, long, color, edge, folds=4):
    """A cloth that hangs in soft folds, with a stripe above its lower edge."""
    r = part.rng
    deep = [0.045 * math.sin(k * 2.1 + r.uniform(0, 1.2)) for k in range(folds + 1)]
    shade, line = part.pick(color, 0.03), part.pick(edge, 0.03)
    ends = [0.0, 0.3, 0.6, 0.78, 0.88, 1.0]
    with part.solid():
        for k in range(folds):
            a, d = x - wide / 2 + wide * k / folds, x - wide / 2 + wide * (k + 1) / folds
            for j, (hi, lo) in enumerate(zip(ends, ends[1:])):
                tone = line if j == 3 else shade
                quad = [(u, y - 0.02 + deep[n] * t, top - long * t) for u, n, t in ((a, k, lo), (d, k + 1, lo), (d, k + 1, hi), (a, k, hi))]
                part.face(quad, tone)
                part.face([(u, v + 0.04, w) for u, v, w in quad][::-1], tuple(value * 0.92 for value in tone))


def folded(part, x, y, z, count, shift=0):
    """Clothes that lie on each other."""
    for n in range(count):
        part.box(x, y, z + n * 0.075, 0.46 - 0.03 * (n % 2), 0.32 - 0.02 * (n % 3), 0.065, DYES[(n + shift) % 6], bevel=0.0)


def fleece(part, x, y, top, wide, color):
    """A fleece over a pole that goes along y: thick at the pole, with a ragged edge."""
    r = part.rng
    with part.solid():
        for side in (-1, 1):
            low = [top - r.uniform(0.62, 0.86) for _ in range(5)]
            us = [y - wide / 2 + wide * k / 4 for k in range(5)]
            for k in range(4):
                for near, dark in ((0.0, 1.0), (0.03, 0.95)):
                    ends = [side * (0.06 - near + 0.05 * math.sin(k + j)) for j in (0, 1)]
                    head = side * (0.055 - near)
                    quad = [(x + ends[0], us[k], low[k]), (x + ends[1], us[k + 1], low[k + 1]), (x + head, us[k + 1], top), (x + head, us[k], top)]
                    part.face(quad if (side > 0) == (near == 0) else quad[::-1], tuple(v * dark for v in part.pick(color, 0.04)))
        part.face([(x - 0.055, y - wide / 2, top), (x + 0.055, y - wide / 2, top), (x + 0.055, y + wide / 2, top), (x - 0.055, y + wide / 2, top)], color)
