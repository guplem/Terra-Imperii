"""The cat of Egypt: sandy, with dark stripes on the back, rings on the legs and the tail, and a light belly.

The cats of the tomb paintings have these colors, as the wild cat of Africa has. A real one is 0.25 to 0.30 m at the
withers. This one is a little larger, so a player sees it on a wall.
"""

from dataclasses import replace

import numpy as np

from kit.mesh import SKIN, rgb
from shapes import parts, pet
from shapes.beast import Beast
from shapes.surface import smooth

from .deer import _mix
from .dog import of_head
from .sizes import CAT

COAT, BACK, STRIPE, BELLY = rgb("C39A66"), rgb("A57B4C"), rgb("6A4830"), rgb("F0E2C8")
NOSE, INSIDE, IRIS = rgb("B4705F"), rgb("DDAF9C"), rgb("D9B23C")


def bands(value, wide, clear=2.2):
    """Stripes across a direction: 1 on a dark one."""
    return np.clip(0.5 + clear * (np.sin(2 * np.pi * value / wide) - 0.35), 0, 1)


def paint(points, normals, beast):
    h = beast.tall
    x, y, z = points.T
    belly = beast.m.place((0, 0, 0.47))[2]
    color = np.tile(np.array(COAT), (len(points), 1))
    color = _mix(color, BACK, smooth(0.2, 0.95, normals[:, 2]) * 0.8)
    trunk = smooth(-0.50 * h, -0.36 * h, y) * smooth(belly + 0.05 * h, belly + 0.17 * h, z)
    # The stripes lean, and they end before the belly.
    color = _mix(color, STRIPE, bands(y + 0.35 * z, 0.165 * h) * trunk * 0.62)
    legs = smooth(belly + 0.02 * h, belly - 0.08 * h, z) * smooth(0.12 * h, 0.20 * h, z)
    color = _mix(color, STRIPE, bands(z, 0.145 * h) * legs * 0.55)
    color = _mix(color, BELLY, smooth(-0.15, -0.75, normals[:, 2]) * smooth(belly - 0.05 * h, belly + 0.02 * h, z) * 0.9)
    color = _mix(color, BELLY, smooth(0.35, 0.80, -normals[:, 1]) * smooth(beast.rest["Neck"][1] + 0.08 * h, beast.rest["Neck"][1], y) * smooth(1.0 * h, 0.82 * h, z) * 0.8)
    color = _mix(color, BELLY, smooth(0.13 * h, 0.05 * h, z) * 0.9)
    color = color * (1 - 0.12 * beast.seam(points)[:, None])
    along, high, near = of_head(points, beast)
    # Three dark lines between the ears, white lips, and a line from the eye to the cheek.
    lines = bands(np.abs(x) + 0.055 * h, 0.075 * h) * smooth(0.22, 0.30, high) * smooth(0.40, 0.25, along)
    color = _mix(color, STRIPE, lines * near * 0.7)
    color = _mix(color, BELLY, smooth(0.52, 0.62, along) * smooth(0.06, -0.02, high) * near)
    color = _mix(color, BELLY, smooth(-0.10, -0.22, high) * smooth(0.05, 0.25, along) * near * 0.9)
    eye, _ = parts.on_head(beast, 0.52, 126)
    spot = np.abs(points * (1, 0, 0)) + points * (0, 1, 1)
    color = _mix(color, BELLY, smooth(0.24, 0.14, np.linalg.norm(spot - eye, axis=1) / beast.head_long) * near * 0.6)
    return _mix(color, NOSE, smooth(0.745, 0.775, along) * smooth(-0.03, 0.01, high) * near)


def ring(share):
    dark = 1.0 if share > 0.86 else float(bands(share, 0.155)) * smooth(0.10, 0.2, share) * 0.8
    return tuple(np.array(COAT) * (1 - dark) + np.array(STRIPE) * dark)


def cat(level):
    beast = Beast(replace(CAT, forms=pet.CAT), paint, level, foot=parts.paw).make()
    parts.ear(beast, long=0.200, wide=0.098, out=(0.42, 0.10, 1.0), inside=INSIDE, outside=BACK, face=(0.40, -1.0, 0.0), outline=(1.0, 0.96, 0.72, 0.50, 0.20, 0.02))
    parts.eyes(beast, along=0.52, angle=126, size=0.120, lid=rgb("5A4030"), iris=IRIS)
    parts.mouth(beast, color=rgb("7A5040"), back=0.60, angle=36, front=0.78)
    parts.long_tail(beast, (0.044, 0.042, 0.040, 0.037, 0.020), ring, end=0.9)
    return beast.done()
