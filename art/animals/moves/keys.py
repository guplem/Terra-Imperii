"""A pose as plain numbers, so that a movement is a table of keys over time.

The names: `x`, `y`, `z`, `pitch`, `yaw`, `roll`, `bend`, `side` and `twist` of the trunk, `low`, `top`, `head`, `turn`,
`look` and `lean` of the neck, `jaw`, `ears`, `earL`, `earR` and `back` of the ears, `lift`, `wag` and `curl` of the tail, and
for each leg `FL.x`, `FL.y`, `FL.z`, `FL.heel`, `FL.fold` and `FL.out`. `HL.sole` lays the long foot of a rabbit flat: see `Pose.foot`. All lengths are shares of the height of the animal.
"""

import numpy as np

from kit.keys import Track

from .pose import LEGS, Pose

TRUNK = ("x", "y", "z", "pitch", "yaw", "roll", "bend", "side", "twist")
FOOT = ("x", "y", "z", "heel", "fold", "out", "sole")


def build(skeleton, numbers):
    n = {name: float(value) for name, value in numbers.items()}
    pose = Pose(skeleton)
    pose.body(**{name: n[name] for name in TRUNK if name in n})
    pose.neck(**{into: n[name] for name, into in (("low", "low"), ("top", "top"), ("head", "head"), ("turn", "side"), ("look", "look"), ("lean", "lean")) if name in n})
    pose.chew(n.get("jaw", 0), n.get("grind", 0))
    for side in "LR":
        pose.ear(side, n.get("ears", 0) + n.get("ear" + side, 0), n.get("back", 0))
    pose.tail(n.get("lift", 0), n.get("wag", 0), n.get("curl", 0))
    for leg in LEGS:
        own = {name: n[f"{leg}.{name}"] for name in FOOT if f"{leg}.{name}" in n}
        for name in ("x", "y", "z"):
            own[name] = own.get(name, 0) * skeleton.tall
        pose.foot(leg, **own)
    return pose


def mix(a, b, share):
    return {name: a.get(name, 0) * (1 - share) + b.get(name, 0) * share for name in {**a, **b}}


def through(keys, loop=None):
    """`keys` are (time, numbers). A name that a key leaves out keeps going to the next key that has it. Gives the
    numbers at a time.
    """
    names = {name for _, numbers in keys for name in numbers}
    tracks = {}
    for name in names:
        own = [(t, numbers[name]) for t, numbers in keys if name in numbers]
        if len(own) == 1:
            own = [(own[0][0] - 1, own[0][1]), *own] if not loop else [own[0], (own[0][0] + loop / 2, own[0][1])]
        tracks[name] = Track(own, loop)
    return lambda t: {name: track(t) for name, track in tracks.items()}


def tip(pose, leg):
    """The point of a foot that stands on the ground."""
    bone = f"{leg[0]}Toe{leg[1]}"
    return pose.on(bone, pose.s.tips[leg])


ON_GROUND = 0.003  # a foot is on the ground when it is lower than this share of the height of the animal


def slide(clip):
    """How far a foot that stands moves over the ground in one step, as a share of the height."""
    tall = clip.poses[0].s.tall
    speed, worst = np.array((0, -clip.stride / (len(clip.poses) - 1))), 0.0
    for leg in LEGS:
        run = np.zeros(2)
        for a, b in zip(clip.poses, clip.poses[1:]):
            p, q = tip(a, leg), tip(b, leg)
            down = max(p[2], q[2]) < ON_GROUND * tall
            run = run + (q - p)[:2] + speed if down else np.zeros(2)
            worst = max(worst, float(np.linalg.norm(run)))
    return worst / tall


def missed(clip):
    """How far a foot that must stand is from its place, as a share of the height. In the air it does not matter."""
    tall = clip.poses[0].s.tall
    return max((far for pose in clip.poses for leg, far in pose.missed.items() if pose.wanted[leg] < ON_GROUND * tall), default=0) / tall
