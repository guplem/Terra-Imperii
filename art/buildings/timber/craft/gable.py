"""A steep roof of straw with two open ends of boards. Only a store has it, so its outline is its own from far."""

import math

from kit import palette as c

from shared import palette as p, sticks


class Gable:
    """The ridge goes from the front to the back. The front stands out over the place where people unload."""

    def __init__(self, part, room, rise, eave=0.5, front=1.3, back=0.35, layers=6):
        self.part, self.room, self.layers = part, room, layers
        self.middle, self.half = (room.x0 + room.x1) / 2, (room.x1 - room.x0) / 2
        self.eave, self.y0, self.y1 = eave, room.y0 - front, room.y1 + back
        self.wall = room.foot + room.height
        self.top = self.wall + rise
        self.pitch = rise / self.half

    def at(self, side, t, y, out=0.0):
        """A point on the straw, from t = 0 at the edge to 1 at the ridge."""
        far = (self.half + self.eave) * (1 - t)
        u = (y - self.y0) / (self.y1 - self.y0)
        hang = 0.16 * math.sin(math.pi * u) * t  # an old ridge hangs a little in its middle
        full = 0.14 * math.sin(math.pi * t)
        return (self.middle + side * (far + out * 0.6), y, self.top - far * self.pitch + full - hang + out)

    def draw(self):
        part, r = self.part, self.part.rng
        count = round((self.y1 - self.y0) / 0.24)
        step = (self.y1 - self.y0) / count

        def face(side, points, color):
            part.face(points if side > 0 else points[::-1], color)

        for side in (-1, 1):
            face(side, [self.at(side, t, y, -0.1) for t, y in ((1, self.y0), (1, self.y1), (0, self.y1), (0, self.y0))], c.DARK_WOOD[0])
            for k in range(self.layers):
                t0, t1 = k / self.layers, min(1.0, (k + 1.3) / self.layers)
                # The edge goes up and down with each bundle, as hands laid it. Two places of one age stay together.
                slips = [(0.018 if i % 2 else -0.018) + r.uniform(-0.014, 0.014) for i in range(count + 1)]
                spot = r.uniform(0, math.tau)
                for i in range(count):
                    a, e = self.y0 + i * step, self.y0 + (i + 1) * step
                    is_old = math.sin(i * 0.33 + spot) + r.uniform(-0.5, 0.5) > (0.2 if k == 0 else 0.9)
                    color = part.pick(p.OLD if is_old else p.NEW[:2], 0.02)
                    low = [self.at(side, t0 + slip, y, 0.13) for slip, y in ((slips[i], a), (slips[i + 1], e))]
                    face(side, [low[0], low[1], self.at(side, t1, e, 0.05), self.at(side, t1, a, 0.05)], color)
                    face(side, [(x, y, z - 0.15) for x, y, z in low] + low[::-1], tuple(v * 0.7 for v in color))
            for y, turn in ((self.y0, -1), (self.y1, 1)):
                # A board closes the edge of the straw, and it crosses the one of the other side.
                part.beam(self.at(side, -0.02, y + turn * 0.04), self.at(-side, 0.94, y + turn * (0.04 + 0.05 * side)), 0.09, 0.34, c.WOOD, up=(0, 0, 1))
        self._ridge()
        self._boards()

    def _ridge(self):
        part, ends = self.part, [self.y0 + 0.15 + (self.y1 - self.y0 - 0.3) * k / 5 for k in range(6)]
        part.bar([(self.middle, y, self.at(1, 1, y)[2] + 0.12) for y in ends], 0.19, p.NEW, sides=8)
        for y in ends:
            z = self.at(1, 1, y)[2]
            for s in (-1, 1):
                sticks.branch(part, (self.middle - s * 0.55, y + s * 0.05, z - 0.3), (self.middle + s * 0.2, y - s * 0.05, z + 0.5), 0.045, c.DARK_WOOD, bend=0.04, sides=5, parts=2)

    def _boards(self):
        """Upright boards close both ends. The front has a hatch high up."""
        r = self.part
        for y, wide in ((self.room.y0 + 0.08, 0.62), (self.room.y1 - 0.08, 0.0)):
            count = 22
            size = 2 * self.half / count
            for k in range(count):
                x = -self.half + (k + 0.5) * size
                high = self.top - self.wall - (abs(x) + size / 2) * self.pitch + 0.1
                hatch = abs(x) < wide
                if high > 0.1:
                    r.box(self.middle + x, y, self.wall - 0.05, size - 0.012, 0.08, 0.6 if hatch else high, c.PALE_WOOD, bevel=0.0)
                if hatch and high > 2.1:
                    r.box(self.middle + x, y, self.wall + 2.0, size - 0.012, 0.08, high - 2.05, c.PALE_WOOD, bevel=0.0)
            if wide:
                r.box(self.middle, y + 0.16, self.wall + 0.5, wide * 2 + 0.3, 0.06, 1.6, c.SOOT, bevel=0.0, bottom=True)
                for side in (-1, 1):
                    r.box(self.middle + side * (wide + 0.12), y - 0.07, self.wall + 0.5, 0.14, 0.1, 1.55, c.DARK_WOOD, bevel=0.0, bottom=True)
                for z in (0.48, 1.98):
                    r.box(self.middle, y - 0.08, self.wall + z, wide * 2 + 0.5, 0.12, 0.13, c.DARK_WOOD, bevel=0.0, bottom=True)

    def poles(self, part, count):
        """The bare frame, before the straw."""
        for k in range(count // 2):
            y = self.y0 + (self.y1 - self.y0) * (k + 0.03) / (count // 2 - 0.94)
            for side in (-1, 1):
                part.beam(self.at(side, 0, y, -0.1), self.at(side, 1, y, -0.1), 0.12, 0.14, c.PALE_WOOD)
        part.beam((self.middle, self.y0, self.top + 0.02), (self.middle, self.y1, self.top + 0.02), 0.16, 0.16, c.WOOD)
