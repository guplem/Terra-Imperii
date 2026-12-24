"""Weapons. The right hand holds one as a tool: it stands on z with an edge to -y, and the hand is at its origin.

A thing of the left hand sits in that hand in the same way in each movement: z goes to the thumb, -y to the fingers, and
x to the back of the hand. So a shield looks to x and its upper border is at +y.
"""

import math

import numpy as np

from kit.measure import LARGE_SHIELD, SHIELD_FRONT, bulge
from kit.mesh import FIXED, rgb
from kit.shade import bake

from .thing import Thing
from .tools import BREAD, DARK, EDGE, IRON, PALE, ROPE, WOOD

BRONZE, GOLD, RED = rgb("B98A3E"), rgb("D9AE5C"), rgb("A8432F")
CREAM, TEAL, BACK, LEATHER = rgb("EAD9B4"), rgb("5E7F8C"), rgb("9A734C"), rgb("6B472D")
FEATHER = rgb("EFE6D4")


def blade(t, rows, color, edge):
    """A blade with two edges and a ridge. A row is (height, half width, half thickness)."""
    rings = [[(thick, 0, z), (0, wide, z), (-thick, 0, z), (0, -wide, z)] for z, wide, thick in rows]
    # Each side has a light and a dark half, so that the ridge shows from far.
    t.loft(rings, lambda _, side: edge if side % 2 else color, flat=True, start=True, end=True)


def gladius():
    t = Thing("Tool")
    t.rod((0, 0, -0.058), (0, 0, 0.062), 0.015, rgb("D8C39C"), 7)
    for z in (-0.028, 0.0, 0.028):
        t.rod((0, 0, z - 0.005), (0, 0, z + 0.005), 0.018, rgb("BDA47A"), 7)
    t.skin.ball((0, 0, -0.076), np.array((0.026, 0.028, 0.024)), t.bone, FIXED, WOOD, sides=8, rows=3)
    t.box((0, 0, 0.074), (0.040, 0.092, 0.026), WOOD, 0.009)
    t.box((0, 0, 0.090), (0.034, 0.080, 0.008), BRONZE, 0.002)
    blade(t, [(0.092, 0.031, 0.010), (0.200, 0.027, 0.010), (0.330, 0.029, 0.009), (0.470, 0.032, 0.008), (0.545, 0.018, 0.006), (0.600, 0.002, 0.002)], IRON, EDGE)
    return t.skin


def training_sword():
    """The wooden sword of a recruit. It is thick and round, and the end is not sharp."""
    t = Thing("Tool")
    t.rod((0, 0, -0.065), (0, 0, 0.066), 0.016, LEATHER, 7)
    t.skin.ball((0, 0, -0.078), np.array((0.026, 0.028, 0.023)), t.bone, FIXED, PALE, sides=8, rows=3)
    t.box((0, 0, 0.076), (0.044, 0.110, 0.028), WOOD, 0.009)
    blade(t, [(0.088, 0.031, 0.016), (0.300, 0.032, 0.016), (0.500, 0.031, 0.015), (0.560, 0.020, 0.012), (0.585, 0.007, 0.006)], PALE, BREAD)
    return t.skin


def spear():
    """The hand holds it near the middle, so that the point and the foot have the same weight."""
    t = Thing("Tool")
    t.rod((0, 0, -0.86), (0, 0, 0.94), 0.016, WOOD, 7, 0.0135)
    t.rod((0, 0, -0.075), (0, 0, 0.075), 0.0220, LEATHER, 7)
    t.rod((0, 0, -0.98), (0, 0, -0.84), 0.004, IRON, 6, 0.020)
    t.rod((0, 0, 0.90), (0, 0, 1.00), 0.020, IRON, 7, 0.013)
    blade(t, [(0.985, 0.012, 0.010), (1.045, 0.037, 0.010), (1.110, 0.030, 0.008), (1.215, 0.002, 0.002)], IRON, EDGE)
    return t.skin


def arrow():
    """Its end is in the fingers, and its point goes to z."""
    t = Thing("Tool")
    t.rod((0, 0, -0.012), (0, 0, 0.690), 0.0065, PALE, 5)
    blade(t, [(0.680, 0.006, 0.006), (0.700, 0.017, 0.006), (0.755, 0.001, 0.001)], IRON, EDGE)
    for i in range(3):
        a = math.tau * i / 3 + math.pi / 2
        way = np.array((math.cos(a), math.sin(a), 0))
        points = [way * r + (0, 0, z) for r, z in ((0.004, 0.022), (0.030, 0.030), (0.030, 0.105), (0.004, 0.140))]
        color = RED if i == 0 else FEATHER
        t.skin.patch(points, t.bone, FIXED, color)
        t.skin.patch(points[::-1], t.bone, FIXED, color)
    return t.skin


# --- the left hand ---------------------------------------------------------------------------------------------------

SMALL = 0.31


def _sheet(t, high, low, wide, out, color, inside=False, columns=10, rows=1):
    """A bent piece of the large shield, `out` metres over its front."""
    rows = np.linspace(low, high, rows + 1)
    cells = np.linspace(-wide, wide, columns + 1) if np.isscalar(wide) else np.linspace(*wide, columns + 1)
    rings = [[(bulge(z) + out, y, z) for z in cells] for y in rows]
    t.loft(rings, color, closed=False, flip=not inside)


def large_shield():
    t = Thing("HandL")
    high, wide = LARGE_SHIELD
    _sheet(t, high, -high, wide, 0.0, RED, rows=2)
    _sheet(t, high, -high, wide, -0.022, BACK, inside=True, rows=2)
    # A border of bronze goes around. It bends at the same points as the front, so it sits on it with no gap.
    cells = np.linspace(-wide, wide, 11)
    around = [(y, z) for y, line in ((-high, cells), (high, cells[::-1])) for z in line]
    t.bar([(bulge(z) - 0.011, y, z) for y, z in around], 0.021, BRONZE, 6, closed=True)
    # A painted frame, and rays from the boss to the corners.
    for y in (high - 0.085, -high + 0.050):
        _sheet(t, y + 0.035, y, wide - 0.050, 0.006, GOLD)
    for side in (1, -1):
        edges = sorted((side * (wide - 0.050), side * (wide - 0.080)))
        _sheet(t, high - 0.050, -high + 0.050, edges, 0.0065, GOLD, columns=1)
    for up in (1, -1):
        for side in (1, -1):
            points = [(0.122, 0.055), (0.340, 0.165), (0.355, 0.185), (0.330, 0.190), (0.122, 0.088)]
            ray = [np.array((bulge(z) + 0.012, y * up, z * side)) for y, z in points]
            t.skin.patch(ray if up * side > 0 else ray[::-1], t.bone, FIXED, GOLD)
    _sheet(t, 0.115, -0.115, 0.105, 0.014, BRONZE, columns=4)
    _boss(t, SHIELD_FRONT + 0.012, 0.085, 0.065)
    t.rod((0.0, 0, -0.17), (0.0, 0, 0.17), 0.014, WOOD)
    for z in (-0.165, 0.165):
        t.rod((-0.010, 0, z), (bulge(z) - 0.015, 0, z), 0.018, DARK)
    return t.skin


def _boss(t, x, radius, deep):
    """A round cup of bronze that protects the hand."""
    rows = [(0.0, 1.0), (0.30, 0.95), (0.70, 0.72), (0.95, 0.34)]
    rings = [[(x + deep * out, math.sin(a) * radius * r, math.cos(a) * radius * r) for a in (math.tau * i / 10 for i in range(10))] for out, r in rows]
    t.loft(rings, GOLD, end=True, flip=True)


def small_shield():
    """A light round shield."""
    t = Thing("HandL")
    sides = 32

    def ring(radius, x):
        return [(x, math.sin(a) * radius, math.cos(a) * radius) for a in (math.tau * i / sides for i in range(sides))]

    def front(radius):
        return 0.080 - 0.035 * (radius / SMALL) ** 2

    bands = [(SMALL, 0.245, TEAL), (0.245, 0.205, CREAM), (0.205, 0.070, TEAL)]  # the boss hides the middle
    for outer, inner, color in bands:
        t.loft([ring(r, front(r)) for r in (outer, inner)], color, flip=True)
    t.loft([ring(r, front(r) - 0.020) for r in (SMALL, 0.16, 0.02)], BACK, end=True)
    t.bar(ring(SMALL, front(SMALL) - 0.010), 0.016, BRONZE, 5, closed=True)
    _boss(t, 0.078, 0.080, 0.060)
    t.rod((0.0, 0, -0.15), (0.0, 0, 0.15), 0.014, WOOD)
    for z in (-0.145, 0.145):
        t.rod((-0.010, 0, z), (front(0.15) - 0.012, 0, z), 0.018, DARK)
    return t.skin


BOW, BRACE = 0.62, 0.155  # half the height of the bow, and the way from the hand to its string
TIP = 0.60  # where the string meets the bow, over the hand
# A pull of `FULL_PULL` metres makes the bow this share deeper and lower. `Gear.cs` has the same five numbers.
FULL_PULL, DEEPER, LOWER = 0.5, 0.9, 0.16


def bow():
    """A bow of wood and horn with no string. The game draws the string, because the other hand pulls it."""
    t = Thing("HandL")
    # The height over the hand, the way to the string, and the radius.
    limb = [(0.09, 0.000, 0.019), (0.155, 0.004, 0.0185), (0.22, 0.012, 0.018), (0.30, 0.030, 0.0165), (0.38, 0.055, 0.015), (0.45, 0.084, 0.0135), (0.52, 0.115, 0.012), (0.57, 0.140, 0.011), (0.61, 0.153, 0.0095), (BOW + 0.03, 0.143, 0.008)]
    whole = [(-z, y, r) for z, y, r in limb[::-1]] + limb
    colors = [DARK] * 2 + [WOOD] * 7 + [LEATHER] + [WOOD] * 7 + [DARK] * 2
    t.bar([(0, y, z) for z, y, _ in whole], [r for *_, r in whole], lambda row, _: colors[row])
    for sign in (1, -1):
        t.rod((0, 0.0, 0.085 * sign), (0, 0.001, 0.105 * sign), 0.0225, ROPE, 6)
    return t.skin


def string():
    """One metre of string. The game makes it longer or shorter."""
    t = Thing("HandL")
    t.rod((0, 0, 0), (0, 0, 1), 0.0045, CREAM, 4)
    return t.skin


WEAPONS = {"Gladius": gladius, "TrainingSword": training_sword, "Spear": spear, "Arrow": arrow}
LEFT = {"LargeShield": large_shield, "SmallShield": small_shield, "Bow": bow, "String": string}


def make_weapon(name):
    skin = (WEAPONS | LEFT)[name]()
    bake(skin)
    return skin
