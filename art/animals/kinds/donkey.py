"""The donkey of Italy, grey brown with a pale muzzle and the dark cross on its shoulders.

A real one is 0.95 to 1.20 m at the withers. It has a big head with very long ears, a short mane that stands up, thin
legs and a thin tail with a tuft. Its back stays free for the pack saddle.
"""

from dataclasses import replace

import numpy as np

from kit.mesh import FIXED, SKIN, rgb
from shapes import parts
from shapes.beast import FRONT, HIND, SHOULDER, THIGH, Beast
from shapes.surface import Tube, smooth, unit

from .cattle import _rows, _thick
from .deer import _mix
from .sizes import DONKEY

COAT, BACK, PALE = rgb("8E7C6C"), rgb("7A695B"), rgb("E3D9C6")
LEG, DARK, NOSE = rgb("75655A"), rgb("3B2F29"), rgb("5B4B44")
HALTER = rgb("3F281E")

FORMS = {
    "TRUNK": _rows([
        (0.545, 0.060, 0.930, 0.760), (0.495, 0.125, 0.982, 0.670), (0.390, 0.170, 0.990, 0.615), (0.250, 0.178, 0.958, 0.545),
        (0.090, 0.198, 0.938, 0.488), (-0.070, 0.198, 0.945, 0.480), (-0.210, 0.178, 0.996, 0.490), (-0.340, 0.145, 0.975, 0.505),
        (-0.440, 0.115, 0.880, 0.535), (-0.505, 0.065, 0.800, 0.610),
    ], DONKEY),
    "NECK": [(0.090, 0.000, 0.125, 0.140, 0.175), (-0.030, 0.060, 0.100, 0.122, 0.145), (-0.140, 0.185, 0.078, 0.095, 0.108), (-0.228, 0.310, 0.066, 0.078, 0.086), (-0.265, 0.360, 0.052, 0.042, 0.062)],
    "HEAD": [
        (-0.12, 0.100, 0.060, 0.090), (0.00, 0.205, 0.165, 0.200), (0.16, 0.245, 0.200, 0.262), (0.32, 0.230, 0.192, 0.262), (0.47, 0.188, 0.162, 0.222),
        (0.63, 0.164, 0.142, 0.180), (0.79, 0.170, 0.142, 0.170), (0.92, 0.184, 0.140, 0.166), (1.00, 0.140, 0.098, 0.118),
    ],
    "FRONT": _thick(FRONT, (1.10, 1.15, 1.25, 1.25, 1.25, 1.25, 1.20, 1.25, 1.30, 1.30, 1.30)[: len(FRONT)]),
    "HIND": _thick(HIND, (1.05, 1.10, 1.20, 1.25, 1.25, 1.25, 1.20, 1.25, 1.30, 1.30)),
    "SHOULDER": _thick(SHOULDER, (1.15, 1.15, 1.20)),
    "THIGH": _thick(THIGH, (1.05, 1.05, 1.10)),
}  # fmt: skip


def paint(points, normals, beast):
    """Grey brown, with a pale belly, muzzle and rings around the eyes."""
    h, rest = beast.tall, beast.rest
    x, y, z = points.T
    color = np.tile(np.array(COAT), (len(points), 1))
    trunk = smooth(-0.56 * h, -0.36 * h, y)
    color = _mix(color, BACK, smooth(0.45, 0.95, normals[:, 2]) * 0.6 * trunk)
    belly = rest["FLowerL"][2]
    color = _mix(color, PALE, smooth(-0.15, -0.65, normals[:, 2]) * smooth(belly - 0.08 * h, belly - 0.02 * h, z) * trunk)
    inner = smooth(0.30, 0.80, -np.sign(x) * normals[:, 0]) * smooth(belly * 0.35, belly * 0.8, z) * smooth(belly * 1.35, belly * 1.05, z)
    color = _mix(color, PALE, inner * 0.75)
    color = _mix(color, LEG, smooth(0.30 * h, 0.14 * h, z))
    color = color * (1 - 0.16 * beast.seam(points)[:, None])
    along, high, near = parts.head_place(points, beast)
    eye, _ = parts.on_head(beast, 0.335, 114)
    spot = np.abs(points * (1, 0, 0)) + points * (0, 1, 1)
    far = np.linalg.norm(spot - eye, axis=1) / beast.head_long
    color = _mix(color, PALE, smooth(0.25, 0.14, far) * near)
    color = _mix(color, PALE, smooth(0.66, 0.76, along) * near)
    color = _mix(color, NOSE, smooth(0.92, 0.98, along) * smooth(-0.12, 0.0, high) * near)
    if beast.level > 1:
        color = _mix(color, HALTER, smooth(0.48, 0.56, along) * smooth(0.72, 0.66, along) * near)
        # From far the cross is painted on the coat.
        line = smooth(0.06 * h, 0.02 * h, np.abs(x)) * smooth(0.6, 0.9, normals[:, 2]) * trunk
        band = smooth(0.09 * h, 0.04 * h, np.abs(y - _withers(beast))) * smooth(0.66 * h, 0.76 * h, z)
        color = _mix(color, DARK, np.maximum(line, band) * 0.8)
    return color


def _withers(beast):
    return beast.m.place((0, -0.200, 0.9))[1]


def _snap(beast, starts, ways, out):
    """The first point of the skin on each ray, a little out of it."""
    steps = np.linspace(0, 0.8, 320) * beast.tall
    found = []
    for start, way in zip(starts, ways):
        line = start + way * steps[:, None]
        point = line[int(np.argmax(beast.body.distance(line) < 0))]
        found.append(point + beast.body.normal(point[None])[0] * out * beast.tall)
    return np.array(found)


def _stripe(beast, starts, ways, across, wide):
    """A dark strip on the skin, where the rays from `starts` meet it. It moves with the skin."""
    h = beast.tall
    rows = [_snap(beast, starts + across * k * h * np.asarray(wide)[:, None], ways, 0.005) for k in (-1, 0, 1)]
    flat = np.concatenate(rows)
    known = {tuple(p): w for p, w in zip(flat, beast.weights(flat))}
    weigh = lambda p, _=None: known[tuple(p)]  # noqa: E731
    middle = len(rows[1]) // 2
    out = beast.body.normal(rows[1][middle : middle + 1])[0]
    flip = np.dot(np.cross(rows[0][middle + 1] - rows[0][middle], rows[2][middle] - rows[0][middle]), out) < 0
    first = len(beast.skin.points)
    beast.skin.loft([list(row) for row in rows], weigh, SKIN, DARK, closed=False, flip=flip)
    for n, way in zip(range(first, len(beast.skin.points)), beast.body.normal(np.array(beast.skin.points[first:]))):
        beast.skin.normals[n] = way


def cross(beast):
    """A dark line on the back from the mane to the tail, and one over the shoulders."""
    if beast.level > 1:
        return
    h, m = beast.tall, beast.m
    count = beast.skin.by_level(20, 11)
    back = np.array([m.place((0, y, 1.0)) + (0, 0, 0.3 * h) for y in np.linspace(-0.30, 0.52, count)])
    _stripe(beast, back, np.tile((0, 0, -1.0), (count, 1)), np.array((1.0, 0, 0)), np.full(count, 0.018))
    # Over the back and down each side.
    withers, middle = _withers(beast), m.place((0, 0, 0.80))[2]
    count = beast.skin.by_level(19, 11)
    turns = np.linspace(-1, 1, count) * np.radians(108)
    ways = -np.stack((np.sin(turns), np.zeros(count), np.cos(turns)), axis=1)
    starts = np.array((0, withers, middle)) - ways * 0.45 * h
    _stripe(beast, starts, ways, np.array((0, 1.0, 0)), 0.028 - 0.018 * np.abs(np.linspace(-1, 1, count)) ** 2)


def mane(beast):
    """Short stiff hair that stands up, from between the ears to the withers."""
    h, skin = beast.tall, beast.skin
    base, poll = beast.rest["Neck"], beast.rest["Head"]
    count = skin.by_level(15, 9, 5, 3)
    top = poll + parts.HEAD_WAY * 0.16 * beast.head_long
    start = base + np.array((0, 0.10, -0.02)) * h
    line = [start + (top - start) * t + np.array((0, 0, 0.45)) * h for t in np.linspace(0, 1, count)]
    # Down from over the neck to its skin.
    feet = []
    for point in line:
        steps = np.linspace(0, 0.75, 150) * h
        way = point[None] - np.array((0, -0.30, 1.0)) * steps[:, None]
        inside = beast.body.distance(way) < 0
        feet.append(way[int(np.argmax(inside))] if inside.any() else point)
    rings = []
    for i, foot in enumerate(feet):
        t = i / (count - 1)
        high = h * 0.095 * np.sin(np.pi * (0.14 + 0.76 * t)) ** 0.5 * (1.0 if skin.level > 0 or i % 2 else 0.84)
        up = unit(np.array((0, 0.50, 0.87)))
        side = np.array((1.0, 0, 0)) * h
        rings.append([foot + side * 0.026 - up * 0.03 * h, foot + side * 0.012 + up * high, foot - side * 0.012 + up * high, foot - side * 0.026 - up * 0.03 * h])
    flat = np.array([p for ring in rings for p in ring])
    known = {tuple(p): w for p, w in zip(flat, beast.weights(flat))}
    skin.loft(rings, lambda p, _=None: known[tuple(p)], SKIN, DARK, start=True, end=True, flip=beast._turned(rings))


def donkey(level):
    beast = Beast(replace(DONKEY, forms=FORMS), paint, level).make()
    parts.ear(beast, long=0.275, wide=0.060, out=(0.36, 0.16, 0.92), inside=rgb("CDBBA2"), outside=BACK, tip=DARK, face=(0.35, -1.0, 0.0), outline=(0.50, 0.68, 1.0, 1.0, 0.66, 0.10))
    parts.eyes(beast, along=0.335, angle=114, size=0.070, lid=rgb("4A3A30"))
    parts.mouth(beast)
    parts.halter(beast, along=0.60, color=HALTER)
    mane(beast)
    cross(beast)
    parts.long_tail(beast, (0.030, 0.018, 0.015, 0.036, 0.008), lambda share: DARK if share > 0.66 else COAT, end=1.2)
    return beast.done()
