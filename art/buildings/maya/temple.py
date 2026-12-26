"""The temple: a red pyramid of five steps, a wide white stair between giant faces, and a small house of stone on its top.

It is 12 m high, more than any other building. The forest and the city must look small below it.
"""

from kit import furniture

from shared import goods, ground, home, mask, outline, palette as p, vault, walls

CY = 1.5  # the middle of the pyramid
STEPS, TALL = 5, 1.24
TOP = STEPS * TALL
HALF, INSET = 6.5, 0.78  # half of the lowest step, and how much smaller each next one is
STAIR, RUN, COUNT = 3.3, 0.31, 20  # its width, the depth of a step and their number
EDGE = CY - (HALF - INSET * (STEPS - 1)) + 0.1  # the front of the platform on the top
FOOT = EDGE - RUN * COUNT
# The house on the top.
HX, HY, H, T = 2.65, 1.95, 2.2, 0.42
HOUSE_Y, F = CY + 0.95, TOP
WALL = outline.rounded(HX, HY, 0.12, 0, HOUSE_Y, bend=2, step=1.2)
DOOR = walls.Hole(0, 1.45, 0, 2.02)
MIDDLE = HOUSE_Y + 0.1  # the wall between the two rooms
RISE = 1.45


def _square(half, r=0.95):
    """The line of one step. It has the same number of points for each size, so a strip can join two of them."""
    return outline.rounded(half, half, r, 0, CY, bend=3, step=(half - r) / 2 * 1.001)


def _tiers(part, count=STEPS, plain=False):
    for n in range(count):
        half = HALF - INSET * n
        z = n * TALL
        line = _square(half)
        style = dict(body=p.LIMESTONE, edge=p.LIMESTONE) if plain else dict(body=p.RED, edge=p.LIME, foot=(0.2, p.DARK_RED))
        edge = ground.tier(part, line, z, z + TALL, lean=0.12, lip=0.1, band=0.26, **style)
        if n < count - 1:
            # Only the strip that the next step leaves free.
            inner = _square(half - INSET - 0.05, 0.9)
            part.loft([[(x, y, z + TALL) for x, y in edge], [(x, y, z + TALL) for x, y in inner]], p.LIMESTONE if plain else p.LIME, smooth=False, top=False)
        else:
            furniture.ground(part, edge, z + TALL, color=p.LIMESTONE if plain else p.FLOOR, soft=0, rings=3, made=ground.STONE)


def build(m):
    b = m.body
    ground.yard(b, [(-6.4, -4.6), (-6.0, FOOT - 0.6), (-3.0, FOOT - 1.6), (3.0, FOOT - 1.6), (6.0, FOOT - 0.6), (6.4, -4.6)], 0.03, color=p.FLOOR, soft=1)
    _tiers(b)
    ground.stair(b, 0, EDGE, 0, TOP, STAIR, COUNT, run=RUN, side=p.RED, step=1.7)
    _faces(b)
    _house(m)
    _comb(m.roof)
    _rooms(m.interior)
    for s in (-1, 1):
        goods.burner(b, s * 2.35, FOOT - 0.35, 0.03, 1.0)
        goods.burner(b, s * 1.55, EDGE + 0.45, F, 0.72)
    home.mat(b, 0.9, FOOT - 1.0, 0.032, 1.1, 0.75)
    goods.basket(b, 0.7, FOOT - 1.0, 0.05, 0.42, fill=p.MAIZE)
    goods.vase(b, 1.18, FOOT - 0.98, 0.05, 0.3)
    m.marker("Door", 0, FOOT - 1.3, 0)
    m.work((0.0, EDGE + 0.62, F, 0), (0.0, HOUSE_Y - 0.85, F, 180), (-1.4, FOOT - 1.0, 0.03, 180), (-3.2, FOOT - 0.4, 0.03, 180), (3.4, FOOT - 0.5, 0.03, 180))
    m.marker("Store", 4.6, FOOT + 0.4, 0.03)
    _site(m.stages)


def _faces(b):
    """A giant face stands on each side of the stair, on two levels. A block carries each one, so it grows out of the steps."""
    for level, w, h, x in ((0, 2.5, 2.15, 3.35), (2, 1.85, 1.75, 2.75)):
        z = level * TALL
        front = CY - HALF + INSET * level - 0.42
        for s in (-1, 1):
            deep = INSET + 1.0
            b.box(s * x, front + deep / 2, z, w + 0.16, deep, h + 0.1, p.RED, bevel=0.0)
            b.box(s * x, front + deep / 2 - 0.02, z + h + 0.1, w + 0.34, deep + 0.12, 0.16, p.LIME, bevel=0.03, bottom=True)
            with b.placed(s * x, front, z + 0.04):
                mask.face(b, w, h, 0.42)


def _house(m):
    b, r = m.body, m.roof
    bands = [(F + 0.3, p.DARK_RED), (F + 0.38, p.CREAM), (99, p.RED)]
    walls.wall(b, WALL, F, F + H, [DOOR], T, bands=bands, inside=p.LIME, cut=p.LIME)
    with b.placed(0, HOUSE_Y - HY, F):
        walls.door_frame(b, DOOR.w, DOOR.high, T)
    with b.indoors():
        ground.floor(b, -HX + T, HOUSE_Y - HY + T, HX - T, HOUSE_Y + HY - T, F + 0.012, p.RED_FLOOR, size=1.2)
        # The wall between the rooms has a wide door too.
        for s in (-1, 1):
            x0, x1 = 0.65, HX - T
            b.loft([[(s * (x0 + x1) / 2 + u * (x1 - x0) / 2, MIDDLE + v * 0.16, z) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for z in (F, F + 1.1, F + H)], p.LIME, smooth=False)
        b.box(0, MIDDLE, F + 2.0, 1.7, 0.36, H - 2.0, p.WOOD, bevel=0.0, bottom=True)
    vault.facade(r, HX, HY, F + H, RISE, cy=HOUSE_Y, color=p.RED, trim=p.LIME, lean=0.12)
    for y0, y1 in ((HOUSE_Y - HY + T, MIDDLE - 0.16), (MIDDLE + 0.16, HOUSE_Y + HY - T)):
        vault.vault(r, -HX + T, y0, HX - T, y1, F + H, RISE - 0.3, cap=0.24)
    with r.placed(0, HOUSE_Y - HY - 0.02, F + H + 0.04):
        mask.face(r, 2.5, 1.6, 0.5)
    for s in (-1, 1):
        with r.placed(s * 1.95, HOUSE_Y - HY - 0.0, F + H + 0.24, tilt=-6.8):
            vault.discs(r, -0.42, 0.42, 0.5, 0.2, 2)
        with r.placed(s * HX, HOUSE_Y, F + H + 0.24, turn=90 * s, tilt=0):
            with r.placed(tilt=-6.8):
                vault.discs(r, -1.5, 1.5, 0.5, 0.24, 4)


def _comb(r):
    """The high crest on the roof: a wall with openings, so that the wind goes through it."""
    y, z0 = HOUSE_Y + 0.75, F + H + RISE - 0.16
    deep, w = 0.62, 4.0
    r.box(0, y, z0, w + 0.3, deep + 0.2, 0.34, p.LIME, bevel=0.03)
    levels = [(z0 + 0.34, 0.72, w, 5), (z0 + 1.24, 0.52, w - 0.7, 4)]
    for z, tall, wide, count in levels:
        for k in range(count):
            x = -wide / 2 + 0.24 + (wide - 0.48) * k / (count - 1)
            r.box(x, y, z, 0.46, deep, tall, p.RED, bevel=0.0)
            for side, turn in ((-1, 0), (1, 180)):
                with r.placed(x, y + side * deep / 2, z, turn=turn):
                    vault.discs(r, -0.2, 0.2, tall * 0.5, 0.17, 1, inner=p.JADE if k % 2 else p.OCHRE)
        r.box(0, y, z + tall, wide + 0.14, deep + 0.14, 0.18, p.LIME, bevel=0.03, bottom=True)
    z = z0 + 1.94
    for k, x in enumerate((-1.0, 0, 1.0)):
        r.box(x, y, z, 0.6, deep - 0.1, 0.42 if x else 0.62, p.RED if x else p.LIME, bevel=0.0, taper=0.7)


def _rooms(i):
    z, back = F + 0.012, HOUSE_Y + HY - T
    # The bench at the back holds the gifts: jade, food and a drink of cacao.
    i.box(0, back - 0.3, z, 2.9, 0.6, 0.5, p.LIME, bevel=0.03)
    i.box(0, back - 0.3, z + 0.3, 2.95, 0.65, 0.12, p.RED, bevel=0.0, bottom=True)
    home.mat(i, 0, back - 0.3, z + 0.5, 1.7, 0.46, trim=p.JADE)
    goods.vase(i, -0.45, back - 0.3, z + 0.52, 0.3)
    goods.bowl(i, 0.0, back - 0.32, z + 0.52, 0.3, color=p.CREAM, fill=p.JADE)
    goods.tamales(i, 0.5, back - 0.3, z + 0.52, 0.34, 5)
    for s in (-1, 1):
        goods.burner(i, s * 1.15, back - 0.3, z + 0.5, 0.42)
        goods.jar(i, s * 1.85, MIDDLE - 0.5, z, 0.52, band=p.RED[0])
    walls.curtain(i, 0, MIDDLE + 0.24, z, 1.6, 1.9, p.BLUE_GREEN)
    home.mat(i, 0, HOUSE_Y - 0.9, z, 1.5, 0.75)


def _site(parts):
    one, two, three = parts
    square = [outline.rounded(HALF - INSET * n, HALF - INSET * n, 0.95, 0, CY, bend=2, step=4) for n in range(STEPS)]
    ground.yard(one, [(-7, -5.4), (-3, FOOT - 0.6), (3, FOOT - 0.6), (7, -5.4), (7.1, 7.9), (0, 8.2), (-7.1, 7.9)], 0.03, soft=1, stones=True)
    ground.pegs(one, square[0])
    ground.pegs(one, [(-STAIR / 2, FOOT), (STAIR / 2, FOOT), (STAIR / 2, CY - HALF), (-STAIR / 2, CY - HALF)])
    ground.stones(one, -2.8, CY - 1.4, across=4, rows=3, high=3)
    ground.stones(one, 2.6, CY + 1.0, across=4, rows=2, high=2)
    ground.plaster_pit(one, 2.4, CY - 2.8, 0.9)
    home.wood_pile(one, -2.4, CY + 2.4, 0.03, length=2.8, across=7, rows=3, turn=85, radius=0.09)
    # The core is rough stone. Workers carry it up the ramp that later becomes the stair.
    _tiers(two, 2, plain=True)
    _blocks(two, 2, 0.45)
    _ramp(two, 2 * TALL)
    _tiers(three, STEPS, plain=True)
    ground.stair(three, 0, EDGE, 0, TOP, STAIR, COUNT, run=RUN, riser=p.LIMESTONE, tread=p.LIMESTONE, side=p.LIMESTONE, step=1.7)
    walls.wall(three, WALL, F, F + H, [DOOR], T, bands=[(99, p.LIMESTONE)], inside=p.LIMESTONE, cut=p.LIMESTONE)
    with three.placed(0, HOUSE_Y - HY, F):
        walls.door_frame(three, DOOR.w, DOOR.high, T)
    for k in range(5):
        x = -HX + 0.4 + (2 * HX - 0.8) * k / 4
        three.rod((x, HOUSE_Y - HY - 0.2, F + H + 0.045), (x, HOUSE_Y + HY + 0.2, F + H + 0.045), 0.06, p.WOOD, sides=5)
    ground.stones(three, -4.4, FOOT + 0.7, across=3)


def _blocks(part, level, height):
    """The next step begins: one row of large blocks around its edge."""
    half = HALF - INSET * level
    line = outline.rounded(half, half, 0.95, 0, CY, bend=3, step=9)
    line = [*line, line[0]]
    around = outline.length(line)
    count = round(around / 0.95)
    for k in range(count):
        if part.rng.random() < 0.22:
            continue
        (x, y), turn = outline.at(line, around * (k + 0.5) / count)
        with part.placed(x, y, level * TALL, turn=turn):
            part.box(0, 0.3, 0, around / count - 0.04, 0.6, height * part.rng.uniform(0.85, 1.1), p.LIMESTONE, bevel=0.03)


def _ramp(part, z):
    front, back = FOOT - 0.4, CY - HALF + INSET + 0.1
    w = STAIR / 2 - 0.4
    part.loft([[(-w, front, 0), (w, front, 0), (w, back, 0), (-w, back, 0)], [(-w + 0.1, front + 0.02, 0.02), (w - 0.1, front + 0.02, 0.02), (w - 0.1, back, z), (-w + 0.1, back, z)]], p.EARTH, smooth=False)
    count = 9
    for k in range(count):
        t = (k + 0.5) / count
        part.rod((-w + 0.16, front + (back - front) * t, z * t + 0.03), (w - 0.16, front + (back - front) * t, z * t + 0.03), 0.05, p.PALE_WOOD, sides=5)
