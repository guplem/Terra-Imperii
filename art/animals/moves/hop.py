"""How a rabbit lives. It sits with a round back on its long back feet, eats with the nose in the grass, sits up on its
back legs to look, and hops. The acts have the names of the deer, so the game needs no other rules.
"""

import numpy as np

from kit.clip import make
from kit.keys import Track

from .calm import _nose, add, twitch, wave
from .gait import step
from .keys import build, mix, through
from .pose import LEGS

FLAT = -43.0  # degrees from the rest pose until the long back foot lies on the ground
SIT = {
    "z": -0.215, "pitch": -4, "bend": 66, "low": -16, "top": -12, "head": 6, "ears": 10, "back": 10, "lift": 10,
    "FL.y": 0.020, "FR.y": 0.045, "HL.y": -0.060, "HR.y": -0.045, "HL.sole": FLAT, "HR.sole": FLAT, "HL.out": 10, "HR.out": 10,
}  # fmt: skip
# The weight goes to the front feet, and the nose is in the grass.
GRAZE = SIT | {"z": -0.235, "pitch": 9, "bend": 46, "low": 62, "top": 66, "head": 34, "back": 22, "jaw": 3, "FL.y": -0.050, "FR.y": 0.010}
UP = {
    "z": -0.050, "y": 0.150, "pitch": -50, "bend": 26, "low": -26, "top": -16, "head": -4, "ears": 0, "back": -4, "lift": 30,
    "FL.y": 0.060, "FR.y": 0.080, "FL.z": 0.600, "FR.z": 0.570, "FL.heel": 60, "FR.heel": 60, "FL.fold": 40, "FR.fold": 44,
}  # fmt: skip
LOW = SIT | {"z": -0.285, "pitch": 0, "bend": 50, "low": -12, "top": -10, "head": 6, "back": 62, "ears": 26, "FL.y": -0.070, "FR.y": -0.050}


def graze_of(skeleton):
    low, high = -60.0, 50.0
    for _ in range(16):
        more = (low + high) / 2
        n = GRAZE | {"low": GRAZE["low"] + more * 0.6, "top": GRAZE["top"] + more * 0.5}
        low, high = (more, high) if _nose(build(skeleton, n))[2] > 0.10 * skeleton.tall else (low, more)
    return n


def sniff(t):
    """The nose of a rabbit is never still."""
    return 1.6 * np.sin(t * 2 * np.pi * 4) * (0.6 + 0.4 * np.sin(t * 2 * np.pi * 0.5))


def stand(skeleton, seconds=6.0):
    look = through([(0, {"turn": 0, "look": 0}), (1.4, {"turn": -10, "look": -12}), (3.0, {"turn": -8, "look": -10}), (3.4, {"turn": 9, "look": 12}), (5.2, {"turn": 7, "look": 9})], seconds)

    def at(t):
        breath = wave(t, seconds, 8)
        return build(skeleton, add(SIT, z=0.004 * breath, bend=1.2 * breath, head=sniff(t), earL=26 * twitch(t, (1.9, 4.6)), earR=22 * twitch(t, (0.7, 3.4)), **look(t)))

    return make("Stand", seconds, at)


def upright(skeleton):
    return SIT | UP


def listen(skeleton, seconds=5.0):
    """It sits up. Only the ears and the head turn."""
    keys = through([
        (0.0, {"turn": 0, "look": 0, "earL": 0, "earR": 0}), (0.9, {"turn": 0, "look": 0, "earL": 0, "earR": 46}), (1.5, {"turn": -14, "look": -24, "earL": 34, "earR": 40}),
        (2.9, {"turn": -14, "look": -26, "earL": 40, "earR": 0}), (3.3, {"turn": 12, "look": 22, "earL": 4, "earR": 0}), (4.4, {"turn": 12, "look": 20, "earL": 0, "earR": 26}),
    ], seconds)  # fmt: skip
    return make("Listen", seconds, lambda t: build(skeleton, add(upright(skeleton), z=0.004 * wave(t, seconds, 6), pitch=0.8 * wave(t, seconds), head=sniff(t), **keys(t))))


def _eating(skeleton):
    base = graze_of(skeleton)

    def at(t, seconds):
        sweep, pull = wave(t, seconds), max(wave(t, seconds, 5), 0) ** 3
        n = add(base, turn=8 * sweep, look=8 * sweep, low=-4 * pull, head=-5 * pull, earL=24 * twitch(t, (1.4, 5.0)), earR=22 * twitch(t, (2.9,)))
        return n | {"jaw": 4 + 4 * wave(t, seconds, 24), "grind": 2.5 * wave(t, seconds, 24, 0.25)}

    return at


def eat(skeleton, seconds=6.0):
    at = _eating(skeleton)
    return make("Eat", seconds, lambda t: build(skeleton, at(t, seconds)))


def _between(skeleton, name, seconds, start, end):
    def at(t):
        s = t / seconds
        n = mix(start, end, s * s * (3 - 2 * s))
        # Each front foot makes a small step of its own.
        for leg, begin, stop in (("FL", 0.05, 0.55), ("FR", 0.45, 0.95)):
            part = np.clip((s - begin) / (stop - begin), 0, 1)
            n[f"{leg}.y"] = start[f"{leg}.y"] + (end[f"{leg}.y"] - start[f"{leg}.y"]) * part * part * (3 - 2 * part)
            n[f"{leg}.z"] = 0.06 * np.sin(np.pi * part) if start[f"{leg}.y"] != end[f"{leg}.y"] else 0
        return build(skeleton, n)

    return make(name, seconds, at, loop=False)


def lower(skeleton):
    return _between(skeleton, "Lower", 0.6, SIT, _eating(skeleton)(0, 6.0))


def raise_(skeleton):
    return _between(skeleton, "Raise", 0.45, _eating(skeleton)(0, 6.0), SIT)


def lie_down(skeleton):
    return _between(skeleton, "LieDown", 1.1, SIT, LOW)


def fall(skeleton):
    """A hunter hit it, and it lies flat in the grass."""
    return _between(skeleton, "Fall", 0.6, SIT, LOW | {"z": -0.310, "roll": 14, "side": 8, "low": 34, "top": 40, "head": 26, "back": 70, "ears": 40})


def rest(skeleton, seconds=8.0):
    def at(t):
        breath = wave(t, seconds, 9)
        return build(skeleton, add(LOW, z=0.004 * breath, bend=1.4 * breath, head=0.6 * sniff(t), earL=22 * twitch(t, (1.2, 5.1)), earR=20 * twitch(t, (3.0, 6.4)), turn=5 * wave(t, seconds)))

    return make("Rest", seconds, at)


def stand_up(skeleton):
    return _between(skeleton, "StandUp", 0.7, LOW, SIT)


def _bound(skeleton, name, seconds, stride, stands, lands, keys, lift, reach):
    """`stands` and `lift` have a number for the front and one for the back. The back feet land together, on the whole
    sole, and leave the ground over the toes.
    """
    tracks = {key: Track(value, 1.0) for key, value in keys.items()}

    def at(t):
        u = t / seconds
        n = {key: track(u) for key, track in tracks.items()}
        for leg in LEGS:
            i = 0 if leg[0] == "F" else 1
            foot = step(u - lands[leg], stands[i], stride, lift[i], (30, 46)[i], 70 if i == 0 else 0, early=0.8, reach=reach[i])
            n |= {f"{leg}.{key}": value for key, value in foot.items()}
            n[f"{leg}.x"] = 0
            if foot["z"] > 0:
                # The feet go up with the body in the jump. After the jump the back feet stay low until they land.
                n[f"{leg}.z"] += max(n["z"] + 0.16, 0) * min(foot["z"] / 0.04, 1) * (1 if i == 0 or u < 0.6 else max(0, 1 - (u - 0.6) / 0.1))
            if i == 1:
                share = (u - lands[leg]) % 1
                n[f"{leg}.sole"] = _sole(share / stands[1]) if share < stands[1] else _sole_back((share - stands[1]) / (1 - stands[1]), runs=stride > 3)
        return build(skeleton, n)

    return make(name, seconds, at, stride=stride * skeleton.tall)


PUSHED = 40.0  # the foot stands on the toes


def _sole(share):
    s = np.clip((share - 0.35) / 0.65, 0, 1)
    return FLAT + (PUSHED - FLAT) * s * s * (3 - 2 * s)


def _sole_back(share, runs):
    """In the air the foot goes back to flat. In a run it first hangs behind. It is flat again before it passes below the
    body, because a steep foot folds the thigh over the back.
    """
    return Track([(0, PUSHED), (0.25, PUSHED + 22), (0.50, FLAT), (1, FLAT)] if runs else [(0, PUSHED), (0.35, FLAT * 0.6), (0.7, FLAT * 0.9), (1, FLAT)])(share)


def walk(skeleton, name="Walk", seconds=0.62):
    """A slow hop: the front feet go ahead one after the other, and both back feet follow in one jump."""
    return _bound(
        skeleton, name, seconds, 1.75, (0.44, 0.42), {"HL": 0.0, "HR": 0.02, "FL": 0.44, "FR": 0.52},
        {
            "z": [(0.05, -0.215), (0.30, -0.150), (0.50, -0.090), (0.70, -0.170), (0.90, -0.190)],
            "pitch": [(0.05, -2), (0.30, -12), (0.50, -4), (0.72, 8), (0.90, 6)],
            "bend": [(0.02, 58), (0.30, 30), (0.52, 18), (0.75, 42), (0.92, 60)],
            "low": [(0.1, 14), (0.5, 20), (0.8, 8)], "top": [(0.1, 6), (0.5, 12), (0.8, 2)], "head": [(0.1, 2), (0.5, 6), (0.8, 0)],
            "back": [(0.1, 14), (0.5, 26)], "ears": [(0.1, 10), (0.5, 14)], "lift": [(0.1, 10), (0.5, 22)],
        }, (0.10, 0.09), (0.02, -0.12),
    )  # fmt: skip


def _run(skeleton, name, seconds, stride, stands, lands, high, lift):
    return _bound(
        skeleton, name, seconds, stride, stands, lands,
        {
            "z": [(0.02, -0.190), (0.12, -0.100), (0.32, high), (0.55, -0.080), (0.68, -0.140), (0.86, -0.060)],
            "pitch": [(0.02, -4), (0.14, -18), (0.34, -4), (0.56, 14), (0.80, 12)],
            "bend": [(0.0, 66), (0.16, 6), (0.34, -14), (0.56, 6), (0.84, 66)],
            "low": [(0.05, 16), (0.35, 26), (0.70, 6)], "top": [(0.05, 8), (0.35, 20), (0.70, 2)], "head": [(0.05, 2), (0.40, 8), (0.72, -2)],
            "back": [(0.1, 74), (0.6, 66)], "ears": [(0.1, 40), (0.6, 44)], "lift": [(0.1, 40), (0.5, 60)],
        }, lift, (-0.04, -0.14),
    )  # fmt: skip


def gallop(skeleton):
    return _run(skeleton, "Gallop", 0.30, 6.0, (0.115, 0.135), {"HL": 0.0, "HR": 0.02, "FL": 0.50, "FR": 0.60}, 0.10, (0.16, 0.18))


def leap(skeleton):
    """A higher jump, as when it changes its way."""
    return _run(skeleton, "Leap", 0.42, 7.4, (0.090, 0.110), {"HL": 0.0, "HR": 0.015, "FL": 0.60, "FR": 0.67}, 0.62, (0.14, 0.16))
