"""Turns as unit quaternions (w, x, y, z) in numpy."""

import math

import numpy as np

NONE = np.array((1.0, 0.0, 0.0, 0.0))


def unit(v):
    v = np.asarray(v, float)
    size = np.linalg.norm(v)
    return v / size if size > 1e-9 else v


def times(a, b):
    """First b, then a."""
    (aw, ax, ay, az), (bw, bx, by, bz) = a, b
    return np.array((
        aw * bw - ax * bx - ay * by - az * bz,
        aw * bx + ax * bw + ay * bz - az * by,
        aw * by - ax * bz + ay * bw + az * bx,
        aw * bz + ax * by - ay * bx + az * bw,
    ))  # fmt: skip


def back(q):
    return np.array((q[0], -q[1], -q[2], -q[3]))


def _cross(a, b):
    """The same as `np.cross`, which is 20 times slower for one point."""
    if a.ndim > 1 or b.ndim > 1:
        return np.cross(a, b)
    (ax, ay, az), (bx, by, bz) = a.tolist(), b.tolist()
    return np.array((ay * bz - az * by, az * bx - ax * bz, ax * by - ay * bx))


def turned(q, v):
    u = np.asarray(q[1:])
    v = np.asarray(v, float)
    t = 2 * _cross(u, v)
    return v + q[0] * t + _cross(u, t)


def around(axis, degrees):
    half = math.radians(degrees) / 2
    return np.concatenate(((math.cos(half),), unit(axis) * math.sin(half)))


def euler(pitch=0.0, yaw=0.0, roll=0.0):
    """Degrees. Pitch bends to the front, yaw turns to the left and roll leans to the left."""
    return times(around((0, 0, 1), yaw), times(around((1, 0, 0), pitch), around((0, 1, 0), roll)))


def of_axes(x, y, z):
    """The turn that takes the axes of the world to these three."""
    m = np.column_stack((x, y, z))
    trace = m[0, 0] + m[1, 1] + m[2, 2]
    if trace > 0:
        s = math.sqrt(trace + 1) * 2
        return unit((s / 4, (m[2, 1] - m[1, 2]) / s, (m[0, 2] - m[2, 0]) / s, (m[1, 0] - m[0, 1]) / s))
    i = int(np.argmax(np.diag(m)))
    j, k = (i + 1) % 3, (i + 2) % 3
    s = math.sqrt(max(1e-12, 1 + m[i, i] - m[j, j] - m[k, k])) * 2
    q = np.zeros(4)
    q[0] = (m[k, j] - m[j, k]) / s
    q[1 + i], q[1 + j], q[1 + k] = s / 4, (m[j, i] + m[i, j]) / s, (m[k, i] + m[i, k]) / s
    return unit(q)


def between(a, b, share):
    """The short way from a to b."""
    a, b = np.asarray(a), np.asarray(b)
    if np.dot(a, b) < 0:
        b = -b
    return unit(a * (1 - share) + b * share)


def toward(start, end):
    """The smallest turn that takes one direction to another."""
    start, end = unit(start), unit(end)
    cross, dot = np.cross(start, end), float(np.dot(start, end))
    if dot < -0.9999:
        return around(np.cross(start, (1, 0, 0) if abs(start[0]) < 0.9 else (0, 1, 0)), 180)
    return unit(np.concatenate(((1 + dot,), cross)))
