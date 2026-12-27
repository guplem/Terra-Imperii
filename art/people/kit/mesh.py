"""Colored faces with bones. The bodies, the clothes and the hair draw into a `Skin`.

Each face has a slot: the game gives the color of the skin, the hair and the clothes to each person. `FIXED` faces keep
their own color. A face can also belong to an option, such as a beard, that only some people have.
"""

import math

import numpy as np

FIXED, SKIN, HAIR, CLOTH, TRIM = range(5)
EYE = 0.25  # as FIXED, but the game closes it for a moment when a person blinks
IRIS = 0.40  # as EYE, and the game moves it to the side where the person looks
WHITE = (1.0, 1.0, 1.0)


def rgb(code):
    return tuple(int(code[i : i + 2], 16) / 255 for i in (0, 2, 4))


def smooth(a, b, v):
    t = min(max((v - a) / (b - a), 0.0), 1.0)
    return t * t * (3 - 2 * t)


def ellipse(sides, rx, ry, cx=0.0, cy=0.0, z=0.0, power=2.0, start=0.0):
    """A ring around the z axis. It starts at the front and goes to the left hand."""
    points = []
    for i in range(sides):
        angle = start + math.tau * i / sides
        s, c = math.sin(angle), math.cos(angle)
        x = math.copysign(abs(s) ** (2 / power), s) * rx
        y = -math.copysign(abs(c) ** (2 / power), c) * ry
        points.append((cx + x, cy + y, z))
    return points


class Skin:
    """`level` is the detail: 0 is for near, and 3 is for a person of some pixels."""

    def __init__(self, level):
        self.level = level
        self.points, self.weights, self.normals, self.tones = [], [], [], []
        self.faces = []  # (indexes, slot, color, option)
        self.option = 0

    @property
    def triangles(self):
        return sum(len(face[0]) - 2 for face in self.faces)

    def by_level(self, *choices):
        return choices[min(self.level, len(choices) - 1)]

    def only(self, bit):
        """The next faces belong to an option. 0 is for everybody."""
        self.option = 0 if bit is None else bit + 1
        return self

    def rows(self, rows):
        """Keeps the rows that this detail needs. The last value of a row is the last level that uses it."""
        return [row[:-1] for row in rows if row[-1] >= self.level]

    def loft(self, rings, weigh, slot, color=WHITE, closed=True, start=False, end=False, crease=(), flat=False, flip=False, loop=False, ribs=False, tones=None):
        """Skin over rings of points. `weigh(point, row)` gives the bones. `color` and `slot` can be functions of (row, side).

        `loop` joins the last ring to the first one. With `ribs`, the light is smooth only from ring to ring.
        `tones` darkens single points, for the bottom of a fold. Then a narrow face turns the light as much as a broad one.
        """
        rings = [[np.asarray(p, float) for p in ring] for ring in rings]
        count = len(rings[0])
        sides = count if closed else count - 1
        quads = {}
        for r in range(len(rings) - (not loop)):
            above = (r + 1) % len(rings)
            for s in range(sides):
                e = (s + 1) % count
                corners = [(r, s), (r, e), (above, e), (above, s)]
                quads[r, s] = corners[::-1] if flip else corners
        normals = {key: self._normal([rings[r][s] for r, s in quad]) for key, quad in quads.items()}
        if tones:
            normals = {key: normal / max(np.linalg.norm(normal), 1e-12) for key, normal in normals.items()}
        known = {}

        def vertex(r, s, face):
            band = face[0] if (r in crease or flat) else -1
            key = (r, s, band, face if flat else face[1] if ribs else None)
            if key not in known:
                total = np.zeros(3)
                for near_r in ((r - 1) % len(rings) if loop else r - 1, r):
                    for near_s in (face[1],) if ribs else (s - 1, s):
                        near = (near_r, near_s % count if closed else near_s)
                        if near in normals and (band < 0 or near_r == band) and (not flat or near == face):
                            total += normals[near]
                known[key] = self._add(rings[r][s], weigh(rings[r][s], r), total, tones[r][s] if tones else 1.0)
            return known[key]

        for face, quad in quads.items():
            shade = color(*face) if callable(color) else color
            self._face([vertex(r, s, face) for r, s in quad], slot(*face) if callable(slot) else slot, shade)
        for wanted, r, turned in ((start, 0, True), (end, len(rings) - 1, False)):
            if wanted:
                ring = rings[r][::-1] if turned != flip else rings[r]
                shade = color(min(r, len(rings) - 2), 0) if callable(color) else color
                self.patch(ring, lambda p, r=r: weigh(p, r), slot(min(r, len(rings) - 2), 0) if callable(slot) else slot, shade)

    def patch(self, points, weigh, slot, color=WHITE):
        """One flat face with its own corners."""
        points = [np.asarray(p, float) for p in points]
        normal = self._normal(points)
        self._face([self._add(p, weigh(p), normal) for p in points], slot, color)

    def ball(self, center, size, weigh, slot, color=WHITE, sides=6, rows=3, turn=None):
        """An egg. `turn` is a function that moves each point around the center."""
        rings = []
        for r in range(rows + 1):
            angle = math.pi * (r + 0.35) / (rows + 0.7)
            ring = ellipse(sides, math.sin(angle), math.sin(angle), z=-math.cos(angle))
            ring = [np.array(p) * size for p in ring]
            rings.append([np.asarray(center) + (turn(p) if turn else p) for p in ring])
        self.loft(rings, lambda p, _: weigh(p), slot, color, start=True, end=True)

    def weld(self, first):
        """Points at the same place get the same normal, from the point `first` on. So the light shows no edge between
        two pieces of skin. The point before `first` that lies at the same place takes part too.
        """
        same = {}
        for i, p in enumerate(self.points):
            same.setdefault(tuple(np.round(p, 5)), []).append(i)
        for group in same.values():
            if len(group) > 1 and group[-1] >= first:
                total = sum(self.normals[i] for i in group)
                size = np.linalg.norm(total)
                for i in group if size > 1e-6 else ():
                    self.normals[i] = total / size

    # --- inside ----------------------------------------------------------------------------------

    @staticmethod
    def _normal(points):
        total = np.zeros(3)
        for a, b in zip(points, points[1:] + points[:1]):
            total += np.cross(a, b)
        return total

    def _add(self, point, weights, normal, tone=1.0):
        weights = {bone: w for bone, w in weights.items() if w > 0.004}
        best = sorted(weights.items(), key=lambda item: -item[1])[: 4 - min(self.level, 2)]
        total = sum(w for _, w in best)
        size = np.linalg.norm(normal)
        self.points.append(point)
        self.tones.append(tone)
        self.weights.append({bone: w / total for bone, w in best})
        self.normals.append(normal / size if size > 1e-12 else np.array((0, 0, 1.0)))
        return len(self.points) - 1

    def _face(self, corners, slot, color):
        kept = []
        for i in corners:
            if all(np.linalg.norm(self.points[i] - self.points[j]) > 1e-5 for j in kept):
                kept.append(i)
        if len(kept) >= 3:
            self.faces.append((kept, slot, color, self.option))
