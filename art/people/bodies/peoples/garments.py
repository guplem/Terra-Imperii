"""The parts that the clothes of several peoples share. All of them follow the Roman body, so armor fits over them."""

import math

import numpy as np

from kit.mesh import CLOTH, FIXED, SKIN, TRIM, ellipse, rgb
from kit.weights import ELBOW, KNEE, SHOULDER, WRIST, arm, hangs, skirt, torso

from ..clothes import IN_METRES, LOOSE, SLEEVE, WAIST, close, sleeve_ring, sleeve_rings, sleeve_weights, torso_rows, upper_rings
from ..extras import _around, _below
from ..folds import Folds, line_of, ring, tones
from ..limbs import ARM_Y, ARM_Z, _hand, mirror, round_x

GOLD = rgb("D9AE5C")


def belt_of(s):
    return WAIST + s.high_belt


def hip_rows(skin, s):
    """Two more rows near the hips. Without them the cloth comes through armor when a fighter lifts a leg."""
    return skin.by_level((belt_of(s) - 0.045, belt_of(s) - 0.09), ())


def outline(s, z):
    """Half width, half depth and middle of the Roman clothes at a height."""
    belt = belt_of(s)
    if z >= belt - 0.012:
        return _around(s, z)
    if z <= belt - 0.014:
        return _below(s, z)
    return _around(s, belt - 0.012)


def _heights(top, hem, steps):
    """The rows of hanging cloth. More of them are near the top, where the hips are round."""
    return [hem + (top - hem) * (i / steps) ** 0.85 for i in range(steps + 1)]


def _spread(z, loose, hem):
    return max(0.0, (loose - z) / (loose - hem))


def hang(skin, s, top, hem, *, out=0.0, flare=0.0, folds=None, slot=CLOTH, steps=(4, 3, 2, 1), border=None, narrow=1.0, long=None, extra=(), loose=None, stripe=None):
    """Cloth that hangs from `top` to `hem`, around both legs. `flare` is in metres at the hem.

    `long` cloth follows the knees. Cloth over a long robe needs it too, or the robe comes through.
    `extra` gives more rows, and the flare begins at `loose`, or at `top`.
    """
    stripe = stripe if skin.level < 3 else None
    steps = skin.by_level(*steps)
    weigh = skirt(belt_of(s) - 0.03, long=hangs(hem) if long is None else long)

    shades = {}

    def row(z, more=0.0):
        rx, ry, cy = outline(s, z)
        share = (top - z) / (top - hem)
        slim = 1 + (narrow - 1) * share
        far = out + more + flare * _spread(z, top if loose is None else loose, hem)
        line = line_of(skin, folds, share, stripe is not None)
        shades[z] = tones(line)
        return ring(line, rx * slim + far, ry * slim + far, cy, z, stripe=stripe.half if stripe else 0.0, lift=0.10)

    ends = (z for z in (stripe.low, stripe.high) if hem < z < top) if stripe else ()
    heights = sorted({*_heights(top, hem, steps), *extra, *ends})
    rings = [row(z) for z in heights]
    skin.loft(rings, lambda p, _=None: weigh(p), stripe.over(slot, heights, len(rings[0])) if stripe else slot, tones=[shades[z] for z in heights] if folds and skin.level == 0 else None)
    if hem < KNEE + 0.1:  # not the short cloth over the hips
        close(skin, rings[0], weigh, slot)
    if border and skin.level < 3:
        for low, high, look in border if skin.level < 2 else border[:1]:
            _band(skin, [row(hem + low, 0.004), row(hem + high, 0.004)], weigh, look)


def _band(skin, rings, weigh, look):
    """A border: `TRIM` for one color, or "squares" for a row of squares with the cloth between them."""
    if look != "squares":
        skin.loft(rings, weigh, look)
        return
    if skin.level > 0:
        return
    # The squares are even, and each one bends with the folds below it.
    low, high = ([np.array(p) for p in (*ring, ring[0])] for ring in rings)
    way = np.cumsum([0, *(np.linalg.norm(b - a) for a, b in zip(low, low[1:]))])
    count = 18
    for i in range(count):
        start, end = (way[-1] * (i + part) / count for part in (0.22, 0.78))
        spots = [start, *(at for at in way if start + 0.002 < at < end - 0.002), end]
        skin.loft([[_between(way, ring, at) for at in spots] for ring in (low, high)], lambda p, _=None: weigh(p), TRIM, closed=False)


def _between(way, ring, at):
    """The point of a row after `at` metres."""
    return np.array([np.interp(at, way, [p[i] for p in ring]) for i in range(3)])


def upper(skin, s, *, slot=CLOTH, low=None, high=None, out=0.0, folds=None, edge=None, stripe=None, loose=0.0, belted=True):
    """The part over the belt, from `low` to `high`. Without `high` it closes around the neck. `loose` cloth hangs a little over the belt."""
    stripe = stripe if skin.level < 3 else None
    sides = skin.by_level(16, 10, 6, 4)
    low = belt_of(s) - 0.012 if low is None else low
    rows = [row for row in skin.rows(torso_rows(s)[0]) if row[0] > low + 0.02 and (high is None or row[0] < high - 0.012)]
    rows = [(low, *outline(s, low)), *rows] + ([(high, *outline(s, high))] if high else [])
    rings, shades = upper_rings(skin, [(z, rx + out, ry + out, cy) for z, rx, ry, cy in rows], folds, stripe, loose, belted)
    heights = [ring[0][2] for ring in rings]
    skin.loft(rings, torso, stripe.over(slot, heights, len(rings[0])) if stripe else slot, end=high is None and skin.level > 1, tones=shades)
    if edge is not None and high is None and skin.level < 2:
        neck = [ellipse(sides, 0.0765 + out, 0.0705 + out, cy=0.012, z=1.374), ellipse(sides, 0.040, 0.038, cy=0.012, z=1.366)]
        skin.loft(neck, torso, edge, (0.92, 0.9, 0.9))


def bare_chest(skin, s, low=None):
    """The skin of the upper body, with a line below the chest."""
    upper(skin, s, slot=SKIN, low=low)
    if skin.level == 0 and low is None:
        for sign in (1, -1):
            # The line under the chest muscle.
            points = [(x * sign, *_front(s, x, z, 0.0025)) for x, z in ((0.012, 1.172), (0.050, 1.160), (0.092, 1.176), (0.050, 1.167))]
            skin.patch(points if sign > 0 else points[::-1], torso, SKIN, (0.80, 0.70, 0.67))


def _front(s, x, z, out, back=False):
    """Depth and height of the point of the chest, or of the back, over x."""
    rx, ry, cy = outline(s, z)
    part = min(abs(x) / (rx + out), 1)
    deep = (ry + out) * (1 - part**2.3) ** (1 / 2.3)
    return (cy + deep if back else cy - deep), z


def bare_shoulders(skin, s, wide):
    """The skin from the chest to the arm. It ends inside the arm."""
    sides = skin.by_level(9, 6, 4, 3)
    rows = [
        (0.100 * s.shoulders, 0.046, 0.043, -0.006, 3),
        (SHOULDER - 0.024, 0.061, 0.053, -0.003, 1),
        (SHOULDER + 0.028, 0.058, 0.060, -0.003, 0),
        (SHOULDER + 0.105, 0.0465 * wide, 0.0485 * wide, 0.0, 3),
    ]
    for side in "LR":
        rings = [round_x(sides, x, ARM_Y - 0.004, ARM_Z + dz, ry, rz) for x, ry, rz, dz in skin.rows(rows)]
        skin.loft(mirror(rings, side), sleeve_weights(side), SKIN, flip=side == "R")


def sleeves(skin, s, end, wide=0.0, trim=TRIM, out=0.0):
    """Sleeves of any length. `wide` is how much they open at the end, in metres."""
    sides = skin.by_level(9, 6, 4, 3)
    x_elbow = ELBOW
    rows = [(0.105 * s.shoulders, 0.048, 0.044, -0.006, 3), (SHOULDER - 0.022, 0.066, 0.056, -0.002, 1), (SHOULDER + 0.035, 0.069, 0.063, -0.003, 0)]
    if end > x_elbow:
        rows += [(x_elbow - 0.055, 0.058, 0.060, -0.006, 1), (x_elbow, 0.056, 0.058, -0.008, 2), (x_elbow + 0.055, 0.058, 0.061, -0.010, 1)]
    last = (0.060 + wide, 0.062 + wide) if end > x_elbow else (0.072 + wide, 0.074 + wide)
    rows.append((end, *last, -0.012, 3))
    for side in "LR":
        rings, shades = sleeve_rings(skin, sides, [(x, ARM_Z + dz, ry + out, rz + out) for x, ry, rz, dz in skin.rows(rows)])
        if skin.level == 0:
            shades.append(shades[-1])
            rings.append(round_x(len(rings[0]), end - 0.014, ARM_Y - 0.004, ARM_Z - 0.008, last[0] - 0.014, last[1] - 0.014))
        count = len(rings)

        def shade(row, _, count=count):
            return (0.62, 0.55, 0.57) if skin.level == 0 and row == count - 2 else (1, 1, 1)

        weigh = sleeve_weights(side)
        skin.loft(mirror(rings, side), weigh, CLOTH, shade, flip=side == "R", crease=(count - 2,) if skin.level == 0 else (), tones=shades)
        if trim is not None and skin.level < 2:
            line, wide = line_of(skin, SLEEVE, 1.0, sides=(sides,)), out + 0.0025 + (LOOSE if skin.level == 0 else 0.0)
            band = [sleeve_ring(line, x, ARM_Z - 0.012, last[0] + wide, last[1] + wide) for x in (end - 0.030, end + 0.001)]
            skin.loft(mirror(band, side), weigh, trim, flip=side == "R")


def forearms(skin, wide, start):
    """The arms below long sleeves."""
    rows = [(start, 0.040, 0.038, 3), (WRIST - 0.040, 0.031, 0.029, 1), (WRIST + 0.004, 0.028, 0.023, 3)]
    sides = skin.by_level(9, 6, 4, 3)
    for side in "LR":
        rings = [round_x(sides, x, ARM_Y, ARM_Z, ry * wide, rz * wide) for x, ry, rz in skin.rows(rows)]
        skin.loft(mirror(rings, side), arm(side), SKIN, flip=side == "R", end=skin.level > 1)
        if skin.level < 3:
            _hand(skin, side, 1.0 + (wide - 1) * 0.6, mirror(rings, side)[-1])


def sash(skin, s, slot=TRIM, tall=0.042, out=0.006, color=(1, 1, 1)):
    """A belt of cloth."""
    if skin.level > 2:
        return
    belt = belt_of(s)
    # The folds end below it, so it lies a little over them.
    out, sides = (out + 0.004, 26) if skin.level == 0 else (out, skin.by_level(16, 10, 6))
    rows = [(-0.032, 0.0), (-0.012, 0.005), (tall - 0.030, 0.0)] if skin.level == 0 else [(-0.032, 0.002), (tall - 0.030, 0.002)]
    rings = []
    for up, more in rows:
        rx, ry, cy = outline(s, belt + up)
        rings.append(ellipse(sides, rx + out + more, ry + out + more, cy=cy, z=belt + up, power=2.2))
    skin.loft(rings, torso, slot, color)


def himation(skin, s, low=0.60, slot=TRIM, over=0.0, long=False):
    """A long cloth over the left shoulder and around the body. The right arm is free."""
    near = skin.level == 0
    rings, shades = [], []
    near_rows = ((0.0, 0.040), (0.3, 0.044), (0.55, 0.046), (0.72, 0.045), (0.86, 0.037), (1.0, 0.020))
    for share, out in skin.by_level(near_rows, ((0.0, 0.040), (0.3, 0.042), (0.6, 0.040), (0.82, 0.034), (1.0, 0.020)), ((0.0, 0.040), (1.0, 0.030))):
        out += over * (1 - share)
        ring = []
        line = line_of(skin, Folds(0.017, gather=0.006, seed=7, count=10), 1 - share)
        shades.append(tones(line, IN_METRES))
        for u, fold in line:
            a = math.tau * u
            left = 0.5 + 0.5 * math.sin(a)
            bottom, top = low + 0.10 * left, 1.00 + 0.365 * left**0.8
            z = bottom + (top - bottom) * share
            rx, ry, cy = outline(s, z)
            if z > 1.30:
                rx = max(rx, 0.150)
            ring.append((math.sin(a) * (rx + out - fold), cy - math.cos(a) * (ry + out - fold), z))
        rings.append(ring)
    weigh = skirt(belt_of(s) - 0.03, long=long)
    skin.loft(rings, lambda p, _=None: weigh(p), slot, (1.0, 1.0, 1.0) if near else lambda r, i: (0.93 + 0.08 * (i % 2),) * 3, tones=shades if near else None)


def pins(skin, s):
    """A round pin on each shoulder that holds the cloth."""
    if skin.level > 0:
        return
    for sign in (1, -1):
        x = 0.098 * s.shoulders
        skin.ball((x * sign, -0.034, 1.352), np.array((0.015, 0.012, 0.015)), torso, FIXED, GOLD, sides=5, rows=2)
