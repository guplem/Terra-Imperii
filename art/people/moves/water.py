"""Swim and stay up in deep water. The surface is at `SURFACE` in each pose, so the game puts the feet that far below the water."""

from dataclasses import dataclass

import numpy as np

from kit.clip import make
from kit.keys import Tracks, wave
from kit.pose import Pose
from kit.skeleton import REST
from kit.turns import around, euler, times, turned

SURFACE = 0.60  # metres. `Swimmers.cs` in the game has the same number
UP = np.array((0, 0, 1.0))


@dataclass(frozen=True)
class Stroke:
    """How one kind of person swims. The head stays over the water, as in the old pictures of Egypt and Rome."""

    seconds: float  # of one stroke
    ground: float  # the metres of one stroke
    wide: float  # how far the hands go out
    long: float  # how far they go to the front
    lift: float  # degrees: the chest comes up with the pull
    kick: float  # how far the feet go out
    apart: float = 0  # 0: both arms together. 0.5: one after the other, as a child paddles
    deep: float = 0  # metres: the body lies lower


# The speed of the rules is 0.57 metres in a second for a normal adult.
STROKES = {
    "Man": Stroke(seconds=2.1, ground=1.20, wide=0.50, long=0.50, lift=9, kick=0.36),
    "Woman": Stroke(seconds=2.0, ground=1.12, wide=0.43, long=0.50, lift=6, kick=0.30),
    "Child": Stroke(seconds=1.3, ground=0.80, wide=0.20, long=0.40, lift=3, kick=0.16, apart=0.5),
    "Old": Stroke(seconds=2.6, ground=1.30, wide=0.44, long=0.43, lift=4, kick=0.26, deep=0.03),
}


def tool_on_back(pose):
    """The hands swim, so a tool lies across the back. Its head is at the hip, and a long handle goes past the head of the person."""
    chest = pose["Chest"]
    pose.tool_at(pose.on("Chest", (0, 0.18, 1.17)), turned(chest, (-0.75, 0.05, -1)), turned(chest, (-1, 0, 0.75)))


def swim(row):
    s = row.seconds
    # From 0 to 1: the hands go to the front, out to the side, and in under the chin.
    arms = Tracks(
        s, True,
        front=[(0.0, 1.0), (0.10 * s, 1.0), (0.42 * s, 0.30), (0.58 * s, 0.24), (0.84 * s, 1.0)],
        out=[(0.0, 0.10), (0.10 * s, 0.16), (0.36 * s, 1.0), (0.58 * s, 0.10), (0.84 * s, 0.02)],
        down=[(0.0, 0.05), (0.30 * s, 0.17), (0.48 * s, 0.24), (0.60 * s, 0.15), (0.84 * s, 0.05)],
    )  # fmt: skip
    legs = Tracks(
        s, True,
        bent=[(0.0, 0.0), (0.38 * s, 0.05), (0.66 * s, 1.0), (0.86 * s, 0.10)],
        out=[(0.0, 0.0), (0.48 * s, 0.10), (0.70 * s, 0.75), (0.80 * s, 1.0), (0.95 * s, 0.05)],
    )  # fmt: skip

    def pose_at(t):
        pull = max(0.0, np.sin(2 * np.pi * (t / s - 0.12))) if not row.apart else 0.4
        pose = Pose()
        hips = SURFACE - 0.15 - row.deep - 0.02 * pull
        roll = 7 * wave(t, s) if row.apart else 0
        pose.body(y=0.30, drop=REST[0][2] - hips, pitch=78, bend=-14 - row.lift * pull, side=roll, look=4 - 4 * pull, face=0)
        for side, sign, late in (("L", 1, 0.0), ("R", -1, row.apart)):
            now = (t + late * s) % s
            shoulder = pose.place("UpperArm" + side)
            front, out, down = arms.front(now), arms.out(now), arms.down(now)
            hand = np.array(((0.07 + row.wide * out) * sign, shoulder[1] - row.long * front - 0.04, SURFACE - 0.03 - down))
            fingers = np.array((-0.45 * sign * (1 - front) + 0.35 * sign * out, -1, -0.25 * (1 - front)))
            palm = np.array((0.55 * sign * out, 0.5 * out, -1))
            pose.touch(side, hand, fingers, palm, elbow=(0.9 * sign, 0.35, 0.25 - 0.9 * front), curl=10)

            bent, wide = legs.bent(now), legs.out(now)
            hip = pose.place("Thigh" + side)
            ankle = np.array((hip[0] + row.kick * wide * sign * 0.8, hip[1] + 0.76 - 0.40 * bent, SURFACE - 0.24 - row.deep - 0.05 * bent))
            foot = times(around(UP, 35 * wide * sign), euler(150 - 45 * wide))
            pose.leg(side, ankle, (0.8 * sign * (0.2 + wide), -0.5, -1), foot)
        tool_on_back(pose)
        return pose

    return make("Swim", s, pose_at, stride=row.ground)


def tread():
    """Upright in the water, with the shoulders at the surface. The hands go to and fro, and the legs pedal."""
    seconds = 2.4

    def pose_at(t):
        pose = Pose()
        rise = 0.012 * wave(t, seconds, 2)
        pose.body(drop=REST[0][2] - (SURFACE - 0.50 + rise), pitch=6, bend=6, look=-3 + 2 * wave(t, seconds), face=5 * wave(t, seconds, 1, 0.2))
        for side, sign, late in (("L", 1, 0.0), ("R", -1, 0.5)):
            sweep = wave(t, seconds)
            shoulder = pose.place("UpperArm" + side)
            hand = np.array(((0.40 + 0.13 * sweep) * sign, shoulder[1] - 0.30 + 0.05 * sweep, SURFACE - 0.10))
            pose.touch(side, hand, (0.5 * sign, -1, 0), (0.35 * sign * sweep, 0, -1), elbow=(0.8 * sign, 0.5, -0.6), curl=12)
            hip = pose.place("Thigh" + side)
            turn = 2 * np.pi * (t / seconds + late)
            ankle = hip + np.array((0.07 * sign, 0.05 - 0.13 * np.sin(turn), -0.56 + 0.10 * np.cos(turn)))
            pose.leg(side, ankle, (0.3 * sign, -1, 0.1), euler(38))
        tool_on_back(pose)
        return pose

    return make("Tread", seconds, pose_at)


def clips():
    return [*(swim(row).of(who) for who, row in STROKES.items()), tread()]
