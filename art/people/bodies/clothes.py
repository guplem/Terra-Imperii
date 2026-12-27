"""Tunics, dresses and the clothes over them. The measures of a `Shape` make each body different."""

import math
from dataclasses import dataclass

import numpy as np

from kit.mesh import CLOTH, FIXED, SKIN, TRIM, ellipse, rgb, smooth
from kit.weights import KNEE, SHOULDER, arm, hangs, skirt, torso

from .folds import Folds, line_of, ring, tones
from .limbs import ARM_Y, ARM_Z, mirror, round_x

WAIST = 0.945
FLOOR = (0.80, 0.77, 0.78)  # the light on the cloth between the knees


@dataclass
class Shape:
    shoulders: float = 1.0
    chest: float = 1.0
    waist: float = 1.0
    hips: float = 1.0
    belly: float = 0.0  # metres to the front
    bust: float = 0.0
    hem: float = KNEE + 0.055  # the height of the lower border
    flare: float = 1.0
    sleeve: float = 0.150  # the length, from the shoulder
    high_belt: float = 0.0  # a dress has its belt under the chest


def torso_rows(s):
    """Height, half width, half depth, middle in depth, last level."""
    w, h = s.waist, s.hips
    belt = WAIST + s.high_belt
    return [
        (belt - 0.012, 0.131 * w, 0.098 * w + s.belly * 0.5, 0.010 - s.belly * 0.5, 3),
        (belt + 0.045, 0.146 * (w + s.chest) / 2, 0.113 * w + s.belly * 0.45, 0.006 - s.belly * 0.4 - s.bust * 0.3, 1),
        (1.120, 0.152 * s.chest, 0.112 * s.chest + s.bust * 0.35, 0.010 - s.bust * 0.45, 3 if s.high_belt == 0 else -1),
        (1.185, 0.160 * s.chest, 0.116 * s.chest + s.bust * 0.7, 0.012 - s.bust * 0.75, 1),
        (1.250, 0.168 * s.shoulders, 0.110 * s.chest + s.bust * 0.2, 0.018 - s.bust * 0.2, 2),
        (1.308, 0.158 * s.shoulders, 0.094, 0.026, 3),
        (1.350, 0.115 * s.shoulders, 0.080, 0.022, 0),
        (1.376, 0.074, 0.068, 0.012, 3),
    ], [
        (1.0, 0.205 * h, 0.166 * h, 0.012, 3),
        (0.62, 0.196 * h, 0.158 * h, 0.012, 2),
        (0.30, 0.180 * h, 0.142 * h + s.belly * 0.3, 0.012 - s.belly * 0.2, 0),
        (0.12, 0.163 * h, 0.124 * h + s.belly * 0.5, 0.012 - s.belly * 0.45, 1),
        (0.0, 0.133 * w, 0.100 * w + s.belly * 0.5, 0.010 - s.belly * 0.5, 3),
    ]  # fmt: skip


def upper_rings(skin, rows, folds, stripe=None, loose=0.0, belted=True):
    """The rows of cloth over the chest. The folds are deep where a belt holds the cloth and at the shoulders, and flat between them."""
    near = skin.level == 0 and folds is not None
    low = rows[0][0]
    if near and loose:
        # The cloth hangs a little over the belt before it goes in.
        z = low + 0.026
        rx, ry, cy = (float(np.interp(z, [row[0] for row in rows], [row[i] for row in rows])) for i in (1, 2, 3))
        rows = sorted([*rows, (z, rx + loose, ry + loose, cy)])
    rings, shades = [], []
    for z, rx, ry, cy in rows:
        share = max(1 - (z - low) / 0.17, 0.0) * belted if z < 1.2 else 0.75 * smooth(1.19, 1.27, z) * smooth(1.385, 1.33, z)
        line = line_of(skin, folds, share, stripe is not None)
        rings.append(ring(line, rx, ry, cy, z, power=2.3, stripe=stripe.half if stripe else 0.0))
        shades.append(tones(line))
    return rings, shades if near else None


def add_tunic(skin, s, trim=True):
    """One piece from the neck to the hem, with a belt."""
    sides = skin.by_level(16, 10, 6, 4)
    upper, lower = torso_rows(s)
    belt = WAIST + s.high_belt
    folds = Folds(0.12 if s.hem < KNEE - 0.1 else 0.13, gather=0.045, seed=s.waist * 7 + s.hips)
    rows = [(belt - 0.014 - share * (belt - 0.014 - s.hem), *rest) for share, *rest in lower if rest[-1] >= skin.level]
    rings, shades = [], []
    for z, rx, ry, cy, _ in rows:
        share = (belt - 0.014 - z) / (belt - 0.014 - s.hem)
        wide = 1 + (s.flare - 1) * (belt - z) / (belt - s.hem)
        line = line_of(skin, folds, share)
        rings.append(ring(line, rx * wide, ry * wide, cy, z, lift=0.10))
        shades.append(tones(line))

    weigh = skirt(belt - 0.03, long=hangs(s.hem))
    skin.loft(rings, weigh, CLOTH, tones=shades if skin.level == 0 else None)
    close(skin, rings[0], weigh)
    if trim and skin.level < 2:
        _hem(skin, rings[:2], weigh)
    top, shades = upper_rings(skin, skin.rows(upper), Folds(0.055, seed=s.chest * 5 + s.hips), loose=0.007)
    skin.loft(top, torso, CLOTH, end=skin.level > 1, tones=shades)
    if skin.level < 2:
        # It goes into the neck, so no gap shows.
        neck = [ellipse(sides, 0.0755, 0.0695, cy=0.012, z=1.375), ellipse(sides, 0.040, 0.038, cy=0.012, z=1.366)]
        skin.loft(neck, torso, TRIM if trim else CLOTH, (0.92, 0.9, 0.9))
    if skin.level < 3:
        _belt(skin, s, sides, belt)
    if s.sleeve > 0:
        _sleeves(skin, s, trim)


def close(skin, hem, weigh, slot=CLOTH):
    """A floor of cloth inside the lower border, so nobody sees under the clothes of a person who sits. The legs go through it."""
    if skin.level > 2 or hem[0][2] < KNEE - 0.25:
        return  # a person of some pixels, or a dress to the ankles, which hangs down before the legs
    middle = np.mean(hem, axis=0) + (0, 0, 0.03)
    ring = [middle + (np.array(p) - middle) * 0.93 for p in hem]
    # Each point moves with its point of the border. With its own weights it would come out of the cloth in a step.
    follow = {tuple(inside): weigh(p) for inside, p in zip(ring, hem)} | {tuple(middle): weigh(middle)}
    for a, b in zip(ring, ring[1:] + ring[:1]):
        skin.patch([middle, b, a], lambda p: follow[tuple(p)], slot, FLOOR)


def _hem(skin, rings, weigh):
    """A band of another color at the border."""
    low, high = np.array(rings[0]), np.array(rings[1])
    share = min(0.030 / max(high[0][2] - low[0][2], 1e-3), 0.9)
    middle = low + (high - low) * share
    out = np.array((1.018, 1.018, 1))
    skin.loft([low * out, middle * out], weigh, TRIM)


def _belt(skin, s, sides, belt):
    w = s.waist
    # The folds of the cloth end below it, so it lies a little over them.
    over, sides = (0.004, 26) if skin.level == 0 else (0.0, sides)
    rows = [(belt - 0.030, 0.140, 0.105), (belt - 0.012, 0.145, 0.109), (belt + 0.010, 0.140, 0.106)]
    rows = rows if skin.level == 0 else rows[::2]
    rings = [ellipse(sides, rx * w + over, ry * w + s.belly * 0.5 + over, cy=0.010 - s.belly * 0.5, z=z, power=2.2) for z, rx, ry in rows]
    leather = rgb("6B472D")
    slot, color = (TRIM, (0.9, 0.88, 0.88)) if s.high_belt else (FIXED, leather)
    skin.loft(rings, torso, slot, color)
    if skin.level == 0 and not s.high_belt:
        y = 0.006 - s.belly - 0.112 * w
        points = [(-0.018, y, belt - 0.030), (0.018, y, belt - 0.030), (0.018, y, belt + 0.010), (-0.018, y, belt + 0.010)]
        skin.patch(points, torso, FIXED, rgb("C99A45"))


def _sleeves(skin, s, trim):
    sides = skin.by_level(9, 6, 4, 3)
    inner, outer = 0.105 * s.shoulders, SHOULDER + s.sleeve
    drop = 0.012
    rows = [
        (inner, 0.048, 0.044, -0.006, 3),
        (SHOULDER - 0.022, 0.066, 0.056, -0.002, 1),
        (SHOULDER + 0.035, 0.069, 0.063, -0.003, 0),
        (outer, 0.072, 0.074, -drop, 3),
    ]
    for side in "LR":
        rings, shades = sleeve_rings(skin, sides, [(x, ARM_Z + dz, ry, rz) for x, ry, rz, dz in skin.rows(rows)])
        if skin.level == 0:
            rings.append(round_x(len(rings[0]), outer - 0.012, ARM_Y - 0.006, ARM_Z - drop, 0.056, 0.058))
            shades.append(shades[-1])

        def shade(row, _):
            return (0.62, 0.55, 0.57) if skin.level == 0 and row == len(rings) - 2 else (1, 1, 1)

        weigh = sleeve_weights(side)
        skin.loft(mirror(rings, side), weigh, CLOTH, shade, flip=side == "R", crease=(3,) if skin.level == 0 else (), tones=shades)
        if trim and skin.level == 0:
            band = [sleeve_ring(SLEEVE.line(1.0), x, ARM_Z - drop, 0.0735 + LOOSE, 0.0755 + LOOSE) for x in (outer - 0.020, outer + 0.001)]
            skin.loft(mirror(band, side), weigh, TRIM, flip=side == "R")


IN_METRES = 11.0  # the shade of a fold whose depth is in metres
SLEEVE = Folds(0.065, gather=0.05, seed=2, count=4)


LOOSE = 0.003  # a sleeve with folds is wider, so that a strong arm stays inside


def sleeve_ring(line, x, cz, ry, rz):
    return [(x, ARM_Y - 0.006 - math.cos(math.tau * u) * ry * (1 - inward), cz - math.sin(math.tau * u) * rz * (1 - inward)) for u, inward in line]


def sleeve_rings(skin, sides, rows):
    """The rows of a sleeve from the shoulder to its end: x, middle in height, half depth and half height. And how bright each point is."""
    lines = [line_of(skin, SLEEVE, i / (len(rows) - 1), sides=(sides,)) for i in range(len(rows))]
    wide = LOOSE if skin.level == 0 else 0.0
    return [sleeve_ring(line, x, cz, ry + wide, rz + wide) for line, (x, cz, ry, rz) in zip(lines, rows)], [tones(line, 2.2) for line in lines] if skin.level == 0 else None


def sleeve_weights(side):
    base = arm(side)

    def weigh(p, _=None):
        w = base(p)
        chest = smooth(0.150, 0.095, abs(p[0]))
        w = {bone: v * (1 - chest) for bone, v in w.items()}
        w["Chest"] = chest
        return w

    return weigh


def shell(skin, s, rows, start, end, weigh, slot, color, out=0.012, folds=None):
    """Cloth over the tunic, from one angle to another. A row is (height, half width, half depth, middle)."""
    near = folds is not None and skin.level == 0
    rings, shades = [], []
    for i, (z, rx, ry, cy) in enumerate(rows):
        line = line_of(skin, folds, 1 - i / (len(rows) - 1), True, sides=(9, 6, 3, 2))
        turns = [(math.radians(start + (end - start) * u), out - inward) for u, inward in line]
        rings.append([(math.sin(a) * (rx + far), cy - math.cos(a) * (ry + far), z) for a, far in turns])
        shades.append(tones(line, IN_METRES))
    skin.loft(rings, weigh, slot, (1.0, 1.0, 1.0) if near else color, closed=False, tones=shades if near else None)


def shoulder_caps(skin, s, end, slot, sides="LR", thick=0.018):
    """Cloth over the shoulders and the upper arms, for a shawl or a cloak."""
    count = skin.by_level(8, 6, 4, 3)
    thick += LOOSE * 3 if skin.level == 0 else 0  # over the wider sleeves of near, with their folds
    for side in sides:
        rows = [(0.085, 0.060, 0.058), (SHOULDER - 0.022, 0.070, 0.062), (end, 0.076, 0.076)]
        rings = [round_x(count, x, ARM_Y - 0.006, ARM_Z - 0.003, ry + thick, rz + thick) for x, ry, rz in rows]
        skin.loft(mirror(rings, side), sleeve_weights(side), slot, (0.97, 0.97, 0.97), flip=side == "R")
