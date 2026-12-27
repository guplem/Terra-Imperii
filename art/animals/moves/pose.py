"""One pose of an animal with four legs, with the tools to set it: bend the back, lower the neck and put down a foot.

The turn of a bone is the difference with the rest pose, in the world, as for the people. A turn around x (`pitch`) moves
the front down, and a leg that hangs goes to the back.
"""

import math

import numpy as np

from kit.turns import NONE, around, euler, times, toward, turned, unit

LEGS = ("FL", "FR", "HL", "HR")
# How each joint shares the fold of a leg. In the front, the elbow brings the lower leg to the front. In the back, the
# knee and the hock always fold together.
SHARES = {"F": (-1.0, 0.0), "H": (1.0, -1.02)}
LEAST, MOST = -42.0, 125.0  # degrees


def pitch(degrees):
    half = math.radians(degrees) / 2
    return np.array((math.cos(half), math.sin(half), 0.0, 0.0))


class Skeleton:
    """The bones of one animal, from its `Measures`."""

    def __init__(self, measures):
        bones = measures.bones()
        self.m, self.tall = measures, measures.height
        self.names = list(bones)
        self.index = {name: i for i, name in enumerate(self.names)}
        self.parent = [self.index[p] if p else -1 for p, _ in bones.values()]
        self.rest = {name: at for name, (_, at) in bones.items()}
        self.offset = [at - (bones[p][1] if p else 0) for p, at in bones.values()]
        # The point of each foot that stands on the ground: a little before the toe bone.
        self.tips = {leg: self.rest[f"{leg[0]}Toe{leg[1]}"] * (1, 1, 0) + (0, -0.045 * self.tall, 0) for leg in LEGS}


class Pose:
    def __init__(self, skeleton):
        self.s = skeleton
        self.turn = np.tile(NONE, (len(skeleton.names), 1))
        self.root = skeleton.rest["Hips"].copy()
        self.wanted = {}  # the height that each foot should have
        self.missed = {}  # for each leg, the metres between the foot and the place that it could not reach

    def __getitem__(self, name):
        return self.turn[self.s.index[name]]

    def __setitem__(self, name, value):
        self.turn[self.s.index[name]] = value

    def place(self, name):
        i = self.s.index[name]
        parent = self.s.parent[i]
        return self.root if parent < 0 else self.place(self.s.names[parent]) + turned(self.turn[parent], self.s.offset[i])

    def on(self, bone, rest_point):
        """Where a point of the rest pose goes when it is fixed to a bone."""
        return self.place(bone) + turned(self[bone], np.asarray(rest_point) - self.s.rest[bone])

    def body(self, x=0.0, y=0.0, z=0.0, pitch=0.0, yaw=0.0, roll=0.0, bend=0.0, side=0.0, twist=0.0):
        """The trunk. The lengths are shares of the height of the animal. `z` moves the middle of the back up. `bend`
        makes the back round (the front and the back come down), `side` turns the front to the left, and `twist` rolls it.
        """
        tall = self.s.tall
        self["Hips"] = euler(pitch - bend * 0.5, yaw, roll)
        self["Loin"] = times(self["Hips"], euler(bend * 0.33, side * 0.33, twist * 0.33))
        self["Spine"] = times(self["Loin"], euler(bend * 0.33, side * 0.33, twist * 0.33))
        self["Chest"] = times(self["Spine"], euler(bend * 0.34, side * 0.34, twist * 0.34))
        self.root = np.zeros(3)
        middle = (self.s.rest["Hips"] + self.s.rest["Chest"]) / 2
        now = (self.place("Hips") + self.place("Chest")) / 2
        self.root = middle - now + np.array((x, y, z)) * tall
        for name in ("Tail", "Tail2", "Tail3", "Tail4"):
            self[name] = self["Hips"]
        for leg in LEGS:
            self[self._bone(leg, 0)] = self["Chest"] if leg[0] == "F" else self["Hips"]
        self.neck()

    def neck(self, low=0.0, top=0.0, head=0.0, side=0.0, look=0.0, lean=0.0):
        """Degrees from the rest pose, in the world and not from the chest: `low` and `top` lower the two parts of the
        neck, and `head` the nose. `side` turns the neck to the left, `look` also the head, and `lean` tilts the head.
        """
        self["Neck"] = times(around((0, 0, 1), side * 0.45), pitch(low))
        self["NeckTop"] = times(around((0, 0, 1), side), pitch(top))
        self["Head"] = times(around((0, 0, 1), side + look), times(pitch(head), around((0, 1, 0), lean)))
        self["Jaw"] = self["Head"]
        for ear in ("EarL", "EarR"):
            self[ear] = self["Head"]

    def chew(self, open_=0.0, side=0.0):
        self["Jaw"] = times(self["Head"], euler(open_, side, 0))

    def ear(self, side, turn=0.0, back=0.0):
        """`turn` moves the hollow of an ear to the side and to the back, and `back` lays the ear on the neck."""
        sign = 1 if side == "L" else -1
        self["Ear" + side] = times(self["Head"], times(around((0, 0, 1), turn * sign), pitch(-back)))

    def tail(self, lift=0.0, side=0.0, curl=0.0):
        """Lifts the tail away from the body. Each of its bones goes on from the one before."""
        turn = self["Hips"]
        for i, name in enumerate(("Tail", "Tail2", "Tail3", "Tail4")):
            turn = times(turn, euler(lift if i == 0 else curl, side * (0.4 + 0.2 * i), 0))
            self[name] = turn

    # --- legs ------------------------------------------------------------------------------------

    def _bone(self, leg, i):
        names = ("FShoulder", "FUpper", "FLower", "FCannon", "FToe") if leg[0] == "F" else ("Hips", "HUpper", "HLower", "HCannon", "HToe")
        return names[i] if names[i] == "Hips" else names[i] + leg[1]

    def foot(self, leg, x=0.0, y=0.0, z=0.0, heel=0.0, fold=0.0, slide=0.30, out=0.0, yaw=0.0, sole=None):
        """Puts the point of a foot at a place: metres from where it stands in the rest pose. `heel` lifts the heel
        around that point. `fold` bends the wrist of a front leg in degrees. `slide` is the part of the swing that the
        shoulder blade makes. `out` turns the knee away from the body. `sole` is the
        turn of the long bone over the toe in degrees, for an animal that stands on its whole back foot.
        """
        tip = self.s.tips[leg] + (x, y, z)
        self.wanted[leg] = z
        toe_turn = times(around((0, 0, 1), yaw), pitch(heel))
        toe = tip + turned(toe_turn, self.s.rest[self._bone(leg, 4)] - self.s.tips[leg])
        if sole is None:
            self.leg(leg, toe, toe_turn, fold, slide, out)
        else:
            self.plant(leg, toe, toe_turn, times(around((0, 0, 1), yaw), pitch(sole)), out)

    def plant(self, leg, toe, toe_turn, cannon_turn, out=0.0):
        """The long bone over the toe has a turn of its own, and the thigh and the shin bring the hock to it."""
        upper, lower, cannon, end = (self._bone(leg, i) for i in range(1, 5))
        offsets = [self.s.offset[self.s.index[name]] for name in (lower, cannon, end)]
        start, hock = self.place(upper), toe - turned(cannon_turn, offsets[2])
        want = float(np.linalg.norm(hock - start))
        way = lambda f: offsets[0] + turned(pitch(f), offsets[1])  # noqa: E731
        low, high = -100.0, (96.0 if self.s.m.pet else 60.0)
        for _ in range(26):
            middle = (low + high) / 2
            low, high = (middle, high) if np.linalg.norm(way(middle)) > want else (low, middle)
        heading = around((0, 0, 1), self.yaw(self["Hips"]))
        aim = times(toward(turned(heading, way(high)), hock - start), heading)
        aim = times(around(unit(hock - start), out if leg[1] == "L" else -out), aim)
        self[upper], self[lower], self[cannon], self[end] = aim, times(aim, pitch(high)), cannon_turn, toe_turn
        # When the leg is too short, the whole foot hangs from it.
        self.missed[leg] = float(np.linalg.norm(self.place(end) - toe))

    def leg(self, leg, toe, toe_turn, fold=0.0, slide=0.30, out=0.0):
        """Brings the lower end of the cannon bone (the long bone over the toe) to a place."""
        toe = np.asarray(toe, float)
        blade, upper, lower, cannon, end = (self._bone(leg, i) for i in range(5))
        base = self["Chest"] if leg[0] == "F" else self["Hips"]
        if leg[0] == "F":
            top = self.place(blade)
            rest = turned(base, self.s.rest[end] - self.s.rest[blade])
            swing = np.degrees(np.arctan2((toe - top)[1], -(toe - top)[2]) - np.arctan2(rest[1], -rest[2]))
            self[blade] = times(pitch(np.clip(swing * slide, -16, 16)), base)
        start = self.place(upper)
        want = float(np.linalg.norm(toe - start))
        shares = SHARES[leg[0]]

        def chain(f):
            """The turns of the three bones before the aim, and the way from the first joint to the last one."""
            a = pitch(shares[0] * f)
            b = times(a, pitch(fold + shares[1] * f))
            offsets = [self.s.offset[self.s.index[name]] for name in (lower, cannon, end)]
            return (NONE, a, b), offsets[0] + turned(a, offsets[1]) + turned(b, offsets[2])

        low, high = LEAST, MOST
        for _ in range(30):
            middle = (low + high) / 2
            if np.linalg.norm(chain(middle)[1]) > want:
                low = middle
            else:
                high = middle
        turns, way = chain((low + high) / 2)
        heading = around((0, 0, 1), self.yaw(base))
        aim = times(toward(turned(heading, way), toe - start), heading)
        aim = times(around(unit(toe - start), out if leg[1] == "L" else -out), aim)
        for name, turn in zip((upper, lower, cannon), turns):
            self[name] = times(aim, turn)
        self[end] = toe_turn
        self.missed[leg] = abs(float(np.linalg.norm(way)) - want)

    @staticmethod
    def yaw(turn):
        ahead = turned(turn, (0, -1.0, 0))
        return float(np.degrees(np.arctan2(ahead[0], -ahead[1])))

    def stand(self):
        for leg in LEGS:
            self.foot(leg)
        return self
