"""How an animal lies down, rests and stands up. As with deer and cows, the front goes down first, and the back comes up
first.
"""

import numpy as np

from kit.clip import make
from kit.turns import turned

from .calm import STAND, _nose, add, twitch, wave
from .keys import build, through
from .pose import LEGS, pitch


def folded(skeleton, leg, x, y, z, heel, fold=0.0, out=0.0):
    """The numbers of a foot whose toe bone goes to a place: `x` and `y` from its rest, `z` over the ground."""
    tall, bone = skeleton.tall, f"{leg[0]}Toe{leg[1]}"
    toe, tip = skeleton.rest[bone], skeleton.tips[leg]
    sign = 1 if leg[1] == "L" else -1
    want = np.array((toe[0] + x * sign * tall, toe[1] + y * tall, z * tall))
    point = want + turned(pitch(heel), tip - toe) - tip
    return {f"{leg}.x": point[0] / tall, f"{leg}.y": point[1] / tall, f"{leg}.z": point[2] / tall, f"{leg}.heel": heel, f"{leg}.fold": fold, f"{leg}.out": out}


def lying_of(skeleton):
    """The breast is on the ground, the front feet are under it, and the back legs lie beside the belly."""
    breast = skeleton.m.place((0, 0, skeleton.m.breast))[2] / skeleton.tall
    n = {"z": 0.018 - breast, "pitch": 1.5, "roll": 5, "twist": -4, "bend": 5, "side": 5, "low": -4, "top": -2, "head": 3, "ears": 16, "back": 2, "lift": 0}
    n |= folded(skeleton, "FL", 0.02, 0.10, 0.060, 168, 128) | folded(skeleton, "FR", 0.00, 0.15, 0.055, 168, 128)
    if skeleton.m.works:
        # The long tail of an ox or a donkey goes back, so that it lies on the ground and not in it.
        n |= {"lift": 22, "curl": 6}
    return n | folded(skeleton, "HL", 0.075, -0.38, 0.050, -62, out=-6) | folded(skeleton, "HR", 0.060, -0.30, 0.045, -62, out=-6)


def lie_down(skeleton, seconds=3.4):
    end = lying_of(skeleton)
    front = {key: value for key, value in end.items() if key[0] == "F"}
    back = {key: value for key, value in end.items() if key[:2] in ("HL", "HR")}
    neck = {"low": end["low"], "top": end["top"], "head": end["head"]}
    lift = lambda leg, more: {key: value + (more if key.endswith(".z") else 0) for key, value in front.items() if key.startswith(leg)}  # noqa: E731
    zero = {f"{leg}.{key}": 0 for leg in LEGS for key in ("x", "y", "z", "heel", "fold", "out")}
    trunk = ("z", "pitch", "roll", "twist", "bend", "side")
    keys = [
        (0.0, zero | dict.fromkeys(trunk, 0) | STAND),
        (0.55, {"low": 34, "top": 30, "head": 12, "z": -0.03, "bend": 9, "FL.z": 0, "FL.y": -0.02, "FR.y": 0.06, "FL.heel": 0, "FL.fold": 0, "HL.y": 0.03, "HR.y": -0.035, "HL.heel": 0, "HR.heel": 0}),
        (0.90, lift("FL", 0.10) | {"z": -0.09, "pitch": 7, "FR.z": 0, "FR.heel": 0, "FR.fold": 0, "FR.y": 0.06}),
        (1.35, lift("FR", 0.05) | lift("FL", 0.02) | {"z": end["z"] * 0.52, "pitch": 21, "bend": 8, "low": 14, "top": 20, "head": 6, "HL.y": 0.03, "HR.y": -0.035, "HL.z": 0, "HR.z": 0, "HL.heel": 0, "HR.heel": 0, "HL.x": 0, "HR.x": 0, "HL.out": 0, "HR.out": 0, "roll": 1}),
        (1.50, {"HL.z": 0.012, "HR.z": 0, "HL.y": 0.02}),
        (1.70, front | {"HR.z": 0.012, "HR.y": -0.045, "z": end["z"] * 0.62, "pitch": 22}),
        (2.45, back | front | {"z": end["z"] + 0.012, "pitch": 3, "roll": end["roll"] * 1.2, "low": 8, "top": 10}),
        (3.0, {"z": end["z"] - 0.004, "bend": end["bend"] + 2} | neck),
        (seconds, end),
    ]  # fmt: skip
    path = through(keys)
    return make("LieDown", seconds, lambda t: build(skeleton, path(t)), loop=False)


def _asleep(skeleton):
    """The neck lies on the grass, with the head beside the front feet."""
    base = lying_of(skeleton) | {"roll": 9, "side": 9, "bend": 3, "head": 18, "ears": 62, "back": 30}
    low, high = 0.0, 110.0
    for _ in range(18):
        more = (low + high) / 2
        n = base | {"low": 4 + more, "top": 2 + more * 0.45}
        low, high = (more, high) if _nose(build(skeleton, n))[2] > 0.035 * skeleton.tall else (low, more)
    return n


def fall(skeleton, seconds=1.1):
    """A hunter hit it. Its legs give way, it sinks to the ground, and it stays there."""
    end = _asleep(skeleton)
    front = {key: value for key, value in end.items() if key[0] == "F"}
    back = {key: value for key, value in end.items() if key[:2] in ("HL", "HR")}
    zero = {f"{leg}.{key}": 0 for leg in LEGS for key in ("x", "y", "z", "heel", "fold", "out")}
    keys = [
        (0.0, zero | dict.fromkeys(("z", "pitch", "roll", "twist", "bend", "side"), 0) | STAND),
        (0.12, {"low": -14, "top": -10, "head": -6, "pitch": -2, "z": -0.015}),
        (0.45, front | {"z": end["z"] * 0.60, "pitch": 19, "roll": 2, "low": 16, "top": 12, "HL.z": 0, "HR.z": 0, "HL.heel": 0, "HR.heel": 0}),
        (0.78, back | {"z": end["z"] + 0.01, "pitch": 3, "roll": 11, "side": 7, "low": 30, "top": 16}),
        (seconds, end),
    ]  # fmt: skip
    path = through(keys)
    return make("Fall", seconds, lambda t: build(skeleton, path(t)), loop=False)


def rest(skeleton, seconds=8.0):
    """It chews the grass of before, and an ear answers to a sound."""
    base = lying_of(skeleton)
    look = through([(0, {"turn": 0, "look": 0, "low": 0}), (2.2, {"turn": 16, "look": 10, "low": 3}), (4.4, {"turn": 18, "look": 13, "low": 5}), (6.4, {"turn": -12, "look": -8, "low": 0})], seconds)

    def at(t):
        chews = max(np.sin(np.pi * t / seconds * 2), 0) ** 0.5 if t < seconds / 2 else 0
        n = add(base, z=0.0022 * wave(t, seconds, 4), bend=0.7 * wave(t, seconds, 4), earL=30 * twitch(t, (1.2, 5.1, 6.9)), earR=26 * twitch(t, (3.0, 5.6)), wag=20 * twitch(t, (6.0,)), **look(t))
        return build(skeleton, n | {"jaw": chews * (2.5 + 2.5 * wave(t, seconds, 16)), "grind": chews * 4 * wave(t, seconds, 16, 0.25)})

    return make("Rest", seconds, at)


def stand_up(skeleton, seconds=2.6):
    start = lying_of(skeleton)
    front = {key: value for key, value in start.items() if key[0] == "F"}
    kneel = {key: value for key, value in front.items() if not key.startswith("FL")}
    keys = [
        (0.0, start),
        (0.45, front | {"low": 26, "top": 22, "head": 8, "pitch": 7, "z": start["z"] * 0.94, "HL.z": start["HL.z"] + 0.03, "HR.z": start["HR.z"] + 0.03}),
        (0.85, {"z": start["z"] * 0.72, "pitch": 17, "HL.y": 0.0, "HL.z": 0.05, "HL.heel": 0, "HL.x": 0, "HL.out": 0, "HR.y": -0.05, "HR.z": 0.05, "HR.heel": 0, "HR.x": 0, "HR.out": 0, "roll": 2, "twist": 0}),
        (1.00, {"HL.z": 0, "HR.z": 0, "HL.y": 0.0, "HR.y": -0.05}),
        (1.40, front | {"z": start["z"] * 0.52, "pitch": 24, "low": 10, "top": 18, "roll": 0, "side": 0, "bend": 8}),
        (1.78, kneel | {"FL.y": -0.06, "FL.z": 0.05, "FL.heel": 0, "FL.fold": 40, "FL.x": 0, "FL.out": 0, "z": -0.12, "pitch": 10}),
        (1.95, {"FL.z": 0, "FL.fold": 0, "FL.y": -0.02, "FL.heel": 0}),
        (2.15, {"FR.z": 0.05, "FR.fold": 40, "FR.heel": 0, "FR.x": 0, "FR.out": 0, "FR.y": 0.03, "z": -0.045, "pitch": 1}),
        (seconds - 0.25, {"HL.y": 0.0, "HR.y": -0.05, "FR.z": 0, "FR.fold": 0, "FR.y": 0.06}),
        (seconds, {f"{leg}.{key}": 0 for leg in LEGS for key in ("x", "z", "heel", "fold", "out")} | {"side": 0, "roll": 0, "twist": 0, "bend": 0, "pitch": 0} | STAND | {"HL.y": 0.0, "HR.y": -0.05}),
    ]  # fmt: skip
    path = through(keys)
    return make("StandUp", seconds, lambda t: build(skeleton, path(t)), loop=False)


