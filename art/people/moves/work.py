"""The heavy work: chop, dig stone, hammer, take and put. A tool leads, and the hands stay on its handle."""

import numpy as np

from kit.clip import blend, make
from kit.keys import Tracks, wave
from kit.pose import BALL, Pose
from kit.turns import euler, turned, unit

from .daily import carry_arms


def feet(pose, left, right, heel_left=0, heel_right=0):
    """Each foot is (x, y, yaw) from its place under the body."""
    for side, (x, y, yaw), heel in (("L", left, heel_left), ("R", right, heel_right)):
        pose.foot(side, x, BALL[1] + y, yaw=yaw, heel=heel)


def both_hands(pose, point, axis, blade, right, left, elbows=(None, None)):
    """`right` and `left` are the places of the hands on the handle, from the origin of the tool."""
    axis = unit(axis)
    pose.tool_at(point, axis, blade)
    pose.hold("L", point + axis * left, axis, elbow=elbows[1])
    pose.hold("R", point + axis * right, axis, elbow=elbows[0])


def chop():
    """A cut from the right into a trunk. The axe goes up slowly, waits, and falls fast."""
    k = Tracks(
        1.9, True,
        point=[(0.0, (-0.03, -0.53, 0.94)), (0.16, (-0.03, -0.53, 0.94)), (0.42, (-0.12, -0.40, 1.00)), (0.95, (-0.36, -0.10, 1.40)), (1.22, (-0.37, -0.05, 1.46)), (1.40, (-0.30, -0.42, 1.22)), (1.50, (-0.03, -0.55, 0.93), "hit")],
        axis=[(0.0, (0.08, -1, -0.16)), (0.16, (0.08, -1, -0.14)), (0.42, (-0.30, -0.85, 0.35)), (0.95, (-0.35, 0.25, 0.90)), (1.22, (-0.30, 0.62, 0.74)), (1.40, (-0.62, -0.62, 0.50)), (1.50, (0.08, -1, -0.16), "hit")],
        blade=[(0.0, (0.80, 0, -0.60)), (0.42, (0.7, -0.4, -0.5)), (0.95, (0.25, -0.95, 0.2)), (1.22, (0.25, -0.75, 0.6)), (1.40, (0.55, -0.75, -0.2)), (1.50, (0.80, 0, -0.60))],
        right=[(0.0, -0.21), (0.20, -0.21), (0.90, 0.06), (1.22, 0.05), (1.48, -0.21)],
        twist=[(0.0, 14), (0.18, 13), (0.95, -36), (1.22, -42), (1.50, 16, "hit")],
        bend=[(0.0, 24), (0.18, 23), (0.95, 0), (1.22, -5), (1.50, 25, "hit")],
        side=[(0.0, 4), (0.95, -5), (1.22, -7), (1.50, 4)],
        yaw=[(0.0, 4), (0.18, 4), (1.05, -20), (1.22, -20), (1.50, 5)],
        x=[(0.0, 0.03), (0.18, 0.03), (1.05, -0.055), (1.22, -0.05), (1.48, 0.03)],
        y=[(0.0, -0.05), (0.18, -0.045), (1.05, 0.06), (1.22, 0.05), (1.48, -0.055)],
        drop=[(0.0, 0.085), (0.18, 0.08), (0.95, 0.03), (1.22, 0.035), (1.50, 0.095, "hit")],
        look=[(0.0, 14), (1.0, 8), (1.5, 14)],
        heel=[(0.0, 26), (0.2, 24), (0.85, 0), (1.25, 0), (1.5, 28)],
    )  # fmt: skip

    def pose_at(t):
        pose = Pose()
        pose.body(face=0, **k.at(t, "x", "y", "drop", "yaw", "bend", "twist", "side", "look"))
        # The trunk shakes the axe a little after the hit.
        shake = 0.012 * np.sin((t - 1.5) * 75) * np.exp(-(t - 1.5) * 16) if t > 1.5 else 0
        feet(pose, (0.17, -0.16, 12), (-0.17, 0.14, -32), heel_right=k.heel(t))
        both_hands(pose, k.point(t) + (0, shake, shake), k.axis(t), k.blade(t), k.right(t), -0.34, elbows=((-1, 0.4, -0.5), (0.5, -0.1, -1)))
        return pose

    return make("Chop", 1.9, pose_at, start=1.50, strikes=True)


def dig_stone():
    """A pick goes over the head and falls into the rock."""
    k = Tracks(
        2.1, True,
        point=[(0.0, (-0.02, -0.52, 0.62)), (0.22, (-0.02, -0.52, 0.63)), (0.50, (-0.04, -0.45, 0.82)), (1.05, (-0.10, -0.17, 1.62)), (1.36, (-0.08, -0.09, 1.70)), (1.54, (-0.05, -0.50, 1.42)), (1.68, (-0.02, -0.53, 0.61), "hit")],
        axis=[(0.0, (0, -0.86, -0.42)), (0.22, (0, -0.86, -0.38)), (0.50, (-0.05, -0.95, 0.10)), (1.05, (-0.08, -0.10, 1)), (1.36, (-0.05, 0.72, 0.62)), (1.54, (-0.03, -0.55, 0.80)), (1.68, (0, -0.86, -0.42), "hit")],
        right=[(0.0, -0.20), (0.25, -0.20), (0.95, 0.10), (1.36, 0.06), (1.62, -0.20)],
        bend=[(0.0, 46), (0.22, 45), (0.50, 34), (1.05, 0), (1.36, -11), (1.68, 47, "hit")],
        pitch=[(0.0, 13), (0.22, 13), (1.05, 0), (1.36, -3), (1.68, 14, "hit")],
        twist=[(0.0, 5), (1.05, -12), (1.36, -10), (1.68, 5)],
        y=[(0.0, 0.05), (0.22, 0.05), (1.05, 0.0), (1.36, 0.03), (1.68, 0.05)],
        drop=[(0.0, 0.135), (0.22, 0.13), (1.05, 0.0), (1.36, 0.01), (1.68, 0.145, "hit")],
        look=[(0.0, 34), (0.5, 28), (1.2, 6), (1.68, 34)],
        heel=[(0.0, 8), (0.3, 6), (1.05, 10), (1.36, 0), (1.68, 10)],
    )  # fmt: skip

    def pose_at(t):
        pose = Pose()
        pose.body(face=0, **k.at(t, "y", "drop", "pitch", "bend", "twist", "look"))
        feet(pose, (0.15, -0.14, 14), (-0.16, 0.12, -22), heel_right=k.heel(t))
        axis = k.axis(t)
        both_hands(pose, k.point(t), axis, np.cross((1, 0, 0), unit(axis)), k.right(t), -0.37, elbows=((-0.9, 0.2, -0.6), (0.9, 0.2, -0.6)))
        return pose

    return make("DigStone", 2.1, pose_at, start=1.68, strikes=True)


def shovel():
    """A spade goes into the earth, lifts it, and throws it to the left. The head of the spade is down."""
    k = Tracks(
        2.4, True,
        point=[(0.0, (0.02, -0.40, 0.74)), (0.30, (0.02, -0.42, 0.57), "hit"), (0.55, (0.02, -0.42, 0.57)), (1.00, (0.02, -0.36, 0.82)), (1.40, (0.12, -0.36, 0.92)), (1.70, (0.15, -0.36, 0.94)), (2.4, (0.02, -0.40, 0.74))],
        axis=[(0.0, (0.02, -0.42, -0.90)), (0.30, (0.02, -0.42, -0.90), "hit"), (0.55, (0.02, -0.62, -0.78)), (1.00, (0.10, -0.92, -0.30)), (1.40, (0.72, -0.66, -0.12)), (1.70, (0.80, -0.55, -0.16)), (2.4, (0.02, -0.42, -0.90))],
        blade=[(0.0, (0, -0.9, 0.42)), (1.00, (0, -0.3, 0.92)), (1.40, (-0.1, -0.1, 1)), (1.62, (0.65, -0.1, 0.55)), (1.80, (0.65, -0.1, 0.55)), (2.4, (0, -0.9, 0.42))],
        left=[(0.0, -0.15), (0.55, -0.19), (1.00, -0.06), (1.70, -0.03), (2.4, -0.15)],
        twist=[(0.0, 6), (0.55, 8), (1.00, 2), (1.45, 30), (1.75, 32), (2.4, 6)],
        bend=[(0.0, 26), (0.30, 36, "hit"), (0.55, 36), (1.05, 20), (1.45, 12), (2.4, 26)],
        yaw=[(0.0, 2), (0.55, 2), (1.50, 14), (1.75, 14), (2.4, 2)],
        y=[(0.0, -0.02), (0.30, -0.06), (1.05, 0.02), (1.60, 0.0), (2.4, -0.02)],
        x=[(0.0, 0.0), (0.55, 0.0), (1.50, 0.05), (1.75, 0.05), (2.4, 0.0)],
        drop=[(0.0, 0.05), (0.30, 0.11, "hit"), (0.55, 0.11), (1.10, 0.05), (1.55, 0.03), (2.4, 0.05)],
        look=[(0.0, 22), (0.6, 24), (1.45, 8), (2.4, 22)],
    )  # fmt: skip

    def pose_at(t):
        pose = Pose()
        pose.body(face=0, **k.at(t, "x", "y", "drop", "yaw", "bend", "twist", "look"))
        feet(pose, (0.15, -0.17, 10), (-0.16, 0.15, -26), heel_right=8)
        both_hands(pose, k.point(t), k.axis(t), k.blade(t), -0.40, k.left(t), elbows=((-1, 0.5, 0.1), (0.8, 0.2, -0.6)))
        return pose

    return make("Shovel", 2.4, pose_at, start=0.30, strikes=True)


def hammer():
    """A person holds the piece with the left hand and hits it with the right one."""
    k = Tracks(
        1.0, True,
        point=[(0.0, (-0.12, -0.44, 0.965)), (0.10, (-0.12, -0.43, 1.00)), (0.52, (-0.23, -0.25, 1.36)), (0.64, (-0.23, -0.22, 1.40)), (0.84, (-0.12, -0.44, 0.965), "hit")],
        axis=[(0.0, (0.12, -1, -0.02)), (0.10, (0.10, -1, 0.20)), (0.52, (0.05, -0.25, 1)), (0.64, (0.05, 0.08, 1)), (0.84, (0.12, -1, -0.02), "hit")],
        bend=[(0.0, 26), (0.55, 17), (0.84, 27, "hit")],
        twist=[(0.0, 6), (0.6, -12), (0.84, 7, "hit")],
        drop=[(0.0, 0.05), (0.6, 0.03), (0.84, 0.055)],
        look=[(0.0, 30), (0.6, 26)],
    )  # fmt: skip

    def pose_at(t):
        pose = Pose()
        pose.body(face=4, **k.at(t, "drop", "bend", "twist", "look"))
        feet(pose, (0.14, -0.12, 12), (-0.15, 0.09, -20))
        axis = unit(k.axis(t))
        pose.tool_at(k.point(t), axis, np.cross((1, 0, 0), axis))
        pose.hold("R", k.point(t), axis, elbow=(-0.8, 0.5, -0.8))
        pose.touch("L", (0.13, -0.47, 0.90), (-0.45, -0.85, -0.05), (-0.25, 0.1, -1), elbow=(0.9, 0.4, -0.7), curl=45)
        return pose

    return make("Hammer", 1.0, pose_at, start=0.84, strikes=True)


def _lifting(low):
    """From standing with the load to holding it on the ground. `low` is 0 up and 1 down."""
    pose = Pose()
    pose.body(y=0.13 * low, drop=0.38 * low + 0.01, pitch=26 * low, bend=38 * low - 3 * (1 - low), look=10 + 28 * low)
    feet(pose, (0.13, -0.05, 14), (-0.14, 0.08, -16), heel_right=26 * low)
    up = pose.copy()
    carry_arms(up)
    if low < 0.02:
        return up
    near = low**2.2  # the load comes to the body first
    base = np.array((0, -0.42, 0.02)) * near + up.load[0] * (1 - near) + np.array((0, -0.04, 0)) * np.sin(np.pi * low)
    turn = euler(0)
    pose.load = (base, blend(_flat(), up, 1 - low)["Chest"] if low < 1 else turn)
    way = pose.load[1]
    for side, sign in (("L", 1), ("R", -1)):
        hand = base + turned(way, (0.172 * sign, -0.02, 0.045 + 0.13 * near))
        pose.touch(side, hand, (-0.42 * sign, -0.55, -0.55 * low), (-0.85 * sign, 0.25, 0.45), elbow=(0.9 * sign, 0.6, -0.4), curl=45)
    return pose


def _flat():
    return Pose()


def take_and_put():
    down = Tracks(1.3, False, low=[(0.0, 0.0), (0.52, 1.0), (0.68, 1.0), (1.3, 0.0)])
    free = Tracks(1.3, False, share=[(0.0, 0.0), (0.46, 1.0), (1.3, 1.0)])
    stand = _lifting(0.0)
    for side, sign in (("L", 1), ("R", -1)):
        shoulder = stand.place("UpperArm" + side)
        stand.arm(side, shoulder + np.array((0.09 * sign, -0.06, -0.468)), elbow=(0.5 * sign, 1, 0), shrug=0.05)
        stand.curl(side, 35)

    def take_at(t):
        """The hands are free at the start, and they hold the load at the end."""
        pose = _lifting(down.low(t))
        share = free.share(t)
        if share < 0.999:
            legs, load = pose, pose.load
            pose = blend(_arms_of(legs, stand), legs, share)
            pose.load = (np.array((0, -0.42, 0.02)), _flat()["Chest"]) if t < 0.52 else load
        return pose

    return [
        make("Take", 1.3, take_at, loop=False),
        make("Put", 1.2, lambda t: take_at(1.3 * (1 - t / 1.2)), loop=False),
    ]


def _arms_of(pose, other):
    """The pose with the free arms of another one."""
    from kit.turns import back, times

    result = pose.copy()
    turn = times(pose["Chest"], back(other["Chest"]))
    for side in "LR":
        for bone in ("Shoulder", "UpperArm", "LowerArm", "Hand", "Fingers", "Tips", "Thumb"):
            result[bone + side] = times(turn, other[bone + side])
    return result


def knead():
    """Both hands push the dough on a table, with the weight of the body."""
    k = Tracks(1.5, True, push=[(0.0, 0.0), (0.45, 1.0), (0.65, 1.0), (1.2, 0.0)], lift=[(0.0, 0.0), (0.65, 0.0), (0.98, 0.055), (1.25, 0.0)])

    def pose_at(t):
        push = k.push(t)
        pose = Pose()
        pose.body(y=0.03 - 0.075 * push, drop=0.02 + 0.03 * push, pitch=4 + 6 * push, bend=20 + 13 * push, look=30, twist=4 * wave(t, 1.5))
        feet(pose, (0.12, -0.10, 10), (-0.13, 0.14, -14), heel_right=6 + 14 * push)
        for side, sign in (("L", 1), ("R", -1)):
            point = np.array((0.055 * sign, -0.38 - 0.13 * push, 0.905 - 0.02 * push + k.lift(t)))
            pose.touch(side, point, (-0.25 * sign, -1, 0.12 + 0.25 * push), (0, -0.15, -1), elbow=(0.95 * sign, 0.35, -0.3), curl=20 + 40 * (1 - push))
        return pose

    return make("Knead", 1.5, pose_at, start=0.45)


def clips():
    return [chop(), dig_stone(), shovel(), hammer(), knead(), *take_and_put()]
