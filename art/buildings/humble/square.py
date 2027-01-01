"""The square of a hamlet: trodden earth, a tall post for the cloth of the city, two logs to sit on, and low racks for the goods of a deal."""

import math

from kit import furniture, palette as c, stages

from shared import palette as p, sticks, straw, yard

POST, HIGH = (0.0, 2.3), 4.35
BAR = 3.62  # the cloth hangs from it, over the heads of the people
SEATS = ((-2.35, -0.75, 72), (2.35, -0.75, -72))  # they look at each other and a little to the front
SEAT = 0.44
RACKS = ((-2.5, 3.3, 3.7, 1.5), (2.48, 3.3, 3.6, 1.5))  # the middle and the size: sacks, baskets and jars stay out of the mud
TOP = 0.13


def build(m):
    b = m.body
    _ground(b)
    _post(b)
    # It has no walls, so the game never opens it (`CityView`), and the branch for the cloth always stays.
    _branch(m.roof)
    for spot in SEATS:
        _seat(b, *spot)
    for spot in RACKS:
        _rack(b, *spot)
    _things(b, m.interior)
    m.marker("Door", 0, -4.7, 0)
    m.marker("Banner1", POST[0], POST[1] - 0.25, BAR - 0.02)
    m.work((0.0, 0.75, 0.02, 0), (-1.05, 0.35, 0.02, 40), (1.05, 0.35, 0.02, -40))
    m.marker("Store", 0.0, -2.2, 0.02)
    m.marker("Corner1", -5, -5, 0)
    m.marker("Corner2", 5, 5, 0)
    # Each good has its own place around the post, with room for six loads. One basket or one sack is one load.
    # The heavy ones lie on the ground, at the two sides.
    m.marker("StockWood_4x1x4_posts_apart120", -4.0, 1.05, 0, 90)
    m.marker("StockStone_1x2x3", 4.1, 1.15, 0)
    m.marker("StockBricks_2x2x3_each2", 4.1, -1.25, 0)
    m.marker("StockBlock_1x2x3", 4.1, -0.05, 0)
    m.marker("StockStraw_1x2x3_each4", -3.97, 3.3, TOP, 90)
    m.marker("StockGrain_3x2x1_each3", -2.78, 3.3, TOP)
    m.marker("StockPot_3x2x2", -1.27, 3.3, TOP)
    for i, good in enumerate(("Bread_1x2x3_each12", "Berries_1x2x3", "Greens_1x2x3", "Meat_1x2x3_each12", "Clay_1x2x3")):
        m.marker(f"Stock{good}", 1.06 + i * 0.71, 3.3, TOP)
    m.marker("SiteWood_3x1x2", -2.0, -5.6, 0)
    m.marker("SiteStone_1x1x1", 1.9, -5.6, 0)
    # The goods of iron.
    m.marker("StockOre_2x1x2_each3", 4.15, -2.60, 0.07, 90)
    m.marker("StockCharcoal_2x1x2_each9", 3.40, -2.60, 0.07, 90)
    m.marker("StockMetal_1x1x3_each4", 4.60, -2.60, 0.07, 90)
    m.marker("StockMetalAxe_1x1x1_each6", 0.55, -2.20, 0.02)
    m.marker("StockMetalPick_1x1x6", -0.35, -1.75, 0.02, 90)
    m.marker("StockMetalSpade_1x1x6", -0.35, -2.65, 0.02)
    m.marker("StockMetalFieldTools_1x1x6", 0.40, -1.75, 0.02)
    _site(m.stages)


def _site(parts):
    """The hole, then the post in its stones, then all but the cloth and the racks."""
    one, two, three = parts
    stages.marked(one, -3.3, -2.6, 3.3, 3.4, pile=False, earth=False)
    yard.hole(one, *POST, 0.34)
    one.rod((-2.2, 0.2, 0.13), (1.9, -0.2, 0.13), 0.12, c.BARK, sides=8, end_color=c.PALE_WOOD)
    for part in (two, three):
        _ground(part)
        _post(part)
    _branch(three)
    two.rod((-1.9, -0.9, 0.17), (0.2, -1.2, 0.17), 0.17, c.BARK, sides=8, end_color=c.PALE_WOOD)
    for spot in SEATS:
        _seat(three, *spot)


def _ground(b):
    line = [(-3.9, -3.0), (-1.9, -4.05), (0.1, -4.55), (2.1, -3.95), (4.0, -2.9), (4.6, -0.5), (4.65, 2.2), (4.3, 4.25), (0.6, 4.6), (-4.1, 4.3), (-4.7, 2.0), (-4.55, -0.8)]
    furniture.ground(b, [tuple(q) for q in furniture._soft(line)], 0.02, soft=0, floor=False)
    # Many people stand and walk in the middle, so the stones lie at the edge.
    keep = [(0, -2.0, 2.6), (0, 1.0, 2.6), (*POST, 1.2), (-4.05, 1.05, 1.6), (4.0, 1.15, 1.4), (4.1, -0.45, 1.0), *((x, y, 2.1) for x, y, _w, _d in RACKS), *((x, y, 1.4) for x, y, _turn in SEATS)]
    yard.field_stones(b, line, 9, keep=keep)


def _post(b):
    """One tall trunk without its bark. Large field stones hold its foot."""
    x, y = POST
    b.bar([(x, y, -0.06), (x + 0.03, y + 0.02, 1.3), (x - 0.03, y + 0.02, 2.7), (x, y, HIGH)], [0.15, 0.13, 0.115, 0.085], c.WOOD[2], sides=9)
    b.lathe(x, y, HIGH - 0.02, [(0.085, 0), (0.13, 0.05), (0.12, 0.16), (0.03, 0.24)], c.PALE_WOOD, sides=9)
    r = b.rng
    # A ring of large stones, and a second one of smaller stones upon it.
    for count, far, high, size in ((8, 0.44, -0.04, 0.46), (6, 0.26, 0.2, 0.34)):
        for k in range(count):
            a = math.tau * k / count + far
            wide = size * r.uniform(0.88, 1.1)
            b.lump(x + math.cos(a) * far, y + math.sin(a) * far, high, (wide, wide * 0.85, wide * 0.75), p.FIELD_STONE, sides=7, rough=0.1, small=True)


def _branch(b):
    """The branch across the post. The cloth of the city hangs from it."""
    x, y = POST
    front = y - 0.12
    sticks.branch(b, (x - 0.72, front, BAR), (x + 0.72, front, BAR + 0.03), 0.05, bend=0.01, sides=7)
    sticks.tie(b, (x, y - 0.03, BAR + 0.01), (0, 0, 1), 0.155, turns=3)
    # Two ropes keep the branch straight.
    for side in (-1, 1):
        b.bar([(x + side * 0.6, front, BAR + 0.04), (x + side * 0.28, y - 0.07, BAR + 0.32), (x, y - 0.03, HIGH - 0.1)], (0.018, 0.018), p.ROPE, sides=5)


def _seat(b, x, y, turn):
    """A split log with its flat side up, on two short pieces of a trunk."""
    with b.placed(x, y, 0, turn=turn):
        for side in (-0.68, 0.68):
            b.rod((side, -0.24, 0.12), (side, 0.24, 0.12), 0.135, c.BARK, sides=8, end_color=c.PALE_WOOD)
        ring = [(math.cos(a) * 0.24, math.sin(a) * 0.2) for a in (math.radians(180 + 180 * k / 6) for k in range(7))]
        b.loft([[(end, u, SEAT + w) for u, w in ring] for end in (-1.08, 1.08)], lambda _, side: c.PALE_WOOD[1] if side == 6 else c.BARK[side % len(c.BARK)], smooth=False, bottom=True)


def _rack(b, x, y, wide, deep):
    """Thin branches side by side over three thick ones, so no sack lies in the wet earth."""
    for k in range(3):
        at = x - wide / 2 + 0.25 + k * (wide - 0.5) / 2
        b.rod((at, y - deep / 2, 0.03), (at, y + deep / 2, 0.03), 0.045, c.BARK, sides=6, end_color=c.PALE_WOOD)
    rows = 11
    for k in range(rows):
        at = y - deep / 2 + 0.07 + k * (deep - 0.14) / (rows - 1)
        lean = b.rng.uniform(-0.03, 0.03)
        b.rod((x - wide / 2 + b.rng.uniform(-0.06, 0.06), at - lean, 0.09), (x + wide / 2 + b.rng.uniform(-0.06, 0.06), at + lean, 0.09), 0.038, c.WOOD, sides=6, end_color=c.PALE_WOOD)


def _things(b, i):
    # A jug of water and two cups on one log for who comes from far, and grass at the foot of the post.
    with i.placed(SEATS[1][0], SEATS[1][1], SEAT, turn=SEATS[1][2]):
        i.lathe(0.72, 0.02, 0, [(0.05, 0), (0.1, 0.06), (0.095, 0.16), (0.045, 0.22), (0.06, 0.27)], c.CLAY, sides=9)
        i.lathe(0.5, 0.08, 0, [(0.03, 0), (0.045, 0.07)], c.WOOD, sides=7)
        i.lathe(0.45, -0.07, 0, [(0.03, 0), (0.045, 0.07)], c.WOOD, sides=7)
    straw.bundle(b, 0.05, 3.42, 0.02, 0.5, turn=20)
