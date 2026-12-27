"""What fills a Celtic house: iron and bronze, dark pots, checked cloth, furs and salted meat."""

import math

from kit import furniture, props

from . import palette as p


def pot(part, x, y, z, size=0.4, color=None, band=p.RED, fill=None, sides=8):
    """A round pot with a narrow foot. The good ones have painted bands."""
    s, shade = size, part.pick(color or p.POT)
    tones = [shade, shade, band or shade, shade]
    part.lathe(x, y, z, [(0.22 * s, 0), (0.48 * s, 0.42 * s), (0.47 * s, 0.6 * s), (0.4 * s, 0.76 * s), (0.44 * s, 0.98 * s)], lambda r, _s: tones[min(r + 1, 3)] if r else shade, sides=sides, top=False)
    part.lathe(x, y, z + 0.84 * s, [(0.4 * s, 0), (0.1 * s, 0.14 * s if fill else 0.01)], fill or p.SOOT, sides=sides)


def cauldron(part, x, y, z, size=0.6, fill=p.SOOT):
    """Bronze with an iron rim and two rings."""
    s = size
    part.lathe(x, y, z, [(0.16 * s, 0), (0.42 * s, 0.16 * s), (0.5 * s, 0.4 * s), (0.46 * s, 0.62 * s)], p.BRONZE, sides=10, bottom=True, top=False)
    part.lathe(x, y, z + 0.6 * s, [(0.47 * s, 0), (0.53 * s, 0.02 * s), (0.53 * s, 0.09 * s), (0.44 * s, 0.1 * s)], p.IRON, sides=10, smooth=False, top=False)
    part.lathe(x, y, z + 0.58 * s, [(0.47 * s, 0), (0.1 * s, 0.03 * s)], fill, sides=10)


def tripod(part, x, y, z, high=1.35, wide=0.62, pan=0.55, fill=p.SOOT):
    """Three poles, a chain and a cauldron over the fire."""
    for i in range(3):
        a = math.tau * (i / 3 + 0.25)
        part.rod((x + math.cos(a) * wide, y + math.sin(a) * wide, z), (x - math.cos(a) * 0.05, y - math.sin(a) * 0.05, z + high + 0.08), 0.028, p.IRON, sides=5)
    part.beam((x, y, z + 0.42 + pan * 0.6), (x, y, z + high), 0.025, 0.025, p.IRON, up=(0, 1, 0), ends=False)
    cauldron(part, x, y, z + 0.42, pan, fill)


def firedog(part, x, y, z, w=0.9, turn=0.0):
    """An iron stand for wood and spits. Its ends are the heads of oxen."""
    with part.placed(x, y, z, turn=turn):
        part.beam((-w / 2, 0, 0.2), (w / 2, 0, 0.2), 0.05, 0.05, p.IRON)
        for k in (-1, 1):
            part.box(k * w / 2, 0, 0, 0.06, 0.06, 0.62, p.IRON, bevel=0.0)
            part.box(k * (w / 2 + 0.05), 0, 0.56, 0.2, 0.09, 0.1, p.IRON, bevel=0.0, bottom=True)
            for side in (-1, 1):
                part.beam((k * w / 2, side * 0.03, 0.64), (k * (w / 2 + 0.02), side * 0.13, 0.78), 0.03, 0.03, p.IRON)


def bed(part, x, y, z, blanket=p.MADDER, stripe=p.WELD, w=0.92, length=1.95, turn=0.0, fur=False):
    """A low frame of oak with straw, a fur or a checked blanket. The head is at +y."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            part.box(sx * (w / 2 - 0.05), 0, 0, 0.1, length, 0.3, p.OAK, bevel=0.0)
        for sy in (-1, 1):
            part.box(0, sy * (length / 2 - 0.05), 0, w - 0.2, 0.1, 0.36 if sy < 0 else 0.56, p.OAK, bevel=0.0)
        part.box(0, 0, 0.05, w - 0.2, length - 0.2, 0.3, p.STRAW, bevel=0.05)
        part.box(0, length / 2 - 0.36, 0.33, w * 0.62, 0.34, 0.14, p.WOOL, bevel=0.05)
        checked(part, 0, -length * 0.13, 0.33, w + 0.02, length * 0.6, 0.1, blanket, stripe)
        if fur:
            part.lump(0.04, -length * 0.3, 0.41, (w * 1.04, 0.8, 0.17), p.WOOL, sides=8, rough=0.16, small=True)


def checked(part, x, y, z, w, d, h, color, stripe, across=2, along=3):
    """A thick blanket with the stripes of a cloak (*sagum*) in both ways."""
    part.box(x, y, z, w, d, h, color, bevel=0.03)
    for i in range(across):
        part.box(x + w * ((i + 0.5) / across - 0.5), y, z + 0.012, 0.075, d + 0.012, h, stripe, bevel=0.0)
    for i in range(along):
        part.box(x, y + d * ((i + 0.5) / along - 0.5), z + 0.006, w + 0.024, 0.075, h, stripe, bevel=0.0)


def hanging(part, x, y, top, w, h, colors=(p.MADDER, p.WELD), nx=5, nz=6, thick=0.05):
    """Checked cloth that hangs down. colors holds the ground and the stripe."""
    ground, stripe = colors
    both = tuple((a + b) / 2 for a, b in zip(ground, stripe))
    shades = [part.pick(tone, 0.0) for tone in (ground, both, stripe)]
    r = part.rng
    wave = [0.03 * math.sin(i * 2.2 + r.uniform(0, 1)) for i in range(nx + 1)]
    with part.solid():
        for i in range(nx):
            for j in range(nz):
                shade = shades[(i % 2) + (j % 2)]
                x0, x1 = x - w / 2 + w * i / nx, x - w / 2 + w * (i + 1) / nx
                z1, z0 = top - h * j / nz, top - h * (j + 1) / nz
                f0, f1 = j / nz, (j + 1) / nz
                quad = [(x0, y - thick / 2 + wave[i] * f1, z0), (x1, y - thick / 2 + wave[i + 1] * f1, z0), (x1, y - thick / 2 + wave[i + 1] * f0, z1), (x0, y - thick / 2 + wave[i] * f0, z1)]
                part.face(quad, shade)
                part.face([(a, b + thick, c) for a, b, c in quad][::-1], tuple(v * 0.9 for v in shade))


def quern(part, x, y, z):
    """The turning millstones, on a low block with the flour around them."""
    part.lathe(x, y, z, [(0.4, 0), (0.4, 0.16), (0.36, 0.2)], p.OAK[0], sides=10, smooth=False)
    part.lathe(x, y, z + 0.2, [(0.35, 0), (0.12, 0.015)], p.WOOL, sides=10)
    part.lathe(x, y, z + 0.2, [(0.27, 0), (0.28, 0.13)], p.GRANITE[1], sides=10, smooth=False)
    part.lathe(x, y, z + 0.34, [(0.27, 0), (0.24, 0.14), (0.07, 0.16)], p.GRANITE[0], sides=10, smooth=False)
    part.box(x + 0.17, y - 0.08, z + 0.46, 0.045, 0.045, 0.24, p.PALE_OAK, bevel=0.0)


def bucket(part, x, y, z, size=0.38, fill=p.WATER):
    """Oak staves with bands and a handle of bronze."""
    s = size
    part.lathe(x, y, z, [(0.42 * s, 0), (0.47 * s, 0.9 * s)], p.PALE_OAK[1], sides=9, smooth=False, top=False)
    for level in (0.14, 0.66):
        part.lathe(x, y, z + level * s, [(0.45 * s, 0), (0.5 * s, 0.01), (0.5 * s, 0.13 * s), (0.45 * s, 0.14 * s)], p.BRONZE, sides=9, smooth=False, top=False)
    part.lathe(x, y, z + 0.76 * s, [(0.46 * s, 0), (0.1 * s, 0.01)], fill, sides=9)
    part.bar([(x + a * s, y, z + up * s) for a, up in ((-0.46, 0.85), (-0.33, 1.17), (0, 1.3), (0.33, 1.17), (0.46, 0.85))], (0.025, 0.025), p.BRONZE, up=(0, 1, 0), ends=False)


def barrel(part, x, y, z, size=0.95, lying=False, turn=0.0):
    """The barrel is a thing of Gaul: oak staves in hoops of hazel."""
    s = size
    with part.placed(x, y, z + (0.37 * s if lying else 0), turn=turn, tilt=90 if lying else 0):
        with part.placed(0, 0, -s / 2 if lying else 0):
            part.lathe(0, 0, 0, [(0.28 * s, 0), (0.36 * s, 0.32 * s), (0.36 * s, 0.68 * s), (0.28 * s, s)], lambda _r, i: p.PALE_OAK[i % 3], sides=9, smooth=False, bottom=lying)
            for level, k in ((0.1, 0.31), (0.8, 0.335)):
                part.lathe(0, 0, level * s, [(k * s, 0), ((k + 0.022) * s, 0.01), ((k + 0.022) * s, 0.07 * s), (k * s, 0.08 * s)], p.WITHY[2], sides=9, smooth=False, top=False)


def table(part, x, y, z, w=1.4, d=0.6, h=0.42, turn=0.0):
    """The low wooden table of a feast. People sit on straw around it."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, h - 0.08, w, d, 0.08, p.PALE_OAK, bevel=0.025, bottom=True)
        for sx in (-1, 1):
            part.box(sx * (w / 2 - 0.16), 0, 0, 0.1, d * 0.72, h - 0.08, p.OAK, bevel=0.0)


def log_seat(part, x, y, z, size=0.4, h=0.4):
    part.rod((x, y, z), (x, y, z + h), size / 2, p.BARK, sides=8, end_color=p.PALE_OAK[1])


def ham(part, x, y, top, size=0.5):
    """Salted pork on a rope."""
    part.beam((x, y, top - 0.14), (x, y, top), 0.02, 0.02, p.WOOL, up=(0, 1, 0), ends=False)
    part.lathe(x, y, top - 0.12 - size, [(0.03, 0), (size * 0.27, size * 0.2), (size * 0.24, size * 0.52), (0.05, size)], part.pick(p.MEAT), sides=6)


def herbs(part, x, y, top, color=None):
    part.lathe(x, y, top - 0.42, [(0.02, 0), (0.1, 0.1), (0.06, 0.32), (0.02, 0.42)], color or part.pick(p.LEAF), sides=5)


def hides(part, x, y, z, w=1.1, d=1.4, turn=0.0):
    """A fur on the floor: thick, with a dark edge and a light middle, so that nobody takes it for a shadow."""
    with part.placed(x, y, z, turn=turn):
        shape = [(-0.3, -0.5), (0.3, -0.5), (0.5, -0.32), (0.36, 0.0), (0.5, 0.36), (0.16, 0.42), (0, 0.55), (-0.16, 0.42), (-0.5, 0.36), (-0.36, 0.0), (-0.5, -0.32)]
        with part.solid():
            low, high = ([(a * w * k, b * d * k, h) for a, b in shape] for k, h in ((1.0, 0.0), (0.93, 0.05)))
            part.loft([low, high], p.FUR[2], smooth=False)
        part.face([(a * w * 0.68, b * d * 0.74, 0.064) for a, b in shape], p.HIDE)


def chest(part, x, y, z, w=0.85, turn=0.0, color=p.OAK):
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, w, 0.48, 0.42, color, bevel=0.0)
        part.box(0, 0, 0.42, w + 0.05, 0.53, 0.1, color, bevel=0.04, bottom=True)
        for k in (-0.3, 0.3):
            part.box(k * w, 0, 0.004, 0.06, 0.56, 0.53, p.IRON, bevel=0.0)


def shelf(part, x, y, z, w=1.3, h=1.2, rows=3, turn=0.0, thing=None):
    furniture.shelf(part, x, y, z, w=w, h=h, d=0.32, rows=rows, turn=turn, goods=thing or (lambda q, a, b, c: pot(q, a, b, c, 0.25, sides=6)))


def spear(part, x, y, z, long=2.3, turn=0.0, tilt=10.0):
    with part.placed(x, y, z, turn=turn, tilt=-tilt):
        part.beam((0, 0, 0), (0, 0, long), 0.035, 0.035, p.PALE_OAK, up=(0, 1, 0))
        part.lathe(0, 0, long - 0.03, [(0.025, 0), (0.065, 0.11), (0.008, 0.36)], p.IRON, sides=4, smooth=False)


def sword(part, x, y, z, long=0.95):
    """A long sword with its point down."""
    with part.placed(x, y, z):
        part.box(0, 0, 0, 0.075, 0.03, long * 0.8, p.IRON, bevel=0.0, bottom=True)
        part.box(0, 0, long * 0.8, 0.17, 0.05, 0.05, p.BRONZE, bevel=0.0, bottom=True)
        part.box(0, 0, long * 0.8 + 0.05, 0.04, 0.04, long * 0.15, p.OAK, bevel=0.0)
        part.box(0, 0, long * 0.95 + 0.05, 0.1, 0.05, 0.05, p.BRONZE, bevel=0.0, bottom=True)


def carnyx(part, x, y, z, tall=2.3, turn=0.0):
    """The war horn: a bronze tube with the head of a boar, over the heads of the people."""
    with part.placed(x, y, z, turn=turn):
        tube = [(0, 0, 0), (0, 0, tall - 0.08), (0, -0.03, tall + 0.04), (0, -0.14, tall + 0.18)]
        part.bar(tube, [0.035, 0.036, 0.048, 0.075], p.BRONZE)
        for k in (0.35, 0.68):
            part.rod((0, 0, tall * k), (0, 0, tall * k + 0.06), 0.06, p.GOLD, sides=6)
        # The head: a thick neck, a long snout with a flat end, an open mouth, small ears and one crest.
        part.rod((0, -0.08, tall + 0.16), (0, -0.4, tall + 0.24), 0.1, p.BRONZE, sides=7, radius_b=0.125)
        part.rod((0, -0.36, tall + 0.27), (0, -0.66, tall + 0.26), 0.1, p.BRONZE, sides=6, radius_b=0.095, end_color=p.GOLD)
        part.beam((0, -0.36, tall + 0.15), (0, -0.64, tall + 0.1), 0.12, 0.05, p.BRONZE)
        for side in (-1, 1):
            part.beam((side * 0.09, -0.24, tall + 0.28), (side * 0.15, -0.16, tall + 0.4), 0.08, 0.04, p.BRONZE, up=(0, 1, 0))
            part.box(side * 0.09, -0.43, tall + 0.33, 0.045, 0.06, 0.045, p.RED, bevel=0.0)
            part.beam((side * 0.1, -0.5, tall + 0.14), (side * 0.13, -0.6, tall + 0.36), 0.045, 0.045, p.CREAM, up=(1, 0, 0))
        # The bristles on the back of the boar.
        part.beam((0, -0.46, tall + 0.4), (0, -0.02, tall + 0.3), 0.035, 0.2, p.GOLD)


def basket(part, x, y, z, size=0.5, fill=p.GRAIN, lumps=0):
    """A basket of hazel. fill is what lies in it, as a heap or as round things."""
    s = size
    part.lathe(x, y, z, [(0.36 * s, 0), (0.48 * s, 0.42 * s), (0.5 * s, 0.52 * s)], lambda r, i: p.WITHY[(r + i) % 4], sides=8, smooth=False, top=False)
    part.lathe(x, y, z + 0.42 * s, [(0.46 * s, 0), (0.12 * s, 0.14 * s)], fill, sides=8)
    for i in range(lumps):
        a, d = i * 2.4, 0.26 * s * (i > 0)
        part.lump(x + math.cos(a) * d, y + math.sin(a) * d, z + 0.46 * s, (0.26 * s, 0.26 * s, 0.2 * s), fill, sides=5, small=True)


def sheaf(part, x, y, z, size=1.0, turn=0.0):
    """Corn that stands: a rope holds it in the middle, and the ears spread at the top."""
    s = size
    with part.placed(x, y, z, turn=turn, tilt=5):
        part.lathe(0, 0, 0, [(0.24 * s, 0), (0.13 * s, 0.5 * s), (0.27 * s, 0.86 * s), (0.2 * s, 0.98 * s)], lambda r, i: p.STRAW[(r + i) % 3], sides=9, smooth=False, wobble=0.06)
        part.lathe(0, 0, 0.44 * s, [(0.15 * s, 0), (0.165 * s, 0.05 * s), (0.15 * s, 0.1 * s)], p.WITHY[2], sides=9, smooth=False, top=False)


def stuck_axe(part, x, y, z):
    """An axe that somebody left in a block of wood. z is the top of the block."""
    with part.placed(x, y, z, turn=35, tilt=-38):
        part.beam((0, 0, 0), (0, 0, 0.75), 0.045, 0.045, p.PALE_OAK, up=(0, 1, 0))
        part.box(0.05, 0, 0.0, 0.22, 0.05, 0.16, p.IRON, bevel=0.0, bottom=True)


def straw_heap(part, x, y, z, size=1.0):
    part.lump(x, y, z, (size, size * 0.9, size * 0.42), p.STRAW, sides=9, rough=0.14)


def wood_pile(part, x, y, z, length=1.1, across=5, rows=3, turn=0.0):
    """Split wood for the fire, under the straw of the roof."""
    radius = 0.13
    with part.placed(x, y, z, turn=turn):
        for row in range(rows):
            for i in range(across - (row % 2)):
                px = (i - (across - (row % 2) - 1) / 2) * radius * 2.05
                deep = length / 2 + part.rng.uniform(-0.05, 0.05)
                part.rod((px, -deep, radius + row * radius * 1.76), (px, deep, radius + row * radius * 1.76), radius * part.rng.uniform(0.9, 1.0), p.BARK, sides=5, end_color=p.PALE_OAK[1])


def flames(part, x, y, z, size=0.5):
    with part.burning(x, y, z + size * 0.4) as fire:
        for i, (h, w, shade) in enumerate(((1.0, 0.34, p.EMBER), (0.7, 0.28, p.YELLOW), (0.75, 0.25, p.EMBER))):
            a = i * 2.1
            fire.lathe(x + math.cos(a) * size * 0.16, y + math.sin(a) * size * 0.16, z, [(w * size * 0.7, 0), (w * size, h * size * 0.3), (0.01, h * size)], shade, sides=5, smooth=False)


amphora, sack, tool = props.amphora, props.sack, props.tool
