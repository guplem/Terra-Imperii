"""The palace of a noble family: three rooms in a row under a flat roof, on a white terrace with a wide stair."""

import math

from shared import goods, ground, home, mask, outline, palette as p, plants, vault, walls

HX, HY, H, F = 7.4, 2.35, 2.35, 0.99
CY, T = 1.5, 0.45  # the middle of the house, and the thickness of its walls
RISE = 1.55  # from the walls to the flat roof
WALL = outline.rounded(HX, HY, 0.14, 0, CY, bend=2, step=1.3)
BASE = outline.rounded(HX + 0.95, 3.6, 0.5, 0, CY - 0.55, bend=3, step=1.7)
FRONT = CY - 0.55 - 3.6 + 0.02  # the edge of the terrace
SPLIT = 2.45  # the walls between the rooms
SIDE = 4.75  # the doors of the two outer rooms
AROUND = outline.length([*WALL, WALL[0]])
DOORS = [walls.Hole(0, 1.75, 0, 2.05), walls.Hole(SIDE, 1.25, 0, 2.0), walls.Hole(AROUND - SIDE, 1.25, 0, 2.0)]
VENTS = [walls.Hole(AROUND / 2 + s, 0.45, 1.45, 1.95) for s in (-SIDE, -1.3, 1.3, SIDE)]
BANDS = [(F + 0.55, p.RED), (F + 0.63, p.CREAM), (F + 0.69, p.RED), (99, p.LIME)]


def build(m):
    b = m.body
    _court(b)
    edge = ground.tier(b, BASE, 0, F, band=0.2, foot=(0.22, p.RED))
    ground.floor(b, -HX - 0.93, FRONT, HX + 0.93, CY + 3.03, F, size=1.3, inside=edge)
    ground.stair(b, 0, FRONT + 0.06, 0, F, 5.6, 4, run=0.34)
    walls.wall(b, WALL, F, F + H, DOORS + VENTS, T, bands=BANDS, inside=p.LIME, cut=p.LIME)
    for o in VENTS:
        walls.light(b, WALL, F, o, T)
    with b.indoors():
        ground.floor(b, -HX + T, CY - HY + T, HX - T, CY + HY - T, F + 0.012, p.RED_FLOOR, size=1.4)
        for s in (-1, 1):
            _partition(b, s * SPLIT)
    _roof(m.roof)
    for x, w, tone in ((0, 1.75, p.RED[0]), (SIDE, 1.25, p.BLUE_GREEN), (-SIDE, 1.25, p.BLUE_GREEN)):
        walls.curtain(m.interior, x, CY - HY + T + 0.07, F, w + 0.24, 2.0, tone)
    _throne(m.interior)
    _side_rooms(m.interior)
    m.marker("Door", 0, FRONT - 2.1, 0)
    m.work((0.0, CY - 1.0, F, 180), (SIDE - 0.55, CY - 0.45, F, 180), (2.35, CY - HY - 0.85, F, 0))
    m.beds((-6.2, CY + 0.35, F + 0.44), (-3.6, CY + 0.35, F + 0.44), (6.15, CY + 0.6, F + 0.44))
    m.marker("Store", 3.35, CY - 0.6, F)
    _site(m.stages)


def _partition(part, x):
    """A wall between two rooms. Each room has its own door to the terrace."""
    y0, y1 = CY - HY + T, CY + HY - T
    part.loft([[(x - 0.18, y0, z), (x + 0.18, y0, z), (x + 0.18, y1, z), (x - 0.18, y1, z)] for z in (F, F + 0.8, F + 1.6, F + H)], p.LIME, smooth=False)


def _roof(r):
    vault.facade(r, HX, HY, F + H, RISE, cy=CY, color=p.RED, trim=p.LIME)
    y0, y1 = CY - HY + T, CY + HY - T
    for a, c in ((-HX + T, -SPLIT - 0.18), (-SPLIT + 0.18, SPLIT - 0.18), (SPLIT + 0.18, HX - T)):
        vault.vault(r, a, y0, c, y1, F + H, RISE - 0.35)
    # The painted band: the woven mat of the rulers, and a face of stucco over the middle door.
    for turn, y in ((0, CY - HY), (180, CY + HY)):
        with r.placed(0, y, F + H, turn=turn):
            for a, c in ((1.35, HX - 0.35), (-HX + 0.35, -1.35)) if turn == 0 else ((-HX + 0.35, HX - 0.35),):
                vault.mat(r, a, c, 0.4, 0.8)
    for s in (-1, 1):
        with r.placed(s * HX, CY, F + H, turn=90 * s):
            vault.mat(r, -HY + 0.35, HY - 0.35, 0.4, 0.8)
    with r.placed(0, CY - HY, F + H + 0.02):
        mask.face(r, 2.3, 1.62, 0.42)


def _court(b):
    ground.yard(b, [(-6.6, FRONT + 0.4), (-7.2, FRONT - 1.4), (-4.6, FRONT - 2.7), (0, FRONT - 3.0), (4.6, FRONT - 2.7), (7.2, FRONT - 1.4), (6.6, FRONT + 0.4)], 0.028, color=p.FLOOR, soft=1)
    for s in (-1, 1):
        goods.burner(b, s * 3.25, FRONT - 0.65, 0.02, 0.95)
        plant = b.rng.uniform(0, 1)
        with b.placed(s * 5.4, FRONT - 0.75, 0, turn=plant * 90):
            b.lathe(0, 0, 0, [(0.52, 0), (0.5, 0.34), (0.42, 0.36), (0.4, 0.28)], p.LIMESTONE, sides=10, smooth=False)
            plants.agave(b, 0, 0, 0.28, 0.75)
    for x, size in ((HX - 0.55, 0.78), (HX - 1.15, 0.6)):
        goods.jar(b, x, CY - HY - 0.45, F, size, band=p.RED[0] if size < 0.7 else p.CREAM)
    # A visitor put down gifts beside the stair: cloth and feathers.
    home.mat(b, -2.0, CY - HY - 0.95, F, 1.0, 0.7)
    home.cloth(b, -2.2, CY - HY - 0.95, F + 0.02, 0.42, 0.32, 3)
    goods.vase(b, -1.75, CY - HY - 0.95, F + 0.02, 0.3)


def _throne(i):
    y = CY + HY - T
    home.bench(i, 0.0, y - 0.57, F + 0.01, 2.9, 1.05, 0.42)
    with i.placed(0, y - 1.095, F + 0.01):
        vault.mat(i, -1.3, 1.3, 0.05, 0.19, band=0.05, disc=None)
    home.hanging(i, 0.0, y - 0.05, F + 1.95, 1.9, 0.95, base=p.CREAM)
    walls.pole(i, -1.05, 1.05, y - 0.05, F + 1.96)
    home.mat(i, 0, CY - 0.55, F + 0.012, 1.9, 1.0)
    # A bowl with glowing wood warms the room and lights it.
    x, v = -1.55, CY - 0.75
    i.lathe(x, v, F + 0.01, [(0.2, 0), (0.13, 0.12), (0.34, 0.34), (0.37, 0.42)], p.CLAY[1], sides=10, top=False)
    i.lathe(x, v, F + 0.35, [(0.34, 0), (0.1, 0.06)], p.CHARCOAL, sides=9)
    goods.flames(i, x, v, F + 0.39, 0.13)
    goods.vase(i, 1.45, CY - 0.55, F + 0.01, 0.36)
    goods.bowl(i, 1.75, CY - 0.2, F + 0.01, 0.26, fill=p.CHOCOLATE)
    # The fan of feathers on its long handle leans in the corner.
    i.rod((1.78, y - 0.42, F), (1.96, y - 0.07, F + 1.5), 0.026, p.WOOD, sides=6)
    for k in range(7):
        a = math.radians(-60 + k * 20)
        i.beam((1.96, y - 0.08, F + 1.45), (1.96 + math.sin(a) * 0.2, y - 0.06, F + 1.5 + math.cos(a) * 0.5), 0.085, 0.02, p.FEATHERS, up=(0, 1, 0))


def _side_rooms(i):
    z = F + 0.01
    home.bench(i, -6.2, CY + 0.35, z, 1.15, 2.1, 0.4, spots=False, cushion=None)
    i.box(-6.2, CY + 0.1, z + 0.42, 0.95, 1.3, 0.07, p.RED[0], bevel=0.025)
    i.box(-6.2, CY + 1.15, z + 0.42, 0.6, 0.26, 0.1, p.COTTON, bevel=0.03)
    home.bench(i, -3.6, CY + 0.35, z, 1.15, 2.1, 0.4, spots=False, cushion=None)
    i.box(-3.6, CY + 0.1, z + 0.42, 0.95, 1.3, 0.07, p.BLUE_GREEN, bevel=0.025)
    i.box(-3.6, CY + 1.15, z + 0.42, 0.6, 0.26, 0.1, p.COTTON, bevel=0.03)
    home.mat(i, -4.9, CY + 0.2, z, 1.0, 1.5)
    home.bench(i, 6.15, CY + 0.6, z, 1.25, 2.1, 0.4, cushion=None, spots=True)
    home.rack(i, 4.1, CY + HY - T - 0.24, z, 1.75, 1.35, 0.38, 3, _treasure)
    # A writer works on the floor: a long folded book, and paint in shells.
    home.mat(i, 4.2, CY + 0.25, z, 1.3, 0.8, trim=p.BLUE_GREEN)
    for k in range(5):
        with i.placed(3.86 + k * 0.17, CY + 0.25, z + 0.02):
            tilt = 0.05 if k % 2 else 0.0
            i.loft([[(-0.085, -0.13, tilt), (0.085, -0.13, 0.05 - tilt), (0.085, 0.13, 0.05 - tilt), (-0.085, 0.13, tilt)], [(-0.085, -0.13, tilt + 0.012), (0.085, -0.13, 0.062 - tilt), (0.085, 0.13, 0.062 - tilt), (-0.085, 0.13, tilt + 0.012)]], p.CREAM, smooth=False)
    for k, tone in enumerate((p.RED[0], p.BLACK, p.BLUE_GREEN)):
        goods.bowl(i, 3.9 + k * 0.24, CY - 0.05, z + 0.02, 0.15, color=p.CREAM, fill=tone)


def _treasure(part, x, y, z, n):
    if n % 4 == 0:
        goods.vase(part, x, y, z, 0.24)
    elif n % 4 == 2:
        home.cloth(part, x, y, z, 0.27, 0.27, 2)
    else:
        goods.bowl(part, x, y, z, 0.24, fill=p.JADE if n % 3 == 1 else None)


def _site(parts):
    one, two, three = parts
    ground.yard(one, [(-8.9, FRONT - 0.5), (0, FRONT - 0.7), (8.9, FRONT - 0.5), (9.1, CY), (8.9, CY + 3.6), (0, CY + 3.8), (-8.9, CY + 3.6), (-9.1, CY)], 0.03, soft=2, stones=True)
    ground.pegs(one, BASE, every=2)
    ground.pegs(one, outline.rounded(HX, HY, 0, 0, CY, step=4))
    ground.stones(one, -3.6, CY - 0.3, across=4)
    ground.stones(one, 3.2, CY + 0.4, across=3, rows=3)
    ground.plaster_pit(one, 0.3, CY - 0.4, 0.8)
    home.wood_pile(one, 5.8, CY - 0.6, 0.03, length=2.4, across=6, rows=3, turn=80, radius=0.08)
    ground.rubble(two, BASE, F)
    _stones(two, 0.5)
    ground.stones(two, -1.4, FRONT - 1.0)
    ground.plaster_pit(two, 1.2, FRONT - 1.2, 0.7)
    edge = ground.tier(three, BASE, 0, F, band=0.2, body=p.LIMESTONE, edge=p.LIMESTONE)
    ground.floor(three, -HX - 0.93, FRONT, HX + 0.93, CY + 3.03, F, p.LIMESTONE, size=1.6, inside=edge)
    ground.stair(three, 0, FRONT + 0.06, 0, F, 5.6, 4, run=0.34, riser=p.LIMESTONE, tread=p.LIMESTONE, side=p.LIMESTONE)
    _stones(three, 1.0)
    _scaffold(three)


def _stones(part, share):
    """Courses of limestone with no plaster yet. With share under 1 the walls end in steps."""
    line = [*WALL, WALL[0]]
    holes = [(0, 0.875), (AROUND - 0.875, AROUND), (SIDE - 0.62, SIDE + 0.62), (AROUND - SIDE - 0.62, AROUND - SIDE + 0.62)]
    spans, now = [], 0.0
    for a, c in sorted(holes):
        if a > now:
            spans.append((now, a))
        now = c
    for low, high in spans:
        count = max(1, round((high - low) / 0.95))
        for k in range(count):
            (x, y), turn = outline.at(line, low + (high - low) * (k + 0.5) / count)
            rows = max(1, round(5 * (share * part.rng.uniform(0.75, 1.15) if share < 1 else 1)))
            for row in range(rows):
                with part.placed(x, y, F + row * H / 5, turn=turn):
                    part.box(0, T / 2, 0, (high - low) / count - 0.02, T - 0.03 * (row % 2), H / 5 - 0.015, p.LIMESTONE, bevel=0.0)


def _scaffold(part):
    """Beams over the doors, and the wood that holds the stones of the vault."""
    for x, w in ((0, 1.75), (SIDE, 1.25), (-SIDE, 1.25)):
        part.box(x, CY - HY + T / 2, F + H - 0.3, w + 0.7, T + 0.08, 0.28, p.WOOD, bevel=0.025, bottom=True)
    for k in range(9):
        x = -HX + 0.5 + (2 * HX - 1.0) * k / 8
        for s in (-1, 1):
            part.rod((x, CY + s * (HY - 0.3), F + H + 0.02), (x, CY + s * 0.03, F + H + 1.0), 0.05, p.PALE_WOOD, sides=5)
        part.rod((x, CY - HY + 0.2, F + H + 0.05), (x, CY + HY - 0.2, F + H + 0.05), 0.055, p.WOOD, sides=5)
    part.rod((-HX + 0.3, CY, F + H + 1.02), (HX - 0.3, CY, F + H + 1.02), 0.055, p.WOOD, sides=5)
