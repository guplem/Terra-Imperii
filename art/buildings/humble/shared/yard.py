"""The ground that feet made bare, and the things that a family has before there is a potter or a smith."""

import math

from kit import furniture, palette as c

from . import palette as p, sticks


def bare_ground(b, points, z=0.02, pebbles=6, keep=()):
    """A soft patch of earth. The pebbles stay away from the places in `keep`: (x, y, radius)."""
    line = [tuple(q) for q in furniture._soft(points)]
    r = b.rng
    x, y = sum(q[0] for q in line) / len(line), sum(q[1] for q in line) / len(line)
    tone, before = b.pick(c.EARTH, 0.0), None
    for k, high in ((1.0, 0.004), (0.9, z), (0.45, z), (0.0, z)):  # a thin edge, so no line of shadow shows around it
        now = [(x + (q[0] - x) * k * r.uniform(0.98, 1.02), y + (q[1] - y) * k * r.uniform(0.98, 1.02), high) for q in line]
        for i in range(len(line) if before else 0):
            j = (i + 1) % len(line)
            b.face([before[i], before[j], now[j], now[i]] if k else [before[i], before[j], (x, y, z)], b.pick(tone, 0.008))
        before = now
    for _ in range(pebbles * 4):
        q, k, size = r.choice(line), r.uniform(0.55, 0.97), r.uniform(0.08, 0.17)
        spot = (x + (q[0] - x) * k, y + (q[1] - y) * k)
        if pebbles and all(math.dist(spot, one[:2]) > one[2] for one in keep):
            b.lump(*spot, 0, (size, size, size * 0.6), p.FIELD_STONE, sides=5, small=True)
            pebbles -= 1


def hole(part, x, y, size=0.24):
    """The hole for a post, with the earth around it."""
    part.lathe(x, y, 0.02, [(size, 0), (size * 0.75, 0.09), (size * 0.42, 0.09), (size * 0.33, 0.02)], c.EARTH[0], sides=7, smooth=False)


def axe(b, x, y, z, turn=30, tilt=-38):
    """A stone axe that sticks in a block."""
    with b.placed(x, y, z, turn=turn, tilt=tilt):
        b.beam((0, 0, 0), (0, 0, 0.72), 0.045, 0.045, c.PALE_WOOD, up=(0, 1, 0))
        b.box(0.05, 0, 0.0, 0.24, 0.075, 0.13, p.FLINT, bevel=0.02, bottom=True)
        sticks.tie(b, (0, 0, 0.07), (1, 0, 0), 0.075, turns=2)


def block(b, x, y, high=0.46, size=0.25):
    b.rod((x, y, 0), (x - 0.02, y, high), size, c.BARK, sides=9, end_color=c.PALE_WOOD)


def basket(b, x, y, z, size=0.5, fill=None, high=0.72):
    """A basket from the hands of the village: wide, with a thick rim."""
    b.lathe(x, y, z, [(size * 0.34, 0), (size * 0.47, size * high * 0.5), (size * 0.44, size * high)], c.STRAW, sides=9, smooth=False, top=False, wobble=0.03)
    b.lathe(x, y, z + size * high * 0.86, [(size * 0.455, 0), (size * 0.5, size * 0.05), (size * 0.44, size * 0.1), (size * 0.38, size * 0.06)], p.OLD[1], sides=9, top=False)
    b.lathe(x, y, z + size * high * 0.72, [(size * 0.43, 0), (size * 0.1, size * 0.09)], fill or p.TOP, sides=9)
