"""Walls that hands made from mud and straw: thick, round and a little uneven, on a foot that the rain made dark."""

import math

from mathutils import Vector

from . import palette as p


def outline(wide, deep, count, power=0.62):
    """Points on a soft rectangle, all at the same distance from each other. They turn left and begin at the middle of the front."""
    fine = []
    for i in range(720):
        a = math.tau * i / 720 - math.pi / 2
        ca, sa = math.cos(a), math.sin(a)
        fine.append(Vector((math.copysign(abs(ca) ** power, ca) * wide, math.copysign(abs(sa) ** power, sa) * deep)))
    ways = [(b - a).length for a, b in zip(fine, fine[1:] + fine[:1])]
    step, result, left = sum(ways) / count, [], 0.0
    for a, b, size in zip(fine, fine[1:] + fine[:1], ways):
        while left < size and len(result) < count:
            result.append(a.lerp(b, left / size))
            left += step
        left -= size
    return result


def _mix(a, b, t):
    return tuple(u + (v - u) * t for u, v in zip(a, b))


class Wall:
    """A closed wall. A hole is (first side, last side, from height, to height, "gate" or "window")."""

    def __init__(self, part, wide, deep, height, thick=0.27, count=30, holes=(), power=0.62, gate=1.1):
        self.part, self.height, self.thick, self.count, self.holes = part, height, thick, count, holes
        self.line = outline(wide, deep, count, power)
        # The two points beside the middle of the front are the sides of the door.
        if gate:
            self.line.insert(1, Vector((gate / 2, self.line[0].y)))
            self.line[0] = Vector((-gate / 2, self.line[0].y))
            self.count = count = count + 1
            self.line = [q for i, q in enumerate(self.line) if i < 2 or (q - self.line[0]).length > 0.2 and (q - self.line[1]).length > 0.2]
            self.count = count = len(self.line)
        r = part.rng
        self.waves = [(r.uniform(0.012, 0.03), k, r.uniform(0, 6.28), r.uniform(1.5, 3.2)) for k in (2, 3, 5, 8)]
        self.outs = []
        for i in range(count):
            way = self.line[(i + 1) % count] - self.line[i - 1]
            self.outs.append(Vector((way.y, -way.x)).normalized())
        if gate:
            self.outs[0] = self.outs[1] = Vector((0, -1))
        marks = {0.0, 0.2, 0.55, 1.1, height, *(z for hole in holes for z in hole[2:4])}
        self.levels = sorted(z for z in marks if z <= height)
        self.levels = [z for i, z in enumerate(self.levels) if i == 0 or z - self.levels[i - 1] > 0.09 or any(z in hole[2:4] for hole in holes) or z == height]

    def _bulge(self, i, z):
        """How far the skin stands out here. The foot is wide and the top is narrow."""
        wave = sum(size * math.sin(k * math.tau * i / self.count + turn + z * lean) for size, k, turn, lean in self.waves)
        foot = 0.17 * max(0.0, 1 - z / 0.5) ** 2
        return wave * min(1.0, 0.4 + z) + foot - 0.05 * z / self.height

    def at(self, i, z, more=0.0):
        """A point on the outer skin."""
        i %= self.count
        spot = self.line[i] + self.outs[i] * (self._bulge(i, z) + more)
        return Vector((spot.x, spot.y, z))

    def inner(self, i, z):
        i %= self.count
        spot = self.line[i] - self.outs[i] * self.thick
        return Vector((spot.x, spot.y, z))

    def _is_hole(self, i, z):
        return any(first <= i <= last and low < z < high for first, last, low, high, *_ in self.holes)

    def _shade(self, i, z, high):
        """Wet at the foot, dry at the top, with large soft spots."""
        base = p.MUD[1]
        spot = 0.5 + 0.5 * math.sin(i * 1.7 + z * 2.1) * math.sin(i * 0.6 - z * 1.3 + 1)
        color = _mix(base, p.MUD[2], spot * 0.7)
        color = _mix(color, p.WET, max(0.0, 1 - z / 0.45) * 0.75)
        return _mix(color, p.DRY, max(0.0, (z - high * 0.55) / (high * 0.45)) * 0.5)

    def _normal(self, i, z):
        i %= self.count
        a, b = self.at(i - 1, z), self.at(i + 1, z)
        low, top = self.at(i, max(0, z - 0.1)), self.at(i, z + 0.1)
        return (b - a).cross(top - low).normalized()

    def draw(self, share=1.0):
        """The wall up to this share of its height. A wall that is not ready has an uneven top."""
        part, r = self.part, self.part.rng
        high = self.height * share
        tops = [high + (0.0 if share == 1 else 0.22 * math.sin(i * 1.3) + r.uniform(-0.08, 0.08)) for i in range(self.count)]
        levels = [z for z in self.levels if z < high - 0.25] + [None]
        with part.solid():
            for i in range(self.count):
                j = (i + 1) % self.count
                for k in range(len(levels) - 1):
                    a, b = levels[k], levels[k + 1]
                    middle = (a + (b if b is not None else high)) / 2
                    if self._is_hole(i, middle):
                        self._edges(i, k, levels, tops)
                        continue
                    zs = (a, a, b if b is not None else tops[j], b if b is not None else tops[i])
                    points = [self.at(n, z) for n, z in zip((i, j, j, i), zs)]
                    part.face(points, p.MUD[0], [self._normal(n, z) for n, z in zip((i, j, j, i), zs)], [self._shade(n, z, self.height) for n, z in zip((i, j, j, i), zs)])
                    with part.indoors():
                        back = [self.inner(n, z) for n, z in zip((j, i, i, j), (zs[1], zs[0], zs[3], zs[2]))]
                        part.face(back, part.pick(p.INNER, 0.02))
                if not self._is_hole(i, (levels[-2] + high) / 2):
                    part.face([self.at(i, tops[i]), self.at(j, tops[j]), self.inner(j, tops[j]), self.inner(i, tops[i])], part.pick(p.TOP, 0.03))
        if share == 1:
            for first, last, low, top, kind in self.holes:
                if kind == "window":
                    a, b = self.at(first, low), self.at(last + 1, top)
                    middle = (a + b) / 2 - Vector((*self.outs[(first + last + 1) // 2], 0)) * self.thick * 0.6
                    way = self.outs[first] + self.outs[(last + 1) % self.count]
                    part.windows.append((part.frame @ middle, part.frame.to_3x3() @ Vector((way.x, way.y, 0)).normalized(), (a - b).to_2d().length, top - low))

    def _edges(self, i, k, levels, tops):
        """The sides of a hole, where a neighbor of this empty place stands."""
        part, j = self.part, (i + 1) % self.count
        a, b = levels[k], levels[k + 1]
        zi, zj = (b if b is not None else tops[i]), (b if b is not None else tops[j])
        shade = part.pick(p.MUD[2], 0.02)
        middle = (a + (b if b is not None else self.height)) / 2
        if not self._is_hole((i - 1) % self.count, middle):
            part.face([self.at(i, a), self.inner(i, a), self.inner(i, zi), self.at(i, zi)], shade)
        if not self._is_hole(j, middle):
            part.face([self.inner(j, a), self.at(j, a), self.at(j, zj), self.inner(j, zj)], shade)
        if k and not self._is_hole(i, (levels[k - 1] + a) / 2):
            part.face([self.at(i, a), self.at(j, a), self.inner(j, a), self.inner(i, a)], shade)
        if b is not None and not self._is_hole(i, b + 0.05):
            part.face([self.inner(i, b), self.inner(j, b), self.at(j, b), self.at(i, b)], shade)

    def spot(self, i, share, z, more=0.0):
        """A place between two points of the outline, and the turn of the wall there."""
        a, b = self.at(i, z, more), self.at(i + 1, z, more)
        way = b - a
        return a.lerp(b, share), math.degrees(math.atan2(way.y, way.x))

    def straw(self, count):
        """Single straws that stick in the mud."""
        part, r = self.part, self.part.rng
        for _ in range(count):
            i, z = r.randrange(self.count), r.uniform(0.25, self.height - 0.2)
            if any(first - 1 <= i <= last + 1 and low - 0.15 < z < high + 0.15 for first, last, low, high, *_ in self.holes):
                continue
            place, turn = self.spot(i, r.uniform(0.2, 0.8), z, 0.012)
            long, lean = r.uniform(0.07, 0.15), r.uniform(-0.8, 0.8)
            with part.placed(place.x, place.y, place.z, turn=turn):
                x, y = math.cos(lean) * long, math.sin(lean) * long
                part.face([(-x, 0, -y - 0.008), (x, 0, y - 0.008), (x, 0, y + 0.012), (-x, 0, -y + 0.012)], part.pick(p.NEW, 0.05))

    def bare(self, i, share, z, rows=4):
        """The mud fell off here, and the woven sticks of the wall show."""
        part, r = self.part, self.part.rng
        place, turn = self.spot(i, share, z)
        with part.placed(place.x, place.y, place.z, turn=turn):
            for row in range(rows):
                wide = (0.26, 0.44, 0.4, 0.22)[row % 4]
                part.box(r.uniform(-0.04, 0.04), 0.012, row * 0.085, wide, 0.055, 0.058, (p.TOP, p.WET)[row % 2], bevel=0.0, bottom=True)


def side_at(line, x, y):
    """The number of the side of an outline whose middle is nearest to this place."""
    spot = Vector((x, y))
    return min(range(len(line)), key=lambda i: ((line[i] + line[(i + 1) % len(line)]) / 2 - spot).length)
