"""Goods, tools and furniture: pots that are made by hand, large flat breads, tusks and low seats of wood and leather."""

import math

from kit import props

from . import palette as p


def jar(part, x, y, z, size=0.8, color=None, lid=False, sides=9):
    """A round jar with a short neck. A flat stone closes it."""
    s, shade = size, part.pick(color or p.CLAY)
    part.lathe(x, y, z, [(0.17 * s, 0), (0.36 * s, 0.2 * s), (0.41 * s, 0.46 * s), (0.3 * s, 0.72 * s), (0.17 * s, 0.82 * s), (0.17 * s, 0.94 * s), (0.22 * s, s)], lambda k, _s: tuple(v * 0.84 for v in shade) if k == 2 else shade, sides=sides, top=False)
    if lid:
        part.lathe(x, y, z + s - 0.005, [(0.27 * s, 0), (0.28 * s, 0.05), (0.24 * s, 0.075)], p.GRAY, sides=7, smooth=False, wobble=0.05, bottom=True)
    else:
        part.lathe(x, y, z + 0.985 * s, [(0.217 * s, 0), (0.04 * s, 0.006)], p.SOOT, sides=sides)


def pot(part, x, y, z, size=0.32, color=None, fill=None, sides=7):
    """A cooking pot, black from the fire or red."""
    s, shade = size, part.pick(color or p.BLACK_CLAY)
    part.lathe(x, y, z, [(0.26 * s, 0), (0.5 * s, 0.34 * s), (0.42 * s, 0.68 * s), (0.44 * s, 0.86 * s)], lambda *_: shade, sides=sides, top=False)
    part.lathe(x, y, z + 0.84 * s, [(0.437 * s, 0), (0.1 * s, 0.04 * s if fill else 0.004)], lambda *_: fill or p.SOOT, sides=sides)


def basket(part, x, y, z, size=0.5, fill=None, stripe=p.RED, lid=False):
    """A coiled basket with a colored ring. fill is the color of grain in it, and lid is a pointed cover."""
    s, tones = size, [p.BASKET[0], stripe, p.BASKET[1]]
    part.lathe(x, y, z, [(0.34 * s, 0), (0.45 * s, 0.18 * s), (0.5 * s, 0.34 * s), (0.53 * s, 0.52 * s)], lambda k, _s: tones[min(k, 2)], sides=10, smooth=False, top=False)
    if lid:
        part.lathe(x, y, z + 0.5 * s, [(0.57 * s, 0), (0.42 * s, 0.24 * s), (0.2 * s, 0.5 * s), (0.05 * s, 0.68 * s)], lambda k, _s: tones[k % 3], sides=10, smooth=False)
    else:
        part.lathe(x, y, z + 0.5 * s, [(0.526 * s, 0), (0.28 * s, 0.13 * s if fill else 0.004), (0.05 * s, 0.17 * s if fill else 0.008)], fill or p.OLD_THATCH[1], sides=10, smooth=False)


def sack(part, x, y, z, size=0.6, open_top=None):
    props.sack(part, x, y, z, size, color=p.SACK, open_top=open_top)


def heap(part, x, y, z, w, d, h, color=p.GRAIN):
    """A soft hill of grain."""
    rings = [[(x + math.cos(a) * w * r, y + math.sin(a) * d * r, z + h * k) for a in (math.tau * n / 11 for n in range(11))] for r, k in ((0.5, 0), (0.33, 0.55), (0.14, 0.93), (0.03, 1.0))]
    part.loft(rings, color, smooth=False, vary=0.03)


def breads(part, x, y, z, count=5, size=0.62, tray=True):
    """Large soft flat breads on a plate of straw."""
    if tray:
        part.lathe(x, y, z, [(size * 0.42, 0), (size * 0.6, 0.05), (size * 0.62, 0.075)], p.BASKET, sides=12, smooth=False)
    for k in range(count):
        r = size * 0.5 * part.rng.uniform(0.94, 1.0)
        part.lathe(x + part.rng.uniform(-0.015, 0.015), y + part.rng.uniform(-0.015, 0.015), z + 0.07 * tray + k * 0.028, [(r, 0), (r, 0.022), (r * 0.93, 0.03)], p.BREAD, sides=12, smooth=False)


def griddle(part, x, y, z, turn=0.0, size=0.72, high=0.42, flame=None, bread=True, lid=False):
    """A round plate of clay on a stand of mud, with the fire under it. The hole for the wood looks to -y."""
    s = size
    with part.placed(x, y, z, turn=turn):
        gap = math.radians(34)
        way = [(-math.pi / 2 + gap + (math.tau - 2 * gap) * k / 10) for k in range(11)]
        shade = part.pick(p.MUD_DARK)
        rings = [[(math.cos(a) * r, math.sin(a) * r, h) for a in way] for r, h in ((s * 0.68, 0), (s * 0.62, high - 0.02))]
        part.loft(rings, lambda *_: shade, closed=False, smooth=False, top=False)
        part.loft([[*reversed([(math.cos(a) * s * 0.5, math.sin(a) * s * 0.5, h) for a in way])] for h in (0, high - 0.02)], p.SOOT, closed=False, smooth=False, top=False)
        for a, flip in ((way[0], -1), (way[-1], 1)):
            c, d = math.cos(a), math.sin(a)
            part.face([(c * s * 0.68, d * s * 0.68, 0), (c * s * 0.5, d * s * 0.5, 0), (c * s * 0.5, d * s * 0.5, high - 0.02), (c * s * 0.62, d * s * 0.62, high - 0.02)][::flip], shade)
        part.lathe(0, 0, high - 0.02, [(s * 0.6, 0), (s * 0.64, 0.05), (s * 0.58, 0.07)], p.BLACK_CLAY, sides=14, smooth=False, bottom=True)
        if bread:
            part.lathe(0, 0, high + 0.05, [(s * 0.5, 0), (s * 0.48, 0.018)], p.BREAD[0], sides=14, smooth=False)
        if lid:  # a pointed cover keeps the steam
            part.lathe(0, 0, high + 0.05, [(s * 0.56, 0), (s * 0.4, 0.16), (s * 0.12, 0.3), (s * 0.07, 0.34), (s * 0.1, 0.4)], p.CLAY, sides=12, smooth=False)
        for k in (-1, 0, 1):
            part.rod((k * 0.09, -s * 0.85, 0.04), (k * 0.05, 0.05, 0.07), 0.035, p.STICKS, sides=5, end_color=p.PALE_WOOD[1])
        if flame is None:
            flames(part, 0, -s * 0.12, 0.06, s * 0.2)
    if flame is not None:  # another part does not know the place of this one
        with flame.placed(x, y, z, turn=turn):
            flames(flame, 0, -s * 0.12, 0.06, s * 0.2)


def flames(part, x, y, z, size):
    for k, (h, w, tone) in enumerate(((1.35, 0.6, p.EMBER), (1.0, 0.45, p.FLAME), (1.15, 0.42, p.EMBER))):
        a = k * 2.1
        part.lathe(x + math.cos(a) * size * 0.3, y + math.sin(a) * size * 0.3, z, [(w * size * 0.7, 0), (w * size, h * size * 0.3), (0.01, h * size)], tone, sides=5, smooth=False)


def mill(part, x, y, z, turn=0.0, flour=p.FLOUR):
    """A hand mill: a hollow stone that lies on a bank of mud, and the small stone that goes over it. The worker stands at -y."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0.0, 0, 0.72, 0.86, 0.6, p.MUD_PALE, bevel=0.05)
        with part.placed(0, 0.02, 0.6, tilt=6):
            part.box(0, 0, -0.03, 0.44, 0.66, 0.13, p.GRAY[3], bevel=0.03)
            part.box(0, -0.06, 0.1, 0.32, 0.46, 0.014, flour, bevel=0.0)
            part.rod((-0.21, -0.02, 0.165), (0.21, -0.02, 0.165), 0.065, p.PALE_GRAY[0], sides=7)
        heap(part, 0, 0.38, 0.6, 0.3, 0.12, 0.06, flour)


def trough(part, x, y, z, w=1.3, d=0.62, h=0.46, turn=0.0, fill=p.WATER[1], notch=0.0):
    """A trough from one block of stone. notch is the width of a cut in its right end, where the water runs over."""
    with part.placed(x, y, z, turn=turn):
        for s in (-1, 1):
            part.box(0, s * (d - 0.13) / 2, 0, w, 0.13, h, p.GRAY, bevel=0.024)
            if s < 0 or not notch:
                part.box(s * (w - 0.14) / 2, 0, 0, 0.14, d - 0.264, h - 0.012, p.GRAY[0], bevel=0.0)
        if notch:
            side = (d - 0.264 - notch) / 2
            for s in (-1, 1):
                part.box((w - 0.14) / 2, s * (notch + side) / 2, 0, 0.14, side, h - 0.012, p.GRAY[0], bevel=0.0)
            part.box((w - 0.14) / 2, 0, 0, 0.139, notch, h * 0.72 - 0.03, p.GRAY[0], bevel=0.0)
        part.box(0, 0, 0, w - 0.29, d - 0.27, h * 0.72, fill, bevel=0.0)


# --- ivory ------------------------------------------------------------------------------------------------


def tusk(part, x, y, z, length=1.7, turn=0.0, bend=62.0, thick=0.085, lie=True, color=None, sides=7, pieces=5):
    """A tusk. With `lie` it rests on its side. Else it stands on its thick end, and the tip bends to +x."""
    shade, radius, rings = part.pick(color or p.IVORY, 0.03), length / math.radians(bend), []
    for k in range(pieces + 1):
        t = k / pieces
        a, r = math.radians(bend) * t, thick * (1 - 0.86 * t**1.6)
        ring = []
        for i in range(sides):
            b = math.tau * i / sides
            out, side = math.cos(b) * r, math.sin(b) * r + (thick - r if lie else 0)  # a lying one touches the ground up to its tip
            ring.append((radius * (1 - math.cos(a)) - math.cos(a) * out, side, radius * math.sin(a) + math.sin(a) * out))
        rings.append(ring[::-1])
    tone = tuple(v * 0.8 for v in shade)
    with part.placed(x, y, z, turn=turn):
        with part.placed(0, 0, thick if lie else 0, tilt=-90 if lie else 0):
            part.loft(rings, lambda k, _s: tone if k == 0 else shade, bottom=True)


def tusk_pile(part, x, y, z, rows=(5, 4, 3), length=1.7, turn=0.0, thick=0.09, sides=7, pieces=5):
    """Tusks side by side and on each other. Each one lies in the gap of the row under it."""
    with part.placed(x, y, z, turn=turn):
        for row, count in enumerate(rows):
            for k in range(count):
                tusk(part, (k - (count - 1) / 2) * thick * 2.15, -length / 2 + part.rng.uniform(-0.04, 0.04), row * thick * 1.66, length * part.rng.uniform(0.93, 1.03), 0, 50, thick, sides=sides, pieces=pieces)


def box(part, x, y, z, w=0.4, d=0.28, h=0.22, turn=0.0, kind=0, open=False):
    """A box with panels of ivory in a frame of dark wood, and a pin of gold."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, w, d, h, p.BEAM[1], bevel=0.0)
        count = 2 + kind % 2
        for side, wide in ((0, w), (180, w), (90, d), (270, d)):
            with part.placed(0, 0, 0, turn=side):
                far = (d if wide == w else w) / 2
                for k in range(count if wide == w else 1):
                    n = count if wide == w else 1
                    part.box((k - (n - 1) / 2) * (wide - 0.03) / n, -far - 0.004, h * 0.16, (wide - 0.03) / n - 0.035, 0.022, h * 0.68, p.IVORY, bevel=0.0, bottom=True)
        if open:
            with part.placed(0, d / 2, h, tilt=-68):
                part.box(0, -d / 2, 0, w + 0.03, d + 0.03, 0.045, p.IVORY, bevel=0.0, bottom=True)
            part.box(0, 0, h, w - 0.06, d - 0.06, 0.012, p.RED, bevel=0.0)
        else:
            part.box(0, 0, h, w + 0.03, d + 0.03, 0.045, p.IVORY, bevel=0.0)
            part.box(0, 0, h + 0.044, 0.05, 0.05, 0.035, p.GOLD, bevel=0.0)


def lathe(part, x, y, z, turn=0.0):
    """A lathe that a bow drives. A leg of ivory turns between two heads. The worker sits at -y."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0.3, 1.45, 0.34, 0.09, p.WOOD, bevel=0.0, bottom=True)
        for s in (-1, 1):
            part.box(s * 0.6, 0, 0, 0.1, 0.3, 0.3, p.BEAM, bevel=0.0)
            part.box(s * 0.5, 0, 0.385, 0.12, 0.2, 0.24, p.BEAM, bevel=0.0)
            part.rod((s * 0.45, 0, 0.55), (s * 0.35, 0, 0.55), 0.03, p.IRON, sides=5, radius_b=0.014)
        profile = [(0.045, 0), (0.05, 0.1), (0.028, 0.14), (0.055, 0.24), (0.062, 0.32), (0.03, 0.42), (0.05, 0.48), (0.04, 0.71)]
        with part.placed(-0.355, 0, 0.55, roll=90):
            part.lathe(0, 0, 0, profile, p.IVORY[0], sides=7, bottom=True)
        # The bow lies on the bench, and its string goes around the ivory.
        part.bar([(0.3, -0.5, 0.42), (0.37, -0.31, 0.435), (0.4, -0.04, 0.44), (0.37, 0.23, 0.435), (0.3, 0.42, 0.42)], (0.035, 0.035), p.PALE_WOOD, up=(0, 0, 1))
        part.bar([(0.3, -0.5, 0.42), (0.3, -0.02, 0.61), (0.3, 0.42, 0.42)], (0.014, 0.014), p.ROPE, up=(1, 0, 0), ends=False)


def rolled_leg(part, x, y, z, size=0.5):
    """A finished leg of a chair, turned from one tusk. It stands."""
    s = size
    part.lathe(x, y, z, [(0.1 * s, 0), (0.12 * s, 0.1 * s), (0.055 * s, 0.2 * s), (0.12 * s, 0.38 * s), (0.13 * s, 0.55 * s), (0.055 * s, 0.75 * s), (0.11 * s, 0.86 * s), (0.09 * s, s)], p.IVORY, sides=7)


# --- furniture --------------------------------------------------------------------------------------------


def stool(part, x, y, z, turn=0.0, size=0.4, h=0.36):
    """A low seat from one block of wood, with a hollow top and three legs."""
    with part.placed(x, y, z, turn=turn):
        for k in range(3):
            a = math.tau * k / 3 + 0.5
            part.beam((math.cos(a) * size * 0.42, math.sin(a) * size * 0.42, 0), (math.cos(a) * size * 0.26, math.sin(a) * size * 0.26, h - 0.07), 0.06, 0.06, p.BEAM)
        part.lathe(0, 0, h - 0.09, [(size * 0.36, 0), (size * 0.5, 0.05), (size * 0.5, 0.09), (size * 0.36, 0.07)], p.WOOD, sides=9, smooth=False, bottom=True)


def bed(part, x, y, z, turn=0.0, blanket=p.RED, w=0.95, length=1.9, frame=p.WOOD):
    """A frame of wood with a net of leather and a cotton blanket. The head is at +y."""
    with part.placed(x, y, z, turn=turn):
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.lathe(sx * (w / 2 - 0.06), sy * (length / 2 - 0.06), 0, [(0.045, 0), (0.065, 0.16), (0.045, 0.24), (0.065, 0.42)], p.BEAM, sides=6, smooth=False)
            part.box(sx * (w / 2 - 0.05), 0, 0.27, 0.085, length - 0.14, 0.09, frame, bevel=0.0, bottom=True)
            part.box(0, sx * (length / 2 - 0.05), 0.275, w - 0.14, 0.085, 0.085, frame, bevel=0.0, bottom=True)
        part.box(0, 0, 0.3, w - 0.17, length - 0.17, 0.05, p.HIDE, bevel=0.0, bottom=True)
        part.box(0, -0.16, 0.345, w - 0.03, length * 0.68, 0.075, blanket, bevel=0.03)
        part.box(0, length * 0.13, 0.35, w - 0.02, 0.17, 0.08, p.COTTON, bevel=0.0)
        part.box(0, length / 2 - 0.27, 0.345, w * 0.55, 0.25, 0.1, p.COTTON[1], bevel=0.04)


def table(part, x, y, z, w=1.1, d=0.65, h=0.7, turn=0.0, color=p.WOOD):
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, h - 0.07, w, d, 0.07, color, bevel=0.024, bottom=True)
        for sx in (-1, 1):
            for sy in (-1, 1):
                part.box(sx * (w / 2 - 0.09), sy * (d / 2 - 0.09), 0, 0.08, 0.08, h - 0.065, p.BEAM, bevel=0.0)


def shelf(part, x, y, z, w=1.3, h=1.35, d=0.36, rows=3, goods=None, turn=0.0):
    """Boards against a wall (its back is +y). goods(part, x, y, z, n) puts one thing on it."""
    with part.placed(x, y, z, turn=turn):
        for side in (-1, 1):
            part.box(side * (w / 2 - 0.035), 0, 0, 0.07, d, h, p.BEAM, bevel=0.0)
        for row in range(rows):
            level = 0.1 + (h - 0.16) * row / max(1, rows - 1)
            part.box(0, -0.005, level, w + 0.02, d + 0.012, 0.05, p.WOOD, bevel=0.0, bottom=True)
            count = max(1, int(w / 0.4))
            for k in range(count if goods else 0):
                goods(part, (k - (count - 1) / 2) * (w - 0.34) / max(1, count - 1), 0, level + 0.05, row * count + k)


def chest(part, x, y, z, w=0.8, turn=0.0):
    """A chest of wood with small plates of ivory."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, w, 0.46, 0.42, p.WOOD, bevel=0.0)
        part.box(0, 0, 0.42, w + 0.05, 0.51, 0.07, p.BEAM, bevel=0.0)
        for k in range(3):
            part.box((k - 1) * w * 0.3, -0.232, 0.13, w * 0.16, 0.024, 0.17, p.IVORY, bevel=0.0, bottom=True)


def mat(part, x, y, z, w, d, turn=0.0, color=p.BASKET[0], stripe=p.RED):
    """A mat of straw with colored stripes at its ends."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, w, d, 0.02, color, bevel=0.0)
        for s in (-1, 1):
            for k, tone in enumerate((stripe, p.BLUE)):
                part.box(0, s * (d / 2 - 0.12 - k * 0.13), 0.018, w - 0.05, 0.07, 0.01, tone, bevel=0.0)


def cloth(part, x, y, z, w=0.46, d=0.34, colors=(p.COTTON[0], p.RED, p.COTTON[1])):
    """Folded cotton cloth."""
    for k, tone in enumerate(colors):
        part.box(x + part.rng.uniform(-0.015, 0.015), y, z + k * 0.075, w - k * 0.02, d - k * 0.015, 0.072, tone, bevel=0.0)


def hide(part, x, y, z, w=1.3, d=1.7, turn=0.0, color=None, thick=0.03, back=False):
    """The skin of an animal, flat on the ground. back closes its other side, when it hangs."""
    outline = [(0.0, -0.5), (0.2, -0.42), (0.5, -0.5), (0.42, -0.2), (0.4, 0.2), (0.52, 0.46), (0.2, 0.4), (0.0, 0.5), (-0.2, 0.4), (-0.52, 0.46), (-0.4, 0.2), (-0.42, -0.2), (-0.5, -0.5), (-0.2, -0.42)]
    with part.placed(x, y, z, turn=turn):
        shade = part.pick(color or p.HIDE)
        part.loft([[(u * w, v * d, h) for u, v in outline] for h in (0, thick)], lambda *_: shade, smooth=False, bottom=back)


def spear(part, a, b):
    """A spear with an iron head in the form of a leaf. b is its tip."""
    way = [q - o for o, q in zip(a, b)]
    long = math.sqrt(sum(v * v for v in way))
    neck, wide = [o + v * (1 - 0.34 / long) for o, v in zip(a, way)], [o + v * (1 - 0.2 / long) for o, v in zip(a, way)]
    part.rod(a, neck, 0.022, p.PALE_WOOD, sides=5)
    part.rod(neck, wide, 0.02, p.IRON, sides=4, radius_b=0.05)
    part.rod(wide, b, 0.05, p.IRON, sides=4, radius_b=0.004)


def shield(part, x, y, z, size=0.62, turn=0.0, tilt=0.0, color=None, sides=9):
    """A small round shield of hide with a boss. It looks to -y, and (x, y, z) is its lowest point."""
    with part.placed(x, y, z, turn=turn, tilt=tilt), part.placed(0, 0, size / 2, tilt=90):
        part.lathe(0, 0, 0, [(size * 0.5, 0), (size * 0.47, 0.05), (size * 0.17, 0.09), (size * 0.12, 0.16)], lambda k, _s: (color or p.HIDE[1]) if k != 1 else p.HIDE[2], sides=sides, smooth=False, bottom=True)


def burner(part, x, y, z, size=0.5, fire=True):
    """A stand of clay for incense, with a square foot, as finds from holy places show."""
    s = size
    part.box(x, y, z, 0.46 * s, 0.46 * s, 0.16 * s, p.CLAY[0], bevel=0.0)
    part.lathe(x, y, z + 0.155 * s, [(0.15 * s, 0), (0.12 * s, 0.3 * s), (0.3 * s, 0.6 * s), (0.34 * s, 0.82 * s), (0.27 * s, 0.82 * s), (0.2 * s, 0.7 * s)], p.CLAY, sides=8, smooth=False)
    if fire:
        flames(part, x, y, z + 0.84 * s, 0.16 * s)
