"""What people eat from. It is a tool in the hand, and no load."""

import numpy as np

from kit.mesh import FIXED, rgb

from .thing import Thing

CLAY = rgb("C4683F")


def bowl():
    """It stays level in the hand, so the game turns it only with the body. The hand holds its side."""
    t = Thing("Tool")
    at = (0, -0.055, -0.01)
    t.lathe([(0.030, -0.030), (0.034, -0.024), (0.062, 0.002), (0.076, 0.030), (0.070, 0.030), (0.064, 0.020)], lambda r, i: tuple(c * (0.9 + 0.05 * r) for c in CLAY), 12, at=at, start=True, crease=(3, 4))
    t.lathe([(0.066, 0.020), (0.030, 0.022)], rgb("A8743A"), 12, at=at, end=True)
    for x, y, color in ((-0.025, 0.012, "D9843B"), (0.022, 0.02, "7F9A4A"), (0.012, -0.028, "D9843B")):
        t.skin.ball((at[0] + x, at[1] + y, at[2] + 0.022), np.array((0.013, 0.013, 0.008)), t.bone, FIXED, rgb(color), sides=6, rows=3)
    return t.skin
