"""Hair and hats of Egypt, Greece and Carthage."""

import math

import numpy as np

from kit.mesh import CLOTH, FIXED, HAIR, TRIM, rgb, smooth
from kit.skeleton import INDEX, REST
from kit.weights import NECK, torso

from ..hair import cap, parted, tail
from ..head import HEAD, place, spot
from .garments import GOLD

# Height over the chin, half width and half depth of a wig. It hangs straight, and does not follow the jaw.
_WIG = [(-0.20, 0.150, 0.150), (-0.06, 0.140, 0.142), (0.02, 0.132, 0.138), (0.10, 0.130, 0.140), (0.18, 0.127, 0.139), (0.225, 0.112, 0.124), (0.256, 0.084, 0.096)]


def _hangs(p, _=None):
    """The hair on the shoulders stays there when the head moves."""
    up = smooth(NECK - 0.03, REST[INDEX["Head"]][2] + 0.02, p[2])
    return {bone: v * (1 - up) for bone, v in torso(p).items()} | {"Head": up}


def _shell(skin, face, bottom, *, slot=HAIR, rows=6, sides=(18, 12, 8, 6), out=0.0, stripe=0.10, over=0.0):
    """A closed shell over the head. `bottom(angle)` gives the height of its straight edge. `over` is how far its lower part goes out behind the ears."""
    rows, count = max(1 if skin.level == 3 else 2, rows - 2 * skin.level), skin.by_level(*sides)
    heights, rx, ry = zip(*_WIG)

    def point(angle, height, more):
        a = math.radians(angle)
        more += over * smooth(0.04, -0.05, height) * smooth(50, 75, min(angle, 360 - angle))
        x, y = np.interp(height, heights, rx) + more, np.interp(height, heights, ry) + more
        # The front lies over the brows of the face.
        return place(face, (math.sin(a) * x, (0.002 if math.cos(a) < 0 else -0.006) - math.cos(a) * y, height))

    # The points are close together at the two sides of the face, where the edge goes down.
    angles = [(i + 0.5) * 360 / count for i in range(count)]
    far = [min(a, 360 - a) for a in angles]

    def ring(share, more):
        # Near the top it goes up a little, as the hair below it.
        return [point(a, bottom(f) + (0.256 - bottom(f)) * share, more) + (0, 0, 0.008 * share**6) for a, f in zip(angles, far)]

    def shade(row, side):
        light = 1.0 - stripe * (side % 2)
        return (light, light, light)

    rings = ([ring(0, out - 0.020)] if skin.level < 2 else []) + [ring(i / rows, out) for i in range(rows + 1)]
    skin.loft(rings, _hangs, slot, shade)
    last = [place(face, (math.sin(a) * (0.046 + out), 0.004 - math.cos(a) * (0.054 + out), 0.286 + out)) for a in np.radians(angles)]
    skin.loft([rings[-1], last, [place(face, (0, 0.004, 0.296 + out))] * count], _hangs, slot, shade)
    return ring


def _band_around(skin, face, height, tall, out, slot, color=(1, 1, 1)):
    count = skin.by_level(16, 10, 6)
    heights, rx, ry = zip(*_WIG)
    rings = []
    for h in (height, height + tall):
        x, y = np.interp(h, heights, rx) + out, np.interp(h, heights, ry) + out
        rings.append([place(face, (math.sin(a) * x, (0.002 if math.cos(a) < 0 else -0.006) - math.cos(a) * y, h)) for a in (math.tau * (i + 0.5) / count for i in range(count))])
    skin.loft(rings, HEAD, slot, color)


def wig(skin, face):
    """A short wig with a straight edge at the forehead and at the jaw."""
    _shell(skin, face, lambda a: 0.186 if a < 48 else 0.034)


def long_wig(skin, face):
    """Hair to the chest, before and behind the shoulders, with a ribbon."""

    def bottom(a):
        if a < 46:
            return 0.186
        return -0.045 if 74 < a < 112 else -0.125

    # It lies over the broad collar on the back and the shoulders. With fewer points, the straight lines between them need more room.
    _shell(skin, face, bottom, rows=7, over=skin.by_level(0.018, 0.028))
    if skin.level < 2:
        _band_around(skin, face, 0.196, 0.016, 0.004, TRIM)


def side_lock(skin, face):
    """The head of a child: very short hair, and one long lock at the right side."""
    cap(skin, face, lambda a: 0.196 - 0.105 * smooth(40, 85, abs(a)), thick=0.016, rows=4)
    tail(skin, face, -0.108, 0.016, 0.160, 0.19, 0.026, "Head")
    if skin.level == 0:
        skin.ball(place(face, (-0.110, 0.022, 0.128)), np.array((0.024, 0.024, 0.010)) * face.size, HEAD, FIXED, GOLD, sides=6, rows=2)


def headcloth(skin, face):
    """A linen cloth against the sun. It covers the hair and falls on the neck."""

    def bottom(a):
        if a < 50:
            return 0.190
        return 0.030 if a < 95 else -0.040

    _shell(skin, face, bottom, slot=CLOTH, rows=5, out=0.004, stripe=0.05)
    if skin.level < 2:
        _band_around(skin, face, 0.190, 0.018, 0.008, TRIM)


def hair_cloth(skin, face):
    """Hair that is tied up in a colored cloth. Only the hair at the forehead shows."""
    parted(skin, face, back=0.080)
    _shell(skin, face, lambda a: 0.246 - 0.166 * smooth(28, 92, a), slot=TRIM, rows=4, sides=(16, 10, 7, 5), out=0.015, stripe=0.07)
    if skin.level == 0:
        skin.ball(place(face, (0, 0.166, 0.128)), np.array((0.030, 0.026, 0.030)) * face.size, HEAD, TRIM, (0.9, 0.9, 0.9), sides=6, rows=3)


def _hat(skin, face, rows, colors, slot):
    """Rings from the edge to the top. A row is (height, half width, last level, how far the top goes back)."""
    sides = skin.by_level(14, 9, 6, 4)
    rows = [row for row in rows if row[2] >= skin.level]
    rings = []
    for height, radius, _, back in rows:
        angles = (math.tau * i / sides for i in range(sides))
        rings.append([place(face, (math.sin(a) * radius, 0.004 + back - math.cos(a) * radius * 1.08, height)) for a in angles])
    skin.loft(rings, HEAD, slot, lambda r, s: tuple(min(1, c * (0.95 + 0.08 * (s % 2))) for c in colors(r)), start=True, end=True)


def sun_hat(skin, face):
    """The wide hat of felt of a traveller, with a low round top."""
    felt, dark = rgb("B08D62"), rgb("7E5B3C")
    rows = [(0.196, 0.215, 0, 0), (0.210, 0.218, 3, 0), (0.224, 0.140, 3, 0), (0.246, 0.136, 1, 0), (0.288, 0.092, 2, 0), (0.304, 0.040, 3, 0)]
    _hat(skin, face, rows, lambda r: dark if skin.level == 0 and r == 2 else felt, FIXED)


def pointed_cap(skin, face):
    """A tall cap of felt with a round point."""
    rows = [(0.188, 0.138, 3, 0), (0.214, 0.140, 0, 0), (0.262, 0.120, 2, 0.004), (0.325, 0.078, 1, 0.012), (0.378, 0.042, 3, 0.022), (0.396, 0.016, 1, 0.026)]
    _hat(skin, face, rows, lambda r: (0.84, 0.84, 0.84) if skin.level == 0 and r == 0 else (1, 1, 1), TRIM)


def round_cap(skin, face):
    """A small cap that sits close to the head."""
    rows = [(0.188, 0.137, 3, 0), (0.214, 0.139, 0, 0), (0.262, 0.119, 2, 0), (0.300, 0.072, 1, 0), (0.312, 0.028, 3, 0)]
    _hat(skin, face, rows, lambda r: (0.84, 0.84, 0.84) if skin.level == 0 and r == 0 else (1, 1, 1), TRIM)


def earrings(skin, face):
    if skin.level > 0:
        return
    for sign in (1, -1):
        center = spot(face, 95 * sign, 0.078, 0.014)
        skin.ball(center, np.array((0.009, 0.013, 0.019)) * face.size, HEAD, FIXED, GOLD, sides=6, rows=3)
