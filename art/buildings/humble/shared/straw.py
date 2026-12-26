"""Roofs of straw that hands laid: thick, soft at the edge, with old and new places, and tied down with rope."""

import math

from mathutils import Vector

from kit import palette as c

from . import palette as p, sticks


def _mix(a, b, t):
    return tuple(u + (v - u) * t for u, v in zip(a, b))


def _soft_noise(r, count):
    """Values from -1 to 1 around a circle. Neighbors are alike."""
    waves = [(r.uniform(0.2, 0.5), k, r.uniform(0, 6.28)) for k in (3, 5, 9)]
    return [sum(size * math.sin(k * math.tau * i / count + turn) for size, k, turn in waves) for i in range(count)]


class Roof:
    """A round roof over a room with soft corners. The ridge lies along x, and it hangs a little in its middle."""

    def __init__(self, part, wide, deep, z, rise, eave=0.5, ridge=0.36, points=42, layers=5, sag=0.08, y=0.0, power=0.6, brow=0.0):
        self.part, self.wide, self.deep, self.z, self.rise, self.y = part, wide, deep, z, rise, y
        self.eave, self.ridge, self.points, self.layers, self.sag, self.power = eave, wide * ridge, points, layers, sag, power
        self.brow = brow  # the straw rises over the door, like a brow over an eye
        self.low = z - eave * rise / deep * 0.8
        r = part.rng
        self.waves = [(r.uniform(0.02, 0.05), k, r.uniform(0, 6.28)) for k in (2, 3, 5)]

    def _wave(self, a):
        return sum(size * math.sin(k * a + turn) for size, k, turn in self.waves)

    def at(self, a, t, out=0.0):
        """A point on the straw at the angle `a`, from t = 0 at the edge to 1 at the ridge."""
        ca, sa = math.cos(a), math.sin(a)
        px, py = math.copysign(abs(ca) ** self.power, ca), math.copysign(abs(sa) ** self.power, sa)
        half_x = (self.wide + self.eave) * (1 - t) + self.ridge * t + out
        half_y = (self.deep + self.eave) * (1 - t) + 0.07 * t + out
        # The slope is round like a loaf: full in the middle, and flat at the edge.
        full = 0.13 * math.sin(math.pi * t) * self.rise
        wave = self._wave(a) * (1 - t)
        hang = -self.sag * math.cos(min(1.0, abs(px * half_x) / max(0.1, self.ridge)) * math.pi / 2) * t
        brow = self.brow * (1 - t) ** 2 * math.exp(-((px * half_x / 0.8) ** 2)) if sa < 0 else 0.0
        return Vector((px * half_x * (1 + wave * 0.3), self.y + py * half_y * (1 + wave * 0.3), self.low + (self.z + self.rise - self.low) * t + full + wave + hang + brow))

    def draw(self):
        part, r, n = self.part, self.part.rng, self.points
        angles = [math.tau * (i + 0.5) / n for i in range(n)]
        # The lower side, dark and warm.
        under = [[self.at(a, t, -0.12) - Vector((0, 0, 0.09)) for a in angles] for t in (0.72, 0.02)]
        part.loft([[v for v in reversed(ring)] for ring in under], lambda *_: c.DARK_WOOD[0], smooth=False, top=False)
        old = [0.5 + 0.5 * math.sin(a * 2 + self.waves[0][2]) * math.sin(a * 3 + self.waves[1][2]) for a in angles]
        for k in range(self.layers):
            a0, a1 = k / self.layers, min(1.0, (k + 1.3) / self.layers)
            ragged = [(0.075 if i % 2 else -0.045) + r.uniform(-0.05, 0.05) for i in range(n)]
            slip = [0.35 * wave / self.layers for wave in _soft_noise(r, n)]
            shades = []
            for age in old:
                age += r.uniform(-0.3, 0.3)
                base = part.pick(p.GRAY if age > 0.95 and k < 2 else p.OLD if age > 0.5 or k == 0 else p.NEW, 0.03)
                shades.append(_mix(base, part.pick(p.MOSS), 0.45) if r.random() < 0.05 and k < 3 else base)
            slip = [e if k else 0.0 for e in slip]
            down = Vector((0, 0, 1))
            rings = [
                [self.at(a, a0 + e, -0.1) - down * 0.03 for a, e in zip(angles, slip)],
                [self.at(a, a0 + e, 0.05) - down * (0.05 + rag) for a, rag, e in zip(angles, ragged, slip)],
                [self.at(a, a0 + e + 0.045, 0.09 + 0.02 * (i % 2)) + down * 0.06 for i, (a, e) in enumerate(zip(angles, slip))],
                [self.at(a, a1, 0.03) + down * 0.05 for a in angles],
            ]
            tone = (0.62, 0.84, 1.0)
            part.loft(rings, lambda q, s, shades=shades: tuple(v * tone[min(q, 2)] for v in shades[s]), top=k == self.layers - 1, crease={1, 2})
        self._top()

    def _top(self):
        """A thick roll of straw keeps the rain out at the ridge. Crossed branches hold it."""
        part, r = self.part, self.part.rng
        ends = self.ridge + 0.24
        top = self.z + self.rise
        line = [Vector((x * ends, self.y + r.uniform(-0.03, 0.03), top + 0.05 - self.sag * math.cos(x * math.pi / 2) + 0.03 * abs(x))) for x in (-1, -0.5, 0, 0.5, 1)]
        part.bar(line, [0.13, 0.18, 0.19, 0.18, 0.13], p.NEW, sides=8)
        count = max(2, round(ends * 2 / 0.62))
        for i in range(count + 1):
            x = -ends + 0.2 + (2 * ends - 0.4) * i / count
            z = top - self.sag * math.cos(x / ends * math.pi / 2)
            for s in (-1, 1):
                sticks.branch(part, (x + s * 0.05, self.y - s * 0.52, z - 0.3), (x - s * 0.05, self.y + s * 0.2, z + 0.42), 0.042, c.DARK_WOOD, bend=0.04, sides=5, parts=2)

    def ropes(self, spots, stone=True):
        """Ropes from the ridge to the edge, each with a stone that pulls it down. `spots` are angles in degrees."""
        for degrees in spots:
            a = math.radians(degrees)
            line = [self.at(a, t, 0.13) + Vector((0, 0, 0.09)) for t in (0.9, 0.7, 0.5, 0.3, 0.12, 0.0)]
            end = line[-1] + Vector((math.cos(a) * 0.03, math.sin(a) * 0.03, -0.3))
            self.part.bar([*line, end], 0.022, p.ROPE, sides=4)
            if stone:
                self.part.lump(end.x, end.y, end.z - 0.2, (0.2, 0.2, 0.24), p.FIELD_STONE, sides=6, small=True)

    def poles(self, part, count=10, share=1.0):
        """The frame of the roof: bent poles that meet at the ridge, and rings of thin sticks."""
        top = self.z + self.rise - 0.1
        part.rod((-self.ridge - 0.2, self.y, top), (self.ridge + 0.2, self.y, top), 0.06, c.BARK, sides=6, end_color=c.PALE_WOOD)
        for i in range(count):
            a = math.tau * (i + 0.5) / count
            points = [self.at(a, t, -0.12) - Vector((0, 0, 0.14)) for t in (0.0, 0.35, 0.7, 0.98)]
            part.bar(points, [0.05, 0.047, 0.042, 0.035], c.PALE_WOOD, sides=5)
        for t in (0.08, 0.34, 0.62):
            if t <= share:
                part.bar([self.at(math.tau * i / 20, t, -0.1) - Vector((0, 0, 0.08)) for i in range(20)], (0.045, 0.045), c.WOOD, closed=True, up=(0, 0, 1))


def bundle(part, x, y, z, high=0.8, turn=0.0, lean=0.0):
    """Straw with a rope around it. It stands or leans."""
    with part.placed(x, y, z, turn=turn, tilt=lean):
        part.lathe(0, 0, 0, [(0.17, 0), (0.15, high * 0.3), (0.11, high * 0.52), (0.17, high * 0.8), (0.22, high)], p.NEW, sides=9, smooth=False, wobble=0.08)
        part.lathe(0, 0, high * 0.47, [(0.125, 0), (0.13, 0.03), (0.12, 0.07)], p.ROPE, sides=8, top=False)
