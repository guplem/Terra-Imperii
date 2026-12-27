"""A throw at an animal: the arm goes back, a step to the front, and the spear leaves the hand."""

import numpy as np

from kit.clip import make
from kit.keys import Tracks
from kit.pose import Pose

SECONDS = 1.7
LEAVES = 1.2  # the rules read the same time: `HuntRules.ThrowTicks`


def throw():
    k = Tracks(
        SECONDS, False,
        hand=[(0.0, (-0.27, -0.12, 0.93)), (0.38, (-0.33, -0.05, 1.42)), (0.72, (-0.36, 0.34, 1.50)), (0.96, (-0.36, 0.38, 1.52)), (1.10, (-0.27, -0.08, 1.68)), (LEAVES, (-0.17, -0.50, 1.62)), (1.38, (0.02, -0.56, 1.14)), (SECONDS, (-0.18, -0.26, 0.92))],
        axis=[(0.0, (0.02, -0.35, 0.94)), (0.38, (0.03, -0.96, 0.28)), (0.72, (0.05, -0.97, 0.20)), (0.96, (0.05, -0.97, 0.22)), (LEAVES, (0.02, -0.99, 0.08)), (SECONDS, (0.02, -0.80, 0.10))],
        elbow=[(0.0, (-0.6, 0.8, -0.3)), (0.38, (-0.9, 0.4, -0.5)), (0.96, (-0.9, 0.5, -0.1)), (1.12, (-0.9, -0.3, 0.1)), (LEAVES, (-0.8, 0.1, -0.5)), (SECONDS, (-0.7, 0.7, -0.3))],
        left=[(0.0, (0.27, -0.10, 0.90)), (0.55, (0.20, -0.50, 1.34)), (0.96, (0.16, -0.56, 1.42)), (LEAVES, (0.32, -0.12, 1.12)), (SECONDS, (0.28, -0.12, 0.92))],
        twist=[(0.0, 0), (0.72, -34), (0.96, -38), (LEAVES, 16, "hit"), (1.38, 24), (SECONDS, 6)],
        yaw=[(0.0, 0), (0.72, -20), (0.96, -20), (LEAVES, 8), (SECONDS, 3)],
        bend=[(0.0, 2), (0.72, -6), (0.96, -8), (LEAVES, 14, "hit"), (1.38, 22), (SECONDS, 6)],
        y=[(0.0, 0.0), (0.72, 0.09), (0.96, 0.08), (LEAVES, -0.10), (1.38, -0.12), (SECONDS, -0.04)],
        drop=[(0.0, 0.01), (0.72, 0.045), (0.96, 0.05), (LEAVES, 0.045), (1.38, 0.05), (SECONDS, 0.02)],
        look=[(0.0, 4), (0.96, 0), (1.38, 8), (SECONDS, 4)],
        step=[(0.0, -0.05), (0.40, -0.10), (0.88, -0.30), (SECONDS, -0.30)],
        up=[(0.0, 0.0), (0.40, 0.0), (0.64, 0.05), (0.88, 0.0), (SECONDS, 0.0)],
        heel=[(0.0, 0), (0.96, 4), (LEAVES, 34), (1.38, 40), (SECONDS, 22)],
        grab=[(0.0, 95), (LEAVES - 0.02, 95), (LEAVES + 0.06, 20), (SECONDS, 30)],
    )  # fmt: skip

    def pose_at(t):
        pose = Pose()
        pose.body(face=0, **k.at(t, "y", "drop", "yaw", "bend", "twist", "look"))
        pose.foot("L", 0.11, k.step(t), yaw=6, z=k.up(t))
        pose.foot("R", -0.13, 0.16, yaw=-34, heel=k.heel(t))
        axis = np.asarray(k.axis(t), float)
        pose.tool_at(k.hand(t), axis, (0.2, 0.0, -1.0))
        pose.hold("R", k.hand(t), axis, elbow=k.elbow(t), curl=k.grab(t))
        way = np.asarray(k.left(t)) - pose.place("UpperArmL")
        pose.touch("L", k.left(t), way, (-0.5, 0.2, -0.8), elbow=(0.8, 0.5, -0.5), curl=22)
        return pose

    return make("Throw", SECONDS, pose_at, loop=False)


def clips():
    return [throw()]
