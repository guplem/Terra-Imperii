"""Soft bodies. A `Tube` is a round part with an axis, such as a neck or a thigh. A `Body` melts the tubes into one skin,
as clay does, so nobody sees where a leg begins.

Every point of the skin asks the same field for its normal, its bones and its color. So two pieces of the mesh that meet
have the same light, and they stay together in each pose.
"""

import numpy as np


def smooth(a, b, v):
    t = np.clip((np.asarray(v, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def curve(points, count):
    """A soft curve through all the points, with `count` steps for each piece."""
    p = np.asarray(points, float)
    p = np.vstack((2 * p[0] - p[1], p, 2 * p[-1] - p[-2]))
    result = []
    for i in range(1, len(p) - 2):
        a, b, c, d = p[i - 1 : i + 3]
        for t in np.arange(count) / count:
            result.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t**2 + (3 * b - a - 3 * c + d) * t**3))
    return np.array([*result, p[-2]])


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


class Tube:
    """`rows` are (place, half width, half height over the axis, half height under it). `up` tells which side is over.

    A ring lies straight across the axis. Where the axis bends much, the rings would cross each other, so `across` gives
    a direction that all of them follow more.
    """

    STEPS = 6

    def __init__(self, rows, up=(0, 0, 1), cap=0.8, across=None):
        rows = [(*place, *sizes) for place, *sizes in rows]
        line = curve(rows, self.STEPS)
        self.axis, self.sizes = line[:, :3], np.maximum(line[:, 3:], 1e-4)
        self.cap = cap
        way = np.gradient(self.axis, axis=0)
        self.way = unit(way)
        up = np.broadcast_to(np.asarray(up, float), self.axis.shape)
        self.up = unit(up - self.way * (up * self.way).sum(1, keepdims=True))
        self.side = np.cross(self.up, self.way)
        way = self.way if across is None else unit(self.way * 0.3 + np.asarray(across, float) * 0.7)
        self.ring_up = unit(up - way * (up * way).sum(1, keepdims=True))
        self.ring_side = np.cross(self.ring_up, way)
        self.count = len(rows)

    def near(self, points):
        """For each point: the place on the axis as a number of rows, and the point as seen from there."""
        a, b = self.axis[:-1], self.axis[1:]
        way = b - a
        t = np.clip(((points[:, None] - a) * way).sum(2) / (way * way).sum(1), 0, 1)
        gone = points[:, None] - (a + t[..., None] * way)
        best = np.argmin((gone * gone).sum(2), axis=1)
        i = np.arange(len(points))
        return best + t[i, best], gone[i, best]

    def at(self, spot, what):
        i = np.minimum(spot.astype(int), len(self.axis) - 2)
        share = (spot - i)[:, None]
        return what[i] * (1 - share) + what[i + 1] * share

    def distance(self, points):
        """Below zero inside. It is exact only near the skin."""
        spot, gone = self.near(points)
        side, up, way = (unit(self.at(spot, v)) for v in (self.side, self.up, self.way))
        wide, high, low = self.at(spot, self.sizes).T
        x, z, y = (gone * side).sum(1), (gone * up).sum(1), (gone * way).sum(1)
        tall = np.where(z > 0, high, low)
        long = np.minimum(wide, (high + low) / 2) * self.cap
        size = np.sqrt((x / wide) ** 2 + (z / tall) ** 2 + (y / long) ** 2)
        return (size - 1) * np.minimum(np.minimum(wide, tall), long * 1.5)

    def ring(self, row, sides, start=0.0):
        """The middle and the directions of a ring at a row (it can be between two). It starts at the lower side."""
        spot = np.array([row * self.STEPS], float)
        middle = self.at(spot, self.axis)[0]
        side, up = unit(self.at(spot, self.ring_side))[0], unit(self.at(spot, self.ring_up))[0]
        wide, high, low = self.at(spot, self.sizes)[0]
        turn = start + 2 * np.pi * np.arange(sides) / sides
        ways = np.sin(turn)[:, None] * side * wide - np.cos(turn)[:, None] * up * np.where(np.cos(turn) < 0, high, low)[:, None]
        return middle, ways


def melt(a, b, soft):
    """The smaller of two distances, with a round seam."""
    h = np.maximum(soft - np.abs(a - b), 0) / soft
    return np.minimum(a, b) - h * h * soft / 4


class Body:
    """`soft` is the size of the round seam between two tubes, in metres."""

    def __init__(self, soft):
        self.soft, self.tubes = soft, []
        self.rough = None  # `rough(points)` gives the metres that the skin stands out, such as the curls of wool

    def add(self, tube, soft=None):
        self.tubes.append((tube, soft or self.soft))
        return tube

    def distance(self, points):
        points = np.asarray(points, float)
        total = None
        for tube, soft in self.tubes:
            own = tube.distance(points)
            total = own if total is None else melt(total, own, soft)
        return total if self.rough is None else total - self.rough(points)

    def normal(self, points, step=0.004):
        points = np.asarray(points, float)
        moves = np.eye(3) * step
        return unit(np.stack([self.distance(points + m) - self.distance(points - m) for m in moves], axis=1))

    def skin(self, tube, row, sides, start=0.0, far=1.35):
        """A ring of a tube, moved out to the skin of the whole body. `far` limits the way: a point deep in another part
        stays there, where nobody sees it.
        """
        middle, ways = tube.ring(row, sides, start)
        steps = np.linspace(0.7, far, 27)
        spots = middle + ways[:, None] * steps[None, :, None]
        field = self.distance(spots.reshape(-1, 3)).reshape(sides, -1)
        points = []
        for i in range(sides):
            out = np.nonzero(field[i] > 0)[0]
            if len(out) == 0:
                share = 1.0
            elif out[0] == 0:
                share = steps[0]
            else:
                b = out[0]
                low, high = field[i, b - 1], field[i, b]
                share = steps[b - 1] + (steps[b] - steps[b - 1]) * -low / (high - low)
            points.append(middle + ways[i] * share)
        return points
