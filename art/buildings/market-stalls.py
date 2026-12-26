"""Four stalls around a small square, under striped cloth. Two are empty, because the game lays the goods of the city there."""

import math

from kit import carts, furniture, palette as c, props, stages

# The top of a table.
HIGH = 0.885

# The low pole of the banner at the way in.
POLE = (-2.1, -3.75)


def build(m):
    b = m.body
    _ground(b)
    # (x, y, turn, width, cloth, goods). A stall looks to -y before its turn.
    stalls = [
        (-2.6, 2.1, 6, 3.1, [c.RED, c.LINEN], _food),
        (2.5, 2.3, -5, 2.9, [c.TEAL, c.LINEN], _pots),
        (-3.4, -1.75, 84, 2.6, [c.YELLOW, c.LINEN], _cloth),
        (3.5, -1.5, -82, 2.7, [c.ROSE, c.WHITE], _wares),
    ]
    for x, y, turn, width, cloth, goods in stalls:
        with b.placed(x, y, 0, turn=turn), m.roof.placed(x, y, 0, turn=turn), m.interior.placed(x, y, 0.02, turn=turn):
            _stall(b, width)
            _cover(m.roof, width, cloth)
            goods(b, m.interior, width)
    _square(b)
    b.rod((*POLE, 0), (*POLE, 2.72), 0.06, c.DARK_WOOD, sides=7, radius_b=0.045)
    _site(m.stages, stalls)
    m.marker("Door", 0, -4.0, 0)
    # The sellers behind the tables, and then two guests before each one. The first guests are at different stalls.
    m.work(
        (-2.7, 3.15, 0, 6), (2.6, 3.3, 0, -5), (-3.92, -1.7, 0, 84), (4.55, -1.65, 0, -82),
        *(_guest(x, y, turn, side * 0.55) for side in (-1, 1) for x, y, turn, *_ in stalls),
    )
    m.marker("Store", 0, 3.3, 0)
    m.marker("Banner1", POLE[0], POLE[1] - 0.12, 2.6)
    # The usual place of the stones has a pebble of the ground under it.
    m.marker("SiteStone", 0.35, -4.9, 0)
    # The city has these goods, and the game lays them here. An empty table says that there is none.
    for stall, good, aside, *back in (
        (stalls[0], "StockBread_2x1x1", -0.7),
        (stalls[0], "StockGrain_1x1x2", 0.33),
        (stalls[0], "StockFlour_1x1x2", 0.98),
        (stalls[3], "StockStoneAxe_1x1x3", -0.5, -0.19),
        (stalls[3], "StockStoneFieldTools_1x1x3", -0.5, 0.19),
        (stalls[3], "StockWater_2x1x1", 0.58),
    ):
        _on_table(m, stall, good, aside, *back)


def _on_table(m, stall, good, aside, back=0.0):
    """A place for a good of the city on the table, this far from its middle to the side and to the back."""
    x, y, turn, *_ = stall
    a, before = math.radians(turn), back - 0.45
    m.marker(good, x + math.cos(a) * aside - math.sin(a) * before, y + math.sin(a) * aside + math.cos(a) * before, HIGH, turn)


def _guest(x, y, turn, aside):
    a = math.radians(turn)
    before = -1.5
    return (x + math.cos(a) * aside - math.sin(a) * before, y + math.sin(a) * aside + math.cos(a) * before, 0.02, turn + 180)


def _site(parts, stalls):
    """First the marks and the poles on the ground, then the posts, then stalls with no cloth."""
    one, two, three = parts
    stages.marked(one, -4.2, -2.8, 4.2, 3.0)
    for x, y, turn, width, *_ in stalls:
        props.log_pile(one, x * 1.02, y * 0.95, 0.03, length=2.3, across=4, rows=1, radius=0.07, turn=turn + 70, stakes=False)
    for part in (two, three):
        _ground(part)
        for x, y, turn, width, *_ in stalls:
            with part.placed(x, y, 0, turn=turn):
                _poles(part, width)
                if part is three:
                    _beams(part, width)
                    _table(part, width)
    props.plank_pile(two, 0.2, 0.0, 0.02, length=2.4, rows=4, turn=30)
    furniture.ladder(two, (-2.6, 0.2, 0), (-2.6, 1.2, 2.3))
    with three.placed(0.2, -0.2, 0.02):
        three.box(0, 0, 0, 1.0, 1.0, 0.2, c.STONE, bevel=0.04)


def _ground(b):
    points = [(-4.9, -3.6), (0, -4.3), (5.1, -4.3), (5.3, 0.2), (4.8, 3.7), (0, 4.2), (-4.9, 3.7), (-5.3, 0)]
    furniture.ground(b, points, 0.02, color=c.EARTH[1])


def _stall(b, w):
    _poles(b, w)
    _beams(b, w)
    _table(b, w)


def _poles(b, w):
    for x in (-w / 2, w / 2):
        b.box(x, -0.75, 0, 0.11, 0.11, 2.2, c.WOOD, bevel=0.0)
        b.box(x, 1.05, 0, 0.11, 0.11, 2.75, c.WOOD, bevel=0.0)


def _beams(b, w):
    for x in (-w / 2, w / 2):
        b.beam((x, -0.9, 2.02), (x, 1.12, 2.62), 0.08, 0.09, c.DARK_WOOD)
    b.beam((-w / 2 - 0.15, 1.05, 2.72), (w / 2 + 0.15, 1.05, 2.72), 0.09, 0.09, c.DARK_WOOD)
    b.beam((-w / 2 - 0.15, -0.75, 2.2), (w / 2 + 0.15, -0.75, 2.2), 0.09, 0.09, c.DARK_WOOD)


def _table(b, w):
    b.box(0, -0.45, 0.8, w - 0.2, 0.95, 0.08, c.PALE_WOOD, bevel=0.02, bottom=True)
    count = 7
    for i in range(count):
        b.box((i - (count - 1) / 2) * (w - 0.3) / count, -0.82, 0.06, (w - 0.3) / count - 0.03, 0.05, 0.74, c.WOOD, bevel=0.0)


def _cover(roof, w, cloth):
    props.awning(roof, -w / 2 - 0.2, w / 2 + 0.2, -1.3, 1.2, 2.18, 2.86, cloth, stripes=8 if w < 3 else 10, sag=0.1, valance=0.26)


def _trays(b, w, z=0.88):
    """A low rim, so that nothing falls from the table."""
    b.box(0, -0.9, z, w - 0.2, 0.05, 0.05, c.WOOD, bevel=0.0)
    for x in (-w / 2 + 0.13, w / 2 - 0.13):
        b.box(x, -0.45, z, 0.05, 0.85, 0.05, c.WOOD, bevel=0.0)


def _food(b, i, w):
    """The game lays bread, grain and flour on the table."""
    _trays(b, w)
    # A small balance for the grain hangs from the front beam.
    x = w / 2 - 0.42
    b.rod((x, -0.75, 2.2), (x, -0.75, 1.92), 0.012, c.BRONZE, sides=4)
    b.beam((x - 0.26, -0.75, 1.92), (x + 0.26, -0.75, 1.92), 0.03, 0.03, c.BRONZE)
    for side in (-1, 1):
        b.rod((x + side * 0.24, -0.75, 1.92), (x + side * 0.24, -0.75, 1.68), 0.008, c.BRONZE, sides=4)
        b.lathe(x + side * 0.24, -0.75, 1.63, [(0.05, 0), (0.13, 0.05)], c.BRONZE, sides=8, bottom=True)
    props.crate(i, 1.05, 0.75, 0, 0.6)
    props.basket(i, -w / 2 - 0.35, -0.85, 0, 0.6, fill=[c.LINEN])


def _pots(b, i, w):
    for k, (dx, dy, size, kind) in enumerate(((-1.05, -0.4, 0.55, 0), (-0.65, -0.6, 0.3, 1), (-0.3, -0.35, 0.42, 1), (0.1, -0.55, 0.5, 0), (0.5, -0.4, 0.36, 1), (0.95, -0.5, 0.6, 0))):
        color = [c.CLAY[k % 3], c.TEAL, c.RED, c.CLAY[1], c.OCHRE, c.CLAY[2]][k]
        if kind:
            props.jar(b, dx, dy, 0.9, size, color)
        else:
            props.amphora(b, dx, dy, 0.9, size, color, handles=False)
    props.amphora(i, -w / 2 - 0.3, -1.0, 0, 0.95)
    props.amphora(i, -w / 2 - 0.05, -1.3, 0, 0.8)
    props.dolium(i, w / 2 + 0.4, -0.85, 0, 0.85)
    props.pot(i, w / 2 + 0.1, -1.35, 0, 0.5, fill=c.GRAIN)


def _cloth(b, i, w):
    tones = [c.RED, c.YELLOW, c.TEAL, c.LINEN, c.BLUE, c.DARK_RED]
    for k in range(6):
        x = (k - 2.5) * 0.36
        b.rod((x, -0.85, 1.01), (x, -0.1, 1.01), 0.13, tones[k], sides=7, end_color=c.LINEN)
    for k in range(3):
        b.rod((-0.7 + k * 0.62, -0.8, 1.2), (-0.7 + k * 0.62, -0.12, 1.2), 0.12, tones[(k + 3) % 6], sides=7, end_color=c.LINEN)
    # Long cloths hang from the back beam.
    for k in range(3):
        x, shade = (k - 1) * 0.75, (c.BLUE, c.ROSE, c.RED)[k]
        b.box(x, 1.0, 1.0, 0.6, 0.04, 1.68, b.pick(shade, 0.02), bevel=0.0, bottom=True)
        b.box(x, 1.0, 1.15, 0.62, 0.06, 0.09, c.YELLOW, bevel=0.0, bottom=True)
    props.basket(i, -w / 2 - 0.3, -0.9, 0, 0.6, fill=[c.LINEN, c.WHITE])


def _wares(b, i, w):
    """The game lays tools and jars with water on the table."""
    _trays(b, w)
    # Empty hooks and a cloth to wipe the tools.
    b.rod((-w / 2, 0.98, 2.3), (w / 2, 0.98, 2.3), 0.025, c.DARK_WOOD, sides=5)
    for k in range(3):
        b.box(-0.7 + k * 0.62, 0.98, 1.72, 0.4, 0.04, 0.58, (c.OCHRE, c.LINEN, c.OCHRE)[k], bevel=0.0, bottom=True)
    props.crate(i, -w / 2 - 0.3, -0.85, 0, 0.62, turn=9)
    # On the side away from the cart, which stands close to the other end.
    props.barrel(i, -w / 2 - 0.35, 0.35, 0, 0.9)


def _square(b):
    """In the middle: a small altar stone with flowers. The hand cart waits beside the way in, so that people pass."""
    with b.placed(0.2, -0.2, 0.02):
        b.box(0, 0, 0, 1.0, 1.0, 0.2, c.STONE, bevel=0.04)
        b.box(0, 0, 0.2, 0.62, 0.62, 0.72, c.MARBLE, bevel=0.03)
        b.box(0, 0, 0.92, 0.84, 0.84, 0.14, c.MARBLE, bevel=0.04, bottom=True)
        props.potted(b, 0, 0, 1.06, 0.5, 1.2)
    with b.placed(3.5, -3.75, 0.02, turn=172):
        carts.cart(b)
