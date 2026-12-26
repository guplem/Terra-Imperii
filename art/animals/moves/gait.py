"""How an animal with four legs goes: the walk, the gallop and the leap."""

import numpy as np

from kit.clip import make
from kit.keys import Track

from .keys import build
from .pose import LEGS


def step(share, stands, stride, lift, heel, fold, early=0.8, reach=0.0):
    """One foot at a share of the turn, which begins when the foot lands. While it stands, it goes back with the ground.
    Then it flies to the front, folded. The lengths are shares of the height.
    """
    share %= 1
    half = stride * stands / 2
    if share < stands:
        s = share / stands
        push = np.clip((s - 0.62) / 0.38, 0, 1) ** 1.6
        return {"y": -half + stride * share + reach, "z": 0.0, "heel": heel * push, "fold": 0.0}
    s = (share - stands) / (1 - stands)
    speed = stride * (1 - stands)
    y = (2 * s**3 - 3 * s**2 + 1) * half + (s**3 - 2 * s**2 + s) * speed - (3 * s**2 - 2 * s**3) * half + (s**3 - s**2) * speed
    up = np.sin(np.pi * s**early)
    turn = Track([(0, heel), (0.35, heel * 1.55), (0.80, -heel * 0.25), (1, 0)])(s)
    return {"y": y + reach, "z": lift * max(up, 0) ** 1.25, "heel": turn, "fold": fold * np.sin(np.pi * min(1, s**early * 1.08)) ** 1.5 if s**early * 1.08 < 1 else 0.0}


def wave(share, shift=0.0, turns=1):
    return float(np.sin(2 * np.pi * (share * turns + shift)))


def walk(skeleton, name="Walk", seconds=None, stride=1.14, low=6.0, nod=3.5):
    """Four single steps: left back, left front, right back, right front. Three or two feet always stand."""
    legs, tall = skeleton.m.legs, skeleton.tall
    pace, stands, high, long = skeleton.m.pace
    seconds = seconds or pace
    stride *= legs * long
    lands = {"HL": 0.0, "FL": 0.25, "HR": 0.5, "FR": 0.75}

    def at(t):
        u = t / seconds
        n = {
            "z": -0.024 + 0.006 * wave(u, 0.10, 2), "pitch": 0.7 * wave(u, 0.0, 2), "yaw": 2.2 * wave(u, 0.13), "side": -4.2 * wave(u, 0.13),
            "roll": 1.6 * wave(u, 0.40), "twist": -1.8 * wave(u, 0.40), "x": 0.006 * wave(u, 0.42),
            "low": low + nod * wave(u, 0.62, 2), "top": low * 0.7 + nod * 0.6 * wave(u, 0.56, 2), "head": 3 + nod * 0.5 * wave(u, 0.5, 2),
            "turn": 1.6 * wave(u, 0.6), "ears": 12, "earL": 5 * wave(u, 0.2, 2), "earR": 5 * wave(u, 0.45, 2), "back": 6, "wag": 5 * wave(u, 0.2), "lift": 4,
        }  # fmt: skip
        for leg in LEGS:
            front = leg[0] == "F"
            foot = step(u - lands[leg], stands, stride, (0.085 if front else 0.070) * high, 40 if front else 32, 62, reach=-0.01 if front else 0.0)
            n |= {f"{leg}.{key}": value for key, value in foot.items()}
            n[f"{leg}.x"] = -0.014 * (1 if leg[1] == "L" else -1)
        return build(skeleton, n)

    return make(name, seconds, at, stride=stride * tall)


def _bound(skeleton, name, seconds, stride, stands, lands, keys, lift, fold):
    """A gallop: `lands` gives the moment when each foot lands, and `keys` move the trunk and the neck."""
    tracks = {key: Track(value, 1.0) for key, value in keys.items()}

    def at(t):
        u = t / seconds
        n = {key: track(u) for key, track in tracks.items()}
        for leg in LEGS:
            front = leg[0] == "F"
            foot = step(u - lands[leg], stands, stride, lift[0 if front else 1], 34 if front else 44, fold, early=0.72 if front else 0.95, reach=-0.05 if front else -0.03)
            foot["heel"] *= 1.35 if foot["z"] > 0 else 1
            n |= {f"{leg}.{key}": value for key, value in foot.items()}
            n[f"{leg}.x"] = -0.012 * (1 if leg[1] == "L" else -1)
            # In the air, the feet go up with the body.
            n[f"{leg}.z"] += max(n["z"] - 0.02, 0) * (1 if foot["z"] > 0 else 0) * min(foot["z"] / 0.05, 1)
        return build(skeleton, n)

    return make(name, seconds, at, stride=stride * skeleton.tall)


def gallop(skeleton, seconds=0.47):
    """The back legs push together, the body flies long, the front legs land one after the other, and the body gathers."""
    return _bound(
        skeleton, "Gallop", seconds, 3.9 * skeleton.m.legs, 0.215, {"HL": 0.0, "HR": 0.06, "FL": 0.47, "FR": 0.57},
        {
            "z": [(0.0, -0.030), (0.13, -0.065), (0.38, 0.060), (0.62, -0.050), (0.88, 0.020)],
            "pitch": [(0.02, 4), (0.22, -9), (0.42, -4), (0.62, 5), (0.82, 9)],
            "bend": [(0.0, 20), (0.25, -4), (0.42, -12), (0.66, 0), (0.88, 24)],
            "low": [(0.05, 20), (0.35, 27), (0.70, 14)], "top": [(0.05, 14), (0.35, 22), (0.70, 10)], "head": [(0.05, 4), (0.40, 8), (0.72, 0)],
            "back": [(0.1, 34), (0.6, 40)], "ears": [(0.1, 60), (0.6, 64)], "lift": [(0.1, 95), (0.5, 112)], "curl": [(0.1, 6), (0.5, 12)],
            "roll": [(0.03, 1.5), (0.52, -1.5)],
        }, (0.19, 0.20), 98,
    )  # fmt: skip


def leap(skeleton, seconds=0.80):
    """One turn of the gallop with a long and high flight, over a bush or only from joy."""
    return _bound(
        skeleton, "Leap", seconds, 6.6 * skeleton.m.legs, 0.128, {"HL": 0.0, "HR": 0.035, "FL": 0.66, "FR": 0.72},
        {
            "z": [(0.0, -0.035), (0.08, -0.080), (0.16, 0.0), (0.24, 0.17), (0.40, 0.400), (0.58, 0.14), (0.75, -0.070), (0.92, 0.010)],
            "pitch": [(0.0, 4), (0.13, -20), (0.38, -4), (0.60, 14), (0.80, 7)],
            "bend": [(0.0, 20), (0.16, -10), (0.40, 4), (0.62, -4), (0.90, 24)],
            "low": [(0.05, 14), (0.30, 6), (0.62, 26), (0.85, 14)], "top": [(0.05, 10), (0.30, 4), (0.62, 20), (0.85, 10)], "head": [(0.05, 4), (0.35, 10), (0.7, 2)],
            "back": [(0.1, 34), (0.6, 30)], "ears": [(0.1, 60), (0.6, 50)], "lift": [(0.1, 95), (0.45, 125)], "curl": [(0.1, 6), (0.5, 14)],
            "roll": [(0.03, 1.5), (0.70, -1.5)],
        }, (0.13, 0.13), 118,
    )  # fmt: skip
