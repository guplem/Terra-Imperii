"""The body of an animal with four legs, from its `Measures`: trunk, neck, head, legs and hooves.

The numbers are those of the doe in `measures.py`. A `Coat` gives the colors.
"""

import numpy as np

from kit.mesh import SKIN, Skin
from kit.shade import bake

from .shell import even_skin, reduced
from .parts import HEAD_WAY, hoof
from .surface import Body, Tube, melt, smooth, unit

# From the rump to the breast: y, z, half width, over the axis, under it.
TRUNK = [
    (0.539, 0.850, 0.040, 0.058, 0.090),
    (0.499, 0.842, 0.084, 0.130, 0.140),
    (0.394, 0.832, 0.108, 0.178, 0.165),
    (0.254, 0.828, 0.110, 0.166, 0.172),
    (0.090, 0.805, 0.136, 0.160, 0.232),
    (-0.070, 0.785, 0.147, 0.180, 0.275),
    (-0.204, 0.775, 0.137, 0.218, 0.283),
    (-0.349, 0.785, 0.098, 0.222, 0.240),
    (-0.449, 0.775, 0.072, 0.140, 0.155),
    (-0.509, 0.760, 0.040, 0.060, 0.070),
]
# y and z from the bone `Neck`, half width, to the back, to the throat.
NECK = [
    (0.090, 0.010, 0.112, 0.125, 0.170),
    (-0.030, 0.085, 0.090, 0.112, 0.145),
    (-0.145, 0.240, 0.067, 0.078, 0.100),
    (-0.232, 0.382, 0.057, 0.062, 0.076),
    (-0.262, 0.425, 0.048, 0.030, 0.058),
]
# Along the head, from the back of the skull to the nose, as shares of its length: place, half width, over, under.
HEAD = [
    (-0.12, 0.080, 0.050, 0.080),
    (0.00, 0.176, 0.155, 0.180),
    (0.16, 0.210, 0.190, 0.242),
    (0.32, 0.205, 0.184, 0.244),
    (0.47, 0.172, 0.152, 0.204),
    (0.63, 0.144, 0.126, 0.163),
    (0.79, 0.134, 0.114, 0.145),
    (0.92, 0.137, 0.112, 0.137),
    (1.00, 0.102, 0.078, 0.098),
]
HEAD_LONG = 0.338
# x, y, z, half width, to the front, to the back.
FRONT = [
    (0.074, -0.294, 0.680, 0.050, 0.085, 0.085),
    (0.085, -0.232, 0.575, 0.043, 0.062, 0.062),
    (0.086, -0.240, 0.450, 0.032, 0.040, 0.040),
    (0.080, -0.249, 0.330, 0.028, 0.034, 0.030),
    (0.078, -0.249, 0.265, 0.020, 0.024, 0.024),
    (0.077, -0.248, 0.170, 0.0175, 0.021, 0.022),
    (0.076, -0.248, 0.090, 0.0225, 0.025, 0.029),
    (0.076, -0.264, 0.050, 0.0185, 0.022, 0.022),
    (0.076, -0.276, 0.030, 0.0215, 0.027, 0.026),
]
HIND = [
    (0.080, 0.354, 0.700, 0.060, 0.150, 0.130),
    (0.098, 0.294, 0.590, 0.052, 0.112, 0.125),
    (0.096, 0.342, 0.480, 0.035, 0.066, 0.062),
    (0.086, 0.404, 0.408, 0.0245, 0.037, 0.040),
    (0.080, 0.440, 0.360, 0.0255, 0.032, 0.044),
    (0.079, 0.438, 0.290, 0.0195, 0.026, 0.028),
    (0.079, 0.426, 0.180, 0.0175, 0.022, 0.023),
    (0.078, 0.416, 0.090, 0.0225, 0.026, 0.030),
    (0.078, 0.398, 0.050, 0.0185, 0.022, 0.022),
    (0.078, 0.386, 0.030, 0.0215, 0.027, 0.026),
]
SHOULDER = [
    (0.034, -0.315, 0.930, 0.040, 0.055, 0.075),
    (0.070, -0.392, 0.750, 0.062, 0.088, 0.112),
    (0.077, -0.280, 0.605, 0.046, 0.076, 0.082),
]
THIGH = [
    (0.058, 0.375, 0.880, 0.066, 0.125, 0.100),
    (0.086, 0.345, 0.740, 0.088, 0.172, 0.150),
    (0.097, 0.296, 0.605, 0.062, 0.118, 0.126),
]
AHEAD = (0, -1, 0)
# The rings of a leg at each level. Each joint keeps a ring on both sides, so that it bends softly.
LEG_ROWS = {
    "F": ([1.35, 1.65, 2, 2.6, 3, 3.4, 4, 5, 5.6, 6, 6.4, 7, 8], [1.15, 2, 3, 4, 5.6, 6, 7, 8], [1.3, 3, 6, 8], [1.2, 3, 8]),
    "H": ([1.6, 2, 2.5, 3, 3.6, 4, 4.4, 5, 6, 6.6, 7, 7.4, 8, 9], [1.3, 2.4, 3, 4, 5, 6.6, 7, 8, 9], [1.6, 2.6, 4, 7, 9], [1.5, 4, 9]),
}
CHAINS = {"F": ("FShoulder", "FUpper", "FLower", "FCannon", "FToe"), "H": ("HUpper", "HLower", "HCannon", "HToe")}
# The rows of the tables `FRONT` and `HIND` where the leg bends, and how far each bend reaches.
JOINTS = {"F": ((0.95, 0.75), (3.0, 0.45), (6.0, 0.45)), "H": ((1.25, 0.95), (4.0, 0.55), (7.0, 0.45))}


class Beast:
    """Makes one level of one animal. `paint(p, normal, beast)` gives the color of the coat at some points."""

    def __init__(self, measures, paint, level, foot=None):
        """`foot(beast, leg)` draws a foot. Without it, the animal has two toes of horn."""
        self.m, self.paint, self.level, self.foot = measures, paint, level, foot or hoof
        self.tall = measures.height
        self.bones = measures.bones()
        self.rest = {name: at for name, (_, at) in self.bones.items()}
        self.skin = Skin(level)
        self.colors = {}
        self._tubes()

    def form(self, name):
        """A table of this file, or the one that the animal has in its place."""
        return self.m.forms.get(name, globals()[name])

    # --- the clay --------------------------------------------------------------------------------

    def _tubes(self):
        m, h = self.m, self.tall
        self.body = Body(0.055 * h)
        self.trunk = self.body.add(Tube([
            (m.place((0, y, z)), w * m.width * h, up * h * self._high, low * h * self._high * m.depth) for y, z, w, up, low in self.form("TRUNK")
        ], cap=0.3))  # fmt: skip
        base, n, t = self.rest["Neck"], m.neck * h, m.neck_thick * h
        hair = [m.throat * h * v for v in (0.5, 1.0, 1.0, 0.55, 0.0)]
        self.neck = self.body.add(Tube([
            (base + (0, y * n, z * n), w * t, up * t, low * t + more) for (y, z, w, up, low), more in zip(self.form("NECK"), hair)
        ], up=(0, 1, 0.6)))  # fmt: skip
        long = HEAD_LONG * m.head * h
        self.nose = self.rest["Head"] + HEAD_WAY * long
        self.head = self.body.add(Tube([
            (self.rest["Head"] + HEAD_WAY * s * long, w * long, up * long, low * long * (m.muzzle if s > 0.5 else 1)) for s, w, up, low in self.form("HEAD")
        ]), 0.03 * h)  # fmt: skip
        self.head_long = long
        self.legs, self.muscles = {}, []
        for end, rows, muscle in (("F", self.form("FRONT"), self.form("SHOULDER")), ("H", self.form("HIND"), self.form("THIGH"))):
            for side, sign in (("L", 1), ("R", -1)):
                big = m.haunch if end == "H" else 1.0
                self.muscles.append(self.body.add(self._limb(muscle, sign, [big] * len(muscle)), 0.034 * h))
                self.legs[end + side] = self.body.add(self._limb(rows, sign, [big] + [m.bone] * (len(rows) - 1)), 0.035 * h)

    @property
    def _high(self):
        """The trunk is lower when the legs are longer."""
        return (1 - 0.57 * self.m.legs) / 0.43

    def _limb(self, rows, sign, thick):
        """`thick` changes the size of each row."""
        return Tube([
            (self.m.place((x * sign, y, z)), *(v * t * self.tall for v in sizes)) for (x, y, z, *sizes), t in zip(rows, thick)
        ], up=AHEAD, cap=0.6, across=(0, 0, -1))  # fmt: skip

    # --- the bones of a point --------------------------------------------------------------------

    def _chain(self, points, names, end, soft):
        """The bones of a chain, from the nearest place on it."""
        line = np.array([self.rest[name] for name in names] + [end])
        way = line[1:] - line[:-1]
        t = np.clip(((points[:, None] - line[:-1]) * way).sum(2) / (way * way).sum(1), 0, 1)
        best = np.argmin(np.linalg.norm(points[:, None] - line[:-1] - t[..., None] * way, axis=2), axis=1)
        long = np.linalg.norm(way, axis=1)
        start = np.concatenate(((0,), np.cumsum(long)))
        gone = start[best] + t[np.arange(len(points)), best] * long[best]
        after = [np.ones(len(points))] + [smooth(s - k, s + k, gone) for s, k in zip(start[1:-1], np.broadcast_to(soft, len(names) - 1))]
        after.append(np.zeros(len(points)))
        return {name: after[i] * (1 - after[i + 1]) if i + 1 < len(names) else after[i] for i, name in enumerate(names)}

    def _leg_bones(self, points, leg):
        """The bones of a leg, from the row of its table that is next to a point. So they change softly downward, also
        behind the knee, where three bones are near.
        """
        row = self.legs[leg].near(points)[0] / Tube.STEPS
        after = [smooth(at - soft, at + soft, row) for at, soft in JOINTS[leg[0]]]
        if leg[0] == "H":
            # Behind the knee the nearest row jumps, so there the height tells the bone.
            after[0] = smooth(*(self.m.place((0, 0, z))[2] for z in self.m.knee), points[:, 2])
        names = [name + leg[1] for name in CHAINS[leg[0]]]
        if leg[0] == "F":
            joint = self.rest["FUpper" + leg[1]][2]
            after.insert(0, smooth(joint + 0.09 * self.tall, joint - 0.05 * self.tall, points[:, 2]))
        steps = [np.ones(len(points)), *after, np.zeros(len(points))]
        result = {}
        for i, name in enumerate(names):
            share = steps[i + 1] if i + 1 < len(names) else 0
            result[name] = steps[i] - np.minimum(share, steps[i])
        return result

    def weights(self, points, head=False):
        """The bones of some points. Where a leg leaves the trunk, both pull, and more of the leg farther out."""
        points = np.asarray(points, float)
        h = self.tall
        if head:
            t = smooth(-0.10, 0.10, ((points - self.rest["Head"]) @ HEAD_WAY) / self.head_long)
            total = {"Head": t, "NeckTop": 1 - t}
        else:
            total = self._chain(points, ("Hips", "Loin", "Spine", "Chest", "Neck", "NeckTop", "Head"), self.nose, np.array((0.08, 0.08, 0.08, 0.16, 0.13, 0.05)) * h)
            if self.m.chin:
                from_poll = points - self.rest["Head"]
                along = from_poll @ HEAD_WAY / self.head_long
                near = np.linalg.norm(from_poll - HEAD_WAY * np.clip(along, 0, 1)[:, None] * self.head_long, axis=1) / self.head_long
                share = smooth(-0.08, 0.14, along) * smooth(0.66, 0.46, near)
                total = {name: w * (1 - share) + (share if name == "Head" else 0) for name, w in total.items()}
                # The breast stays with the chest when the neck goes down.
                breast = smooth(self.rest["Neck"][2] - 0.02 * h, self.rest["Neck"][2] - 0.20 * h, points[:, 2])
                for name in ("Neck", "NeckTop"):
                    total["Chest"] = total["Chest"] + total[name] * breast
                    total[name] = total[name] * (1 - breast)
            inner = melt(self.trunk.distance(points), self.neck.distance(points), 0.05 * h)
            for number, leg in enumerate(self.legs):
                # The skin on the middle line belongs to no side.
                same = smooth(0.004 * h, self.m.apart * h if leg[0] == "F" else 0.035 * h, points[:, 0] * (1 if leg[1] == "L" else -1))
                skin = np.minimum(self.legs[leg].distance(points), self.muscles[number].distance(points))
                share = smooth((0.030 if leg[0] == "F" else 0.045) * h, 0.0, skin) * smooth(-0.045 * h, 0.022 * h, inner) * same
                total = {name: w * (1 - share) for name, w in total.items()}
                for name, w in self._leg_bones(points, leg).items():
                    total[name] = w * share
        return [{name: float(w[i]) for name, w in total.items()} for i in range(len(points))]

    def seam(self, points):
        """1 on the line where a thigh or a shoulder leaves the trunk, and 0 away from it."""
        inner = melt(self.trunk.distance(points), self.neck.distance(points), 0.05 * self.tall)
        muscle = np.min([tube.distance(points) for tube in self.muscles], axis=0)
        near = smooth(0.030 * self.tall, 0.0, np.abs(inner - muscle))
        return near * smooth(0.030 * self.tall, 0.010 * self.tall, np.maximum(inner, muscle))

    # --- the mesh --------------------------------------------------------------------------------

    def loft(self, tube, rows, sides, head=False, start=0.0, far=1.35, ends=(False, False), buried=False):
        first = len(self.skin.points)
        rings = [self.body.skin(tube, row, sides, start, far) for row in rows]
        if buried:
            # The open end goes on inside the shell, so nobody sees its edge.
            middle = np.mean(rings[0], axis=0)
            rings.insert(0, [middle + (p - middle) * 0.6 for p in rings[0]])
        flat = np.array([p for ring in rings for p in ring])
        known = {tuple(p): w for p, w in zip(flat, self.weights(flat, head))}
        own = lambda p, _=None: known[tuple(p)]  # noqa: E731
        self.skin.loft(rings, own, SKIN, start=ends[0], end=ends[1], flip=self._turned(rings))
        self._finish(first)

    @staticmethod
    def _turned(rings):
        """True when the ring goes the other way around the axis, so that the faces look out."""
        # A ring in the middle tells it, because the ones at the ends can lie inside the body.
        i = len(rings) // 2
        a, b = np.array(rings[i - 1]), np.array(rings[i])
        out = np.cross(np.roll(a, -1, axis=0) - a, b.mean(0) - a.mean(0))
        return float((out * (a - a.mean(0))).sum()) < 0

    def _shell(self, triangles):
        """`triangles` is for the levels of far.

        The trunk, the neck and the upper legs in one piece. The rings of the head and the lower legs begin in it."""
        h, m, poll = self.tall, self.m, self.rest["Head"]
        cut = {"F": m.place((0, 0, m.cut[0]))[2], "H": m.place((0, 0, m.cut[1]))[2]}
        joints = np.array([self.rest[name + "L"] for name in ("FLower", "HLower")] + [self.rest[n] for n in ("Neck", "NeckTop", "Head")])

        def keep(p):
            leg = np.where(p[:, 1] < 0.05 * h, cut["F"], cut["H"])
            return (p[:, 2] > leg) & (((p - poll) @ HEAD_WAY < 0.36 * self.head_long) | (self.head.distance(p) > 0.004 * h))

        def dense(p):
            near = np.abs(p) * (1, 0, 0) + p * (0, 1, 1)
            bends = smooth(0.20 * h, 0.05 * h, np.linalg.norm(near[:, None] - joints, axis=2).min(1)) * 0.6
            # The light place around the tail needs a clear edge.
            return np.maximum(bends, smooth(0.24 * h, 0.12 * h, np.linalg.norm(p - self.rest["Tail4"], axis=1)) * 0.8)

        low, high = m.place((-0.36, -1.15, 0.36)), m.place((0.36, 0.72, 1.0)) + (0, 0, 0.62 * m.neck * h)
        if self.level < 2:
            points, faces = even_skin(self.body, low, high, h / (20, 12)[self.level] / m.grain, keep)
        else:
            points, faces = reduced(self.body, *even_skin(self.body, low, high, h / 40, keep), triangles, dense)
        first = len(self.skin.points)
        for point, bones in zip(points, self.weights(points)):
            self.skin._add(point, bones, np.array((0, 0, 1.0)))
        for face in faces:
            self.skin._face([first + i for i in face], SKIN, (1.0, 1.0, 1.0))
        self._finish(first)

    def _finish(self, first):
        """Takes the light and the color from the whole body, so that no edge shows between two parts."""
        points = np.array(self.skin.points[first:])
        normals = self.body.normal(points)
        colors = self.paint(points, normals, self)
        for i, (normal, color) in enumerate(zip(normals, colors)):
            self.skin.normals[first + i] = normal
            self.colors[first + i] = color

    def make(self):
        choose = self.skin.by_level
        self._shell(choose(0, 0, *self.m.far))
        heads = choose([0, 0.4, 1, 1.5, 2, 2.5, 3, 3.5, 4, 4.5, 5, 5.5, 6, 6.5, 7, 7.4, 7.75, 8], [0, 1, 2, 3, 4, 5.5, 7, 8], [0, 1.5, 3, 5, 8], [0, 2, 8])
        self.loft(self.head, heads, choose(16, 8, 6, 4), head=True, far=1.25, ends=(True, True))
        for leg, tube in self.legs.items():
            fine, *others = LEG_ROWS[leg[0]]
            rows = choose(fine, *others)
            self.loft(tube, rows, choose(9, 6, 4, 3), far=1.35, buried=True)
            self.foot(self, leg)
        return self

    def done(self):
        """Bakes the soft shadow and mixes it with the colors of the coat."""
        bake(self.skin)
        for i, color in self.colors.items():
            self.skin.light[i] = tuple(a * b for a, b in zip(self.skin.light[i], color))
        return self.skin
