"""The clothes that only some people wear: aprons, cloaks, shawls and veils."""

import math

import numpy as np

from kit.mesh import CLOTH, FIXED, TRIM, ellipse, rgb, smooth
from kit.skeleton import INDEX, REST
from kit.weights import CHEST, KNEE, NECK, SHOULDER, hangs, skirt, torso

from .clothes import IN_METRES, WAIST, shell, shoulder_caps, torso_rows
from .folds import Folds, line_of, tones
from .hair import cap
from .head import HEAD, place

APRON = rgb("CDB180")


def _around(s, z):
    """Half width, half depth and middle of the clothes at a height over the belt."""
    upper = sorted(torso_rows(s)[0])
    return [float(np.interp(z, [row[0] for row in upper], [row[i] for row in upper])) for i in (1, 2, 3)]


def _below(s, z):
    """The same for a height under the belt."""
    belt = WAIST + s.high_belt - 0.014
    share = (belt - z) / (belt - s.hem)
    lower = sorted(torso_rows(s)[1])
    rx, ry, cy = [float(np.interp(share, [row[0] for row in lower], [row[i] for row in lower])) for i in (1, 2, 3)]
    wide = 1 + (s.flare - 1) * share
    return rx * wide, ry * wide, cy


def apron(skin, s):
    """A work apron of leather, from the waist to the knees."""
    belt = WAIST + s.high_belt
    low = max(s.hem + 0.03, KNEE + 0.03)
    heights = [low, (low + belt) / 2]
    if skin.level == 0:
        # The rows of the cloth below it, or the cloth comes through in a step.
        heights = [low, *(z for z in sorted(belt - 0.014 - share * (belt - 0.014 - s.hem) for share, *_ in torso_rows(s)[1]) if low + 0.02 < z < belt - 0.02)]
    rows = [*((z, *_below(s, z)) for z in heights), (belt + 0.005, *_around(s, belt))]
    shell(skin, s, rows, -62, 62, skirt(belt - 0.03, long=hangs(s.hem)), FIXED, APRON, out=0.016)


def _arms(skin, s, end, slot):
    """From far, the cloth on the arms is too small to see, and each hidden triangle costs time."""
    if skin.level < 3:
        shoulder_caps(skin, s, end, slot)


def cloak(skin, s):
    """A cloak on the back, closed with a pin on the right shoulder."""
    low = KNEE + 0.10
    rows = [
        (low, 0.225, 0.190, 0.020),
        (0.80, 0.205, 0.165, 0.022),
        (1.02, 0.190, 0.140, 0.020),
        (1.200, 0.188, 0.130, 0.020),
        (1.300, 0.178, 0.112, 0.024),
        (1.350, 0.120, 0.092, 0.018),
    ]
    if skin.level > 1:
        rows = rows[::2] + rows[-1:] if skin.level == 2 else [rows[0], rows[3], rows[-1]]

    def weigh(p, _=None):
        """It hangs from the back and follows the legs, or the tunic of a long step comes through."""
        z = p[2]
        if z > CHEST - 0.05:
            return torso(p)
        low_share = smooth(0.95, 0.60, z)
        left = smooth(-0.12, 0.12, p[0])
        up = smooth(0.95, CHEST - 0.05, z)
        return {"Chest": up, "Hips": (1 - up) * (1 - 0.8 * low_share), "ThighL": (1 - up) * 0.8 * low_share * left, "ThighR": (1 - up) * 0.8 * low_share * (1 - left)}

    shell(skin, s, rows, 68, 292, weigh, TRIM, lambda r, i: (0.95 + 0.07 * (i % 2),) * 3, out=0.022, folds=Folds(0.019, gather=0.006, seed=4, count=7))
    # The upper part closes around the neck.
    sides = skin.by_level(10, 8, 5, 4)
    collar = [ellipse(sides, rx, ry, cy=cy, z=z) for z, rx, ry, cy in ((1.245, 0.186, 0.140, 0.012), (1.312, 0.172, 0.114, 0.024), (1.360, 0.112, 0.092, 0.016), (1.386, 0.080, 0.076, 0.012))]
    for ring in collar[:2]:
        for i, (x, y, z) in enumerate(ring):
            ring[i] = (x, y, z + 0.035 * smooth(0.10, -0.10, y) * (1 if x < 0.05 else 0.4))
    _arms(skin, s, SHOULDER + 0.06, TRIM)
    skin.loft(collar if skin.level < 3 else collar[1::2], torso, TRIM, (1.0, 1.0, 1.0))
    if skin.level == 0:
        skin.ball((-0.085, -0.075, 1.345), np.array((0.017, 0.012, 0.017)), torso, FIXED, rgb("C99A45"), sides=6, rows=2)


def drape(skin, s, slot=TRIM):
    """A long cloth from the left shoulder, around the body and under the right arm, as a small toga."""
    rings, shades = [], []
    for share, out in ((0.0, 0.024), (0.35, 0.037), (0.7, 0.032), (1.0, 0.016)):
        ring = []
        line = line_of(skin, Folds(0.011, gather=0.006, seed=6), 1 - share)
        shades.append(tones(line, IN_METRES))
        for u, inward in line:
            a, far = math.tau * u, out - inward
            left = 0.5 + 0.5 * math.sin(a)  # 1 at the left side
            low, high = 0.76 + 0.40 * left**1.3, 1.03 + 0.335 * left**0.8
            z = low + (high - low) * share
            rx, ry, cy = _around(s, z) if z > WAIST + s.high_belt else _below(s, z)
            if z > 1.30:  # over the shoulder, not into the arm
                rx = max(rx, 0.150)
            ring.append((math.sin(a) * (rx + far), cy - math.cos(a) * (ry + far), z))
        rings.append(ring)

    def weigh(p, _=None):
        return skirt(0.90)(p) if p[2] < 0.90 else torso(p)

    near = skin.level == 0
    skin.loft(rings, weigh, slot, (1.0, 1.0, 1.0) if near else lambda r, i: (0.93 + 0.08 * (i % 2),) * 3, tones=shades if near else None)


def shawl(skin, s, slot=TRIM):
    """A warm cloth around the shoulders."""
    sides = skin.by_level(12, 7, 6, 4)
    rings = []
    for z, rx, ry, cy in ((1.140, 0.178, 0.145, 0.006), (1.235, 0.182, 0.138, 0.012), (1.322, 0.168, 0.112, 0.024), (1.384, 0.088, 0.082, 0.012)):
        ring = []
        for x, y, _ in ellipse(sides, rx, ry + s.bust * 0.7, cy=cy - s.bust * 0.6):
            point = 0.10 * max(0, 1 - abs(x) / 0.13) if z < 1.2 else 0.0
            ring.append((x, y, z - point))
        rings.append(ring)

    _arms(skin, s, SHOULDER + 0.085, slot)
    skin.loft(rings, torso, slot, lambda r, i: (0.94 + 0.07 * (i % 2),) * 3)


def veil(skin, face, s, front=0.232):
    """A cloth over the hair that falls on the back, as a married woman wore it. `front` is its height at the forehead."""

    def low(angle):
        return front - (front - 0.017) * smooth(34, 66, abs(angle))

    cap(skin, face, low, thick=lambda a: 0.026 + 0.010 * smooth(60, 150, abs(a)), rows=5, slot=TRIM)
    sides = skin.by_level(9, 6, 4, 3)
    top = place(face, (0, 0, 0.09))[2]
    rings = []
    for z, rx, ry, cy in ((0.99, 0.185, 0.135, 0.030), (1.16, 0.186, 0.132, 0.026), (1.30, 0.182, 0.124, 0.026), (1.372, 0.125, 0.122, 0.012), (top, 0.128 * face.size, 0.142 * face.size, -0.004)):
        ring = []
        for i in range(sides):
            a = math.radians(78 + 204 * i / (sides - 1))
            ring.append((math.sin(a) * rx, cy - math.cos(a) * ry, z))
        rings.append(ring)
    head_z = REST[INDEX["Head"]][2]

    def weigh(p, _=None):
        up = smooth(NECK - 0.02, head_z + 0.03, p[2])
        w = {bone: v * (1 - up) for bone, v in torso(p).items()}
        return w | {"Head": up}

    skin.loft(rings, weigh, TRIM, lambda r, i: (0.93 + 0.08 * (i % 2),) * 3, closed=False)


__all__ = ["CLOTH", "HEAD", "apron", "cloak", "drape", "shawl", "veil"]
