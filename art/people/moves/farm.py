"""The work on a field and at a well."""

import numpy as np

from kit.clip import make
from kit.keys import Tracks, wave
from kit.pose import Pose
from kit.turns import euler, times, turned, unit

from .work import both_hands, feet


def hoe():
    """The hoe goes up, falls into the earth and pulls it back."""
    k = Tracks(
        2.0, True,
        point=[(0.0, (-0.06, -0.50, 0.74)), (0.12, (-0.06, -0.49, 0.74)), (0.60, (-0.08, -0.33, 0.83)), (1.12, (-0.09, -0.47, 1.26)), (1.32, (-0.09, -0.45, 1.33)), (1.55, (-0.06, -0.50, 0.74), "hit")],
        axis=[(0.0, (0.03, -0.66, -0.74)), (0.12, (0.03, -0.66, -0.74)), (0.60, (0.03, -0.50, -0.82)), (1.12, (0.02, -0.95, 0.42)), (1.32, (0.02, -0.85, 0.62)), (1.55, (0.03, -0.66, -0.74), "hit")],
        right=[(0.0, 0.0), (0.6, 0.02), (1.2, 0.03), (1.5, 0.0)],
        bend=[(0.0, 31), (0.12, 31), (0.60, 20), (1.2, 5), (1.32, 4), (1.55, 32, "hit")],
        pitch=[(0.0, 10), (0.60, 4), (1.3, 0), (1.55, 11)],
        twist=[(0.0, 4), (0.6, -10), (1.3, -14), (1.55, 5)],
        y=[(0.0, -0.02), (0.12, -0.02), (0.60, 0.07), (1.3, 0.05), (1.55, -0.02)],
        drop=[(0.0, 0.09), (0.60, 0.06), (1.3, 0.015), (1.55, 0.095)],
        look=[(0.0, 34), (0.6, 36), (1.3, 18)],
        heel=[(0.0, 22), (0.6, 0), (1.3, 0), (1.55, 24)],
    )  # fmt: skip

    def pose_at(t):
        pose = Pose()
        pose.body(face=0, **k.at(t, "y", "drop", "pitch", "bend", "twist", "look"))
        feet(pose, (0.13, -0.17, 10), (-0.15, 0.13, -26), heel_right=k.heel(t))
        axis = unit(k.axis(t))
        # The blade looks down and to the person.
        both_hands(pose, k.point(t), axis, np.cross((1, 0, 0), axis), k.right(t), -0.30, elbows=((-0.9, 0.4, -0.5), (0.7, 0.5, -0.7)))
        return pose

    return make("Hoe", 2.0, pose_at, start=1.55, strikes=True)


def _basket_at_hip(pose):
    """The left arm holds a basket against the hip."""
    chest = pose["Chest"]
    base = pose.on("Hips", (0.235, -0.105, 0.895))
    turn = times(euler(yaw=0), pose["Hips"])
    pose.load = (base, turn)
    rim = base + turned(turn, (0.115, -0.125, 0.085))
    pose.touch("L", rim, turned(chest, (-0.55, -0.60, -0.15)), turned(chest, (-0.65, 0.6, 0.1)), elbow=turned(chest, (0.9, 0.75, -0.5)), curl=42)


def sow():
    """The hand takes seed from the basket and throws it in a wide half circle."""
    k = Tracks(
        2.2, True,
        hand=[(0.0, (0.155, -0.245, 1.10)), (0.18, (0.165, -0.225, 1.045)), (0.32, (0.160, -0.235, 1.05)), (0.62, (0.06, -0.42, 1.20)), (0.92, (-0.28, -0.50, 1.22)), (1.15, (-0.52, -0.16, 1.18)), (1.40, (-0.50, -0.02, 1.02)), (1.85, (-0.10, -0.36, 1.10))],
        twist=[(0.0, 14), (0.3, 16), (1.05, -26), (1.35, -28), (2.0, 10)],
        yaw=[(0.0, 5), (0.3, 6), (1.15, -9)],
        x=[(0.0, 0.03), (0.3, 0.035), (1.15, -0.035)],
        bend=[(0.0, 11), (0.3, 13), (1.0, 4)],
        look=[(0.0, 22), (0.25, 26), (0.95, 9), (1.4, 10)],
        face=[(0.0, 14), (0.3, 16), (1.05, -20), (1.4, -18)],
        curl=[(0.0, 30), (0.30, 85), (0.62, 80), (0.95, 5), (1.5, 15)],
        heel=[(0.0, 14), (0.3, 16), (1.0, 0), (1.5, 0)],
    )  # fmt: skip

    def pose_at(t):
        pose = Pose()
        pose.body(drop=0.02, **k.at(t, "x", "yaw", "twist", "bend", "look", "face"))
        feet(pose, (0.12, -0.13, 8), (-0.13, 0.08, -18), heel_right=k.heel(t))
        _basket_at_hip(pose)
        hand = k.hand(t)
        open_way = min(max((t - 0.6) / 0.5, 0), 1) * min(max((1.9 - t) / 0.4, 0), 1)
        palm = np.array((0.2, 0.1, -1)) * (1 - open_way) + np.array((0.5, -0.5, 0.7)) * open_way
        fingers = hand - pose.place("UpperArmR") + np.array((0.0, -0.10, -0.12 * (1 - open_way)))
        pose.touch("R", hand, fingers, palm, elbow=(-0.8, 0.5, -0.8), curl=k.curl(t))
        return pose

    return make("Sow", 2.2, pose_at, start=0.95)


def harvest():
    """The left hand holds the ears of grain, and the sickle cuts under it."""
    k = Tracks(
        2.4, True,
        left=[(0.0, (0.10, -0.40, 0.72)), (0.40, (0.05, -0.60, 0.62)), (0.62, (0.04, -0.60, 0.61)), (1.15, (0.06, -0.57, 0.63)), (1.65, (0.26, -0.33, 0.86)), (1.95, (0.27, -0.30, 0.84))],
        right=[(0.0, (-0.32, -0.42, 0.58)), (0.45, (-0.36, -0.52, 0.44)), (0.70, (-0.36, -0.53, 0.42)), (1.12, (-0.05, -0.50, 0.41)), (1.40, (-0.08, -0.44, 0.48)), (1.9, (-0.28, -0.36, 0.58))],
        way=[(0.0, (0.1, -1, 0.1)), (0.6, (-0.3, -1, 0.0)), (1.12, (0.75, -0.75, 0.05)), (1.5, (0.5, -0.9, 0.1))],
        bend=[(0.0, 46), (0.6, 62), (1.12, 61), (1.75, 34)],
        pitch=[(0.0, 16), (0.6, 26), (1.12, 26), (1.75, 11)],
        twist=[(0.0, 2), (0.65, -12), (1.12, 9), (1.7, 10)],
        drop=[(0.0, 0.13), (0.6, 0.22), (1.12, 0.22), (1.75, 0.09)],
        y=[(0.0, 0.09), (0.6, 0.13), (1.12, 0.13), (1.75, 0.05)],
        look=[(0.0, 45), (0.6, 52), (1.12, 52), (1.75, 34)],
        face=[(0.0, 0), (0.65, -6), (1.7, 12)],
        grab=[(0.0, 25), (0.40, 25), (0.62, 88), (1.75, 88), (2.05, 25)],
    )  # fmt: skip

    def pose_at(t):
        pose = Pose()
        pose.body(**k.at(t, "y", "drop", "pitch", "bend", "twist", "look", "face"))
        feet(pose, (0.15, -0.17, 12), (-0.16, 0.10, -24), heel_right=12)
        pose.hold("L", k.left(t), (-0.25, -0.15, 1), reach=(-0.45, -1, -0.15), elbow=(0.9, 0.3, 0.3), curl=k.grab(t))
        # The handle stands up in the hand and the blade lies flat over the ground.
        way = unit(k.way(t))
        side = unit(np.cross(way, (0, 0, 1)))
        axis = unit(np.array((0, 0, 0.25)) - side * 1.0)
        pose.tool_at(k.right(t), axis, way)
        pose.hold("R", k.right(t), axis, reach=way, elbow=(-0.9, 0.3, 0.2))
        return pose

    return make("Harvest", 2.4, pose_at, start=1.12)


def gather():
    """The right hand picks something low, two times, and lays it into the load at the left hip."""
    k = Tracks(
        2.8, True,
        hand=[(0.0, (0.02, -0.60, 0.35)), (0.18, (0.02, -0.59, 0.37)), (0.42, (-0.06, -0.57, 0.47)), (0.66, (-0.12, -0.58, 0.35)), (0.84, (-0.12, -0.57, 0.37)), (1.30, (0.02, -0.46, 0.86)), (1.62, (0.150, -0.255, 1.10)), (1.82, (0.155, -0.235, 1.06)), (2.10, (0.05, -0.40, 0.98)), (2.45, (0.02, -0.60, 0.50))],
        bend=[(0.0, 58), (0.84, 56), (1.62, 14), (1.85, 13), (2.45, 48)],
        pitch=[(0.0, 24), (0.84, 23), (1.62, 3), (1.85, 3), (2.45, 18)],
        twist=[(0.0, 10), (0.66, 4), (1.62, 15), (2.3, 9)],
        drop=[(0.0, 0.30), (0.84, 0.29), (1.62, 0.03), (1.85, 0.03), (2.45, 0.20)],
        y=[(0.0, 0.13), (0.84, 0.13), (1.62, 0.02), (2.45, 0.10)],
        look=[(0.0, 48), (0.84, 48), (1.62, 26), (2.45, 42)],
        face=[(0.0, 0), (0.66, -5), (1.62, 14), (2.3, 2)],
        curl=[(0.0, 70), (0.36, 82), (0.56, 40), (0.70, 82), (1.62, 80), (1.82, 15), (2.3, 15), (2.65, 25)],
        heel=[(0.0, 24), (0.84, 24), (1.62, 4), (2.45, 18)],
    )  # fmt: skip

    def pose_at(t):
        pose = Pose()
        pose.body(**k.at(t, "y", "drop", "pitch", "bend", "twist", "look", "face"))
        feet(pose, (0.15, -0.18, 10), (-0.15, 0.14, -22), heel_right=k.heel(t))
        _basket_at_hip(pose)
        hand = k.hand(t)
        fingers = hand - pose.place("UpperArmR") + np.array((0.05, -0.12, -0.10))
        pose.touch("R", hand, fingers, (0.45, 0.35, -0.8), elbow=(-0.8, 0.5, -0.3), curl=k.curl(t))
        return pose

    return make("Gather", 2.8, pose_at, start=1.62)


def draw_water():
    """Hand over hand on the rope of a well. One hand holds while the other one goes to take."""
    half = 0.95
    low, high = 0.88, 1.32
    k = Tracks(2 * half, True, z=[(0.0, high), (half * 1.05, low), (half * 1.12, low), (half * 1.88, high)], out=[(0.0, 0.0), (half * 1.10, 0.0), (half * 1.5, 1.0), (half * 1.92, 0.0)])

    def pose_at(t):
        beat = wave(t, 2 * half)
        work = 0.5 + 0.5 * wave(t, half, 1, 0.1)
        pose = Pose()
        pose.body(y=0.02 + 0.03 * work, drop=0.045 + 0.02 * work, bend=17 - 6 * work, twist=8 * wave(t, 2 * half, 1, 0.25), side=2.5 * beat, look=30, face=0)
        feet(pose, (0.17, -0.10, 14), (-0.17, 0.02, -14))
        pose.tool_at((0, -0.40, 1.02), (0, 0, 1), (0, -1, 0))
        for side, sign, shift in (("R", -1, 0.0), ("L", 1, half)):
            out = k.out(t + shift)
            point = np.array((0.085 * sign * out, -0.40 + 0.06 * out, k.z(t + shift)))
            pose.hold(side, point, (0, 0, 1), reach=(-0.45 * sign, -1, 0), elbow=(0.9 * sign, 0.3, -0.7), curl=95 - 60 * out)
        return pose

    return make("DrawWater", 2 * half, pose_at)


def grind():
    """A person pushes the beam of a mill with the whole body, step after step, and pulls it back."""
    k = Tracks(2.0, True, push=[(0.0, 1.0), (0.18, 1.0), (0.95, 0.0), (1.10, 0.0)])

    def pose_at(t):
        push = k.push(t)
        pose = Pose()
        pose.body(y=0.09 - 0.20 * push, drop=0.05 + 0.07 * push, pitch=5 + 12 * push, bend=4 + 14 * push, look=12 + 6 * push, twist=3 * wave(t, 2.0))
        feet(pose, (0.13, -0.20, 8), (-0.14, 0.26, -18), heel_right=14 + 20 * push)
        beam = np.array((0, -0.42 - 0.22 * push, 1.03))
        for side, sign in (("L", 1), ("R", -1)):
            pose.hold(side, beam + (0.20 * sign, 0, 0), (-sign, 0, 0), reach=(0, -1, 0.25), elbow=(0.8 * sign, 0.3, -0.7))
        return pose

    return make("Grind", 2.0, pose_at)


def clips():
    return [grind(), hoe(), sow(), harvest(), gather(), draw_water()]
