"""A Roman grave: a bed of earth with violets, a stone with a round top, and a lamp.

It has three pieces. `Mound` and `Stone` are the grave from near, and the stone comes after the mound. `Far` is both in
a few triangles. The front looks to -y, and a visitor stands there.
"""

import math

from kit import palette as c

TALL, WIDE, THICK, BACK = 1.12, 0.62, 0.17, 0.42


def build(m):
    _mound(m.piece("Mound"))
    _stone(m.piece("Stone"))
    _far(m.piece("Far"))


def _mound(p):
    """The bed of earth, with small stones around it."""
    ring = lambda k, z: [(math.cos(math.tau * i / 14) * 0.47 * k, -0.06 + math.sin(math.tau * i / 14) * 0.6 * k, z) for i in range(14)]
    p.loft([ring(1.06, -0.1), ring(1.0, 0.03), ring(0.82, 0.12), ring(0.45, 0.17)], c.EARTH[2])
    r = p.rng
    for i in range(17):
        a = math.tau * i / 17
        p.lump(math.cos(a) * 0.5, -0.06 + math.sin(a) * 0.62, 0.02, (0.19, 0.15, 0.13), c.ROCK, sides=6, small=True)
    # Violets: a tuft of leaves with a few flowers.
    for x, y in ((-0.2, -0.1), (0.17, -0.2), (0.02, 0.12), (-0.12, -0.36), (0.24, 0.06)):
        for i in range(5):
            a = math.tau * i / 5 + x * 9
            tip = (x + math.cos(a) * 0.09, y + math.sin(a) * 0.09, 0.24)
            side = (-math.sin(a) * 0.03, math.cos(a) * 0.03)
            p.face([(x, y, 0.13), (tip[0] - side[0], tip[1] - side[1], 0.21), tip, (tip[0] + side[0], tip[1] + side[1], 0.21)], p.pick(c.LEAF))
        for i in range(2):
            p.lump(x + r.uniform(-0.06, 0.06), y + r.uniform(-0.06, 0.06), 0.23, (0.06, 0.06, 0.05), c.rgb("7E5A9B"), sides=5, small=True)


def _slab(p, wide, thick, low, high, color, steps=8):
    """A stone with a round top. The points go around its front."""
    half, spring = wide / 2, high - wide / 2
    edge = [(-half, low), (half, low), (half, spring)]
    edge += [(math.cos(math.pi * i / steps) * half, spring + math.sin(math.pi * i / steps) * half) for i in range(1, steps)] + [(-half, spring)]
    y0, y1 = BACK - thick / 2, BACK + thick / 2
    p.face([(x, y0, z) for x, z in edge], color)
    p.face([(x, y1, z) for x, z in reversed(edge)], color)
    for (x, z), (u, v) in zip(edge, edge[1:] + edge[:1]):
        p.face([(x, y0, z), (x, y1, z), (u, y1, v), (u, y0, v)], color)


def _stone(p):
    p.box(0, BACK, -0.1, WIDE + 0.24, THICK + 0.2, 0.24, c.STONE, bevel=0.03)
    _slab(p, WIDE, THICK, 0.1, TALL, c.MARBLE[0])
    face = BACK - THICK / 2
    # A wreath, and the lines of a text that nobody can read from here.
    for i in range(14):
        a = math.tau * i / 14
        p.lump(math.cos(a) * 0.13, face - 0.012, 0.8 + math.sin(a) * 0.13, (0.075, 0.045, 0.06), c.LEAF[1:], sides=5, small=True)
    for row, wide in enumerate((0.42, 0.36, 0.4, 0.24)):
        z = 0.54 - row * 0.085
        p.face([(-wide / 2, face - 0.006, z), (wide / 2, face - 0.006, z), (wide / 2, face - 0.006, z + 0.032), (-wide / 2, face - 0.006, z + 0.032)], c.DARK_RED)
    # The lamp stands on the foot of the stone.
    p.lathe(0.27, BACK - 0.13, 0.13, [(0.03, 0), (0.06, 0.025), (0.055, 0.05), (0.02, 0.06)], c.CLAY, sides=8)
    p.rod((0.27, BACK - 0.17, 0.165), (0.27, BACK - 0.24, 0.175), 0.022, c.CLAY, sides=5)


def _far(p):
    """From the usual height: a low, dark bed with a pale edge, and a stone with a round top."""
    ring = lambda k, z: [(math.cos(math.tau * i / 7) * 0.5 * k, -0.06 + math.sin(math.tau * i / 7) * 0.62 * k, z) for i in range(7)]
    p.loft([ring(1.14, -0.1), ring(0.8, 0.12)], c.ROCK[1], top=False)
    # The leaves and flowers are gone from here, so the earth takes their shade.
    p.loft([ring(0.92, 0.11), ring(0.5, 0.17)], tuple(part * 0.7 for part in c.EARTH[2]))
    _slab(p, WIDE, THICK, 0.0, TALL, c.MARBLE[0], steps=4)
