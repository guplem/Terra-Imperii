"""Arms, hands, legs and feet. `wide` makes them thicker or thinner."""

import math

import numpy as np

from kit.mesh import FIXED, SKIN, rgb
from kit.skeleton import INDEX, REST
from kit.weights import ANKLE, ELBOW, HIPS, KNEE, SHOULDER, WRIST, arm, foot, leg

from .hands import add_hand

LEATHER = rgb("7B4B2E")
SOLE = rgb("5A3823")
ARM_Y, ARM_Z = REST[INDEX["LowerArmL"]][1], REST[INDEX["LowerArmL"]][2]


def round_x(sides, x, cy, cz, ry, rz, start=0.0):
    """A ring around the x axis, for an arm that goes to the left hand."""
    turn = [start + math.tau * i / sides for i in range(sides)]
    return [(x, cy - math.cos(a) * ry, cz - math.sin(a) * rz) for a in turn]


def mirror(rings, side):
    return rings if side == "L" else [[(-x, y, z) for x, y, z in ring] for ring in rings]


def add_arms(skin, wide=1.0, start=SHOULDER + 0.055, bracelet=None):
    rows = [
        (start, 0.046 if skin.level == 0 else 0.042, 0.047 if skin.level == 0 else 0.043, 3),
        ((start + ELBOW) / 2 + 0.02, 0.045, 0.047, 0),
        (ELBOW - 0.035, 0.040, 0.041, 1),
        (ELBOW, 0.038, 0.039, 3 if skin.level != 3 else -1),
        (ELBOW + 0.030, 0.041, 0.041, 1),
        (ELBOW + 0.085, 0.043, 0.041, 0),
        (WRIST - 0.055, 0.031, 0.029, 1),
        (WRIST + 0.004, 0.028, 0.023, 3),
    ]
    sides = skin.by_level(9, 6, 4, 3)
    for side in "LR":
        rings = [round_x(sides, x, ARM_Y, ARM_Z, ry * wide, rz * wide) for x, ry, rz in skin.rows(rows)]
        skin.loft(mirror(rings, side), arm(side), SKIN, flip=side == "R", end=skin.level > 1)
        if skin.level < 3:
            _hand(skin, side, 1.0 + (wide - 1) * 0.6, mirror(rings, side)[-1])
        if bracelet and skin.level == 0:
            cuff = [round_x(8, x, ARM_Y, ARM_Z, ry * wide, rz * wide) for x, ry, rz in ((WRIST - 0.052, 0.036, 0.034), (WRIST - 0.022, 0.034, 0.031))]
            skin.loft(mirror(cuff, side), arm(side), FIXED, bracelet, flip=side == "R", flat=True)


def _hand(skin, side, wide, wrist):
    """From near, a whole hand. From farther away, a palm and the fingers as one piece that bends."""
    if skin.level == 0:
        add_hand(skin, side, wide, wrist)
        return
    knuckle = REST[INDEX["FingersL"]][0]
    y, z = ARM_Y, ARM_Z - 0.003
    hand = "Hand" + side
    if skin.level == 2:
        rings = [round_x(4, x, y, z, ry, rz) for x, ry, rz in ((WRIST, 0.028, 0.022), (knuckle + 0.045, 0.030, 0.018))]
        skin.loft(mirror(rings, side), lambda *_: {hand: 1}, SKIN, flip=side == "R", end=True)
        return

    def weigh(p, _):
        t = min(max((abs(p[0]) - knuckle + 0.012) / 0.024, 0), 1)
        tip = abs(p[0]) > knuckle + 0.05
        return {hand: 1 - t, ("Tips" if tip else "Fingers") + side: t}

    # The fingers are already a little bent, so the closed hand goes around a handle.
    rows = [(WRIST - 0.002, 0.029, 0.023, 0.000), (knuckle - 0.010, 0.045, 0.020, 0.002), (knuckle + 0.068, 0.031, 0.013, -0.024)]
    rings = [round_x(5, x, y, z + dz, ry * wide, rz * wide) for x, ry, rz, dz in rows]

    def shade(row, i):
        return (0.97, 0.91, 0.89) if row >= 1 else (1, 1, 1)

    skin.loft(mirror(rings, side), weigh, SKIN, shade, flip=side == "R", end=True)


def add_legs(skin, wide=1.0, top=HIPS - 0.06):
    """`top` is where the leg begins, under the clothes."""
    x0 = REST[INDEX["ThighL"]][0]
    rows = [
        (ANKLE - 0.035, 0.036, 0.042, 0.030, 3),
        (ANKLE + 0.025, 0.034, 0.040, 0.030, 1),
        (ANKLE + 0.17, 0.048, 0.056, 0.026, 0),
        (KNEE - 0.105, 0.052, 0.060, 0.020, 2),
        (KNEE - 0.030, 0.047, 0.050, 0.004, 0),
        (KNEE + 0.020, 0.050, 0.055, -0.002, 3),
        (KNEE + 0.120, 0.062, 0.066, 0.000, 0),
        (HIPS - 0.060, 0.074, 0.080, 0.002, 2),
    ]
    rows = [row for row in rows if row[0] <= top + 0.001]
    sides = skin.by_level(8, 6, 4, 3)
    for side, sign in (("L", 1), ("R", -1)):
        rings = []
        for z, rx, ry, cy in skin.rows(rows):
            turn = [math.tau * i / sides for i in range(sides)]
            rings.append([(x0 * sign + math.sin(a) * rx * wide, cy - math.cos(a) * ry * wide, z) for a in turn])
        skin.loft(rings, leg(side), SKIN)


def add_feet(skin, wide=1.0, shoe=LEATHER, closed=False):
    """Sandals with straps, or closed shoes."""
    x0 = REST[INDEX["ThighL"]][0]
    if skin.level == 3:
        for side, sign in (("L", 1), ("R", -1)):
            x = x0 * sign
            points = [(x - 0.04, -0.16, 0.0), (x + 0.04, -0.16, 0.0), (x + 0.035, 0.07, 0.0), (x - 0.035, 0.07, 0.0)]
            top = [(x, 0.02, 0.09)] * 4
            skin.loft([points, top], foot(side), FIXED, shoe)
        return
    # From the heel to the toes: depth, half width, height of the top, last level.
    rows = skin.rows([
        (0.082, 0.024, 0.045, 2),
        (0.060, 0.036, 0.075, 0),
        (0.015, 0.040, 0.090, 1),
        (-0.040, 0.043, 0.066, 0),
        (-0.100, 0.050, 0.044, 2),
        (-0.150, 0.046, 0.034, 0),
        (-0.182, 0.028, 0.026, 2),
    ])  # fmt: skip
    sides = skin.by_level(8, 6, 4)
    for side, sign in (("L", 1), ("R", -1)):
        rings, soles = [], []
        for y, rx, top in rows:
            turn = [math.tau * (i + 0.5) / sides for i in range(sides)]
            ring = []
            for a in turn:
                up = -math.cos(a)
                ring.append((x0 * sign + math.sin(a) * rx * wide * 1.05, y, 0.016 + (top - 0.016) * (0.5 + 0.5 * up) ** 0.8))
            rings.append(ring)
            soles.append((x0 * sign, y, rx * wide * 1.05 + 0.006))

        bare = not closed and skin.level < 2
        skin.loft(rings, foot(side), SKIN if bare else FIXED, (1, 1, 1) if bare else shoe, start=True, end=True)
        if not closed and skin.level == 0:
            _straps(skin, rings, side, shoe)
        if skin.level < 2:
            bottom = [(x - w, y, 0.0) for x, y, w in soles] + [(x + w, y, 0.0) for x, y, w in soles[::-1]]
            high = [(x, y, 0.020) for x, y, _ in bottom]
            skin.loft([bottom, high], foot(side), FIXED, SOLE, flat=True, end=True)


def _straps(skin, rings, side, shoe):
    """Two bands of leather over the foot."""
    for a, b in ((1, 2), (3, 4)):
        first, second = np.array(rings[a]), np.array(rings[b])
        near = first + (second - first) * 0.25
        far = first + (second - first) * 0.85
        middle = (near.mean(0) + far.mean(0)) / 2
        band = [middle + (p - middle) * (1.10, 1, 1.12) for p in near], [middle + (p - middle) * (1.10, 1, 1.12) for p in far]
        skin.loft(band, foot(side), FIXED, shoe)
