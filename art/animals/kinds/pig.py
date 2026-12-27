"""The wild pig of Europe: a boar, a sow and a piglet with stripes.

Real ones, at the withers: a boar 0.75 to 0.95 m, a sow 0.60 to 0.75 m. The front is heavy and the rump is low. The head
is a long wedge that ends in a flat disc. Bristles stand on the back. The boar has tusks, and the piglet has light
stripes along its body until its first autumn.
"""

from dataclasses import replace

import numpy as np

from kit.mesh import FIXED, SKIN, rgb
from shapes import parts
from shapes.beast import FRONT, HIND, SHOULDER, THIGH, Beast
from shapes.parts import HEAD_WAY
from shapes.surface import Tube, smooth, unit

from .cattle import _rows, _thick
from .deer import _mix
from .sizes import BOAR, PIGLET, SOW

COAT, BACK, BELLY = rgb("6E594A"), rgb("463830"), rgb("8E7762")
SOW_COAT, SOW_BACK = rgb("7E664F"), rgb("574536")
LEG, CHEEK, DISC, HOLE = rgb("3C302A"), rgb("9A846C"), rgb("7D5F55"), rgb("2A1E1B")
YOUNG, YOUNG_BACK, STRIPE = rgb("9A6B42"), rgb("6A4629"), rgb("E9CF9F")
TUSK, TUFT = rgb("EDE3CB"), rgb("2F2622")

HEAD = [
    (-0.12, 0.150, 0.090, 0.130), (0.00, 0.270, 0.190, 0.270), (0.16, 0.285, 0.205, 0.320), (0.32, 0.255, 0.188, 0.300), (0.47, 0.210, 0.162, 0.250),
    (0.63, 0.172, 0.142, 0.196), (0.79, 0.146, 0.130, 0.154), (0.93, 0.138, 0.128, 0.134), (1.00, 0.130, 0.122, 0.122),
]  # fmt: skip
SHORT_HEAD = [(s, w * 1.12, up * 1.16, low * 1.05) for s, w, up, low in HEAD]


def _forms(measures, head=HEAD, front=1.0, belly=0.0):
    """`front` makes the shoulders higher and wider than the rump. A sow has a lower belly."""
    return {
        "TRUNK": _rows([
            (0.545, 0.060, 0.830, 0.680), (0.500, 0.128, 0.875, 0.590), (0.390, 0.170, 0.900, 0.510), (0.250, 0.186, 0.905, 0.440 - belly),
            (0.090, 0.204, 0.920, 0.395 - belly), (-0.070, 0.216 * front, 0.955, 0.380 - belly), (-0.200, 0.216 * front, 0.990, 0.385), (-0.310, 0.200 * front, 0.985, 0.405),
            (-0.420, 0.168 * front, 0.930, 0.455), (-0.500, 0.100 * front, 0.830, 0.550),
        ], measures),
        "NECK": [(0.090, 0.030, 0.178, 0.190, 0.240), (-0.020, 0.035, 0.170, 0.178, 0.235), (-0.090, 0.075, 0.158, 0.160, 0.215), (-0.160, 0.130, 0.135, 0.130, 0.170), (-0.215, 0.160, 0.090, 0.070, 0.100)],
        "HEAD": head,
        "FRONT": _thick(FRONT, (1.35, 1.45, 1.40, 1.15, 1.05, 1.05, 1.0, 1.0, 1.0)),
        "HIND": _thick(HIND, (1.15, 1.15, 1.20, 1.20, 1.10, 1.05, 1.05, 1.0, 1.0, 1.0)),
        "SHOULDER": _thick(SHOULDER, (1.35, 1.40, 1.45)),
        "THIGH": _thick(THIGH, (1.15, 1.20, 1.30)),
    }  # fmt: skip


def paint(coat, back, stripes=False):
    """Dark on the back and on the legs, a pale cheek, and a bare disc at the end of the nose."""

    def colors(points, normals, beast):
        h, rest = beast.tall, beast.rest
        x, y, z = points.T
        color = np.tile(np.array(coat), (len(points), 1))
        along, high, near = parts.head_place(points, beast)
        body = 1 - near
        color = _mix(color, back, smooth(0.35, 0.95, normals[:, 2]) * body * 0.9)
        color = _mix(color, BELLY, smooth(-0.15, -0.85, normals[:, 2]) * body * 0.6)
        if stripes:
            color = _mix(color, STRIPE, _stripes(points, beast) * body)
        color = _mix(color, LEG, smooth(0.36 * h, 0.16 * h, z) * (0.45 if stripes else 0.95))
        # Coarse hair: lines that go to the back and down.
        lines = np.sin((y * 0.8 + z * 0.6) * 2 * np.pi / (0.055 * h) + 2.5 * np.sin(z * 2 * np.pi / (0.21 * h)))
        color = color * (1 + 0.035 * lines * body)[:, None] * (1 - 0.15 * beast.seam(points)[:, None])
        color = _mix(color, CHEEK, smooth(0.05, 0.22, along) * smooth(0.62, 0.40, along) * smooth(0.02, -0.14, high) * near * 0.75)
        color = _mix(color, back, smooth(0.30, 0.70, along) * near * 0.75)
        return _mix(color, DISC, smooth(0.955, 0.985, along) * near)

    return colors


def _stripes(points, beast):
    """Four light bands on each side, from the shoulder to the rump. They follow the round body."""
    h = beast.tall
    x, y, z = points.T
    middle = beast.m.place((0, 0, 0.66))[2]
    angle = np.degrees(np.arctan2(np.abs(x) / (0.20 * h), (z - middle) / (0.27 * h)))  # 0 is the middle of the back
    band = np.max([smooth(7.5, 4.5, np.abs(angle - at + 2.5 * np.sin(y * 9 / h))) for at in (17, 42, 67, 92)], axis=0)
    return band * smooth(-0.44 * h, -0.36 * h, y) * smooth(0.50 * h, 0.42 * h, y)


def snout(beast):
    """The flat disc, with two round holes. It has an edge, so that the light shows it."""
    if beast.level > 2:
        return
    head, long = (lambda *_: {"Head": 1.0}), beast.head_long
    side, over = np.array((1.0, 0, 0)), unit(np.array((0, -0.51, 0.86)))
    middle = beast.rest["Head"] + HEAD_WAY * long + over * 0.012 * long
    sides = beast.skin.by_level(16, 10, 6)

    def ring(wide, high, out, at=(0.0, 0.0)):
        return [middle + HEAD_WAY * out * long + side * (at[0] + np.cos(a) * wide) * long + over * (at[1] + np.sin(a) * high) * long for a in 2 * np.pi * np.arange(sides) / sides]

    rings = [ring(0.134, 0.126, -0.060), ring(0.152, 0.142, 0.004), ring(0.143, 0.134, 0.036), ring(0.070, 0.064, 0.043)]
    beast.skin.loft(rings, head, SKIN, DISC, flip=beast._turned(rings), end=True)
    if beast.level > 1:
        return
    for sign in (1, -1):
        hole = ring(0.028, 0.039, 0.046, (0.057 * sign, 0.004))
        if np.dot(np.cross(hole[1] - hole[0], hole[2] - hole[1]), HEAD_WAY) < 0:
            hole.reverse()
        beast.skin.patch(hole, head, FIXED, HOLE)


def tusks(beast, size=1.0):
    """They come out of the lower jaw and turn up beside the lip."""
    if beast.level > 2:
        return
    long, over = beast.head_long, unit(np.array((0, -0.51, 0.86)))
    for sign in (1, -1):
        root, out = parts.on_head(beast, 0.74, 62 * sign, -0.02 * long)
        line = [root, root + (out * 0.075 + over * 0.020) * long * size, root + (out * 0.110 + over * 0.105) * long * size, root + (out * 0.085 + over * 0.185 - HEAD_WAY * 0.030) * long * size]
        tube = Tube([(at, w * long, w * long, w * long) for at, w in zip(line, (0.026, 0.025, 0.018, 0.004))], up=(sign, 0, 0))
        sides = beast.skin.by_level(6, 5, 3)
        rings = [[tube.ring(r, sides)[0] + w for w in tube.ring(r, sides)[1]] for r in np.linspace(0, 3, beast.skin.by_level(8, 5, 4))]
        beast.skin.loft(rings, lambda *_: {"Head": 1.0}, FIXED, TUSK, flip=beast._turned(rings), end=True)


def bristles(beast, tall=0.050):
    """A low crest from the neck to the middle of the back. It is a part of the body, so it bends with it."""
    h = beast.tall
    line = [((0, 0.20, 0.880), 0.35), ((0, 0.00, 0.925), 0.75), ((0, -0.18, 0.975), 1.0), ((0, -0.32, 0.975), 1.0), ((0, -0.43, 0.935), 0.85), ((0, -0.50, 0.900), 0.5)]
    rows = [(beast.m.place(at) + np.array((0, 0, tall * share * 0.45)) * h, 0.030 * h, tall * share * h, tall * share * h) for at, share in line]
    beast.body.add(Tube(rows, up=(0, 0, 1)), 0.030 * h)


def tail(beast, sizes=(0.026, 0.018, 0.014, 0.024, 0.012)):
    """Thin and straight, with a tuft at its end."""
    parts.long_tail(beast, sizes, lambda share: TUFT if share > 0.70 else COAT, end=0.8)


def _pig(measures, level, coat, eye, crest=0.0, head=HEAD, **form):
    beast = Beast(replace(measures, forms=_forms(measures, head, **form)), coat, level)
    if crest:
        bristles(beast, crest)
    beast.make()
    parts.ear(beast, long=0.185, wide=0.066, out=(0.62, 0.42, 0.72), inside=CHEEK, outside=LEG if crest else YOUNG_BACK, face=(0.62, -0.78, 0.10))
    parts.eyes(beast, along=0.31, angle=124, size=eye, lid=LEG)
    parts.mouth(beast, back=0.60, front=0.90, angle=60)
    snout(beast)
    tail(beast)
    return beast


def boar(level):
    beast = _pig(BOAR, level, paint(COAT, BACK), 0.046, crest=0.050, front=1.10)
    tusks(beast)
    return beast.done()


def sow(level):
    return _pig(SOW, level, paint(SOW_COAT, SOW_BACK), 0.052, crest=0.030, belly=0.025).done()


def piglet(level):
    return _pig(PIGLET, level, paint(YOUNG, YOUNG_BACK, stripes=True), 0.074, head=SHORT_HEAD).done()
