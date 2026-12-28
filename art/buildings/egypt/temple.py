"""A small temple: two high towers with a gate, an open court with columns, and the dark house of the god."""

import math

from shared import columns, goods, ground, palette as e, plants, walls
from shared.outline import cornice, rim, surface

X = 4.7  # half the width of the court
FRONT, MIDDLE, BACK = -5.0, 0.6, 7.2  # the back of the towers, the front of the hall, the end of the temple
COURT, H, F = 3.0, 4.0, 0.16
T = 0.5
HALL = walls.rectangle(-X + 0.2, MIDDLE, X - 0.2, BACK)
YARD = walls.rectangle(-X, FRONT - 0.5, X, MIDDLE + 0.5)
TOWER = (1.35, 5.2, -6.9, -4.9)  # one tower: x0, x1, y0, y1. The other one is its mirror.
TALL = 6.6


def build(m):
    b = m.body
    _pylon(b)
    _front(b)
    _court(m)
    _hall(m)
    m.marker("Door", 0, TOWER[2] - 0.75, 0)
    # Most people pray around the gifts in the open court. Few go on to the dark rooms of the god.
    m.work(
        (-1.3, -2.6, F, 90), (1.3, -2.6, F, -90), (0, -3.9, F, 180), (-1.2, -1.2, F, 180), (1.2, -1.2, F, 180),
        (0, 2.7, F, 180), (-2.7, 2.7, F, 180), (2.7, 2.7, F, 180), (0, 5.0, F, 180),
        (-2.15, -3.6, F, 180), (2.15, -3.6, F, 180), (-2.2, -1.7, F, 180), (2.2, -1.7, F, 180), (0, -0.95, F, 180), (-0.75, 1.75, F, 180), (0.75, 1.75, F, 180),
    )
    m.marker("Store", 2.6, 5.6, F)
    # A banner hangs from each mast beside the gate.
    for n, x in enumerate((-2.25, 2.25), 1):
        m.marker(f"Banner{n}", x, TOWER[2] - 0.29, 3.9)
    _site(m.stages)


# --- the towers ----------------------------------------------------------------------------------------


def _tower(part, side, tall=TALL, color=None, crown=True):
    x0, x1, y0, y1 = TOWER
    corners = walls.rectangle(*((x0, y0, x1, y1) if side > 0 else (-x1, y0, -x0, y1)))
    lean = 0.085
    rim(part, corners, 0, tall, color or e.LIMESTONE[0], thick=0.9, lean=lean, radius=0.12, step=1.3, bands=[(0.7, e.SANDSTONE[0])], wave=0.0, soft=0.02)
    if not crown:
        surface(part, corners, tall - 0.02, color or e.LIMESTONE, inset=lean * tall + 0.05, size=1.4)
    else:
        cornice(part, corners, tall - 0.05, 0.6, 0.3, inset=lean * tall + 0.02, colors=e.PAINTS, step=0.32, roll=e.YELLOW, floor=e.SANDSTONE)
    return corners, lean


def _pylon(b):
    for side in (-1, 1):
        corners, lean = _tower(b, side)
        # Painted signs on the front, in rows between lines of color.
        with b.placed(corners[0][0], corners[0][1], 0, tilt=-4.86):
            wide = corners[1][0] - corners[0][0]
            for z, tone in ((1.0, e.BLUE), (2.55, e.RED), (5.55, e.BLUE)):
                inner = lean * z + 0.25
                b.box(wide / 2, 0.02, z, wide - inner * 2, 0.09, 0.09, tone, bevel=0.0, bottom=True)
            _figure(b, wide / 2 - side * 0.62, 2.85, 2.1, -side)
            columns.text(b, wide / 2 + side * 0.35, wide / 2 + side * 1.0, 5.45, 0.56, first=1 if side > 0 else 4, down=True, count=4)
            columns.text(b, 0.5, wide - 0.5, 1.3, 0.95, first=2, count=3)
        # A mast with a flag stands in front of each tower.
        for x in (2.25, 4.3):
            _mast(b, side * x, TOWER[2] - 0.16)
    _gate(b)


def _figure(b, x, z, s, look):
    """A king who greets the god, in flat paint. He looks to the gate."""

    def plate(points, color, y=0.0):
        points = [(px * look, pz) for px, pz in points]
        columns.plate(b, points[::look], x, y, z, s, b.pick(color, 0.02))

    skin = (0.72, 0.40, 0.26)
    plate([(-0.12, 0.0), (0.0, 0.0), (0.02, 0.42), (-0.1, 0.42)], skin)
    plate([(0.12, 0.0), (0.26, 0.0), (0.12, 0.42), (0.02, 0.42)], skin)
    plate([(-0.14, 0.32), (0.26, 0.28), (0.1, 0.56), (-0.08, 0.56)], e.WHITE, -0.007)
    plate([(-0.07, 0.55), (0.09, 0.55), (0.16, 0.8), (-0.15, 0.8)], skin)
    plate([(-0.15, 0.76), (0.16, 0.76), (0.12, 0.83), (-0.11, 0.83)], e.BLUE, -0.007)
    plate([(0.1, 0.72), (0.4, 0.86), (0.38, 0.93), (0.1, 0.8)], skin, -0.014)
    plate([(-0.15, 0.78), (-0.1, 0.78), (-0.2, 0.5), (-0.25, 0.52)], skin)
    plate([(-0.06, 0.83), (0.05, 0.83), (0.12, 0.9), (0.1, 1.0), (-0.07, 1.0)], skin)
    plate([(-0.09, 0.84), (-0.02, 0.92), (0.1, 0.97), (0.05, 1.2), (-0.06, 1.25), (-0.13, 1.05)], e.DEEP_BLUE, -0.007)


def _mast(b, x, y):
    b.box(x, y, 0, 0.42, 0.42, 0.4, e.GRANITE, bevel=0.03)
    b.rod((x, y, 0.3), (x, y + 0.1, TALL + 2.1), 0.085, e.WOOD, sides=7, radius_b=0.055)
    b.lathe(x, y + 0.1, TALL + 2.05, [(0.08, 0), (0.09, 0.1), (0.01, 0.34)], e.GOLD, sides=7)
    for k, tone in enumerate((e.RED, e.GOLD) if abs(x) < 3 else (e.BLUE, e.GOLD)):
        # Long ribbons blow to one side.
        z = TALL + 1.85 - k * 0.34
        points = [(0.05, 0.0), (0.55, -0.12), (1.2 - k * 0.3, -0.02 - k * 0.05)]
        for (x0, d0), (x1, d1) in zip(points, points[1:]):
            quad = [(x + x0, y + 0.1 + d0 * 0.5, z - 0.24 + d0), (x + x1, y + 0.1 + d1 * 0.5, z - 0.22 + d1), (x + x1, y + 0.1 + d1 * 0.5, z + d1), (x + x0, y + 0.1 + d0 * 0.5, z + d0)]
            b.face(quad, tone)
            b.face([(p[0], p[1] + 0.02, p[2]) for p in quad][::-1], tuple(v * 0.86 for v in tone))


def _gate(b):
    """The gate between the towers, with the sun that spreads its wings."""
    y0, y1 = TOWER[2] + 0.25, TOWER[3] - 0.25
    y, deep = (y0 + y1) / 2, y1 - y0
    for side in (-1, 1):
        b.box(side * 1.3, y, 0, 0.75, deep, 3.5, e.LIME, bevel=0.0)
        columns.text(b, side * 1.12 - 0.2, side * 1.12 + 0.2, 3.35, 0.42, first=3 + side, y=y0, down=True, count=5)
        with b.placed(side * 0.9, y + 0.5, 0.1, turn=90 - side * 4):
            b.box(0.42, side * 0.06, 0, 0.84, 0.09, 3.2, e.WOOD, bevel=0.0)
            for z in (0.4, 1.5, 2.6):
                b.box(0.42, side * 0.06, z, 0.8, 0.14, 0.14, e.GOLD, bevel=0.0, bottom=True)
    b.box(0, y, 3.4, 3.7, deep + 0.03, 0.75, e.LIME, bevel=0.0, bottom=True)
    cornice(b, walls.rectangle(-1.75, y0 - 0.02, 1.75, y1 + 0.02), 4.12, 0.5, 0.2, colors=e.PAINTS, step=0.3, roll=e.YELLOW, floor=e.SANDSTONE)
    columns.winged_sun(b, 0, y0 - 0.03, 3.78, wide=2.6, size=0.27)
    b.box(0, y, 0, 1.9, deep + 0.7, 0.1, e.LIMESTONE[1], bevel=0.02)


def _front(b):
    ground.yard(b, [(-5.0, -6.6), (-5.0, -8.6), (-2.0, -9.5), (2.0, -9.5), (5.0, -8.6), (5.0, -6.6)], 0.03)
    for i in range(3):
        b.box(b.rng.uniform(-0.05, 0.05), -7.5 - i * 0.78, 0, 1.7, 0.7, 0.08, e.LIMESTONE, bevel=0.024, jitter=0.03)
    for side in (-1, 1):
        _sphinx(b, side * 1.75, -8.35)
        _obelisk(b, side * 3.3, -8.0)


def _obelisk(b, x, y, h=3.6):
    b.box(x, y, 0, 0.85, 0.85, 0.3, e.GRANITE, bevel=0.03)
    w = 0.27
    ring = lambda k, z: [(x - k, y - k, z), (x + k, y - k, z), (x + k, y + k, z), (x - k, y + k, z)]  # noqa: E731
    b.loft([ring(w, 0.3), ring(w * 0.72, h)], e.GRANITE[0], smooth=False, top=False)
    b.loft([ring(w * 0.74, h - 0.01), ring(0.01, h + 0.42)], e.GOLD, smooth=False)
    with b.placed(x, y - w - 0.005, 0.3, tilt=-1.3):
        columns.text(b, -0.17, 0.17, 2.95, 0.3, first=2, down=True, count=6)


def _sphinx(b, x, y):
    """A lion with the head of a king. It lies beside the way and looks at the people who come."""
    with b.placed(x, y, 0):
        stone = e.SANDSTONE[2]
        b.box(0, 0.1, 0, 0.72, 1.75, 0.34, e.LIMESTONE, bevel=0.03)
        with b.placed(0, 0, 0.34):
            rings = [(0.85, 0.2, 0.42), (0.55, 0.27, 0.5), (0.0, 0.23, 0.44), (-0.32, 0.25, 0.56), (-0.45, 0.18, 0.5)]
            b.loft([[(-w, yy, 0), (-w * 1.05, yy, hh * 0.55), (-w * 0.6, yy, hh), (w * 0.6, yy, hh), (w * 1.05, yy, hh * 0.55), (w, yy, 0)] for yy, w, hh in rings][::-1], stone, bottom=True)
            for s in (-1, 1):
                b.box(s * 0.17, -0.42, 0, 0.15, 0.62, 0.15, stone, bevel=0.024)
                b.box(s * 0.27, 0.55, 0, 0.14, 0.5, 0.26, stone, bevel=0.024)
            # The striped cloth of a king falls on the shoulders.
            tones = [e.BLUE, e.GOLD]
            b.lathe(0, -0.3, 0.46, [(0.26, 0), (0.25, 0.16), (0.2, 0.36), (0.1, 0.46)], lambda _r, s: tones[s % 2], sides=10, smooth=False)
            b.box(0, -0.45, 0.55, 0.2, 0.2, 0.27, stone, bevel=0.04, bottom=True)
            b.box(0, -0.55, 0.46, 0.06, 0.06, 0.13, e.DEEP_BLUE, bevel=0.0, bottom=True)


# --- the court -----------------------------------------------------------------------------------------


def _court(m):
    b, r = m.body, m.roof
    skirt = [(0.6, e.SANDSTONE[0])]
    rim(b, YARD, 0, COURT, e.LIMESTONE[1], thick=0.42, lean=0.05, gaps=[(0, 0.7, 2 * X - 0.7), (2, 0.7, 2 * X - 0.7)], bands=skirt, step=1.6, wave=0.0, soft=0.05, radius=0.1)
    surface(b, walls.rectangle(-X, FRONT, X, MIDDLE + 0.6), F, e.LIMESTONE, inset=0.35, size=1.25)
    for side in (-1, 1):
        for y in (-3.9, -2.3, -0.7):
            columns.papyrus(b, side * 2.95, y, F, COURT - F, 0.2)
        # Flat stones between the columns and the wall give shade. The middle stays open to the sky.
        x0, x1 = sorted((side * 2.68, side * (X - 0.12)))
        r.box((x0 + x1) / 2, (FRONT + MIDDLE) / 2 + 0.05, COURT - 0.02, x1 - x0, MIDDLE - FRONT - 0.35, 0.3, e.LIMESTONE[0], bevel=0.0, bottom=True)
        r.box(side * 2.66, (FRONT + MIDDLE) / 2 + 0.05, COURT + 0.05, 0.12, MIDDLE - FRONT - 0.5, 0.14, e.BLUE, bevel=0.0, bottom=True)
        # The outside of the wall has signs too.
        with b.along(*((YARD[1], YARD[2]) if side > 0 else (YARD[3], YARD[0]))), b.placed(0, 0, 0, tilt=-2.86):
            columns.text(b, 1.0, 5.2, 1.55, 0.8, first=1, count=4)
        plants.papyrus(b, side * 1.95, -0.05, F, 1.3, stalks=5, spread=0.18)
        b.lathe(side * 1.95, -0.05, F, [(0.24, 0), (0.33, 0.3), (0.3, 0.42)], e.BLUE, sides=8, smooth=False)
    goods.offering(b, 0, -2.6, F, 1.05)


# --- the house of the god ------------------------------------------------------------------------------


def _hall(m):
    b, r, i = m.body, m.roof, m.interior
    skirt = [(0.7, e.SANDSTONE[0]), (0.8, e.BLUE), (9, e.LIMESTONE[0])]
    gate = walls.gap(X - 0.2, 1.7, 2.85, F)
    slits = [walls.window(u, 0.7, 0.45, 2.35) for u in (1.7, 4.2)]
    walls.enclosure(b, HALL, H - 0.35, [[gate], slits, [], slits], skirt, [(0.9, e.DEEP_BLUE), (1.0, e.GOLD), (9, e.LIME)], thick=T, lean=0.05, step=1.5, radius=0.1, cut=e.SANDSTONE[1])
    # The long walls outside tell of the king and the gods.
    for n in (1, 2, 3):
        a, e_ = HALL[n], HALL[(n + 1) % 4]
        long = abs(a[0] - e_[0]) + abs(a[1] - e_[1])
        with b.along(a, e_), b.placed(0, 0, 0, tilt=-2.86):
            for k, look in ((0.3, 1), (0.7, -1)):
                _figure(b, long * k, 0.86, 1.5 if n == 2 else 1.05, look)
            columns.text(b, long * 0.42, long * 0.58, 2.6 if n == 2 else 2.0, 0.55, first=n * 2, down=True, count=2)
            if n == 2:
                columns.text(b, 0.5, long - 0.5, 2.75, 0.55, first=5, count=9)
    y = MIDDLE - 0.02
    for side in (-1, 1):
        b.box(side * 1.05, y, F, 0.4, 0.4, 2.9, e.LIME, bevel=0.0)
        columns.text(b, side * 1.05 - 0.17, side * 1.05 + 0.17, 2.95, 0.34, first=4 + side, y=y - 0.2, down=True, count=6)
    b.box(0, y, 3.0, 2.7, 0.44, 0.42, e.LIME, bevel=0.0, bottom=True)
    columns.winged_sun(b, 0, y - 0.24, 3.21, wide=2.3, size=0.18)
    with b.indoors():
        surface(b, HALL, F, e.SANDSTONE, inset=T - 0.03, size=1.2)
        walls.partition(b, (-X + T + 0.1, 3.95), (X - T - 0.1, 3.95), H - 0.37, [walls.gap(X - T - 0.1, 1.3, 2.5)], [(0.9, e.DEEP_BLUE), (1.0, e.GOLD), (9, e.LIME)], step=1.6)
        for x in (-1.45, 1.45):
            columns.papyrus(b, x, 2.45, F, H - 0.36 - F, 0.24, stalk=e.BLUE, open_top=True)
    # The roof: flat stones with a painted sky under them.
    top = H - 0.35
    low, high = HALL[0], HALL[2]
    r.face([(low[0] + 0.25, low[1] + 0.25, top + 0.03), (low[0] + 0.25, high[1] - 0.25, top + 0.03), (high[0] - 0.25, high[1] - 0.25, top + 0.03), (high[0] - 0.25, low[1] + 0.25, top + 0.03)], e.DEEP_BLUE)
    rim(r, HALL, top, top + 0.4, e.LIMESTONE[0], inset=0.05 * top, thick=0.35, lean=0.0, radius=0.1, step=2.2, wave=0.0, soft=0.02)
    cornice(r, HALL, top + 0.3, 0.52, 0.28, inset=0.05 * top + 0.01, colors=e.PAINTS, step=0.36, roll=e.YELLOW, floor=e.SANDSTONE, sunk=0.28)
    _god(i)


def _god(i):
    """The statue in its shrine, a boat for the feasts, and gifts."""
    x, y = 0, 6.05
    i.box(x, y, F, 1.75, 1.15, 0.3, e.GRANITE, bevel=0.04)
    for side in (-1, 1):
        i.box(x + side * 0.7, y, F + 0.3, 0.2, 0.95, 1.7, e.GOLD, bevel=0.0)
    i.box(x, y + 0.42, F + 0.3, 1.3, 0.12, 1.7, e.DEEP_BLUE, bevel=0.0)
    i.box(x, y, F + 1.98, 1.75, 1.05, 0.2, e.GOLD, bevel=0.0, bottom=True)
    i.box(x, y - 0.02, F + 2.18, 1.9, 1.2, 0.12, e.RED, bevel=0.03, bottom=True)
    # The god sits with his hands on his knees, and he has the head of a falcon.
    i.box(x, y + 0.12, F + 0.3, 0.55, 0.5, 0.45, e.LIME, bevel=0.0)
    i.box(x, y - 0.2, F + 0.3, 0.38, 0.26, 0.5, e.GOLD, bevel=0.03)
    i.box(x, y + 0.02, F + 0.72, 0.42, 0.42, 0.16, e.WHITE, bevel=0.03)
    i.box(x, y + 0.14, F + 0.84, 0.46, 0.26, 0.42, e.GOLD, bevel=0.05, taper=1.1)
    i.lathe(x, y + 0.1, F + 1.24, [(0.2, 0), (0.17, 0.16), (0.08, 0.27)], e.BLUE, sides=8)
    i.beam((x, y, F + 1.4), (x, y - 0.2, F + 1.33), 0.09, 0.09, e.GOLD)
    i.lathe(x, y + 0.1, F + 1.5, [(0.13, 0), (0.13, 0.05)], e.RED, sides=9, smooth=False)
    goods.offering(i, -1.4, 5.5, F, 0.85)
    goods.offering(i, 1.4, 5.5, F, 0.85)
    # The boat that carries the god through the city.
    with i.placed(-3.0, 5.45, F, turn=90):
        for dx in (-0.45, 0.45):
            i.box(dx, 0, 0, 0.2, 0.5, 0.55, e.LIME, bevel=0.03)
        hull = [(-1.15, 0.86, 0.05), (-0.75, 0.58, 0.18), (0.0, 0.48, 0.25), (0.75, 0.58, 0.18), (1.15, 0.92, 0.05)]
        i.loft([[(dx, -w, z + 0.18), (dx, 0, z), (dx, w, z + 0.18)] for dx, z, w in hull], e.GOLD, closed=False, top=False, bottom=False, smooth=False)
        i.loft([[(dx, w, z + 0.18), (dx, 0, z + 0.12), (dx, -w, z + 0.18)] for dx, z, w in hull], e.WOOD, closed=False, top=False, smooth=False)
        i.box(0, 0, 0.6, 0.6, 0.36, 0.42, e.RED, bevel=0.0)
        i.box(0, 0, 1.02, 0.72, 0.46, 0.08, e.GOLD, bevel=0.024, bottom=True)
    goods.chest(i, 3.3, 6.2, F, 0.85, turn=-90, paint=e.RED)
    for k in range(3):
        goods.jar(i, 3.4, 4.6 + k * 0.45, F, 0.75, color=[e.BLUE, e.LINEN[0], e.BLUE][k])
    # The first room: fire bowls beside the way, and mats for the singers.
    for side in (-1, 1):
        i.lathe(side * 2.6, 1.55, F, [(0.17, 0), (0.05, 0.08), (0.045, 0.95), (0.22, 1.1)], e.GOLD, sides=8, smooth=False)
        goods.flames(i, side * 2.6, 1.55, F + 1.08, 0.24)
        goods.rug(i, side * 2.7, 2.95, F, 1.2, 1.0, border=e.BLUE)


# --- the building site ---------------------------------------------------------------------------------


def _site(parts):
    one, two, three = parts
    ground.marked(one, -5.0, -7.0, 5.0, BACK)
    door = [(0, X - 0.2 - 0.85, X - 0.2 + 0.85)]
    for part, share in ((two, 0.45), (three, 1.0)):
        ground.yard(part, [(-5.6, -7.6), (5.6, -7.6), (5.6, BACK + 0.4), (-5.6, BACK + 0.4)], 0.03)
        _blocks(part, HALL, H - 0.4, share, door)
        _blocks(part, YARD, COURT, share, [(0, 0.0, 2 * X), (2, 0.0, 2 * X)])
        for side in (-1, 1):
            _tower(part, side, 1.9 if part is two else 5.4, color=e.SANDSTONE[2], crown=False)
            for y in (-3.9, -2.3, -0.7):
                part.lathe(side * 2.95, y, 0.03, [(0.31, 0), (0.31, 0.12), (0.2, 0.14), (0.18, 0.8 if part is two else COURT - 0.1)], e.LIMESTONE, sides=8, smooth=False)
    # A ramp of earth: the workers pull the stones up on it.
    for part, tall in ((two, 1.5), (three, 2.6)):
        part.loft([[(-0.8, -8.6, 0.02), (0.8, -8.6, 0.02), (0.8, -5.2, 0.02), (-0.8, -5.2, 0.02)], [(-0.6, -8.4, 0.12), (0.6, -8.4, 0.12), (0.6, -5.3, tall), (-0.6, -5.3, tall)]], e.WET_BRICKS, smooth=False)
        slope = (tall - 0.12) / 3.1
        with part.placed(0.1, -7.3, 0.12 + 1.1 * slope, tilt=math.degrees(math.atan(slope))):
            part.box(0, 0, -0.01, 0.6, 0.75, 0.4, e.LIMESTONE, bevel=0.03)
    for k in range(3):
        two.box(-1.6 + k * 1.3, 3.4 + (k % 2) * 0.7, 0.03, 0.9, 0.6, 0.5, e.LIMESTONE, bevel=0.04)
    ground.beams(three, HALL, H - 0.38, mats=False)


def _blocks(part, corners, height, share, door):
    """Large blocks of stone in the place of bricks."""
    first = len(part.faces)
    ground.brick_walls(part, corners, height, share, door, wide=1.7, lean=0.05, thick=0.45)
    tones, known = e.LIMESTONE + e.SANDSTONE[2:], {}
    for face in part.faces[first:]:
        if face.solid not in known:
            known[face.solid] = part.pick(tones, 0.03)
        face.colors = [known[face.solid]] * len(face.colors)
