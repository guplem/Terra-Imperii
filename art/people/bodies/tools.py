"""What people hold. A tool stands on z with its head up and its blade to -y, and the right hand is at its origin.

A load stands on its origin: in the arms, or on the right shoulder.
"""

import math

import numpy as np

from kit.mesh import FIXED, rgb
from kit.shade import bake

from . import hunting
from .thing import Thing

WOOD, DARK, PALE = rgb("A67548"), rgb("6B472D"), rgb("CFA268")
IRON, EDGE = rgb("6E7074"), rgb("B4B8BA")
CLAY, STRAW, GRAIN, SACK = rgb("C4683F"), rgb("CFA44E"), rgb("E2B850"), rgb("CDB180")
BLOCK, BREAD, ROPE, BARK = rgb("DCCDAE"), rgb("C98A45"), rgb("C9B27C"), rgb("7B563B")

FLINT, FLINT_EDGE = rgb("8F887C"), rgb("C9C3B4")
IRON, IRON_EDGE = rgb("3F4147"), rgb("8B929B")
CORD = rgb("D9C08A")


def _lashing(t, low, high, wide):
    """A cord of leather or grass holds the head. It is what a player sees of a tool without metal."""
    turns = 4
    for i in range(turns):
        z = low + (high - low) * i / (turns - 1)
        t.rod((0, 0, z - 0.008), (0, 0, z + 0.008), wide, CORD if i % 2 else DARK, 7)


def axe(head=FLINT, edge=FLINT_EDGE):
    """A broad stone in the split end of a branch."""
    t = Thing("Tool")
    t.rod((0, 0, -0.40), (0, 0, 0.33), 0.017, WOOD, r2=0.021)
    t.plate([(-0.165, 0.325), (-0.180, 0.250), (-0.165, 0.180), (-0.030, 0.205), (0.060, 0.215), (0.070, 0.250), (0.060, 0.290), (-0.030, 0.300)], 0.058, head, edge)
    _lashing(t, 0.175, 0.325, 0.030)
    return t.skin


def pick(head=FLINT, edge=FLINT_EDGE):
    """A long stone with two points, across the handle."""
    t = Thing("Tool")
    t.rod((0, 0, -0.44), (0, 0, 0.37), 0.018, WOOD, r2=0.021)
    t.plate([(-0.300, 0.225), (-0.170, 0.262), (0.0, 0.272), (0.150, 0.265), (0.265, 0.232), (0.160, 0.335), (0.0, 0.356), (-0.170, 0.340)], 0.062, head, edge)
    _lashing(t, 0.250, 0.372, 0.034)
    return t.skin


def spade(leaf=PALE):
    """One board of hard wood: a long handle and a leaf that goes thin at its edge."""
    t = Thing("Tool")
    t.rod((0, 0, -0.52), (0, 0, 0.30), 0.017, WOOD, r2=0.021)
    t.rod((-0.065, 0, -0.52), (0.065, 0, -0.52), 0.016, DARK, 6)
    blade = [[(-w, -d, z), (w, -d, z), (w, d, z), (-w, d, z)] for w, d, z in ((0.030, 0.020, 0.27), (0.098, 0.020, 0.34), (0.105, 0.016, 0.48), (0.088, 0.010, 0.58), (0.040, 0.005, 0.635))]
    t.loft(blade, lambda r, i: PALE if r < 1 else leaf if r < 2 else tuple(c * 0.86 for c in leaf), flat=True, start=True, end=True)
    return t.skin


def hammer():
    """A mallet of wood, because the builders have it before any metal."""
    t = Thing("Tool")
    t.rod((0, 0, -0.10), (0, 0, 0.24), 0.014, WOOD)
    t.box((0, -0.008, 0.20), (0.070, 0.140, 0.075), PALE, 0.014)
    return t.skin


def _hoe(color, edge):
    t = Thing("Tool")
    t.rod((0, 0, -0.50), (0, 0, 0.66), 0.016, WOOD, r2=0.018)
    _lashing(t, 0.605, 0.675, 0.028)
    blade = [[(-0.030, -0.015, 0.660), (0.030, -0.015, 0.660), (0.030, -0.010, 0.645), (-0.030, -0.010, 0.645)], [(-0.075, -0.190, 0.570), (0.075, -0.190, 0.570), (0.075, -0.188, 0.564), (-0.075, -0.188, 0.564)]]
    t.loft(blade, edge, flat=True, end=True, flip=True)
    t.loft(blade, color, flat=True, end=True)
    return t.skin


def hoe():
    return _hoe(FLINT, FLINT_EDGE)


def wood_hoe():
    return _hoe(PALE, WOOD)


def _sickle(color, teeth):
    """A curved branch. In the better one, small sharp stones sit along its inner side."""
    t = Thing("Tool")
    t.rod((0, 0, -0.075), (0, 0, 0.065), 0.016, WOOD)
    middle, wide = [], []
    for i in range(14):
        a = math.radians(-20 + 200 * i / 13)
        # The blade is widest in its middle, and it ends in a point.
        w = 0.004 if i == 13 else 0.046 * math.sin(math.pi * (0.22 + 0.78 * (1 - i / 13) * 0.9))
        middle.append((0, -0.125 + math.cos(a) * (0.125 - w / 2), 0.105 + math.sin(a) * (0.150 - w / 2)))
        wide.append((w, 0.017))
    t.bar(middle, wide, color, up=(1, 0, 0))
    if teeth:
        for i in range(2, 12):
            a = math.radians(-20 + 200 * i / 13)
            out, inside = (0, -0.125 + math.cos(a) * 0.092, 0.105 + math.sin(a) * 0.112), (0, -0.125 + math.cos(a) * 0.060, 0.105 + math.sin(a) * 0.075)
            t.rod(out, inside, 0.014, teeth, 4, 0.004)
    return t.skin


def sickle():
    return _sickle(WOOD, FLINT_EDGE)


def wood_sickle():
    return _sickle(PALE, None)


def stone():
    """A sharp stone in the closed hand, for a person with no axe. Its edge is before the fingers."""
    t = Thing("Tool")
    t.loft([[(x * w, y, z * w) for x, z in ((-0.034, -0.050), (0.030, -0.062), (0.044, 0.006), (0.024, 0.066), (-0.030, 0.052), (-0.046, -0.004))] for y, w in ((0.030, 0.55), (-0.010, 1.0), (-0.060, 0.95), (-0.105, 0.34))], lambda r, i: tuple(c * (0.86 + 0.09 * ((r + i) % 3)) for c in FLINT), flat=True, start=True, end=True)
    return t.skin


def bucket():
    t = Thing("Tool")
    # It hangs to -y, because the fingers of a hand that hangs point down.
    def ring(y, r, sides=9):
        return [(math.sin(a) * r, y, math.cos(a) * r) for a in (math.tau * i / sides for i in range(sides))]

    t.loft([ring(-0.42, 0.100), ring(-0.36, 0.108), ring(-0.17, 0.130)], lambda r, i: PALE if i % 2 else WOOD, start=True, flip=True)
    t.loft([ring(-0.172, 0.118), ring(-0.36, 0.098)], DARK, end=True, flip=True)
    # Each hoop begins and ends on the wood, so no gap shows below it.
    for y, low, high in ((-0.225, 0.1235, 0.126), (-0.375, 0.106, 0.1085)):
        t.loft([ring(y, low), ring(y, low + 0.007), ring(y + 0.022, high + 0.007), ring(y + 0.022, high)], IRON, flip=True, crease=(1, 2))
    t.path([(0, -0.18, -0.128), (0, -0.05, -0.085), (0, 0.0, -0.035), (0, 0.0, 0.035), (0, -0.05, 0.085), (0, -0.18, 0.128)], 0.008, ROPE)
    return t.skin


def bread():
    t = Thing("Tool")
    t.skin.ball((0, -0.012, 0.0), np.array((0.040, 0.048, 0.098)), t.bone, FIXED, BREAD, sides=7, rows=5)
    return t.skin


def bowl():
    """It stays level in the hand, so the game turns it only with the body. The hand holds its side."""
    t = Thing("Tool")
    at = (0, -0.055, -0.01)
    t.lathe([(0.030, -0.030), (0.034, -0.024), (0.062, 0.002), (0.076, 0.030), (0.070, 0.030), (0.064, 0.020)], lambda r, i: tuple(c * (0.9 + 0.05 * r) for c in CLAY), 12, at=at, start=True, crease=(3, 4))
    t.lathe([(0.066, 0.020), (0.030, 0.022)], rgb("A8743A"), 12, at=at, end=True)
    for x, y, color in ((-0.025, 0.012, "D9843B"), (0.022, 0.02, "7F9A4A"), (0.012, -0.028, "D9843B")):
        t.skin.ball((at[0] + x, at[1] + y, at[2] + 0.022), np.array((0.013, 0.013, 0.008)), t.bone, FIXED, rgb(color), sides=6, rows=3)
    return t.skin


def rope():
    """The rope of a well: it hangs down through the hands."""
    t = Thing("Tool")
    t.bar([(0, 0, -0.95 + i * 0.175) for i in range(10)], 0.012, lambda i, _: ROPE if i % 2 else rgb("B79E68"), 5)
    return t.skin


AXE_CUT = 0.24


def log():
    t = Thing("Load")
    sides, r = 8, 0.105

    def ring(y, size, cut=0.0):
        # `cut` makes the end slanted, as an axe leaves it. The pale wood faces the head of the person who carries it.
        points = []
        for a in (math.tau * i / sides for i in range(sides)):
            x, z = math.sin(a) * size, -math.cos(a) * size
            points.append((x, y + cut * (0.5 + (0.9 * x + 0.4 * z) / (2 * r)), r + z))
        return points

    t.loft([ring(0.72, r * 0.94), ring(0.25, r), ring(-0.30, r * 0.97), ring(-0.78, r * 1.04, AXE_CUT)], lambda k, i: tuple(c * (0.92 + 0.13 * ((i + k) % 2)) for c in BARK), flat=True)
    for y, size, turned in ((0.72, r * 0.94, True), (-0.78, r * 1.04, False)):
        for share, color in ((1.0, PALE), (0.62, rgb("B4854E")), (0.30, PALE)):
            # Rings nearer than 5 mm flicker from far away.
            out = (1 - share) * (0.0175 if turned else -0.0265)
            points = ring(y + out, size * share, 0.0 if turned else AXE_CUT)
            t.skin.patch(points[::-1] if turned else points, t.bone, FIXED, color)
    t.rod((0.07, -0.35, r + 0.07), (0.12, -0.42, r + 0.13), 0.022, BARK, 5, 0.016)
    return t.skin


def block():
    t = Thing("Load")
    t.box((0, 0, 0.125), (0.40, 0.27, 0.25), BLOCK, 0.022)
    return t.skin


def sack():
    t = Thing("Load")
    rows = [(0.40, 0.030, 0.10), (0.36, 0.105, 0.085), (0.22, 0.158, 0.085), (0.02, 0.150, 0.110), (-0.18, 0.150, 0.075), (-0.32, 0.105, 0.030), (-0.37, 0.045, 0.020)]
    sides = 9
    rings = []
    for y, size, z in rows:
        rings.append([(math.sin(a) * size, y, z - math.cos(a) * size * 0.72) for a in (math.tau * i / sides for i in range(sides))])
    t.loft(rings, lambda r, i: tuple(c * (0.94 + 0.08 * (i % 2)) for c in SACK), start=True, end=True)
    ear = [[(math.sin(a) * s, y, 0.02 - math.cos(a) * s) for a in (math.tau * i / 6 for i in range(6))] for y, s in ((-0.35, 0.030), (-0.375, 0.024), (-0.43, 0.050))]
    t.loft(ear, SACK, end=True)
    return t.skin


def _basket(t):
    profile = [(0.135, 0.0), (0.165, 0.07), (0.190, 0.165), (0.198, 0.185), (0.180, 0.185), (0.170, 0.150)]
    t.lathe(profile, lambda r, i: tuple(c * (0.86 + 0.18 * ((r + i) % 2)) for c in STRAW), 11, start=True, crease=(3, 4))


def basket():
    """With grain."""
    t = Thing("Load")
    _basket(t)
    t.lathe([(0.172, 0.150), (0.120, 0.195), (0.045, 0.225)], GRAIN, 9, end=True)
    return t.skin


def bread_basket():
    t = Thing("Load")
    _basket(t)
    t.lathe([(0.172, 0.140), (0.05, 0.150)], rgb("EFE3C8"), 9, end=True)
    for x, y, z, turn in ((-0.07, -0.05, 0.185, 0.3), (0.07, -0.06, 0.185, -0.5), (0.0, 0.07, 0.190, 1.4), (0.01, -0.01, 0.235, 0.9)):
        def lean(p, turn=turn):
            return np.array((p[0] * math.cos(turn) - p[1] * math.sin(turn), p[0] * math.sin(turn) + p[1] * math.cos(turn), p[2]))

        t.skin.ball((x, y, z), np.array((0.095, 0.058, 0.045)), t.bone, FIXED, BREAD, sides=7, rows=3, turn=lean)
    return t.skin


def _heap(t, colors, size, seed, layers=((0.115, 9, 0.150), (0.060, 6, 0.185), (0.0, 1, 0.215))):
    """Many small things on top of a basket."""
    rng = np.random.default_rng(seed)
    t.lathe([(0.172, 0.140), (0.10, 0.165), (0.03, 0.180)], tuple(v * 0.72 for v in colors[0]), 9, end=True)
    for wide, count, z in layers:
        for i in range(count):
            a = math.tau * (i + rng.uniform(-0.2, 0.2)) / count + z * 9
            t.skin.ball((math.cos(a) * wide, math.sin(a) * wide, z), np.array(size) * rng.uniform(0.85, 1.15), t.bone, FIXED, colors[i % len(colors)], sides=6, rows=3)


def berry_basket():
    t = Thing("Load")
    _basket(t)
    _heap(t, (rgb("B02A3C"), rgb("8E1F45"), rgb("C8402F")), (0.034, 0.034, 0.032), 3)
    return t.skin


def greens_basket():
    """Leaves, roots and some eggs."""
    t = Thing("Load")
    _basket(t)
    _heap(t, (rgb("6E9B3C"), rgb("86B04A"), rgb("5A8636")), (0.060, 0.046, 0.030), 5)
    for x, y in ((-0.045, -0.075), (0.02, -0.105), (0.055, -0.045)):
        t.skin.ball((x, y, 0.212), np.array((0.025, 0.031, 0.024)), t.bone, FIXED, rgb("F1E4C9"), sides=7, rows=4)
    return t.skin


def stone_basket():
    """Small stones that a hand can pick up."""
    t = Thing("Load")
    _basket(t)
    _heap(t, (rgb("B9AE99"), rgb("9C9282"), rgb("CDC2AB")), (0.060, 0.050, 0.040), 8, ((0.105, 7, 0.155), (0.045, 4, 0.200)))
    return t.skin


def clay_basket():
    """Wet lumps of red clay, as the spade cut them."""
    t = Thing("Load")
    _basket(t)
    _heap(t, (rgb("B0573A"), rgb("9A4A30"), rgb("C06B4A")), (0.066, 0.056, 0.040), 9, ((0.095, 6, 0.158), (0.035, 3, 0.200)))
    return t.skin


def bricks():
    """Bricks on a small board, and two round tiles of a roof on top."""
    t = Thing("Load")
    t.box((0, 0, 0.012), (0.44, 0.30, 0.024), PALE, 0.004)
    shades = (rgb("B9633F"), rgb("C8754D"), rgb("A85436"), rgb("D08760"))
    for layer in range(3):
        for i in range(3 if layer % 2 == 0 else 2):
            x, y, w, d = ((i - 1) * 0.134, 0, 0.128, 0.26) if layer % 2 == 0 else (0, (i - 0.5) * 0.134, 0.27 * 1.45, 0.128)
            t.box((x, y, 0.052 + layer * 0.056), (w, d, 0.050), shades[(layer * 3 + i) % 4], 0.004)
    for i, x in enumerate((-0.095, 0.095)):
        ring = [(x + math.cos(a) * 0.088, math.sin(a) * 0.085) for a in (math.pi - math.pi * k / 7 for k in range(8))]
        t.loft([[(u, y, 0.193 + v) for u, v in ring] for y in (-0.15, 0.15)], shades[i], flat=True, start=True, end=True)
    return t.skin


HOME = 1.18


def _home(content):
    """The wide basket of a home keeper. `content` puts the goods into it."""
    t = Thing("Load")
    profile = [(0.140, 0.0), (0.172, 0.07), (0.196, 0.165), (0.204, 0.190), (0.186, 0.190), (0.174, 0.150)]
    t.lathe([(r * HOME, z * HOME) for r, z in profile], lambda r, i: tuple(c * (0.84 + 0.2 * ((r + i) % 2)) for c in STRAW), 12, start=True, crease=(3, 4))
    # The rim is one dark rope, so this basket is not the one of a gatherer.
    t.bar([(math.sin(a) * 0.195 * HOME, math.cos(a) * 0.195 * HOME, 0.190 * HOME) for a in (math.tau * i / 14 for i in range(14))], 0.013, rgb("8A6A3C"), 5, closed=True)
    content(t)
    return t.skin


def _cloth(t, z=0.150):
    t.lathe([(0.176 * HOME, z * HOME), (0.05, z * HOME + 0.012)], rgb("EFE3C8"), 10, end=True)


def _loaves(t, places):
    for x, y, z, turn in places:
        def lean(p, turn=turn):
            return np.array((p[0] * math.cos(turn) - p[1] * math.sin(turn), p[0] * math.sin(turn) + p[1] * math.cos(turn), p[2]))

        t.skin.ball((x, y, z), np.array((0.095, 0.058, 0.045)), t.bone, FIXED, BREAD, sides=7, rows=3, turn=lean)


def _fresh(t, x, y, z):
    """A few leaves and berries at one side."""
    rng = np.random.default_rng(6)
    for i in range(7):
        a = math.tau * i / 7
        color = rgb("6E9B3C") if i % 2 else rgb("86B04A")
        t.skin.ball((x + math.cos(a) * 0.055, y + math.sin(a) * 0.055, z + rng.uniform(-0.01, 0.015)), np.array((0.052, 0.040, 0.030)), t.bone, FIXED, color, sides=6, rows=3)
    for i in range(5):
        a = math.tau * i / 5 + 0.4
        t.skin.ball((x + math.cos(a) * 0.028, y + math.sin(a) * 0.028, z + 0.038), np.array((0.022, 0.022, 0.021)), t.bone, FIXED, rgb("B02A3C"), sides=6, rows=3)


def _split_logs(t):
    """Two pieces of firewood stand in the basket and lean out to one side."""
    for x, y, lean, turn in ((0.075, -0.02, 0.10, 0.3), (0.085, 0.085, 0.13, 1.5)):
        foot, head = np.array((x, y, 0.06)), np.array((x + lean, y * 1.2, 0.52))
        t.rod(tuple(foot), tuple(head), 0.052, lambda r, i: BARK if i % 3 else PALE, 6, 0.050)
        t.rod(tuple(head), tuple(head + (head - foot) * 0.012), 0.040, PALE, 6, 0.036)


def empty_basket():
    return _home(lambda t: t.lathe([(0.160 * HOME, 0.045), (0.05, 0.040)], tuple(c * 0.55 for c in STRAW), 10, end=True))


def home_food():
    """Bread, leaves and berries for a family."""
    def content(t):
        _cloth(t)
        _loaves(t, ((-0.09, -0.04, 0.215, 0.3), (-0.02, -0.12, 0.215, -0.2), (-0.05, 0.07, 0.220, 1.2), (-0.05, -0.02, 0.265, 0.8)))
        _fresh(t, 0.09, 0.04, 0.215)
    return _home(content)


def home_grain():
    """A small sack of grain, with leaves and berries."""
    def content(t):
        _cloth(t)
        t.lathe([(0.105, 0.150), (0.118, 0.215), (0.090, 0.275), (0.035, 0.300), (0.028, 0.312), (0.052, 0.345)], lambda r, i: tuple(c * (0.94 + 0.08 * (i % 2)) for c in SACK), 9, end=True)
        _fresh(t, 0.13, 0.05, 0.210)
    return _home(content)


def home_wood():
    """Firewood and bread in one walk."""
    def content(t):
        _cloth(t)
        _split_logs(t)
        _loaves(t, ((-0.10, -0.05, 0.215, 0.3), (-0.02, -0.13, 0.215, -0.2), (-0.08, 0.07, 0.220, 1.2)))
    return _home(content)


def straw():
    """A bundle with a rope around its middle. It lies across the arms, and single stalks stick out."""
    t = Thing("Load")
    sides, rows = 10, ((-0.40, 0.108), (-0.10, 0.090), (0.0, 0.076), (0.10, 0.090), (0.40, 0.110))
    rings = [[(x, math.cos(a) * size, 0.115 + math.sin(a) * size * 0.88) for a in (math.tau * i / sides for i in range(sides))] for x, size in rows]
    light, dark = np.array(rgb("E6C67C")), np.array(rgb("B08A4A"))
    t.loft(rings, lambda r, i: tuple(dark + (light - dark) * ((i * 7 + r) % 4) / 3), start=True, end=True)
    rng = np.random.default_rng(12)
    for i in range(26):
        a, wide, side = i * 2.4, 0.1 * math.sqrt((i + 0.5) / 26), 1 if i % 2 else -1
        y, z = math.cos(a) * wide, math.sin(a) * wide * 0.88
        t.rod((side * 0.37, y, 0.115 + z), (side * (0.44 + rng.uniform(0, 0.09)), y * 1.25, 0.115 + z * 1.25), 0.012, tuple(light * rng.uniform(0.8, 1.05)), sides=3, r2=0.004)
    rope = [(0.0, math.cos(a) * 0.084, 0.115 + math.sin(a) * 0.076) for a in (math.tau * i / 10 for i in range(10))]
    t.bar(rope, 0.012, rgb("8A6A3C"), 5, closed=True)
    return t.skin


def amphora():
    """A jar with water, wine or oil."""
    t = Thing("Load")
    shape = [(0.045, 0.0), (0.055, 0.02), (0.130, 0.17), (0.150, 0.272), (0.155, 0.30), (0.148, 0.328), (0.130, 0.40), (0.060, 0.455), (0.048, 0.52), (0.070, 0.545), (0.045, 0.545), (0.040, 0.50)]
    t.lathe(shape, lambda row, _: rgb("8F4133") if row in (3, 4) else CLAY, 10, start=True, end=True, crease=(8, 9, 10))
    for sign in (1, -1):
        t.path([(x * sign, 0, z) for x, z in ((0.050, 0.508), (0.084, 0.512), (0.110, 0.502), (0.126, 0.479), (0.130, 0.446), (0.126, 0.395))], 0.012, CLAY, 5)
    return t.skin


TOOLS = {"Axe": axe, "Pick": pick, "Hammer": hammer, "Hoe": hoe, "Sickle": sickle, "Bucket": bucket, "Bread": bread, "Bowl": bowl, "Rope": rope, "Stone": stone, "Spade": spade, "WoodHoe": wood_hoe, "WoodSickle": wood_sickle, "IronAxe": lambda: axe(IRON, IRON_EDGE), "IronPick": lambda: pick(IRON, IRON_EDGE), "IronSpade": lambda: spade(IRON_EDGE), "IronHoe": lambda: _hoe(IRON, IRON_EDGE), "IronSickle": lambda: _sickle(IRON, IRON_EDGE), "WoodSpear": hunting.wood_spear, "StoneSpear": hunting.stone_spear}
LOADS = {"Log": log, "Sack": sack, "Amphora": amphora, "Block": block, "Basket": basket, "BreadBasket": bread_basket, "BerryBasket": berry_basket, "GreensBasket": greens_basket, "StoneBasket": stone_basket, "ClayBasket": clay_basket, "Bricks": bricks, "Straw": straw, "EmptyBasket": empty_basket, "HomeFood": home_food, "HomeGrain": home_grain, "HomeWood": home_wood, "MeatBasket": hunting.meat_basket, "Deer": hunting.deer, "Rabbits": hunting.rabbits, "WildPig": hunting.wild_pig}
SHOULDER = ("Log", "Sack", "Amphora", "Deer", "WildPig")


def make_thing(name):
    skin = (TOOLS | LOADS)[name]()
    bake(skin)
    return skin
