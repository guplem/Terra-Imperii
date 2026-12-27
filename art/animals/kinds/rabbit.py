"""The wild rabbit of Europe and its young one, a kit.

A real one is 35 to 45 cm long and sits about 20 cm high. This one is a bit larger, so a player sees it. The back legs
are much longer than the front ones, the head is round, the eyes are at its sides, and the tail is white below. The
colors are those of dry grass.
"""

from dataclasses import replace

import numpy as np

from kit.mesh import SKIN, rgb
from shapes import parts
from shapes.beast import Beast
from shapes.surface import Tube, smooth, unit

from .deer import _mix
from .sizes import KIT, RABBIT

COAT, BACK, BELLY, NAPE = rgb("9C7C56"), rgb("664F3A"), rgb("EFE6D6"), rgb("B27C4E")
PAW, NOSE, EAR, INSIDE, TIP = rgb("C2A683"), rgb("B77F74"), rgb("8E7355"), rgb("DDB3A0"), rgb("4E3F33")
YOUNG, YOUNG_BACK = rgb("A98A62"), rgb("7A5D42")

FORMS = {
    "TRUNK": [
        (0.560, 0.700, 0.060, 0.080, 0.100), (0.500, 0.700, 0.130, 0.180, 0.180), (0.380, 0.705, 0.185, 0.240, 0.220), (0.220, 0.700, 0.200, 0.275, 0.245),
        (0.060, 0.690, 0.198, 0.275, 0.250), (-0.100, 0.685, 0.182, 0.262, 0.245), (-0.240, 0.685, 0.162, 0.245, 0.235), (-0.360, 0.695, 0.132, 0.215, 0.205),
        (-0.450, 0.705, 0.098, 0.155, 0.150), (-0.510, 0.715, 0.055, 0.080, 0.080),
    ],
    "NECK": [(0.090, -0.020, 0.130, 0.150, 0.170), (-0.030, 0.060, 0.122, 0.138, 0.155), (-0.110, 0.150, 0.110, 0.124, 0.135), (-0.170, 0.225, 0.095, 0.100, 0.110), (-0.200, 0.260, 0.070, 0.050, 0.070)],
    "HEAD": [
        (-0.10, 0.100, 0.080, 0.100), (0.00, 0.215, 0.200, 0.200), (0.16, 0.275, 0.265, 0.275), (0.32, 0.285, 0.275, 0.295), (0.47, 0.255, 0.245, 0.280),
        (0.62, 0.222, 0.212, 0.262), (0.76, 0.192, 0.186, 0.228), (0.86, 0.152, 0.150, 0.178), (0.92, 0.085, 0.085, 0.100),
    ],
    "FRONT": [
        (0.075, -0.330, 0.600, 0.065, 0.090, 0.090), (0.085, -0.260, 0.470, 0.055, 0.070, 0.070), (0.080, -0.250, 0.370, 0.045, 0.052, 0.052), (0.072, -0.270, 0.180, 0.038, 0.042, 0.042),
        (0.071, -0.272, 0.145, 0.036, 0.040, 0.040), (0.070, -0.275, 0.100, 0.036, 0.040, 0.040), (0.070, -0.282, 0.062, 0.038, 0.044, 0.042), (0.070, -0.296, 0.046, 0.038, 0.045, 0.040),
        (0.070, -0.306, 0.036, 0.037, 0.044, 0.038),
    ],
    "HIND": [
        (0.095, 0.370, 0.700, 0.080, 0.170, 0.150), (0.125, 0.240, 0.580, 0.085, 0.150, 0.160), (0.125, 0.250, 0.460, 0.065, 0.100, 0.110), (0.112, 0.390, 0.375, 0.045, 0.060, 0.065),
        (0.100, 0.487, 0.300, 0.036, 0.042, 0.050), (0.100, 0.450, 0.255, 0.036, 0.040, 0.042), (0.100, 0.350, 0.160, 0.038, 0.040, 0.040), (0.100, 0.250, 0.068, 0.042, 0.042, 0.042),
        (0.100, 0.215, 0.050, 0.043, 0.045, 0.040), (0.100, 0.195, 0.038, 0.042, 0.048, 0.038),
    ],
    "SHOULDER": [(0.050, -0.280, 0.800, 0.060, 0.090, 0.100), (0.085, -0.360, 0.640, 0.075, 0.100, 0.120), (0.085, -0.280, 0.500, 0.060, 0.080, 0.080)],
    "THIGH": [(0.080, 0.360, 0.800, 0.090, 0.170, 0.150), (0.120, 0.280, 0.660, 0.115, 0.200, 0.190), (0.130, 0.230, 0.520, 0.085, 0.140, 0.150)],
}  # fmt: skip


def paint(coat, back):
    """Dark on the back, white below, a red nape, and a light ring around the eye."""

    def colors(points, normals, beast):
        h, rest = beast.tall, beast.rest
        x, y, z = points.T
        color = np.tile(np.array(coat), (len(points), 1))
        color = _mix(color, back, smooth(0.30, 0.95, normals[:, 2]) * 0.75)
        color = _mix(color, BELLY, smooth(-0.15, -0.70, normals[:, 2]) * smooth(0.30 * h, 0.42 * h, z))
        color = _mix(color, PAW, smooth(0.42 * h, 0.16 * h, z) * 0.8)
        nape = np.linalg.norm(points - (rest["Neck"] + rest["NeckTop"]) / 2 - np.array((0, 0.10, 0.12)) * h, axis=1)
        color = _mix(color, NAPE, smooth(0.24 * h, 0.08 * h, nape) * 0.75)
        color = _mix(color, BELLY, smooth(0.17 * h, 0.08 * h, np.linalg.norm(points - rest["Tail"] + (0, 0, 0.07 * h), axis=1)))
        color = color * (1 - 0.16 * beast.seam(points)[:, None])
        # The head: a light eye ring, chin and lips, and a pink nose.
        from_poll = points - rest["Head"]
        along = from_poll @ parts.HEAD_WAY / beast.head_long
        high = from_poll @ unit(np.array((0, -0.51, 0.86))) / beast.head_long
        near = smooth(0.42, 0.34, np.linalg.norm(from_poll - parts.HEAD_WAY * np.clip(along, 0, 1)[:, None] * beast.head_long, axis=1) / beast.head_long)
        head = smooth(0.05, 0.25, along) * near
        eye, _ = parts.on_head(beast, 0.42, 98)
        far = np.linalg.norm(np.abs(points * (1, 0, 0)) + points * (0, 1, 1) - eye, axis=1) / beast.head_long
        color = _mix(color, BELLY, smooth(0.24, 0.13, far) * head * 0.7)
        color = _mix(color, BELLY, smooth(-0.08, -0.20, high) * head * 0.9)
        color = _mix(color, BELLY, smooth(0.72, 0.84, along) * smooth(0.06, 0.0, high) * near * 0.9)
        return _mix(color, NOSE, smooth(0.875, 0.905, along) * smooth(-0.045, -0.01, high) * near)

    return colors


def puff(beast):
    """A round tail, dark on the top and white below."""
    h = beast.tall
    start, way = beast.rest["Tail"] - np.array((0, 0.03, 0.02)) * h, unit(np.array((0, 0.80, 0.55)))
    tube = Tube([(start + way * t * h, *([w * h] * 3)) for t, w in ((0.0, 0.045), (0.05, 0.080), (0.11, 0.088), (0.17, 0.062), (0.205, 0.012))], up=(0, -0.55, 0.80))
    sides = beast.skin.by_level(9, 6, 4, 3)
    rings = [[tube.ring(r, sides)[0] + w for w in tube.ring(r, sides)[1]] for r in beast.skin.by_level((0, 0.5, 1, 1.5, 2, 2.5, 3, 3.5, 4), (0, 1, 2, 3, 4), (0, 1.5, 3, 4), (0, 2, 4))]
    middle = start + way * 0.1 * h

    def shade(row, i):
        point = np.mean([rings[row][i], rings[row + 1][(i + 1) % sides]], axis=0) if row + 1 < len(rings) else rings[row][i]
        return BACK if (point - middle) @ np.array((0, -0.6, 0.8)) > 0.035 * h else BELLY

    beast.skin.loft(rings, lambda *_: {"Tail": 1.0}, SKIN, shade, flip=beast._turned(rings), end=True)


def _rabbit(measures, coat, back, eye, level):
    beast = Beast(replace(measures, forms=FORMS), paint(coat, back), level, foot=parts.paw).make()
    parts.ear(beast, long=0.58, wide=0.095, out=(0.20, 0.38, 1.0), inside=INSIDE, outside=EAR, tip=TIP)
    parts.eyes(beast, along=0.42, angle=98, size=eye, lid=rgb("6B553F"))
    parts.mouth(beast, back=0.76, angle=40, front=0.89)
    puff(beast)
    return beast.done()


def rabbit(level):
    return _rabbit(RABBIT, COAT, BACK, 0.105, level)


def kit(level):
    return _rabbit(KIT, YOUNG, YOUNG_BACK, 0.125, level)
