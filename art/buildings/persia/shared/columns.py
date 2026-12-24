"""Columns of wood on bells of stone. A rich one carries two bulls, and the beam lies on their backs."""

import math

from . import palette as p

PAINT = (p.RED, p.CREAM, p.BLUE, p.CREAM)


def base(part, x, y, z, r, high=None, square=True):
    """A bell of gray stone with a round ring on it. Leaves show as lines from its top to its foot. Returns its height."""
    h = high or r * 2.6
    low = r * 0.5 if square else 0.0
    if square:
        part.box(x, y, z, r * 4.2, r * 4.2, low, p.STONE, bevel=0.024)
    light, dark = part.pick(p.PALE_STONE, 0.01), part.pick(p.STONE[0], 0.01)
    shape = [(r * 1.85, low), (r * 1.95, low + r * 0.3), (r * 1.35, h - r * 0.75), (r * 1.2, h - r * 0.6)]
    part.lathe(x, y, z, shape, lambda _r, s: light if s % 2 else dark, sides=10, smooth=False, top=False)
    part.lathe(x, y, z, [(r * 1.2, h - r * 0.6), (r * 1.42, h - r * 0.3), (r * 1.2, h)], light, sides=8)
    return h


def shaft(part, x, y, z, h, r, color=p.CEDAR, sides=10, painted=None, rows=None):
    """The wood. `painted` gives the colors of the lozenges around it."""
    if not painted:
        light = part.pick(color, 0.02)
        dark = tuple(v * 0.88 for v in light)
        part.lathe(x, y, z, [(r, 0), (r * 0.94, h * 0.5), (r * 0.84, h)], lambda _r, s: light if s % 2 else dark, sides=sides, smooth=False, top=False)
        return
    sides = 8
    rows = rows or max(4, round(h / (r * 1.7)))

    def at(k, s):
        size, turn = r * (1 - 0.12 * k / rows), math.tau * (s + (0.5 if k % 2 else 0.0)) / sides
        return (x + math.cos(turn) * size, y + math.sin(turn) * size, z + h * k / rows)

    tones = [part.pick(tone, 0.01) for tone in painted]
    with part.solid():
        for k in range(rows):
            shift = 1 if k % 2 else 0
            for s in range(sides):
                part.face([at(k, s), at(k, s + 1), at(k + 1, s + shift)], tones[k % len(tones)])
                part.face([at(k + 1, s), at(k, s + 1 - shift), at(k + 1, s + 1)], tones[(k + 1) % len(tones)])


def bracket(part, x, y, z, r, turn=0.0, color=p.CEDAR):
    """The top of a plain column: a round cushion and a long block that carries the beam. It is r * 2 high."""
    part.lathe(x, y, z, [(r * 0.84, 0), (r * 1.25, r * 0.7), (r * 1.15, r)], color, sides=8, top=False)
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, r * 0.9, r * 6, r * 2, r * 1.1, color, bevel=0.024, bottom=True)


BULLS = 4.65  # the height of a capital with bulls, for a column with the radius 1


def bulls(part, x, y, z, r, turn=0.0, coat=p.CREAM):
    """Two kneeling bulls, back to back. They look away from the beam, and it lies on their backs at z + r * BULLS."""
    part.lathe(x, y, z, [(r * 0.86, 0), (r * 1.2, r * 0.45), (r * 0.95, r * 0.6), (r * 1.3, r * 1.1)], p.YELLOW, sides=7, smooth=False)
    k = r / 0.2
    tone = part.pick(coat, 0.01)
    with part.placed(x, y, z + r * 1.05, turn=turn + 90, scale=k):
        part.box(0, 0, 0, 0.66, 0.42, 0.72, tone, bevel=0.0, bottom=True)
        for side in (-1, 1):
            with part.placed(0, 0, 0, turn=0 if side > 0 else 180):
                chest = [[(a, -w, b), (a, w, b), (c, w, d), (c, -w, d)] for a, b, c, d, w in ((0.3, 0.0, 0.3, 0.7, 0.2), (0.52, 0.04, 0.4, 0.8, 0.19), (0.68, 0.36, 0.42, 0.9, 0.13))]
                part.loft([ring[::-1] for ring in chest][::-1], lambda *_: tone, smooth=False, bottom=True)
                part.box(0.5, 0, 0.36, 0.26, 0.4, 0.09, p.BLUE, bevel=0.0, bottom=True)  # a collar
                with part.placed(0.6, 0, 0.8, roll=52):  # the head looks down at the people
                    part.box(0.16, 0, -0.13, 0.42, 0.28, 0.24, tone, bevel=0.024, bottom=True, taper=0.86)
                    part.box(0.37, 0, -0.12, 0.09, 0.23, 0.17, p.DARK_STONE, bevel=0.0, bottom=True)
                    for s in (-1, 1):
                        part.box(0.13, s * 0.125, 0.02, 0.07, 0.045, 0.07, p.SOOT, bevel=0.0)
                for s in (-1, 1):
                    part.bar([(0.58, s * 0.1, 0.8), (0.6, s * 0.23, 0.81), (0.63, s * 0.3, 0.86), (0.7, s * 0.29, 0.96)], [0.045, 0.044, 0.036, 0.008], p.GOLD, sides=3)
                    part.beam((0.55, s * 0.12, 0.78), (0.55, s * 0.33, 0.72), 0.1, 0.05, tone)
                    part.beam((0.5, s * 0.14, 0.12), (0.78, s * 0.14, 0.1), 0.1, 0.15, tone)  # a bent leg


def column(part, x, y, z, h, r=0.15, turn=0.0, rich=False, painted=None, color=p.CEDAR, square=True, sides=10, rows=None):
    """A whole column of the height h. turn 0 means that the beam over it runs along x."""
    foot = base(part, x, y, z, r, square=square)
    top = r * BULLS if rich else r * 2
    shaft(part, x, y, z + foot, h - foot - top, r, color, sides=sides, painted=painted, rows=rows)
    if rich:
        bulls(part, x, y, z + h - top, r, turn)
    else:
        bracket(part, x, y, z + h - top, r, turn, color=p.CEDAR)


def beam(part, a, b, z, w=0.3, h=0.26, color=p.CEDAR):
    """A beam that lies on columns, from (x, y) to (x, y). z is its lower side."""
    part.beam((*a, z + h / 2), (*b, z + h / 2), w, h, color, bevel=0.02)
