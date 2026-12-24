"""The well: a ring of stone, and a small roof of tiles that keeps the pulley and the rope dry."""

import math

from shared import frame, goods, palette as p, plants, tiles
from shared.hall import ground, heap, timber
from kit import stages

S = 0.62  # half of the hole
POST, H = 1.12, 2.55
Z = 0.16


def build(m):
    b = m.body
    ground(b, [(-2.5, -2.3), (0, -2.8), (2.5, -2.3), (2.8, 0), (2.4, 2.2), (0, 2.5), (-2.4, 2.2), (-2.8, 0)], 0.02, soft=2)
    _floor(b)
    _curb(b)
    _posts(b)
    _pulley(b)
    _around(b)
    r = m.roof
    tiles.gable(r, -1.28, -0.52, 1.28, 0.52, H + 0.62, 0.5, eave=0.62, side=0.4, wall=p.LIME, thick=0.12, col=0.4, row=0.62, tails=0.45, posts=False)
    m.marker("Door", 0, -2.9, 0, 180)
    m.work((0, -1.12, Z, 180), (0.35, 1.12, Z, 0))
    m.marker("Store", -2.05, -0.95, 0.02)
    _site(m.stages)


def _floor(b):
    """Slabs that slope away from the hole, with a rim."""
    for i in range(4):
        for k in range(4):
            if i in (1, 2) and k in (1, 2):
                continue
            b.box(-1.2 + i * 0.8, -1.2 + k * 0.8, 0, 0.79, 0.79, Z + b.rng.uniform(-0.012, 0.006), p.STONE, bevel=0.0)


def _curb(b, ready=True):
    """Four slabs that lock at the corners. The water is dark and deep."""
    for side in (-1, 1):
        for r in range(2 if ready else 1):
            b.box(0, side * (S + 0.1), 0.02 + r * 0.38, 2 * S + 0.42 - r * 0.02, 0.2, 0.37, p.ROCK, bevel=0.0)
            b.box(side * (S + 0.1), 0, 0.02 + r * 0.38, 0.2, 2 * S, 0.37, p.ROCK, bevel=0.0)
    if ready:
        for side in (-1, 1):
            b.box(0, side * (S + 0.1), 0.78, 2 * S + 0.5, 0.29, 0.09, p.STONE, bevel=0.02, bottom=True)
            b.box(side * (S + 0.1), 0, 0.78, 0.29, 2 * S - 0.1, 0.09, p.STONE, bevel=0.02, bottom=True)
    for half, z, light in ((S, 0.06, 0.32), (S * 0.5, 0.072, 0.62)):
        b.face([(-half, -half, z), (half, -half, z), (half, half, z), (-half, half, z)], tuple(v * light for v in (p.WATER if ready else p.EARTH_FOOT)))


def _posts(b):
    for x in (-POST, POST):
        frame.column(b, x, 0, Z, H - Z, 0.12)
        frame.bracket(b, x, 0, H, turn=90, wide=0.95)
        for y in (-0.42, 0.42):
            b.beam((x - 0.14, y, H + 0.56), (x + 0.14, y, H + 0.56), 0.14, 0.12, p.WOOD)
    for y in (-0.42, 0, 0.42):
        b.beam((-1.62, y, H + 0.56), (1.62, y, H + 0.56), 0.12, 0.13, p.WOOD)
    b.beam((-POST - 0.3, 0, H - 0.24), (POST + 0.3, 0, H - 0.24), 0.13, 0.17, p.RED)


def _pulley(b):
    """The wheel hangs from the beam. One bucket goes down when the other one comes up."""
    z = H - 0.72
    for y in (-0.09, 0.09):
        b.box(0, y, z - 0.08, 0.1, 0.05, 0.45, p.DARK_WOOD, bevel=0.0, bottom=True)
    b.rod((0, -0.15, z), (0, 0.15, z), 0.035, p.IRON, sides=6)
    ring = [(math.cos(k * math.tau / 12) * 0.23, math.sin(k * math.tau / 12) * 0.23) for k in range(12)]
    b.bar([(a, 0, z + c) for a, c in ring], (0.07, 0.07), p.PALE_WOOD, closed=True, up=(0, 1, 0))
    for k in range(0, 12, 3):
        b.beam((0, 0, z), (ring[k][0], 0, z + ring[k][1]), 0.05, 0.045, p.WOOD, up=(0, 1, 0), ends=False)
    b.beam((0.26, 0, 1.39), (0.26, 0, z), 0.03, 0.03, p.HEMP, up=(0, 1, 0), ends=False)
    b.beam((-0.26, 0, 0.08), (-0.26, 0, z), 0.03, 0.03, p.HEMP, up=(0, 1, 0), ends=False)
    goods.bucket(b, 0.26, 0, 1.0, 0.32)


def _around(b):
    goods.jar(b, -2.05, -0.2, 0.02, 0.62, fill=p.WATER)
    goods.jar(b, -2.1, 0.45, 0.02, 0.5, lid=True)
    goods.bucket(b, 1.35, -1.35, Z, 0.34)
    goods.bucket(b, 1.95, -0.75, 0.02, 0.36, fill=p.SOOT)
    # A trough of stone for the ox.
    with b.placed(2.15, 0.75, 0.02, turn=90):
        for side in (-1, 1):
            b.box(0, side * 0.23, 0, 1.4, 0.13, 0.42, p.ROCK, bevel=0.025)
            b.box(side * 0.64, 0, 0, 0.13, 0.34, 0.41, p.ROCK, bevel=0.0)
        b.face([(-0.58, -0.17, 0.32), (0.58, -0.17, 0.32), (0.58, 0.17, 0.32), (-0.58, 0.17, 0.32)], p.WATER)
    plants.bamboo(b, -1.95, 1.9, 0, 7, 2.6, 0.7)
    plants.rock(b, -1.35, 2.15, 0, (0.55, 0.45, 0.34))
    plants.bush(b, 1.5, 2.1, 0, 0.5)


def _site(parts):
    one, two, three = parts
    stages.marked(one, -1.7, -1.7, 1.7, 1.7, pile=False)
    one.lathe(0, 0, 0.03, [(0.95, 0), (0.86, 0.14), (0.7, 0.14), (0.62, 0.02)], p.EARTH_FOOT, sides=12, smooth=False, top=False, wobble=0.04)
    one.lathe(0, 0, 0.035, [(0.66, 0), (0.1, 0.012)], p.SOOT, sides=12)
    heap(one, 1.05, 1.3, 1.1)
    for part in (two, three):
        ground(part, [(-2.1, -2.1), (2.1, -2.1), (2.1, 2.1), (-2.1, 2.1)], 0.03, soft=0)
        _floor(part)
        _curb(part, ready=part is three)
    timber(two, 0.0, 1.7, 1.6, 2, 4)
    _posts(three)
