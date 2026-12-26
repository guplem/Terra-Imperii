"""The white working ox of Italy, as on the Roman reliefs: the Chianina and the Maremmana.

A real one is 1.35 to 1.60 m at the withers. This one is smaller, so that it fits the streets and a man can lead it. It
has a deep and heavy trunk, a straight back with a low hump, short strong legs, a broad head that it carries low, a
dewlap and horns like a lyre. Its width must let two of them stand with 0.98 m between their middles.
"""

from dataclasses import replace

import numpy as np

from kit.mesh import FIXED, rgb
from shapes import parts
from shapes.beast import FRONT, HIND, SHOULDER, THIGH, Beast
from shapes.surface import Tube, smooth

from .deer import _mix
from .sizes import OX

COAT, NECK_GREY, LIGHT = rgb("D8CDB6"), rgb("B4A995"), rgb("EBE3D0")
LEG, MUZZLE, PALE = rgb("776656"), rgb("3B302B"), rgb("F0E9DA")
LID, TUFT, HALTER = rgb("5A4A3E"), rgb("3C312A"), rgb("4A2F22")
HORN, TIP = rgb("E4D6B4"), rgb("4E3F33")


def _rows(rows, measures):
    """From rows of (y, half width, top, bottom), all shares of the height, to the rows of a trunk."""
    elbow = 0.57 * measures.legs
    high = (1 - 0.57 * measures.legs) / 0.43
    result = []
    for y, wide, top, bottom in rows:
        middle = bottom + 0.52 * (top - bottom)
        z = middle / measures.legs if middle < elbow else 0.57 + (middle - elbow) * 0.43 / (1 - elbow)
        result.append((y, z, wide / measures.width, (top - middle) / high, (middle - bottom) / high))
    return result


def _thick(rows, shares, wide=1.0):
    return [(x * wide, y, z, w * k, a * k, b * k) for (x, y, z, w, a, b), k in zip(rows, shares)]


FORMS = {
    "TRUNK": _rows([
        (0.545, 0.070, 0.900, 0.730), (0.500, 0.160, 0.958, 0.640), (0.390, 0.222, 0.966, 0.555), (0.250, 0.228, 0.942, 0.480),
        (0.090, 0.245, 0.932, 0.428), (-0.070, 0.247, 0.940, 0.418), (-0.200, 0.232, 0.995, 0.420), (-0.310, 0.210, 0.990, 0.428),
        (-0.420, 0.170, 0.890, 0.455), (-0.500, 0.100, 0.780, 0.540),
    ], OX),
    "NECK": [(0.090, -0.010, 0.170, 0.160, 0.230), (-0.030, 0.025, 0.148, 0.138, 0.225), (-0.135, 0.080, 0.126, 0.122, 0.190), (-0.225, 0.135, 0.108, 0.104, 0.140), (-0.285, 0.170, 0.074, 0.052, 0.082)],
    "HEAD": [
        (-0.12, 0.130, 0.070, 0.100), (0.00, 0.245, 0.160, 0.220), (0.16, 0.272, 0.188, 0.270), (0.32, 0.252, 0.178, 0.262), (0.47, 0.212, 0.158, 0.232),
        (0.63, 0.190, 0.148, 0.204), (0.79, 0.196, 0.152, 0.194), (0.92, 0.208, 0.150, 0.188), (1.00, 0.158, 0.104, 0.128),
    ],
    "FRONT": _thick(FRONT, (1.45, 1.75, 2.05, 2.05, 2.05, 2.10, 2.00, 1.85, 1.95)[: len(FRONT)] + (1.95,) * max(len(FRONT) - 9, 0)),
    "HIND": _thick(HIND, (1.35, 1.45, 1.70, 2.00, 2.00, 2.10, 2.10, 1.95, 1.95, 1.95)),
    "SHOULDER": _thick(SHOULDER, (1.5, 1.5, 1.6)),
    "THIGH": _thick(THIGH, (1.35, 1.35, 1.45)),
}  # fmt: skip


def paint(points, normals, beast):
    """White grey to light sand, more grey on the neck and the shoulders, dark low on the legs and on the muzzle."""
    h, rest = beast.tall, beast.rest
    x, y, z = points.T
    color = np.tile(np.array(COAT), (len(points), 1))
    trunk = smooth(-0.60 * h, -0.36 * h, y)
    color = _mix(color, NECK_GREY, smooth(-0.14 * h, -0.34 * h, y) * smooth(0.45 * h, 0.66 * h, z) * 0.75)
    color = _mix(color, LIGHT, smooth(-0.05, -0.70, normals[:, 2]) * trunk)
    color = _mix(color, LEG, smooth(0.34 * h, 0.14 * h, z))
    color = color * (1 - 0.16 * beast.seam(points)[:, None])
    along, high, near = parts.head_place(points, beast)
    # The dewlap has a soft shade, so that it shows as a fold of its own.
    fold = smooth(-0.40 * h, -0.50 * h, y) * smooth(0.72 * h, 0.55 * h, z) * (1 - near)
    color = _mix(color, NECK_GREY, fold * 0.8)
    head = smooth(0.0, 0.15, along) * near
    color = _mix(color, COAT, head * 0.6)
    eye, _ = parts.on_head(beast, 0.33, 114)
    spot = np.abs(points * (1, 0, 0)) + points * (0, 1, 1)
    far = np.linalg.norm(spot - eye, axis=1) / beast.head_long
    color = _mix(color, NECK_GREY, smooth(0.24, 0.10, far) * near)
    # A pale ring behind the dark muzzle.
    color = _mix(color, PALE, smooth(0.68, 0.76, along) * near)
    color = _mix(color, MUZZLE, smooth(0.80, 0.87, along) * near)
    if beast.level > 1:
        color = _mix(color, HALTER, smooth(0.52, 0.60, along) * smooth(0.76, 0.70, along) * near)
    return color


def dewlap(beast):
    """The loose skin that hangs from the throat to the breast."""
    h, m, poll = beast.tall, beast.m, beast.rest["Head"]
    chin = poll + (parts.HEAD_WAY * 0.20 + np.array((0, 0.08, -0.45))) * beast.head_long
    breast = m.place((0, -0.360, 0.520))
    middle = (chin + breast) / 2 + np.array((0, -0.010, -0.125)) * h
    rows = [(chin, 0.022 * h, 0.030 * h, 0.030 * h), (middle, 0.030 * h, 0.085 * h, 0.085 * h), (breast, 0.040 * h, 0.060 * h, 0.060 * h)]
    beast.body.add(Tube(rows, up=(0, -0.45, 0.9)), 0.045 * h)


def horns(beast):
    """Each horn goes out, then up and a little in, as the arm of a lyre."""
    h, skin = beast.tall, beast.skin
    top = beast.rest["Head"]
    line = [(0.045, 0.015, 0.035), (0.120, 0.025, 0.060), (0.180, 0.015, 0.105), (0.208, -0.010, 0.170), (0.200, -0.030, 0.240), (0.178, -0.020, 0.300)]
    thick = [0.040, 0.034, 0.028, 0.022, 0.015, 0.005]
    count = len(line) - 1
    for sign in (1, -1):
        tube = Tube([(top + np.array((x * sign, y, z)) * h, *([w * h] * 3)) for (x, y, z), w in zip(line, thick)], up=(0, -1, 0.2))
        sides = skin.by_level(7, 6, 4, 3)
        steps = np.linspace(0, count, skin.by_level(11, 7, 4, 3))
        rings = [[tube.ring(s, sides)[0] + w for w in tube.ring(s, sides)[1]] for s in steps]

        def shade(row, _, steps=steps):
            dark = float(np.clip((steps[min(row + 1, len(steps) - 1)] / count - 0.55) / 0.45, 0, 1))
            return tuple(a * (1 - dark) + b * dark for a, b in zip(HORN, TIP))

        skin.loft(rings, lambda *_: {"Head": 1.0}, FIXED, shade, flip=beast._turned(rings), end=True)


def tail(beast):
    """Long and thin, with a dark tuft at its end."""
    parts.long_tail(beast, (0.038, 0.022, 0.018, 0.048, 0.022), lambda share: TUFT if share > 0.66 else COAT, end=1.1)


def ox(level):
    beast = Beast(replace(OX, forms=FORMS), paint, level)
    dewlap(beast)
    beast.make()
    parts.ear(beast, long=0.158, wide=0.070, out=(1.0, 0.22, -0.16), inside=rgb("C9AE93"), outside=NECK_GREY, face=(0.30, -1.0, 0.15), outline=(0.50, 0.70, 1.0, 0.95, 0.60, 0.08))
    parts.eyes(beast, along=0.33, angle=114, size=0.062, lid=LID)
    parts.mouth(beast, color=rgb("221915"))
    parts.halter(beast, color=HALTER)
    horns(beast)
    tail(beast)
    return beast.done()
