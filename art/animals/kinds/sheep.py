"""The white sheep of Italy: a ewe, a ram with curled horns and a lamb.

Real ones, at the withers: a ewe 0.65 to 0.75 m, a ram up to 0.85 m. The wool covers the trunk, the neck, the top of the
legs and the crown. The face, the ears and the lower legs have short hair. The game makes the wool thinner after the
shears: `skin.thick` says how much of it each point can lose.
"""

from dataclasses import replace

import numpy as np

from kit.mesh import FIXED, SKIN, rgb
from shapes import parts
from shapes.beast import THIGH, Beast
from shapes.surface import Tube, smooth, unit

from .deer import _mix
from .sizes import EWE, LAMB, RAM

WOOL, SHADE = rgb("E9D9BC"), rgb("C0AB87")
FACE, NOSE, LEG, INSIDE = rgb("A98563"), rgb("4A362D"), rgb("86684E"), rgb("CF9F88")
HORN, RING, TIP = rgb("B79F78"), rgb("8F774F"), rgb("6A5638")
CURL = 0.185  # the size of a curl, as a share of the height

FORMS = {
    "TRUNK": [
        (0.545, 0.800, 0.090, 0.100, 0.130), (0.500, 0.790, 0.170, 0.170, 0.200), (0.390, 0.785, 0.212, 0.205, 0.250), (0.250, 0.785, 0.232, 0.210, 0.270),
        (0.090, 0.775, 0.246, 0.208, 0.285), (-0.070, 0.770, 0.246, 0.212, 0.290), (-0.200, 0.770, 0.232, 0.218, 0.285), (-0.345, 0.785, 0.196, 0.212, 0.250),
        (-0.445, 0.800, 0.148, 0.170, 0.190), (-0.505, 0.810, 0.080, 0.090, 0.100),
    ],
    "NECK": [(0.090, 0.000, 0.190, 0.190, 0.220), (-0.030, 0.085, 0.168, 0.168, 0.205), (-0.145, 0.240, 0.138, 0.132, 0.170), (-0.232, 0.382, 0.116, 0.108, 0.130), (-0.268, 0.440, 0.080, 0.060, 0.070)],
    "HEAD": [
        (-0.12, 0.100, 0.080, 0.100), (0.00, 0.200, 0.180, 0.190), (0.16, 0.228, 0.205, 0.250), (0.32, 0.216, 0.200, 0.255), (0.47, 0.186, 0.182, 0.220),
        (0.63, 0.162, 0.160, 0.186), (0.79, 0.148, 0.138, 0.165), (0.92, 0.142, 0.114, 0.150), (1.00, 0.100, 0.074, 0.100),
    ],
    "SHOULDER": [(0.050, -0.315, 0.900, 0.080, 0.100, 0.110), (0.105, -0.375, 0.740, 0.100, 0.120, 0.130), (0.105, -0.285, 0.600, 0.072, 0.092, 0.096)],
    "THIGH": [(x * 1.18, y, z, w * 1.20, a * 1.08, b * 1.08) for x, y, z, w, a, b in THIGH],
}  # fmt: skip


def curls(points, size):
    """Soft locks: from 0 between them to 1 on the top of each. Rows that are turned do not look like a grid."""
    p = np.asarray(points) * 2 * np.pi / size
    x, y, z = (p @ np.array([[0.80, 0.36, -0.48], [-0.60, 0.48, -0.64], [0.0, 0.80, 0.60]])).T
    wave = (np.sin(x + 0.8 * np.sin(y * 0.7)) + np.sin(y + 0.9 * np.sin(z * 0.6)) + np.sin(z + 0.7 * np.sin(x * 0.8))) / 3
    return np.clip(0.5 + 0.75 * wave, 0, 1)


def wooly(beast, points):
    """1 on the wool, and 0 on the short hair of the face and of the lower legs."""
    points = np.asarray(points, float)
    h = beast.tall
    from_poll = points - beast.rest["Head"]
    along = from_poll @ parts.HEAD_WAY / beast.head_long
    near = np.linalg.norm(from_poll - parts.HEAD_WAY * np.clip(along, 0, 1)[:, None] * beast.head_long, axis=1) / beast.head_long
    face = smooth(0.10, 0.17, along) * smooth(0.52, 0.40, near)
    belly = beast.m.place((0, 0, 0.455))[2]
    return (1 - face) * smooth(belly - 0.045 * h, belly - 0.005 * h, points[:, 2])


def paint(points, normals, beast):
    h = beast.tall
    wool = wooly(beast, points)
    lock = curls(points, CURL * h)
    white = np.array(WOOL) * (0.90 + 0.10 * lock)[:, None]
    white = _mix(white, SHADE, smooth(0.0, -0.8, normals[:, 2]) * 0.8)
    from_poll = points - beast.rest["Head"]
    along = from_poll @ parts.HEAD_WAY / beast.head_long
    high = from_poll @ unit(np.array((0, -0.51, 0.86))) / beast.head_long
    skin = np.tile(np.array(FACE), (len(points), 1))
    skin = _mix(skin, LEG, smooth(0.36 * h, 0.10 * h, points[:, 2]))
    front = smooth(0.80, 0.93, along) * (points[:, 2] > 0.5 * h)
    skin = _mix(skin, NOSE, front * smooth(-0.10, 0.02, high) * 0.9)
    return _mix(skin, white, wool) * (1 - 0.12 * beast.seam(points)[:, None] * wool[:, None])


def crown(beast):
    """The wool between the ears."""
    h, poll = beast.tall, beast.rest["Head"]
    beast.body.add(Tube([(poll + np.array((0, y, z)) * h, w * h, w * h, w * h) for y, z, w in ((0.060, 0.030, 0.070), (0.005, 0.055, 0.092), (-0.050, 0.050, 0.074), (-0.080, 0.030, 0.030))]), 0.035 * h)


def tail(beast, long=0.36):
    """It hangs, with wool to its end."""
    h = beast.tall
    base, way = beast.rest["Tail"] + np.array((0, -0.055, 0.01)) * h, unit(np.array((0, 0.30, -1.0)))
    rows = [(base + way * t * long * h, *([w * h] * 3)) for t, w in ((0, 0.040), (0.25, 0.058), (0.6, 0.060), (0.88, 0.046), (1, 0.010))]
    tube = Tube(rows, up=(0, 1, 0))
    sides = beast.skin.by_level(7, 6, 4, 3)
    steps = beast.skin.by_level(np.linspace(0, 4, 9), np.linspace(0, 4, 5), (0, 1, 3, 4), (0, 2, 4))
    rings = [[tube.ring(r, sides)[0] + w for w in tube.ring(r, sides)[1]] for r in steps]
    first = len(beast.skin.points)
    beast.skin.loft(rings, lambda _, row: {f"Tail{int(steps[row]) + 1 if steps[row] >= 1 else str()}": 1.0} if steps[row] < 4 else {"Tail4": 1.0}, SKIN, flip=beast._turned(rings), end=True)
    points = np.array(beast.skin.points[first:])
    for i, lock in enumerate(curls(points, CURL * h)):
        beast.colors[first + i] = np.array(WOOL) * (0.88 + 0.12 * lock)
        beast.skin.thick[first + i] = 0.025 * h


def horns(beast):
    """Each horn is one bent bar that gets thin: back, down, and to the front again beside the cheek."""
    h, skin = beast.tall, beast.skin
    middle = beast.rest["Head"] + np.array((0, 0.055, -0.035)) * h
    count = 12
    line = []
    for i in range(count):
        s = i / (count - 1)
        turn, far = np.radians(-35 + 425 * s), 0.135 - 0.050 * s
        line.append((0.050 + 0.150 * s**0.85, far * np.sin(turn), far * np.cos(turn), 0.056 * (1 - s) ** 0.75 + 0.006))
    for sign in (1, -1):
        tube = Tube([(middle + np.array((x * sign, y, z)) * h, w * 0.85 * h, w * h, w * h) for x, y, z, w in line], up=(sign, 0, 0))
        sides = skin.by_level(7, 6, 4, 3)
        steps = np.linspace(0, count - 1, skin.by_level(26, 15, 9, 6))
        rings = []
        for number, step in enumerate(steps):
            at, ways = tube.ring(step, sides)
            # Rings of growth, only from near.
            rings.append([at + w * (1.0 if skin.level > 0 or number % 2 else 0.90) for w in ways])

        def shade(row, _, steps=steps):
            s = steps[row] / (count - 1)
            color = np.array(HORN if skin.level > 0 or row % 2 else RING)
            return tuple(color * (1 - s**3) + np.array(TIP) * s**3)

        skin.loft(rings, lambda *_: {"Head": 1.0}, FIXED, shade, flip=beast._turned(rings), end=True)


def slope(body, points, step):
    """The way out of the body at each point, 1 long."""
    ways = np.stack([body.distance(points + axis * step) - body.distance(points - axis * step) for axis in np.eye(3)], axis=1)
    return ways / np.maximum(np.linalg.norm(ways, axis=1), 1e-9)[:, None]


def _sheep(measures, level, thick, eye):
    beast = Beast(replace(measures, forms=FORMS), paint, level)
    beast.skin.thick = {}
    crown(beast)
    size = CURL * beast.tall
    beast.body.rough = lambda p: 0.012 * beast.tall * curls(p, size) * wooly(beast, p)
    beast.make()
    points = np.array(beast.skin.points)
    # A thin part, such as the top of a leg, loses only a part of its own thickness.
    away = slope(beast.body, points, 0.004 * beast.tall)
    deep = np.max([-beast.body.distance(points - away * k * 0.03 * beast.tall) for k in range(1, 7)], axis=0)
    for i, share in enumerate(wooly(beast, points)):
        if share > 0:
            beast.skin.thick[i] = float(share * min(thick * beast.tall, max(deep[i], 0) * 0.42))
    parts.ear(beast, long=0.175, wide=0.058, out=(1.0, 0.18, -0.12), inside=INSIDE, outside=FACE)
    parts.eyes(beast, along=0.36, angle=106, size=eye, lid=rgb("7A5F4B"))
    parts.mouth(beast)
    tail(beast)
    return beast


def ewe(level):
    return _sheep(EWE, level, 0.075, 0.085).done()


def ram(level):
    beast = _sheep(RAM, level, 0.075, 0.080)
    horns(beast)
    return beast.done()


def lamb(level):
    return _sheep(LAMB, level, 0.030, 0.105).done()
