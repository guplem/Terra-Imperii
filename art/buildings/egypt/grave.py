"""An Egyptian grave: a small pyramid of white mud brick, with a dark tip, a painted stone and gifts.

The builders of the royal tombs had such pyramids over their own graves. It has the same three pieces as `../grave.py`:
`Mound`, `Stone` and `Far`.
"""

import math

from shared import palette as e

SIDE, TALL, BACK = 1.02, 1.38, 0.28


def build(m):
    _mound(m.piece("Mound"))
    _stone(m.piece("Stone"))
    _far(m.piece("Far"))


def _mound(p):
    """A floor of mud brick, and a mat before it."""
    p.box(0, BACK - 0.06, -0.12, 1.3, 1.26, 0.2, [e.MUD, e.MUD_PALE], bevel=0.03, jitter=0.01)
    p.box(0, -0.58, -0.1, 0.72, 0.36, 0.125, [e.MUD_DARK, e.MUD], bevel=0.02)


def _pyramid(p, side, tall, low, color, cap):
    """Four sides that lean to one point. The top is a stone of its own."""
    cut = 0.76
    ring = lambda k: [(x * side / 2 * (1 - k), BACK + y * side / 2 * (1 - k), low + tall * k) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    base, neck = ring(0), ring(cut)
    top = (0, BACK, low + tall)
    for i in range(4):
        j = (i + 1) % 4
        p.face([base[i], base[j], neck[j], neck[i]], color)
        p.face([neck[i], neck[j], top], cap)


def _stone(p):
    _pyramid(p, SIDE, TALL, 0.06, e.LIME, e.DARK_STONE[0])
    # The painted stone stands upright in the side that leans.
    y = BACK - SIDE / 2 - 0.02
    p.box(0, y + 0.13, 0.06, 0.44, 0.24, 0.46, e.SANDSTONE, bevel=0.02)
    face = y + 0.006
    arch = [(-0.16, 0.12), (0.16, 0.12), (0.16, 0.36)] + [(math.cos(math.pi * i / 6) * 0.16, 0.36 + math.sin(math.pi * i / 6) * 0.11) for i in range(1, 6)] + [(-0.16, 0.36)]
    p.face([(x, face, z) for x, z in arch], e.LIME)
    p.face([(x * 0.8, face - 0.006, 0.36 + (z - 0.36) * 0.75) for x, z in arch[2:]], e.BLUE)
    for row in range(3):
        z = 0.17 + row * 0.06
        p.face([(-0.12, face - 0.006, z), (0.12, face - 0.006, z), (0.12, face - 0.006, z + 0.026), (-0.12, face - 0.006, z + 0.026)], e.RED if row == 2 else e.MUD_DARK)
    # Bread, a jar of beer and a lotus for the dead.
    p.lathe(-0.2, -0.56, 0.02, [(0.05, 0), (0.085, 0.09), (0.05, 0.19), (0.055, 0.23)], e.CLAY, sides=8)
    for x, z in ((0.1, 0.03), (0.22, 0.03), (0.16, 0.09)):
        p.lump(x, -0.57, z + 0.02, (0.13, 0.1, 0.07), e.BREAD, sides=7, rough=0.08, smooth=True, small=True)


def _far(p):
    p.box(0, BACK - 0.06, -0.12, 1.3, 1.26, 0.2, e.MUD, bevel=0.0)
    _pyramid(p, SIDE, TALL, 0.06, e.LIME, e.DARK_STONE[0])
    p.box(0, BACK - SIDE / 2 + 0.11, 0.06, 0.44, 0.24, 0.46, e.SANDSTONE[1], bevel=0.0)
