"""Steep roofs of palm leaves over a line with round corners: a long house with round ends, a round store or an open shed."""

import math

from . import palette as p

THICK = 0.26  # the straw, across the slope


def _ring(x, y, r, nu, nv, bend):
    """A rectangle with round corners as points that turn left. The number of points never changes."""
    r = min(r, x, y)
    points = []
    corners = [(1, -1, -90, nv), (1, 1, 0, nu), (-1, 1, 90, nv), (-1, -1, 180, nu)]
    for n, (sx, sy, start, straight) in enumerate(corners):
        for k in range(bend + 1):
            a = math.radians(start + 90 * k / bend)
            points.append((sx * (x - r) + math.cos(a) * r, sy * (y - r) + math.sin(a) * r))
        ax, ay, sa, _ = corners[(n + 1) % 4]
        a = math.radians(sa)
        end = (ax * (x - r) + math.cos(a) * r, ay * (y - r) + math.sin(a) * r)
        begin = points[-1]
        if straight == 0:
            points.pop()  # the next corner starts at the same place
        for k in range(1, straight):
            points.append((begin[0] + (end[0] - begin[0]) * k / straight, begin[1] + (end[1] - begin[1]) * k / straight))
    return points


class Roof:
    """hx, hy and r are the outer line of the walls or posts, and z their top. The ridge lies along x."""

    def __init__(self, hx, hy, r, z, pitch=1.3, eave=0.45, cx=0.0, cy=0.0, end=1.0, thick=THICK, cell=0.42, tip=0.1, bend=None):
        self.cx, self.cy, self.pitch, self.end, self.tip = cx, cy, pitch, end, tip
        self.x, self.y, self.r = hx + eave, hy + eave, r + eave
        self.round_ends = r >= hy - 1e-6
        self.circle = self.round_ends and abs(hx - hy) < 1e-6
        self.deep = thick * math.sqrt(1 + pitch * pitch)
        self.low = z + 0.02 + self.deep - pitch * eave
        self.high = self.low + pitch * (self.y - tip)
        self.cell = cell
        self.bend = bend or max(2, round(self.r * math.pi / 2 / cell))

    def _counts(self, cell):
        nu = 0 if self.circle else max(2, round(2 * (self.x - self.r) / cell))
        nv = 0 if self.round_ends else max(2, round(2 * (self.y - self.r) / cell))
        return nu, nv, max(2, round(self.bend * self.cell / cell))

    def _at(self, t, out=0.0, up=0.0, cell=None, fringe=0.0, rng=None):
        d = (self.y - self.tip) * t
        x, y = self.x - d * self.end + out, self.y - d + out
        r = y if self.round_ends else max(0.12, self.r - d + out)
        ring = _ring(max(x, y), y, r, *self._counts(cell or self.cell))
        z = self.low + (self.high - self.low) * t + up
        result = []
        for i, (a, b) in enumerate(ring):
            fall = (fringe * (1.0 if i % 2 else -0.35) * rng.uniform(0.55, 1.25)) if fringe else 0.0
            k = 1 + fall / self.pitch / max(0.5, math.hypot(a, b))  # an uneven edge moves along the slope
            result.append((self.cx + a * k, self.cy + b * k, z - fall))
        return result

    def straw(self, part, layers=5, upto=1.0):
        """Thick rows of palm leaves. The tips of the leaves make a ragged edge."""
        rng, size = part.rng, None
        with part.solid():
            for n in range(layers):
                a, b = n / layers, (n + 1) / layers
                if b > upto + 1e-6:
                    break
                foot = self._at(0, -0.12, -self.deep + 0.12 * self.pitch) if n == 0 else self._at(a, -0.03, -0.07)
                rings = [foot, self._at(a, 0.075, -0.05, fringe=0.085, rng=rng), self._at(a, 0.05, 0.06), self._at(min(1.0, b + 0.012), 0.0, -0.01)]
                size = size or len(foot)
                old = max(0.0, 0.75 - n / layers * 1.4)
                tones = []
                for i in range(size):
                    one, two = p.THATCH[(n * 3 + i // 2) % 4], p.OLD_THATCH[(n + i // 3) % 3]
                    k, light = old * rng.uniform(0.5, 1.1), rng.uniform(0.95, 1.05)
                    tones.append(tuple((u + (v - u) * k) * light for u, v in zip(one, two)))
                part.loft(rings, lambda r, s, tones=tones: tuple(v * (0.74, 0.9, 1.0)[min(r, 2)] for v in tones[s]), top=n == layers - 1, smooth=False)
            under = [self._at(t, -0.12 if t == 0 else 0.0, -self.deep + (0.12 * self.pitch if t == 0 else 0), cell=self.cell * 2) for t in (upto, upto * 0.5, 0)]
            part.loft([ring for ring in under], p.UNDER, smooth=False, top=False)
        if upto < 1:
            return
        if self.circle:
            self._knot(part)
        else:
            self._ridge(part)

    def _ridge(self, part):
        """A thick saddle of straw on the ridge, held by crossed sticks."""
        long = self.x - (self.y - self.tip) * self.end
        count = max(4, 2 * round(long / 0.45))
        rings = []
        for i in range(count + 1):
            x = self.cx - long - 0.2 + (2 * long + 0.4) * i / count
            w = (0.5 if i % 2 else 0.4) * (0.62 if i in (0, count) else 1.0)
            top = self.high + self.pitch * self.tip
            low = top - self.pitch * w
            rings.append([(x, self.cy + y, z) for y, z in ((-w, low - 0.1), (w, low - 0.1), (w, low + 0.1), (0.15, top + 0.04), (0, top + 0.12), (-0.15, top + 0.04), (-w, low + 0.1))])
        part.loft(rings, lambda *_: part.pick(p.STRAW, 0.03), smooth=False, bottom=True)
        # A long pole on each side, and crossed sticks, press the saddle down.
        top, pairs = self.high + self.pitch * self.tip, max(2, round(long * 2 / 0.85))
        for side in (-1, 1):
            part.rod((self.cx - long - 0.12, self.cy + side * 0.3, top - 0.2), (self.cx + long + 0.12, self.cy + side * 0.3, top - 0.2), 0.032, p.WOOD, sides=5)
            for i in range(pairs):
                x = self.cx - long + 2 * long * (i + 0.5) / pairs
                for lean in (-1, 1):
                    lift = 0.02 if lean > 0 else 0.0
                    part.beam((x - lean * 0.2, self.cy + side * 0.43, top - 0.4 + lift), (x + lean * 0.2, self.cy + side * 0.17, top + 0.09 + lift), 0.036, 0.036, p.WOOD)

    def _knot(self, part):
        """The leaves meet in a knot, and a pot upside down keeps the rain out."""
        z = self.high
        part.lathe(self.cx, self.cy, z - 0.2, [(0.2, 0), (0.37, 0.1), (0.2, 0.22), (0.18, 0.32)], p.STRAW, sides=9, smooth=False)
        part.lathe(self.cx, self.cy, z + 0.08, [(0.27, 0), (0.24, 0.05), (0.29, 0.2), (0.2, 0.34), (0.08, 0.4)], p.CLAY[1], sides=9, bottom=True)

    def frame(self, part, every=2, battens=3, color=None):
        """The poles under the leaves. They end at the ridge."""
        drop = -self.deep - 0.06 * math.sqrt(1 + self.pitch**2)
        cell = self.cell * 1.3
        low, high = self._at(0.03, 0, drop, cell), self._at(1.0, -0.02, drop, cell)
        for i in range(0, len(low), every):
            part.rod(low[i], high[i], 0.045, color or p.WOOD, sides=5)
        for n in range(battens):
            part.bar(self._at((n + 0.6) / battens * 0.85, 0.0, drop + 0.07, cell), (0.05, 0.045), p.PALE_WOOD, closed=True, up=(0, 0, 1))
        if not self.circle:
            long = self.x - (self.y - self.tip) * self.end
            part.rod((self.cx - long - 0.1, self.cy, self.high + drop), (self.cx + long + 0.1, self.cy, self.high + drop), 0.07, p.WOOD, sides=6)
