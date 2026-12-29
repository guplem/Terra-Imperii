"""What a hunter holds: the two spears, and the animals on the way home."""

import math

import numpy as np

from kit.mesh import FIXED, rgb

from .thing import Thing

WOOD, DARK, PALE = rgb("A67548"), rgb("6B472D"), rgb("CFA268")
FLINT, FLINT_EDGE, CORD = rgb("8F887C"), rgb("C9C3B4"), rgb("D9C08A")
HAIR, BELLY, TAIL, BACK = rgb("A9713F"), rgb("D8B88C"), rgb("F2E8D6"), rgb("8E5B31")
GRAY, SOFT = rgb("94785C"), rgb("CDB99C")
BRISTLE, RIDGE, SNOUT = rgb("6E594A"), rgb("463830"), rgb("8B695D")
MEAT, FAT = rgb("A64B3A"), rgb("E9CDB0")


def _pole(t, tip, thick=0.0155):
    """The hand holds it a little behind the middle, so that it flies with its point ahead."""
    t.bar([(0, 0, -0.78), (0.006, 0, -0.25), (-0.004, 0.004, 0.30), (0, 0, tip)], thick, WOOD, 7)
    t.rod((0, 0, -0.07), (0, 0, 0.07), thick + 0.009, DARK, 7)


def wood_spear():
    """A pole with a point that the fire made hard."""
    t = Thing("Tool")
    # A whole young tree, so it is thicker than the light one of stone, and a player sees it from far.
    _pole(t, 0.78, 0.0215)
    t.rod((0, 0, 0.775), (0, 0, 0.99), 0.0210, lambda r, i: PALE if i % 2 else DARK, 7, 0.003)
    return t.skin


def stone_spear():
    """A leaf of flint in the split end, with a cord around it."""
    t = Thing("Tool")
    _pole(t, 0.84)
    for i in range(3):
        z = 0.755 + i * 0.033
        t.rod((0, 0, z - 0.012), (0, 0, z + 0.012), 0.0275, CORD if i % 2 else DARK, 7)
    leaf = [(0.80, 0.014, 0.010), (0.87, 0.040, 0.013), (0.93, 0.034, 0.010), (1.05, 0.003, 0.003)]
    t.loft([[(-d, 0, z), (0, -w, z), (d, 0, z), (0, w, z)] for z, w, d in leaf], lambda r, i: FLINT_EDGE if (r + i) % 2 else FLINT, flat=True, start=True, end=True)
    return t.skin


def _leg(t, points, size, color):
    t.bar(points, size, color, 5)


def deer():
    """Over the right shoulder: the head and the front legs hang before the breast, and the back legs behind."""
    t = Thing("Load")
    path = [(0.02, -0.41, -0.15), (0.01, -0.36, -0.04), (0.0, -0.26, 0.07), (0.0, -0.13, 0.135), (0.0, 0.02, 0.155), (0.0, 0.17, 0.130), (0.0, 0.30, 0.065), (0.0, 0.39, -0.03), (0.0, 0.425, -0.12)]
    sizes = [0.080, 0.112, 0.132, 0.136, 0.130, 0.128, 0.138, 0.112, 0.060]
    t.bar(path, sizes, lambda r, i: BELLY if i in (5, 6, 7) else BACK if i in (11, 0, 1) else HAIR, 12, up=(1, 0, 0))
    # The neck and the head hang down.
    t.bar([(0.01, -0.38, -0.10), (0.015, -0.435, -0.25), (0.02, -0.445, -0.37)], [0.062, 0.050, 0.046], HAIR, 7)
    t.skin.ball((0.02, -0.455, -0.46), np.array((0.048, 0.052, 0.105)), t.bone, FIXED, HAIR, sides=8, rows=5)
    t.skin.ball((0.02, -0.462, -0.555), np.array((0.026, 0.028, 0.036)), t.bone, FIXED, DARK, sides=6, rows=3)
    for side in (-1, 1):
        t.bar([(0.02 + side * 0.035, -0.43, -0.385), (0.02 + side * 0.075, -0.40, -0.42), (0.02 + side * 0.085, -0.395, -0.50)], [0.018, 0.026, 0.006], HAIR, 5)
        _leg(t, [(side * 0.065, -0.33, 0.0), (side * 0.075, -0.375, -0.20), (side * 0.060, -0.355, -0.42), (side * 0.055, -0.365, -0.62)], [0.034, 0.022, 0.015, 0.013], HAIR)
        _leg(t, [(side * 0.070, 0.37, 0.02), (side * 0.080, 0.44, -0.20), (side * 0.062, 0.40, -0.40), (side * 0.058, 0.415, -0.66)], [0.050, 0.028, 0.016, 0.013], HAIR)
        for y, z in ((-0.366, -0.625), (0.416, -0.665)):
            t.rod((side * 0.056, y, z + 0.01), (side * 0.056, y, z - 0.045), 0.015, DARK, 5, 0.012)
    t.skin.ball((0, 0.475, -0.065), np.array((0.032, 0.030, 0.060)), t.bone, FIXED, TAIL, sides=6, rows=3)
    return t.skin


def wild_pig():
    """Over the right shoulder, as the deer. It is thicker and shorter, and its long head hangs before the breast."""
    t = Thing("Load")
    path = [(0.02, -0.44, -0.19), (0.01, -0.41, -0.06), (0.0, -0.31, 0.085), (0.0, -0.15, 0.170), (0.0, 0.02, 0.192), (0.0, 0.19, 0.160), (0.0, 0.33, 0.085), (0.0, 0.415, -0.02), (0.0, 0.435, -0.12)]
    sizes = [0.112, 0.150, 0.172, 0.176, 0.170, 0.164, 0.158, 0.126, 0.066]
    t.bar(path, sizes, lambda r, i: RIDGE if i in (11, 0, 1) else BRISTLE, 12, up=(1, 0, 0))
    t.bar([(0.015, -0.435, -0.15), (0.02, -0.445, -0.30), (0.02, -0.455, -0.44), (0.02, -0.460, -0.55)], [0.112, 0.102, 0.068, 0.052], lambda r, i: RIDGE if r == 2 else BRISTLE, 9)
    t.rod((0.02, -0.460, -0.535), (0.02, -0.462, -0.572), 0.060, SNOUT, 9)
    for side in (-1, 1):
        t.bar([(0.02 + side * 0.068, -0.460, -0.235), (0.02 + side * 0.118, -0.445, -0.235), (0.02 + side * 0.145, -0.435, -0.300)], [0.022, 0.034, 0.007], RIDGE, 5)
        _leg(t, [(side * 0.095, -0.35, 0.0), (side * 0.112, -0.385, -0.18), (side * 0.117, -0.370, -0.39)], [0.046, 0.030, 0.019], RIDGE)
        _leg(t, [(side * 0.085, 0.37, 0.02), (side * 0.095, 0.445, -0.18), (side * 0.080, 0.410, -0.41)], [0.056, 0.032, 0.019], RIDGE)
        for y, z in ((-0.369, -0.395), (0.410, -0.415)):
            t.rod((side * (0.117 if y < 0 else 0.080), y, z + 0.01), (side * (0.117 if y < 0 else 0.080), y, z - 0.040), 0.020, DARK, 5, 0.015)
    t.bar([(0, 0.480, -0.03), (0.01, 0.505, -0.15), (0.01, 0.500, -0.27)], [0.013, 0.009, 0.015], RIDGE, 4)
    return t.skin


def rabbits():
    """Two of them lie over the arms."""
    t = Thing("Load")
    for x, y, turn in ((-0.11, 0.0, 1), (0.10, 0.015, -1)):
        t.bar([(x, y - 0.17, 0.045), (x, y - 0.09, 0.095), (x, y + 0.05, 0.100), (x, y + 0.13, 0.055)], [0.045, 0.072, 0.080, 0.050], lambda r, i: SOFT if i in (3, 4) else GRAY, 8)
        t.skin.ball((x + turn * 0.01, y - 0.215, 0.015), np.array((0.040, 0.052, 0.042)), t.bone, FIXED, GRAY, sides=7, rows=4)
        t.skin.ball((x, y + 0.165, 0.055), np.array((0.026, 0.024, 0.026)), t.bone, FIXED, TAIL, sides=6, rows=3)
        for side in (-1, 1):
            t.bar([(x + side * 0.018, y - 0.20, 0.045), (x + side * 0.030, y - 0.155, 0.085), (x + side * 0.034, y - 0.100, 0.150)], [0.010, 0.017, 0.005], GRAY, 5)
            t.bar([(x + side * 0.040, y + 0.09, 0.050), (x + side * 0.050, y + 0.165, 0.0), (x + side * 0.046, y + 0.185, -0.090)], [0.034, 0.018, 0.011], GRAY, 5)
            t.bar([(x + side * 0.032, y - 0.12, 0.045), (x + side * 0.038, y - 0.175, -0.02), (x + side * 0.034, y - 0.180, -0.085)], [0.020, 0.012, 0.009], GRAY, 5)
    return t.skin


def meat_basket():
    """Legs of meat for a store, with leaves between them."""
    from .tools import _basket

    t = Thing("Load")
    _basket(t)
    t.lathe([(0.176, 0.150), (0.05, 0.158)], rgb("7E9B45"), 10, end=True)
    for i in range(5):
        a = math.tau * i / 5 + 0.3
        x, y = math.cos(a) * 0.088, math.sin(a) * 0.088
        t.skin.ball((x, y, 0.200), np.array((0.062, 0.062, 0.052)), t.bone, FIXED, MEAT if i % 2 else tuple(c * 1.12 for c in MEAT), sides=7, rows=4)
        t.rod((x * 1.25, y * 1.25, 0.218), (x * 2.05, y * 2.05, 0.262), 0.014, FAT, 5, 0.017)
    return t.skin
