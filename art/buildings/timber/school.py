"""The first school: benches under a roof of straw. A low wall keeps the wind out, and the whole street hears the lesson."""

import math

from kit import furniture, lamps, palette as c, props, walls

from craft import frame
from craft.frame import FLOOR as F, Room
from shared import palette as p, red, straw, yard

X, Y0, Y1 = 3.6, -3.0, 3.3
BENCHES = [(x, y) for y in (0.95, -0.2) for x in (-1.65, 1.65)]
SEAT = 0.32  # low, because children sit here
# The walls are open above: only posts and a beam carry the straw. The front is open to the ground.
HALL = Room(-X, Y0, X, Y1, 2.6, [
    [walls.gap(1.3, 2.05, 2.4, F), walls.gap(3.6, 2.3, 2.4, F), walls.gap(5.9, 2.05, 2.4, F)],
    [walls.gap(1.2, 1.7, 1.45, 0.95), walls.gap(3.15, 1.75, 1.45, 0.95), walls.gap(5.1, 1.7, 1.45, 0.95)],
    [frame.window(1.4), frame.window(5.8)],
    [walls.gap(1.2, 1.7, 1.45, 0.95), walls.gap(3.15, 1.75, 1.45, 0.95), walls.gap(5.1, 1.7, 1.45, 0.95)],
])
LINES = [[(0, 0), (0.35, 1), (0.7, 0)], [(0.14, 0.36), (0.56, 0.36)], [(1.05, 1), (1.05, 0), (1.55, 0)], [(1.85, 1), (2.18, 0), (2.51, 1)]]


def build(m):
    b = m.body
    HALL.draw(b)
    frame.earth_floor(b, HALL)
    b.box(0, Y0 + 0.13, 0, X * 2 - 0.5, 0.3, F - 0.006, c.WOOD, bevel=0.0)
    roof = HALL.roof(m.roof, 2.35)
    roof.draw()
    _street(b)
    with m.porch.placed(-1.21, Y0 - 0.08, 0):
        m.porch.light(*lamps.bowl(m.porch, 1.6), way=(0, -1, 0))
    _class(m.interior)
    _teacher(m.interior)
    _wall(m.interior)
    m.marker("Door", 0, Y0 - 1.4, 0)
    # The teacher stands. The pupils sit on the benches and look to the teacher.
    teacher, feet = (0.0, 1.95), 0.3
    pupils = [(x + dx, y + feet) for x, y in BENCHES for dx in (-0.42, 0.42)]
    m.work((*teacher, F, 0), *((x, y, F, math.degrees(math.atan2(teacher[0] - x, y - teacher[1]))) for x, y in pupils))
    m.marker("Store", 2.7, 1.75, F)
    m.marker("StockBread_4x2x2", -2.55, -2.1, F)
    m.marker("StockWood_3x1x4_posts", 1.6, -1.9, F)
    m.marker("SiteWood_3x1x3", 2.6, -4.9, 0)
    m.marker("SiteStraw_2x1x3", -0.4, -4.8, 0)
    frame.site(m, [HALL], [roof])


def _street(b):
    """What the children leave at the door."""
    with b.placed(3.05, Y0 - 0.3, 0.02, tilt=-14):
        ring = [(math.cos(k * math.tau / 16) * 0.36, 0, 0.38 + math.sin(k * math.tau / 16) * 0.36) for k in range(16)]
        b.bar(ring, (0.05, 0.04), c.PALE_WOOD, closed=True, up=(0, 1, 0))
    b.lump(2.5, Y0 - 0.5, 0, (0.2, 0.2, 0.19), c.YELLOW, sides=7, rough=0.03, smooth=True)
    b.lump(2.25, Y0 - 0.35, 0, (0.16, 0.16, 0.15), c.RED, sides=7, rough=0.03, smooth=True)
    # Hands of the children, in white earth on the wall beside the way in.
    for k, (u, z, tone) in enumerate(((-3.5, 0.95, p.LIME), (-3.46, 1.3, p.OCHRE_RED), (3.48, 1.05, p.LIME), (3.45, 1.42, p.OCHRE_RED))):
        with b.placed(u, Y0 - 0.12, z, roll=(-12, 15, 10, -18)[k]):
            b.box(0, 0, 0, 0.09, 0.02, 0.09, tone, bevel=0.0, bottom=True)
            for n in range(4):
                b.box(-0.036 + n * 0.024, 0, 0.09, 0.016, 0.018, 0.07 - 0.012 * (n in (0, 3)), tone, bevel=0.0)
    props.amphora(b, X + 0.35, -1.0, 0, 0.7)
    props.bush(b, -X - 0.4, 0.75, 0, 0.6)


def _tablet(part, x, y, z, turn):
    """A flat piece of clay with signs. A stick writes on it."""
    with part.placed(x, y, z, turn=turn):
        part.box(0, 0, 0, 0.32, 0.23, 0.035, red.DRY, bevel=0.012)
        for row in range(3):
            part.box(0.0, -0.06 + row * 0.06, 0.036, 0.22, 0.014, 0.004, red.WET, bevel=0.0)
        part.beam((0.22, -0.1, 0.012), (0.25, 0.1, 0.012), 0.018, 0.018, c.PALE_WOOD)


def _class(i):
    for n, (x, y) in enumerate(BENCHES):
        frame.log_bench(i, x, y, F, 1.75, turn=(2, -2, -3, 2)[n], high=SEAT)
        _tablet(i, x + 0.02, y + 0.01, F + SEAT, 8 - n * 6)
        _tablet(i, x + 0.02, y + 0.47, F, 25 - n * 17)


def _teacher(i):
    """A block to sit on with a hide, and a table with stones to count."""
    yard.block(i, 0.0, 2.62, F + 0.44, 0.27)
    i.lump(0.0, 2.6, F + 0.42, (0.66, 0.6, 0.06), p.HIDE, sides=9, rough=0.12, small=True)
    furniture.table(i, 1.45, 1.95, F, 1.05, 0.62, 0.72, turn=-8, color=c.PALE_WOOD)
    with i.placed(1.45, 1.95, F + 0.72, turn=-8):
        i.box(0, 0, 0, 0.8, 0.42, 0.03, c.WOOD, bevel=0.0)
        for row, count in enumerate((4, 2, 5)):
            for k in range(count):
                i.lump(-0.3 + k * 0.12, -0.13 + row * 0.13, 0.025, (0.07, 0.06, 0.045), p.FIELD_STONE, sides=5, small=True)
    yard.basket(i, -1.3, 2.55, F, 0.5, fill=red.DRY)


def _wall(i):
    """A large board with the first letters, and what the class made."""
    y = Y1 - 0.33
    with i.placed(0.0, y, 1.0):
        i.box(0, 0, 0, 2.0, 0.07, 1.05, c.DARK_WOOD, bevel=0.0, bottom=True)
        i.box(0, -0.045, 0.07, 1.84, 0.03, 0.91, p.WET, bevel=0.0, bottom=True)
        for line in LINES:
            for a, e in zip(line, line[1:]):
                i.beam((-0.72 + a[0] * 0.57, -0.068, 0.22 + a[1] * 0.57), (-0.72 + e[0] * 0.57, -0.068, 0.22 + e[1] * 0.57), 0.075, 0.02, p.LIME, up=(0, -1, 0))
    furniture.shelf(i, -2.55, y - 0.16, F, w=1.3, h=0.95, d=0.34, rows=2, goods=lambda part, x, y_, z: _tablet(part, x, y_, z, 90))
    straw.bundle(i, 3.0, 2.75, F, 0.75)
    furniture.lamp(i, 2.25, 2.75, F)
