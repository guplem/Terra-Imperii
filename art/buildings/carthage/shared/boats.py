"""The ships of Carthage: a war galley with eyes and a ram, and the small boat with the head of a horse."""

import math

from . import goods, palette as p, signs
from .roofs import curtain

# For each station from the bow to the stern: its place, the half width, the height of the rail and of the keel.
GALLEY = [(0.0, 0.05, 1.95, 0.42), (0.07, 0.36, 1.72, 0.12), (0.2, 0.8, 1.55, 0.0), (0.36, 1.0, 1.48, 0.0), (0.55, 1.0, 1.48, 0.0), (0.74, 0.9, 1.6, 0.05), (0.89, 0.62, 2.0, 0.5), (1.0, 0.14, 2.65, 1.5)]
SMALL = [(0.0, 0.05, 1.0, 0.5), (0.12, 0.5, 0.78, 0.1), (0.35, 0.96, 0.68, 0.0), (0.65, 0.96, 0.68, 0.0), (0.88, 0.5, 0.78, 0.1), (1.0, 0.05, 1.0, 0.5)]


def hull(part, length, beam, stations, deck=0.38, tones=(p.PURPLE, p.CEDAR, p.PITCH), eye=0.15):
    """A shell of planks with a rail, a deck and two eyes. The keel lies on z = 0, and the bow looks to -y."""
    half = beam / 2
    spots = [(-length / 2 + t * length, w * half, rail, keel) for t, w, rail, keel in stations]
    rings = []
    for y, w, rail, keel in spots:
        tall = rail - keel
        side = [(w, rail), (w * 1.04, rail - tall * 0.16), (w * 0.94, keel + tall * 0.42), (w * 0.34, keel + tall * 0.07), (0.0, keel)]
        rings.append([(x, y, z) for x, z in side] + [(-x, y, z) for x, z in reversed(side[:-1])])
    paint = [tones[0], tones[1], tones[2], tones[2], tones[2], tones[2], tones[1], tones[0]]
    part.loft(rings, lambda _r, s: part.pick(paint[s], 0.02), closed=False)
    thick = 0.07
    with part.solid():
        for (y0, w0, r0, k0), (y1, w1, r1, k1) in zip(spots, spots[1:]):
            i0, i1 = max(0.01, w0 - thick), max(0.01, w1 - thick)
            d0, d1 = max(k0 + 0.1, r0 - deck), max(k1 + 0.1, r1 - deck)
            part.face([(-i0, y0, d0), (i0, y0, d0), (i1, y1, d1), (-i1, y1, d1)], part.pick(p.PALE_WOOD, 0.03))
            for side in (1, -1):
                part.face([(side * i0, y0, r0), (side * w0, y0, r0), (side * w1, y1, r1), (side * i1, y1, r1)][::side], p.DARK_CEDAR[1])
                part.face([(side * i0, y0, d0), (side * i0, y0, r0), (side * i1, y1, r1), (side * i1, y1, d1)][::side], tones[1][0] if isinstance(tones[1], list) else tones[1])
    (y0, w0, r0, k0), (y1, w1, r1, k1) = spots[1], spots[2]
    z = (r0 + r1) / 2 - (r0 - k0) * 0.3
    for side in (1, -1):
        a, b = (side * w0, y0), (side * w1, y1)
        with part.along(*((a, b) if side > 0 else (b, a))):
            u = math.dist(a, b) * (0.3 if side > 0 else 0.7)
            signs.disc(part, u, 0.0, z, eye, p.LINEN[2], 0.05)
            signs.disc(part, u, -0.03, z, eye * 0.5, p.PITCH, 0.05, sides=7)
    return spots


def galley(part, x, y, z, length=13.4, beam=2.5, tilt=0.0, sail=p.PURPLE):
    """A warship on its slip. Its mast lies on the deck, because the ship sleeps in a shed."""
    with part.placed(x, y, z, tilt=tilt):
        spots = hull(part, length, beam, GALLEY)
        front, back = -length / 2, length / 2
        # The ram: one piece of bronze that goes on from the keel, with three blades.
        part.loft([[(sx * w, front + dy, 0.55 + sz * h) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for dy, w, h in ((1.3, 0.3, 0.42), (0.2, 0.19, 0.27), (-0.55, 0.13, 0.22), (-0.8, 0.09, 0.2))], p.BRONZE, smooth=False)
        for level in (-0.13, 0.0, 0.13):
            part.box(0, front - 0.62, 0.53 + level, 0.34, 0.44, 0.07, p.BRONZE, bevel=0.0, bottom=True)
        # The post of the bow bends forward, and the stern ends in a fan.
        post = [(front + 0.02, 1.7), (front - 0.07, 2.12), (front - 0.15, 2.4), (front - 0.26, 2.6), (front - 0.42, 2.72)]
        part.bar([(0, *q) for q in post], [(0.2, 0.13)] * 3 + [(0.18, 0.12), (0.15, 0.11)], lambda k, _: p.PURPLE if k < 2 else p.GOLD, up=(1, 0, 0))
        bend = [(back - 0.1, 2.4), (back + 0.12, 2.64), (back + 0.21, 2.9), (back + 0.13, 3.17), (back - 0.04, 3.32), (back - 0.25, 3.4)]
        part.bar([(0, *q) for q in bend], (0.13, 0.2), p.PURPLE, up=(1, 0, 0))
        for k, (y0, z0) in enumerate(((0.17, 3.06), (0.08, 3.21), (-0.04, 3.31), (-0.2, 3.38))):
            part.beam((0, back + y0, z0), (0, back - 0.45 - k * 0.12, 3.15 + k * 0.12), 0.06, 0.1, p.GOLD if k % 2 else p.BLUE, up=(1, 0, 0))
        # Holes for the oars, under a blue line.
        for side in (1, -1):
            for k in range(8):
                t = 0.27 + k * 0.066
                w = _width(spots, front + t * length)
                part.box(side * w * 1.0, front + t * length, 1.02, 0.09, 0.2, 0.17, p.LINEN[1], bevel=0.0, bottom=True)
        for k in range(7):
            part.box(0, front + length * (0.26 + k * 0.075), 1.1, beam * 0.86, 0.22, 0.2, p.PALE_WOOD, bevel=0.0, bottom=True)
        part.rod((0.0, front + 2.9, 1.39), (0.0, back - 2.7, 1.39), 0.1, p.CEDAR, sides=7)
        for k in range(6):
            part.rod((0.35, front + 3.6 + k * 0.85, 1.42), (0.35, front + 4.4 + k * 0.85, 1.42), 0.13 + 0.015 * (k % 2), sail, sides=7)
        # A small tent of cloth for the captain.
        w = _width(spots, back - 2.0)
        y0, y1 = back - 2.5, back - 1.4
        for side in (1, -1):
            part.box(side * (w - 0.12), y0, 1.38, 0.06, 0.06, 1.27, p.CEDAR, bevel=0.0)
            part.box(side * (w - 0.3), y1, 1.61, 0.06, 0.06, 1.09, p.CEDAR, bevel=0.0)
        rows = [[(math.cos(a) * (w - 0.1 - 0.15 * n), yy, 2.6 + math.sin(a) * 0.42) for a in (math.pi * k / 6 for k in range(7))] for n, yy in enumerate((y0, y1))]
        part.sheet(rows, lambda _r, k: p.PURPLE if k % 2 else p.LINEN[0], thick=0.03)


def _width(spots, y):
    for (y0, w0, *_), (y1, w1, *_) in zip(spots, spots[1:]):
        if y0 <= y <= y1:
            return w0 + (w1 - w0) * (y - y0) / (y1 - y0)
    return spots[-1][1]


def horse_boat(part, x, y, z, length=4.6, beam=1.6, turn=0.0, cradle=True, cargo=False):
    """The boat that the Greeks called a horse, because of the head on its bow. It carried fish and jars."""
    up = 0.26 if cradle else 0.0
    with part.placed(x, y, z, turn=turn):
        for side in (-1, 1) if cradle else ():
            part.box(0, side * length * 0.22, 0, beam * 0.95, 0.22, up + 0.02, p.DARK_CEDAR, bevel=0.0)
            for end in (-1, 1):
                part.beam((end * beam * 0.55, side * length * 0.22, 0.02), (end * beam * 0.44, side * length * 0.22, 0.62), 0.1, 0.12, p.DARK_CEDAR)
        with part.placed(0, 0, up):
            hull(part, length, beam, SMALL, deck=0.3, tones=(p.BLUE, p.PALE_WOOD, p.PITCH), eye=0.1)
            front = -length / 2
            _horse(part, front)
            for k in (-0.16, 0.12):
                part.box(0, k * length, 0.5, beam * 0.88, 0.22, 0.07, p.CEDAR, bevel=0.0, bottom=True)
            for k in range(6) if cargo else ():
                goods.jar(part, -0.24 + (k % 2) * 0.48, -0.42 + (k // 2) * 0.36, 0.38, 0.72, tilt=-10, seal=True)
            back = length / 2
            tail = [(back - 0.08, 0.8), (back + 0.08, 1.06), (back + 0.1, 1.28), (back - 0.12, 1.55)]
            part.bar([(0, *q) for q in tail], (0.09, 0.16), p.BLUE, up=(1, 0, 0))


def _horse(part, front):
    tone = p.LINEN[2]
    neck = [(0, front + 0.12, 0.75), (0, front - 0.04, 1.0), (0, front - 0.13, 1.24), (0, front - 0.18, 1.5)]
    part.bar(neck, [(0.31, 0.17), (0.29, 0.17), (0.26, 0.165), (0.24, 0.16)], tone, up=(1, 0, 0))
    part.beam((0, front - 0.06, 1.55), (0, front - 0.5, 1.33), 0.15, 0.19, tone)
    part.beam((0, front + 0.09, 1.0), (0, front - 0.07, 1.62), 0.07, 0.06, p.PURPLE, up=(1, 0, 0))
    for side in (-1, 1):
        part.beam((side * 0.05, front - 0.1, 1.6), (side * 0.06, front - 0.07, 1.76), 0.04, 0.05, tone)
        part.box(side * 0.075, front - 0.22, 1.49, 0.02, 0.05, 0.05, p.PITCH, bevel=0.0, bottom=True)


def sail_line(part, x0, x1, y, z, colors, drop=1.6, height=2.6):
    """Sails that dry on a line between two poles."""
    for x in (x0, x1):
        part.rod((x, y, z), (x, y, z + height), 0.05, p.CEDAR, sides=6)
    part.rod((x0 - 0.1, y, z + height - 0.05), (x1 + 0.1, y, z + height - 0.05), 0.025, p.ROPE, sides=4)
    wide = (x1 - x0 - 0.2) / len(colors)
    for k, tone in enumerate(colors):
        curtain(part, x0 + 0.1 + wide * k + 0.05, x0 + 0.1 + wide * (k + 1) - 0.05, y, z + height - 0.05, drop, tone, folds=3)
