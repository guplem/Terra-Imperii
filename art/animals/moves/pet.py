"""How a dog and a cat live beside people. They walk, trot and run, sit and lie down, and both answer to a friend. A dog
barks. A cat washes itself, creeps and jumps on a wall.

A pet always sits before it lies: `LieDown` begins in `Sit`, and `StandUp` ends there. `GetUp` brings it to its feet.
"""

from functools import lru_cache

import numpy as np

from kit.clip import make
from kit.turns import turned

from . import gait
from .calm import add, twitch, wave
from .gait import step
from .keys import build, mix, through
from .pose import LEGS, Pose

STAND = {"z": -0.012, "low": -4, "top": -4, "head": -10, "ears": 6, "back": 0, "lift": 8, "FL.y": -0.015, "FR.y": 0.035, "HL.y": 0.030, "HR.y": -0.030}


def is_cat(skeleton):
    """A cat has a round back, and its tail hangs down when it does nothing."""
    return skeleton.rest["Tail4"][1] > skeleton.rest["Tail"][1] + 0.35 * skeleton.tall


def standing(skeleton):
    return STAND | ({"lift": -18, "curl": 3, "bend": 4} if is_cat(skeleton) else {})


@lru_cache(None)
def sole_of(skeleton, leg):
    """The turn of the long back bone when the animal stands. So a foot that goes flat begins without a jump."""
    toe = turned(build(skeleton, standing(skeleton))[f"HCannon{leg[1]}"], (0, 0, -1.0))
    return float(np.degrees(np.arctan2(toe[1], -toe[2])))


def flat_of(skeleton):
    """The turn that lays the long back bone on the ground."""
    down = skeleton.rest["HToeL"] - skeleton.rest["HCannonL"]
    return -(90 - 5 - float(np.degrees(np.arctan2(-down[1], -down[2]))))


def _settled(skeleton, n, *points):
    """Lowers the body until the first of some points of the hips comes to the ground."""
    low, high = -0.80, 0.10
    for _ in range(18):
        middle = (low + high) / 2
        pose = Pose(skeleton)
        pose.body(z=middle, pitch=n["pitch"], bend=n["bend"], side=n.get("side", 0))
        low, high = (middle, high) if min(pose.on(bone, point)[2] for bone, point in points) < 0.010 * skeleton.tall else (low, middle)
    return n | {"z": high}


def _tail_on_ground(skeleton, n):
    """Lifts the tail of an animal that is low, so that it lies on the ground and not in it."""
    for lift in range(-60, 130, 2):
        pose = build(skeleton, n | {"lift": lift})
        end = pose.on("Tail4", skeleton.rest["Tail4"] * 1.6 - skeleton.rest["Tail3"] * 0.6)
        if min(pose.place("Tail3")[2], pose.place("Tail4")[2], end[2]) > 0.035 * skeleton.tall:
            return n | {"lift": lift}
    return n


@lru_cache(None)
def seat_of(skeleton):
    """It sits: the back feet lie flat, the rump is on the ground, and the front legs are straight."""
    cat, flat, tall = is_cat(skeleton), flat_of(skeleton), skeleton.tall
    n = {
        "pitch": -46 if cat else -44, "bend": 30 if cat else 14, "low": 18 if cat else 14, "top": 8, "head": -4, "ears": 4, "back": 0, "wag": 0,
        "HL.sole": flat, "HR.sole": flat, "HL.out": 16, "HR.out": 16, "HL.x": 0.03, "HR.x": -0.03, "FL.heel": 0, "FR.heel": 0,
    }  # fmt: skip
    n = _settled(skeleton, n, ("Hips", skeleton.rest["Tail"] + (0, 0.01 * tall, -0.17 * tall)))
    pose = Pose(skeleton)
    pose.body(z=n["z"], pitch=n["pitch"], bend=n["bend"])
    front = (pose.place("FUpperL")[1] - skeleton.rest["FUpperL"][1]) / tall
    back = (pose.place("HUpperL")[1] - skeleton.rest["HUpperL"][1]) / tall
    n |= {"FL.y": front + 0.030, "FR.y": front + 0.060, "HL.y": back - 0.325, "HR.y": back - 0.310}
    # A tail in a ring stays over the back.
    return _tail_on_ground(skeleton, n | {"curl": 8 if cat else 0})


@lru_cache(None)
def lying_of(skeleton):
    """It lies on its belly, with the front legs ahead and the chin near them."""
    seat, tall = seat_of(skeleton), skeleton.tall
    low = skeleton.m.place((0, -0.15, 0.500))
    n = seat | {"pitch": 1.0, "bend": 16, "low": 24, "top": 32, "head": 10, "wag": 14, "side": 5, "HL.out": 40, "HR.out": 40}
    n = _settled(skeleton, n, ("Chest", low))
    n |= {"FL.x": 0.01, "FR.x": -0.01, "HL.y": -0.260, "HR.y": -0.230, "HL.x": 0.06, "HR.x": -0.06}
    # The front feet go as far to the front as the legs need: a folded leg has a least length.
    def far(reach):
        return n | {"FL.y": -reach, "FR.y": 0.04 - reach}

    n = far(min(np.arange(0.28, 0.56, 0.01), key=lambda reach: round(max(build(skeleton, far(reach)).missed.values()) / tall, 3)))
    return _tail_on_ground(skeleton, n)


def _go(skeleton, name, seconds, start, end, lifts=()):
    """From one pose to another. `lifts` are (leg, begin, stop, height) of the feet that make a step."""

    def at(t):
        s = t / seconds
        n = mix(start, end, s * s * (3 - 2 * s))
        for leg, begin, stop, high in lifts:
            part = float(np.clip((s - begin) / (stop - begin), 0, 1))
            soft = part * part * (3 - 2 * part)
            for key in ("x", "y"):
                a, b = start.get(f"{leg}.{key}", 0), end.get(f"{leg}.{key}", 0)
                n[f"{leg}.{key}"] = a + (b - a) * soft
            n[f"{leg}.z"] = high * np.sin(np.pi * part)
        return build(skeleton, n)

    return make(name, seconds, at, loop=False)


def _with_soles(skeleton, n):
    return n | {f"{leg}.sole": sole_of(skeleton, leg) for leg in ("HL", "HR")}


STEPS = (("FL", 0.10, 0.50, 0.05), ("FR", 0.45, 0.85, 0.05), ("HL", 0.05, 0.55, 0.04), ("HR", 0.35, 0.85, 0.04))
RISES = (("FL", 0.10, 0.50, 0.05), ("FR", 0.35, 0.75, 0.05), ("HL", 0.45, 0.85, 0.05), ("HR", 0.55, 0.95, 0.05))
# The front feet go ahead before the chest comes down, and back after it went up.
DOWN = (("FL", 0.0, 0.42, 0.06), ("FR", 0.22, 0.62, 0.06), ("HL", 0.30, 0.80, 0.02), ("HR", 0.35, 0.85, 0.02))
UP = (("FL", 0.38, 0.78, 0.06), ("FR", 0.58, 1.0, 0.06), ("HL", 0.20, 0.70, 0.02), ("HR", 0.15, 0.65, 0.02))


def sit_down(skeleton):
    return _go(skeleton, "SitDown", 0.75, _with_soles(skeleton, stand_at(skeleton, 0)), sit_at(skeleton, 0), STEPS)


def get_up(skeleton):
    return _go(skeleton, "GetUp", 0.65, sit_at(skeleton, 0), _with_soles(skeleton, stand_at(skeleton, 0)), RISES)


def lie_down(skeleton):
    return _go(skeleton, "LieDown", 1.1, sit_at(skeleton, 0), rest_at(skeleton, 0), DOWN)


def stand_up(skeleton):
    return _go(skeleton, "StandUp", 0.9, rest_at(skeleton, 0), sit_at(skeleton, 0), UP)


def wags(skeleton, t, seconds, turns, wide):
    """A dog wags. The tail of a cat only moves its end."""
    return {"curl": 4 + 5 * wave(t, seconds, 2)} if is_cat(skeleton) else {"wag": wide * wave(t, seconds, turns)}


LOOKS = [(0, {"turn": 0, "look": 0, "lean": 0}), (1.2, {"turn": 9, "look": 14}), (2.6, {"turn": 8, "look": 12, "lean": 4}), (3.2, {"turn": -10, "look": -14, "lean": 0}), (5.0, {"turn": -8, "look": -12, "lean": -3})]


def stand_at(skeleton, t, seconds=6.0):
    look = through(LOOKS, seconds)(t)
    return add(standing(skeleton), z=0.002 * wave(t, seconds, 4), earL=16 * twitch(t, (1.7, 4.4)), earR=16 * twitch(t, (2.9,)), **look, **wags(skeleton, t, seconds, 6, 14))


def stand(skeleton, seconds=6.0):
    return make("Stand", seconds, lambda t: build(skeleton, stand_at(skeleton, t)))


def sit_at(skeleton, t, seconds=6.0):
    look = through(LOOKS, seconds)(t)
    look = {key: value * 1.4 for key, value in look.items()}
    return add(seat_of(skeleton), bend=0.8 * wave(t, seconds, 4), earL=18 * twitch(t, (1.5, 4.8)), earR=18 * twitch(t, (3.1,)), **look, **wags(skeleton, t, seconds, 6, 12))


def sit(skeleton, seconds=6.0):
    return make("Sit", seconds, lambda t: build(skeleton, sit_at(skeleton, t)))


def rest_at(skeleton, t, seconds=8.0):
    return add(lying_of(skeleton), bend=1.4 * wave(t, seconds, 3), earL=16 * twitch(t, (2.2, 6.4)), earR=14 * twitch(t, (4.7,)))


def rest(skeleton, seconds=8.0):
    return make("Rest", seconds, lambda t: build(skeleton, rest_at(skeleton, t)))


def bark(skeleton, seconds=1.5):
    """Two barks. The whole body gives a small push, and the front feet stay on the ground."""

    def at(t):
        push = max(twitch(t, (0.32,)), twitch(t, (0.80,)))
        n = add(standing(skeleton), low=-12, top=-10, head=2 - 14 * push, bend=5 * push, z=-0.012 * push, y=-0.018 * push, back=10, lift=16, **wags(skeleton, t, seconds, 4, 9))
        return build(skeleton, n | {"jaw": 24 * push})

    return make("Bark", seconds, at)


def greet(skeleton, seconds=2.4):
    """The answer to a hand: the head comes up and leans into it, and the tail says the rest."""
    cat = is_cat(skeleton)

    def at(t):
        sway = wave(t, seconds)
        n = add(standing(skeleton), low=-10, top=-12, head=-8 + 4 * wave(t, seconds, 2), lean=16 * sway, turn=7 * sway, side=(2 if cat else 5) * wave(t, seconds, 2 if cat else 4), back=14, bend=(8 if cat else 0) + 3 * wave(t, seconds, 2))
        n |= {"lift": 62 + 6 * sway, "curl": 6, "wag": 10 * wave(t, seconds, 2)} if cat else {"lift": 24, "wag": 34 * wave(t, seconds, 7)}
        return build(skeleton, n | {"jaw": 0 if cat else 9})

    return make("Greet", seconds, at)


def pose_mouth(skeleton, n):
    """The place of the lips in a pose."""
    way = np.array((0, -0.86, -0.51)) * 0.338 * 0.78 * skeleton.m.head * skeleton.tall
    return build(skeleton, n).on("Head", skeleton.rest["Head"] + way + (0, 0, -0.05 * skeleton.tall))


def wash(skeleton, seconds=5.0):
    """A cat sits, licks a front foot and moves it over its ear."""
    base = seat_of(skeleton)
    down = {"low": 26, "top": 34, "head": 22, "turn": 6, "look": 8}
    mouth = pose_mouth(skeleton, add(base, **down)) - skeleton.tips["FL"]
    x, y, z = mouth / skeleton.tall

    def at(t):
        up = float(np.clip(min(t / 0.6, (seconds - t) / 0.6), 0, 1))
        up = up * up * (3 - 2 * up)
        lick = wave(t, seconds, 12)
        over = max(np.sin(2 * np.pi * t / seconds * 2 - 0.8), 0) ** 2 * up
        n = add(base, **{key: value * up for key, value in down.items()})
        n = add(n, head=(4 * lick + 6 * over) * up, lean=-12 * over)
        n |= {"FL.x": (x + 0.03 * over) * up, "FL.y": base["FL.y"] * (1 - up) + (y - 0.01) * up, "FL.z": (z - 0.03 + 0.07 * over + 0.012 * lick) * up, "FL.heel": 40 * up, "FL.fold": 40 * up}
        return build(skeleton, n | {"jaw": (4 + 3 * lick) * up})

    return make("Wash", seconds, at)


def _pairs(skeleton, name, seconds, stride, stands, lift, body, lands, fold=52):
    def at(t):
        u = t / seconds
        n = dict(standing(skeleton)) | body(u)
        for leg in LEGS:
            front = leg[0] == "F"
            foot = step(u - lands[leg], stands, stride, lift, 40 if front else 32, fold if front else fold * 0.6)
            n |= {f"{leg}.{key}": value for key, value in foot.items()}
            n[f"{leg}.x"] = -0.022 * (1 if leg[1] == "L" else -1)
        return build(skeleton, n)

    return make(name, seconds, at, stride=stride * skeleton.tall)


FOUR = {"HL": 0.0, "FL": 0.25, "HR": 0.5, "FR": 0.75}


def walk(skeleton):
    def body(u):
        w = gait.wave
        return {
            "z": -0.030 + 0.006 * w(u, 0.10, 2), "pitch": 0.6 * w(u, 0, 2), "yaw": 2.0 * w(u, 0.13), "side": -4.0 * w(u, 0.13), "roll": 1.8 * w(u, 0.40), "twist": -2.0 * w(u, 0.40),
            "low": 6 + 2.5 * w(u, 0.62, 2), "top": 4 + 1.5 * w(u, 0.56, 2), "head": -6 + 1.5 * w(u, 0.5, 2), "wag": 9 * w(u, 0.2), "earL": 3 * w(u, 0.2, 2), "earR": 3 * w(u, 0.45, 2),
        }  # fmt: skip

    return _pairs(skeleton, "Walk", 0.78 if skeleton.tall > 0.5 else 0.56, 0.98 * skeleton.m.legs, 0.63, 0.085, body, FOUR)


def trot(skeleton):
    """Two legs across from each other move together, with a short flight between."""

    def body(u):
        w = gait.wave
        return {
            "z": -0.030 + 0.020 * w(u, 0.42, 2), "pitch": 0.8 * w(u, 0, 2), "roll": 1.0 * w(u, 0.25), "low": 4 + 2 * w(u, 0.3, 2), "top": 2, "head": -7 + 2 * w(u, 0.1, 2),
            "wag": 10 * w(u, 0.1), "back": 10, "earL": 6 * w(u, 0.1, 2), "earR": 6 * w(u, 0.1, 2),
        }  # fmt: skip

    return _pairs(skeleton, "Trot", 0.44 if skeleton.tall > 0.5 else 0.32, 1.50 * skeleton.m.legs, 0.42, 0.13, body, {"HL": 0.0, "FR": 0.02, "HR": 0.5, "FL": 0.52}, 74)


def creep(skeleton):
    """Low and slow, with the head still. A cat hunts so."""

    def body(u):
        w = gait.wave
        return {
            "z": -0.150 + 0.005 * w(u, 0.1, 2), "pitch": 2, "bend": -2, "yaw": 2.4 * w(u, 0.13), "side": -5 * w(u, 0.13), "low": 38, "top": 34, "head": -16,
            "back": 8, "ears": 0, "lift": -10, "curl": 2 + 3 * w(u, 0.3),
        }  # fmt: skip

    return _pairs(skeleton, "Creep", 1.10, 0.74 * skeleton.m.legs, 0.68, 0.070, body, FOUR, 40)


def gallop(skeleton):
    """The gallop of the deer with a back that bends more."""
    return gait.gallop(skeleton, 0.40 if skeleton.tall > 0.5 else 0.31)


def jump(skeleton, seconds=0.9):
    """One jump: it gathers, flies long and lands on its front feet. The game carries the body from 0.28 to 0.72 of the
    seconds, so no foot stands on the ground in between.
    """
    base = {f"{leg}.{key}": 0 for leg in LEGS for key in ("x", "y", "z", "heel", "fold")} | {"pitch": 0} | stand_at(skeleton, 0)
    feet = {name: value for name, value in base.items() if name[2:3] == "."}

    def legs(front, back):
        return {f"{leg}.{key}": value + feet[f"{leg}.{key}"] for leg in LEGS for key, value in (front if leg[0] == "F" else back).items()}

    here = {"z": 0.0, "y": 0.0, "fold": 0, "heel": 0}
    keys = [
        (0.0, base),
        (0.22, {"z": -0.200, "pitch": -7, "bend": 26, "low": -8, "top": -10, "head": -8, "back": 4} | feet),
        (0.29, {"z": -0.080, "pitch": -20, "bend": 6} | legs({"z": 0.10, "y": -0.08, "fold": 50, "heel": 20}, here | {"heel": 30})),
        (0.40, {"z": 0.0, "pitch": -16, "bend": -10, "lift": 20} | legs({"z": 0.16, "y": -0.20, "fold": 40, "heel": 24}, {"z": 0.10, "y": 0.24, "heel": 62, "fold": 0})),
        (0.60, {"z": 0.0, "pitch": 2, "bend": 10, "lift": 16} | legs({"z": 0.10, "y": -0.18, "fold": 10, "heel": 0}, {"z": 0.20, "y": 0.02, "heel": 40, "fold": 0})),
        (0.71, {"z": -0.060, "pitch": 10, "bend": 20, "low": 2, "top": 0, "head": -12} | legs(here, {"z": 0.12, "y": -0.08, "heel": 16, "fold": 0})),
        (0.78, {"z": -0.120, "pitch": 6, "bend": 24} | feet),
        (seconds, base),
    ]  # fmt: skip
    path = through(keys)
    return make("Jump", seconds, lambda t: build(skeleton, path(t)), loop=False)


DOG = (stand, walk, trot, gallop, sit_down, sit, get_up, lie_down, rest, stand_up, bark, greet)
CAT = (stand, walk, trot, gallop, sit_down, sit, get_up, lie_down, rest, stand_up, greet, wash, creep, jump)


def moves_of(skeleton):
    return CAT if is_cat(skeleton) else DOG

