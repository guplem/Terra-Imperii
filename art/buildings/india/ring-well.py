"""The well: a deep shaft of rings of burnt clay, a floor of bricks, and a small roof that keeps the rope dry."""

import math

from kit import stages

from shared import frame, goods, palette as p, plants
from shared.hut import Hut, bricks, clay_heap, ground, timber
from shared.shapes import disc

R = 0.56  # of the hole
Z = 0.14
POST, H = 1.18, 2.5
ROOF = Hut(2.7, 1.7, H + Z, 0.95, eave=0.34, side=0.3, prow=0.24, drop=0.2, layers=5, cell=0.7, finials=1, tips=2, wall=None, roll=1.2)


def build(m):
    b = m.body
    ground(b, [(-2.3, -2.2), (0, -2.6), (2.3, -2.2), (2.7, 0), (2.3, 2.2), (0, 2.5), (-2.3, 2.2), (-2.7, 0)], 0.02)
    _floor(b)
    _shaft(b, 2)
    _frame(b)
    _wheel(b)
    _around(b)
    ROOF.roof(m.roof)
    m.marker("Door", 0, -2.8, 0, 180)
    m.work((0, -1.12, Z, 180), (0.35, 1.12, Z, 0))
    m.marker("Store", -1.95, -1.1, 0.02)
    _site(m.stages)


def _floor(b):
    """Bricks around the shaft in two rings."""
    for ring, (r0, r1, count) in enumerate(((R + 0.1, 1.12, 14), (1.13, 1.6, 20))):
        for k in range(count):
            a, c = (math.tau * (k + m) / count + ring * 0.1 for m in (0.02, 0.98))
            low = [(math.cos(t) * d, math.sin(t) * d) for t, d in ((a, r0), (a, r1), (c, r1), (c, r0))]
            top = Z + b.rng.uniform(-0.01, 0.006) - ring * 0.02
            b.loft([[(x, y, h) for x, y in low] for h in (0, top)], b.pick(p.BRICK, 0.05), smooth=False)


def _shaft(b, rings, low=Z - 0.05):
    """Clay rings stand on each other. The ones over the ground keep children away from the hole."""
    for k in range(rings):
        shade = b.pick(p.CLAY, 0.05)
        z = low + k * 0.36
        b.lathe(0, 0, z, [(R + 0.08, 0), (R + 0.08, 0.27), (R + 0.14, 0.29), (R + 0.14, 0.355), (R, 0.355), (R, 0)], lambda *_, shade=shade: shade, sides=16, top=False, smooth=False)
    b.lathe(0, 0, 0.03, [(R, 0.0), (R, Z)][::-1], p.CLAY[2], sides=16, top=False, smooth=False)
    disc(b, 0, 0, 0.035, R + 0.05, tuple(v * 0.34 for v in p.WATER), 16)
    disc(b, 0.03, 0.02, 0.045, R * 0.55, tuple(v * 0.62 for v in p.WATER), 12)


def _frame(b):
    for x in (-POST, POST):
        for y in (-0.62, 0.62):
            frame.post(b, x, y, 0 if abs(x) > 2 else Z - 0.02, H + 0.02, 0.13, brace=0.0)
        b.beam((x, -0.88, H + 0.06), (x, 0.88, H + 0.06), 0.13, 0.14, p.TIMBER)
    for y in (-0.72, 0.72):
        b.beam((-1.5, y, H + 0.17), (1.5, y, H + 0.17), 0.13, 0.13, p.TIMBER)
    b.beam((-POST - 0.2, 0, H - 0.1), (POST + 0.2, 0, H - 0.1), 0.13, 0.16, p.RED)
    for x in (-POST, POST):
        b.box(x, 0, H - 0.05, 0.13, 0.13, 0.12, p.TIMBER, bevel=0.0)


def _wheel(b):
    """The wheel hangs from the red beam. One pot goes down when the other one comes up."""
    z = H - 0.68
    for y in (-0.09, 0.09):
        b.box(0, y, z - 0.08, 0.1, 0.05, 0.6, p.DARK_TIMBER, bevel=0.0, bottom=True)
    b.rod((0, -0.15, z), (0, 0.15, z), 0.035, p.IRON, sides=6)
    ring = [(math.cos(k * math.tau / 12) * 0.23, math.sin(k * math.tau / 12) * 0.23) for k in range(12)]
    b.bar([(a, 0, z + c) for a, c in ring], (0.07, 0.07), p.PALE_TIMBER, closed=True, up=(0, 1, 0))
    for k in range(0, 12, 3):
        b.beam((0, 0, z), (ring[k][0], 0, z + ring[k][1]), 0.05, 0.045, p.TIMBER, up=(0, 1, 0), ends=False)
    b.beam((0.26, 0, 1.38), (0.26, 0, z), 0.03, 0.03, p.OLD_THATCH, up=(0, 1, 0), ends=False)
    b.beam((-0.26, 0, 0.05), (-0.26, 0, z), 0.03, 0.03, p.OLD_THATCH, up=(0, 1, 0), ends=False)
    goods.pot(b, 0.26, 0, 1.05, 0.38, fill=p.WATER)
    b.lathe(0.26, 0, 1.345, [(0.085, 0), (0.095, 0.03), (0.06, 0.06)], p.OLD_THATCH, sides=7, smooth=False)


def _around(b):
    goods.pot(b, -1.95, -0.35, 0.02, 0.58, fill=p.WATER, ring=True)
    goods.pot(b, -2.05, 0.35, 0.02, 0.5, lid=True, ring=True)
    goods.pot(b, 1.0, -1.95, 0.02, 0.46, fill=p.WATER, ring=True)
    # New rings for the next shaft wait on the ground.
    for k in range(2):
        shade = b.pick(p.CLAY, 0.06)
        b.lathe(-1.55, 1.75, 0.02 + k * 0.33, [(0.42, 0), (0.42, 0.25), (0.47, 0.27), (0.47, 0.33), (0.37, 0.33), (0.37, 0.02)], lambda *_, shade=shade: shade, sides=12, top=False, smooth=False)
    disc(b, -1.55, 1.75, 0.045, 0.4, p.GROUND[2], 12)
    # The oxen drink from a trough.
    with b.placed(2.1, 0.55, 0.02, turn=90):
        for side in (-1, 1):
            b.box(0, side * 0.23, 0, 1.4, 0.13, 0.42, p.SANDSTONE, bevel=0.025)
            b.box(side * 0.64, 0, 0, 0.13, 0.34, 0.41, p.SANDSTONE, bevel=0.0)
        b.face([(-0.58, -0.17, 0.32), (0.58, -0.17, 0.32), (0.58, 0.17, 0.32), (-0.58, 0.17, 0.32)], p.WATER)
    plants.banana(b, 1.45, 2.0, 0, 1.0)


def _site(parts):
    one, two, three = parts
    stages.marked(one, -1.7, -1.7, 1.7, 1.7, pile=False)
    one.lathe(0, 0, 0.03, [(1.0, 0), (0.9, 0.15), (0.72, 0.15), (0.62, 0.02)], p.MUD_FOOT, sides=12, smooth=False, top=False, wobble=0.04)
    disc(one, 0, 0, 0.045, 0.68, p.SOOT, 12)
    clay_heap(one, 1.15, 1.2, 1.0)
    for part in (two, three):
        ground(part, [(-2.0, -2.0), (2.0, -2.0), (2.0, 2.0), (-2.0, 2.0)], 0.03, soft=0)
        _shaft(part, *((1, 0.0) if part is two else (2,)))
    bricks(two, (-1.9, -1.4), (-1.9, 0.2), 0.8, 0.5)
    timber(two, 0.2, 1.6, 1.8, 2, 86)
    _floor(three)
    _frame(three)
