"""The dogs of the families: a black watch dog and a small white house dog in Rome, and a slender dog in Egypt.

Columella wants a watch dog that is black, broad and heavy, with a large head and ears that hang. The small dog of Malta
lies on the laps of Roman tombs: long white hair, a pointed nose and a tail over the back. The slender dog of the
Egyptian tombs, the tesem, has long legs, ears that stand and a tail in a ring.
"""

from dataclasses import replace

import numpy as np

from kit.mesh import FIXED, SKIN, rgb
from shapes import parts, pet
from shapes.beast import Beast
from shapes.surface import Tube, smooth, unit

from .deer import _mix
from .sheep import curls
from .sizes import HOUSEDOG, SLENDERDOG, WATCHDOG

BLACK, BLACK_BACK, TAN, TAN_LIGHT = rgb("4A3A33"), rgb("35292A"), rgb("A8683C"), rgb("C58A58")
SAND, SAND_BACK, CREAM = rgb("C08A55"), rgb("9C693F"), rgb("F1E4CC")
WHITE, SHADE, HONEY = rgb("F2E9D8"), rgb("CDBBA0"), rgb("CFA06C")
NOSE, INSIDE, LEATHER, BRONZE = rgb("2A2022"), rgb("C99A86"), rgb("9A3F2C"), rgb("D2A24C")

# An ear that hangs shows its back, and its end is round.
FALLEN, FLAP = (-0.95, -0.15, -0.30), (0.62, 0.85, 1.0, 1.0, 0.72, 0.12)


def of_head(points, beast):
    """For each point: the share along the head, the height over its axis, and 1 on the head."""
    away = points - beast.rest["Head"]
    along = away @ parts.HEAD_WAY / beast.head_long
    high = away @ unit(np.array((0, -0.51, 0.86))) / beast.head_long
    near = smooth(0.62, 0.42, np.linalg.norm(away - parts.HEAD_WAY * np.clip(along, 0, 1)[:, None] * beast.head_long, axis=1) / beast.head_long)
    return along, high, near


def paint(coat, back, light, paws, muzzle, nose=0.945):
    """`light` is the color of the breast and the belly, `paws` of the feet, and `muzzle` of the nose and the brows."""

    def colors(points, normals, beast):
        h = beast.tall
        z, belly = points[:, 2], beast.m.place((0, 0, 0.47))[2]
        color = np.tile(np.array(coat), (len(points), 1))
        color = _mix(color, back, smooth(0.20, 0.90, normals[:, 2]) * 0.8)
        color = _mix(color, light, smooth(-0.15, -0.75, normals[:, 2]) * smooth(belly - 0.05 * h, belly + 0.02 * h, z) * 0.85)
        breast = smooth(0.30, 0.75, -normals[:, 1]) * smooth(beast.rest["Neck"][1] + 0.10 * h, beast.rest["Neck"][1], points[:, 1]) * smooth(0.98 * h, 0.80 * h, z) * smooth(0.45 * h, 0.55 * h, z)
        color = _mix(color, light, breast * 0.9)
        color = _mix(color, paws, smooth(0.40 * h, 0.20 * h, z) * 0.92)
        color = color * (1 - 0.14 * beast.seam(points)[:, None])
        along, high, near = of_head(points, beast)
        color = _mix(color, muzzle, smooth(0.40, 0.56, along) * smooth(0.12, 0.04, high) * near)
        color = _mix(color, muzzle, smooth(-0.02, -0.14, high) * smooth(0.10, 0.30, along) * near * 0.9)
        # A small light brow over each eye.
        eye, _ = parts.on_head(beast, 0.33, 142)
        spot = np.abs(points * (1, 0, 0)) + points * (0, 1, 1)
        color = _mix(color, muzzle, smooth(0.12, 0.05, np.linalg.norm(spot - eye, axis=1) / beast.head_long) * near)
        return _mix(color, NOSE, smooth(nose - 0.02, nose + 0.02, along) * smooth(-0.045, 0.005, high) * near)

    return colors


def collar(beast, color, ring=None):
    """A band around the neck, so everybody sees that the dog has a family."""
    skin = beast.skin
    sides = skin.by_level(14, 9, 6, 4)
    middle, ways = beast.neck.ring(1.85, sides)
    below = beast.neck.ring(1.55, sides)
    wide = 1.10 if skin.level < 2 else 1.16
    rings = []
    for part, out in ((0.0, 0.97), (0.0, wide), (1.0, wide), (1.0, 0.97)):
        center = middle * (1 - part) + below[0] * part
        rings.append([center + (a * (1 - part) + b * part) * out for a, b in zip(ways, below[1])])
    known = {}
    for band in rings:
        for p, w in zip(band, beast.weights(np.array(band))):
            known[tuple(p)] = w
    skin.loft(rings, lambda p, _: known[tuple(p)], FIXED, color, flip=beast._turned(rings[1:3]))
    if ring and skin.level == 0:
        # A round tag hangs at the throat.
        at = np.mean([rings[1][0], rings[2][0]], axis=0) + np.array((0, 0.004, -0.020)) * beast.tall
        disc = Tube([(at + np.array((0, y, 0)) * beast.tall, *([0.032 * beast.tall] * 3)) for y in (0.008, -0.008)], up=(0, 0, 1))
        faces = [[disc.ring(r, 8)[0] + w for w in disc.ring(r, 8)[1]] for r in (0, 1)]
        own = beast.weights(np.array([rings[2][0]]))[0]
        skin.loft(faces, lambda *_: own, FIXED, ring, start=True, end=True, flip=beast._turned(faces))


def _dog(measures, colors, level, rough=None, forms=pet.HOUND):
    beast = Beast(replace(measures, forms=forms), colors, level, foot=parts.paw)
    if rough:
        beast.body.rough = lambda p: rough * beast.tall * curls(p, 0.24 * beast.tall) * smooth(0.36 * beast.tall, 0.55 * beast.tall, p[:, 2]) * (1 - of_head(p, beast)[2] * 0.9)
    return beast.make()


def _blend(a, b, start, end):
    return lambda share: tuple(np.array(a) + (np.array(b) - np.array(a)) * float(smooth(start, end, share)))


def watchdog(level):
    beast = _dog(WATCHDOG, paint(BLACK, BLACK_BACK, TAN, TAN_LIGHT, TAN), level, forms=pet.HOUND | {"HEAD": pet.BROAD_HEAD})
    parts.ear(beast, long=0.200, wide=0.078, out=(0.36, -0.22, -0.90), inside=TAN, outside=BLACK_BACK, face=FALLEN, outline=FLAP)
    parts.eyes(beast, along=0.36, angle=126, size=0.082, lid=BLACK_BACK)
    parts.mouth(beast, back=0.56, angle=52, front=0.97)
    parts.long_tail(beast, (0.050, 0.046, 0.040, 0.032, 0.010), _blend(BLACK_BACK, BLACK, 0.3, 0.9))
    collar(beast, LEATHER, BRONZE)
    return beast.done()


def housedog(level):
    beast = _dog(HOUSEDOG, paint(WHITE, WHITE, WHITE, WHITE, WHITE, nose=0.845), level, rough=0.020, forms=pet.HOUND | {"HEAD": pet.SMALL_HEAD})
    parts.ear(beast, long=0.290, wide=0.115, out=(0.34, -0.12, -0.92), inside=SHADE, outside=HONEY, face=FALLEN, outline=FLAP)
    parts.eyes(beast, along=0.42, angle=122, size=0.115, lid=SHADE)
    parts.mouth(beast, back=0.58, angle=50, front=0.86)
    parts.long_tail(beast, (0.060, 0.085, 0.100, 0.085, 0.015), _blend(WHITE, HONEY, 0.5, 1.0), end=0.9)
    collar(beast, LEATHER)
    return beast.done()


def slenderdog(level):
    beast = _dog(SLENDERDOG, paint(SAND, SAND_BACK, CREAM, CREAM, CREAM), level)
    parts.ear(beast, long=0.215, wide=0.062, out=(0.30, 0.22, 1.0), inside=INSIDE, outside=SAND_BACK)
    parts.eyes(beast, along=0.36, angle=124, size=0.076, lid=rgb("6E4A32"))
    parts.mouth(beast, back=0.56, angle=52, front=0.97)
    parts.long_tail(beast, (0.036, 0.032, 0.028, 0.024, 0.010), _blend(SAND, CREAM, 0.75, 0.95), end=1.0)
    collar(beast, rgb("2F7F9A"), BRONZE)
    return beast.done()
