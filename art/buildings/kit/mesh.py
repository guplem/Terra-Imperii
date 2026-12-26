"""A list of colored faces that grows piece by piece. All the other modules draw into a `Part`.

Axes: x to the right, y to the back, z up. The front of a building looks to -y, which is +Z in Godot.
"""

import itertools
import math
import random
from contextlib import contextmanager

from mathutils import Matrix, Vector

from .bar import is_flat, rings_along

# What a floor is made of. The file keeps it in the alpha of the color, and `Buildings/floors.gdshaderinc` draws it.
PLAIN, EARTH, STONE, OPEN = 1.0, 0.75, 0.5, 0.25


class Face:
    __slots__ = ("points", "normals", "colors", "inside", "solid", "loose", "made")

    def __init__(self, points, normals, colors, inside, solid, loose, made=PLAIN):
        self.points, self.normals, self.colors, self.inside = points, normals, colors, inside
        self.solid, self.loose = solid, loose  # the piece of the face, and whether `settle` can move it
        self.made = made  # EARTH or STONE gives a floor the texture of its material


def flat_normal(points):
    """Newell's method: it also works for a polygon with many corners."""
    n = Vector((0, 0, 0))
    for a, b in zip(points, points[1:] + points[:1]):
        n += Vector(((a.y - b.y) * (a.z + b.z), (a.z - b.z) * (a.x + b.x), (a.x - b.x) * (a.y + b.y)))
    return n.normalized() if n.length > 1e-12 else Vector((0, 0, 0))


class Part:
    numbers = itertools.count()  # all parts share it, so each piece has its own number

    def __init__(self, rng, inside=False, site=False):
        self.rng = rng
        self.faces = []
        self.frame = Matrix.Identity(4)
        self.inside = inside
        self.site = site  # a step of the building site, which has no floor of its own yet
        self.made = PLAIN
        self.yards, self.tone = [], None  # the points of each yard: the game draws the trodden earth there
        self.piece = None  # the number of the piece that is drawn now
        self.windows = []  # the middle, the direction to the outside, the width and the height of each
        self.fires = []  # the middle of the flames of each fire, and whether it burns in a room
        self.lamps = []  # the foot of the flame of each lamp, and the direction away from its wall
        self.flame = None  # the part for the flames of the fires in this part

    @property
    def triangles(self):
        return sum(len(face.points) - 2 for face in self.faces)

    # --- where to draw ---------------------------------------------------------------------------

    @contextmanager
    def placed(self, x=0.0, y=0.0, z=0.0, turn=0.0, tilt=0.0, roll=0.0, scale=1.0):
        """Moves everything drawn inside the block. Angles are in degrees: turn is around z."""
        before = self.frame
        move = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z")
        move = move @ Matrix.Rotation(math.radians(tilt), 4, "X") @ Matrix.Rotation(math.radians(roll), 4, "Y")
        self.frame = before @ move @ Matrix.Scale(scale, 4)
        yield self
        self.frame = before

    def along(self, a, b, z=0.0):
        """The frame of a wall from a to b: x goes along it, -y looks out of the building."""
        return self.placed(a[0], a[1], z, turn=math.degrees(math.atan2(b[1] - a[1], b[0] - a[0])))

    @contextmanager
    def burning(self, x, y, z):
        """Draws flames into the part that the game hides while the fire is out. x, y, z is the middle of the light."""
        self.fires.append((self.frame @ Vector((x, y, z)), self.inside))
        with self.glowing() as fire:
            yield fire

    @contextmanager
    def glowing(self):
        """Draws coal or hot iron: it is a part of a fire, but it needs no light of its own."""
        fire = self.flame or self
        before, fire.frame = fire.frame, self.frame
        yield fire
        fire.frame = before

    def light(self, x, y, z, way=(0, 0, 1)):
        """The foot of the small flame of a lamp. The game draws it in the evening.

        `way` looks away from the wall behind the lamp, so that nobody sees the flame through this wall.
        """
        self.lamps.append((self.frame @ Vector((x, y, z)), (self.frame.to_3x3() @ Vector(way)).normalized()))

    @contextmanager
    def indoors(self):
        """Faces of a room. Their baked shadow ignores the roof, because the game hides it."""
        before, self.inside = self.inside, True
        yield self
        self.inside = before

    @contextmanager
    def floor_of(self, made):
        """The faces of the block are a floor of EARTH or STONE, and the game gives it a texture."""
        before, self.made = self.made, made
        yield self
        self.made = before

    @contextmanager
    def solid(self):
        """All faces of the block are one piece. `settle` can move its sides away from other pieces."""
        before = self.piece
        if before is None:
            self.piece = next(Part.numbers)
        yield self
        self.piece = before

    @contextmanager
    def seeded(self, seed):
        """Fixed chances inside the block, so that two parts can draw exactly the same thing."""
        before, self.rng = self.rng, random.Random(seed)
        yield self
        self.rng = before

    # --- color -----------------------------------------------------------------------------------

    def pick(self, color, amount=0.05):
        """One color of a list, or the color itself, with a small painted difference."""
        if isinstance(color, list):
            color = self.rng.choice(color)
        light = 1 + self.rng.uniform(-amount, amount)
        warm = self.rng.uniform(-amount, amount) * 0.35
        return tuple(min(1, max(0, c * light + w)) for c, w in zip(color, (warm, 0, -warm)))

    # --- the ground ------------------------------------------------------------------------------

    def yard(self, points, tone=None):
        """The outline of an open yard. Only a yard of another material than earth has a `tone`, such as bare rock."""
        self.yards.append([self.frame @ Vector(p) for p in points])
        self.tone = tone or self.tone

    # --- faces -----------------------------------------------------------------------------------

    def face(self, points, color, normals=None, corner_colors=None):
        points = [self.frame @ Vector(p) for p in points]
        flat = flat_normal(points)
        if flat.length == 0:
            return
        if normals is None:
            normals = [flat] * len(points)
        else:
            turn = self.frame.to_3x3()
            normals = [(turn @ n).normalized() for n in normals]
        piece = next(Part.numbers) if self.piece is None else self.piece
        self.faces.append(Face(points, normals, corner_colors or [color] * len(points), self.inside, piece, self.piece is not None, self.made))

    def loft(self, rings, color, smooth=True, bottom=False, top=True, closed=True, vary=0.03, crease=None, loop=False, ribs=False):
        """Skin over rings with the same number of points. A ring turns left, seen from its top.

        `loop` joins the last ring to the first one. With `ribs`, the light is smooth only from ring to ring.
        """
        rings = [[Vector(p) for p in ring] for ring in rings]
        count = len(rings[0])
        sides = count if closed else count - 1
        quads = {}
        for r in range(len(rings) - (not loop)):
            above = rings[(r + 1) % len(rings)]
            for s in range(sides):
                e = (s + 1) % count
                quads[r, s] = [rings[r][s], rings[r][e], above[e], above[s]]
        flats = {key: flat_normal(quad) for key, quad in quads.items()}

        def normal(r, s, own):
            total = Vector((0, 0, 0))
            if loop:
                r %= len(rings)
            for dr in ((r - 1) % len(rings) if loop else r - 1, r):
                if crease and r in crease and dr != own[0]:
                    continue
                for ds in (own[1],) if ribs else (s - 1, s):
                    total += flats.get((dr, ds % count if closed else ds), Vector((0, 0, 0)))
            return total if total.length > 1e-6 else flats[own]

        with self.solid():
            self._skin(rings, quads, normal if smooth else None, color, vary, top and not loop, bottom and not loop)

    def _skin(self, rings, quads, normal, color, vary, top, bottom):
        for (r, s), quad in quads.items():
            e = (s + 1) % len(rings[0])
            shade = color(r, s) if callable(color) else self.pick(color, vary)
            corners = [(r, s), (r, e), (r + 1, e), (r + 1, s)]
            normals = [normal(i, j, (r, s)) for i, j in corners] if normal else None
            keep = [i for i in range(4) if (quad[i] - quad[i - 1]).length > 1e-5]
            if len(keep) < 3:
                continue
            self.face([quad[i] for i in keep], shade, normals and [normals[i] for i in keep])
        end = color(len(rings) - 1, 0) if callable(color) else self.pick(color, vary)
        if top:
            self.face(rings[-1], end)
        if bottom:
            self.face(rings[0][::-1], color(0, 0) if callable(color) else end)

    # --- solids ----------------------------------------------------------------------------------

    def box(self, x, y, z, sx, sy, sz, color, bevel=0.03, bottom=False, jitter=0.0, taper=1.0):
        """A block that stands on z, centered on x and y. `bevel` cuts the top and the upright edges."""
        shade = self.pick(color)
        hx, hy = sx / 2, sy / 2

        def ring(height, inset, scale=1.0):
            w, d, b = hx * scale - inset, hy * scale - inset, bevel * 0.9
            if bevel == 0 or bevel < 0.025:
                return [(-w, -d, height), (w, -d, height), (w, d, height), (-w, d, height)]
            return [
                (-w + b, -d, height), (w - b, -d, height), (w, -d + b, height), (w, d - b, height),
                (w - b, d, height), (-w + b, d, height), (-w, d - b, height), (-w, -d + b, height),
            ]  # fmt: skip

        bevel = min(bevel, hx * 0.45, hy * 0.45, sz * 0.45)
        rings = [ring(0, 0)]
        if bevel > 0:
            rings += [ring(sz - bevel, 0, taper), ring(sz, bevel, taper)]
        else:
            rings += [ring(sz, 0, taper)]
        r = self.rng
        moved = [
            [(x + p[0] + r.uniform(-jitter, jitter), y + p[1] + r.uniform(-jitter, jitter), z + p[2]) for p in one]
            for one in rings
        ]
        self.loft(moved, lambda *_: shade, smooth=False, bottom=bottom)

    def beam(self, a, b, w, h, color, bevel=0.0, ends=True, up=(0, 0, 1)):
        """A straight piece of wood from a to b. w is its width, h its height."""
        a, b = Vector(a), Vector(b)
        way = (b - a).normalized()
        side = way.cross(Vector(up))
        side = side.normalized() if side.length > 1e-4 else Vector((1, 0, 0))
        top = side.cross(way)
        w, h = w / 2, h / 2
        if bevel:
            c = min(bevel, w * 0.6, h * 0.6)
            shape = [(-w + c, -h), (w - c, -h), (w, -h + c), (w, h - c), (w - c, h), (-w + c, h), (-w, h - c), (-w, -h + c)]
        else:
            shape = [(-w, -h), (w, -h), (w, h), (-w, h)]
        shade = self.pick(color)
        rings = [[end + side * s + top * t for s, t in shape] for end in (b, a)]
        self.loft(rings, lambda *_: shade, smooth=False, bottom=ends, top=ends)

    def bar(self, points, size, color, sides=6, closed=False, up=None, ends=True):
        """One bent piece along a path: a rope, a hoop, a branch, a rim. `rings_along` explains the sizes and `up`.

        Use it for each thing that has no joint in the real world. A chain of `rod` or `beam` shows cracks.
        """
        rings, corners = rings_along(points, size, sides, closed, up)
        shade = color if callable(color) else self.pick(color)
        paint = shade if callable(color) else lambda *_: shade
        self.loft(rings, paint, top=ends, bottom=ends, crease=corners, loop=closed, ribs=is_flat(size))

    def lathe(self, x, y, z, profile, color, sides=10, smooth=True, bottom=False, top=True, wobble=0.0, crease=None, spin=0.0):
        """A round shape from a list of (radius, height)."""
        r = self.rng
        rings = []
        for radius, height in profile:
            ring = []
            for i in range(sides):
                angle = spin + math.tau * i / sides
                size = radius * (1 + r.uniform(-wobble, wobble))
                ring.append((x + math.cos(angle) * size, y + math.sin(angle) * size, z + height))
            rings.append(ring)
        self.loft(rings, color, smooth=smooth, bottom=bottom, top=top, vary=0.02, crease=crease)

    def rod(self, a, b, radius, color, sides=6, end_color=None, radius_b=None):
        """A round pole or a log from a to b."""
        a, b = Vector(a), Vector(b)
        way = (b - a).normalized()
        side = way.cross(Vector((0, 0, 1)) if abs(way.z) < 0.9 else Vector((1, 0, 0))).normalized()
        other = way.cross(side)
        rings = []
        for end, size in ((a, radius), (b, radius_b or radius)):
            turn = [math.tau * i / sides for i in range(sides)]
            rings.append([end + (side * math.cos(t) + other * math.sin(t)) * size for t in turn])
        shade = self.pick(color)
        self.loft(rings, lambda *_: shade, top=False)
        cap = self.pick(end_color or color)
        self.face(rings[1], cap)
        self.face(rings[0][::-1], cap)

    def lump(self, x, y, z, size, color, sides=7, rough=0.18, smooth=False, vary=0.05, small=False):
        """A rock, a bush or a pile: a ball with an uneven skin. size is (sx, sy, sz)."""
        r = self.rng
        rings = []
        shape = ((0.0, 0.86), (0.5, 0.95), (1.0, 0.34)) if small else ((0.0, 0.86), (0.38, 1.0), (0.75, 0.72), (1.0, 0.26))
        for height, radius in shape:
            spin = r.uniform(0, 0.5)
            ring = []
            for i in range(sides):
                angle = spin + math.tau * i / sides
                out = radius * (1 + r.uniform(-rough, rough)) / 2
                up = height * (1 + r.uniform(-rough, rough) * 0.5)
                ring.append((x + math.cos(angle) * out * size[0], y + math.sin(angle) * out * size[1], z + up * size[2]))
            rings.append(ring)
        self.loft(rings, color, smooth=smooth, vary=vary)

    def sheet(self, grid, color, thick=0.025):
        """Cloth: a grid of points, seen from both sides. color can be a function of (row, column)."""
        rows = [[Vector(p) for p in row] for row in grid]
        for side in (1, -1):
            lift = Vector((0, 0, thick / 2 * side))
            for r in range(len(rows) - 1):
                for c in range(len(rows[0]) - 1):
                    quad = [rows[r][c], rows[r][c + 1], rows[r + 1][c + 1], rows[r + 1][c]]
                    shade = color(r, c) if callable(color) else self.pick(color, 0.02)
                    if side < 0:
                        shade = tuple(v * 0.86 for v in shade)
                    self.face([p + lift for p in quad][::side], shade)
