"""A home of timber for a large family: a kitchen and a room to sleep, under one long roof of straw.

The places of the family are the ones of `../brick-house.py`, so nobody has to find a new way after a change of the house.
"""

from kit import furniture, palette as c, props, walls

from craft import frame
from craft.frame import FLOOR as F, Room
from shared import palette as p, straw, yard

HOUSE = Room(-3.7, -2.3, 3.7, 2.7, 2.6, [
    [frame.door(1.75), frame.window(5.45, 0.85)],
    [frame.window(1.4), frame.window(3.6)],
    [frame.window(2.0)],
    [frame.window(2.6)],
])
X0, Y0, X1, Y1 = HOUSE.x0, HOUSE.y0, HOUSE.x1, HOUSE.y1


def build(m):
    b = m.body
    HOUSE.draw(b)
    frame.earth_floor(b, HOUSE)
    roof = HOUSE.roof(m.roof, 1.95, layers=4)
    roof.draw()
    _yard(b)
    _rooms(m.interior)
    m.marker("Door", X0 + 1.75, Y0 - 1.0, 0)
    m.work((-2.6, 1.2, F, 180), (-1.3, -1.4, F, 180), (2.0, Y0 - 1.15, 0, 0))
    m.beds((1.25, 1.3, 0.59), (2.78, 1.3, 0.59))
    m.marker("Store", -0.6, 1.5)
    m.marker("Mat1", 2.15, -0.15, 0.14, 90)
    m.marker("Mat2", 2.15, -0.8, 0.14, 90)
    m.marker("Seat1", -2.4, -0.68, F, 180)
    m.marker("Seat2", -1.6, -0.68, F, 180)
    m.marker("Seat3", -2.4, 0.68, F)
    m.marker("Seat4", -1.6, 0.68, F)
    m.marker("Smoke", -2.35, 1.6, 3.7)
    m.marker("StockWood_2x1x4_posts_each3", -1.4, 3.3, 0)
    m.marker("StockBread_1x1x2_each12", -0.17, 1.1, F)
    m.marker("StockGrain_1x1x1_each7", -0.17, -0.1, F)
    m.marker("StockBerries_1x1x1_each7", -0.2, 0.5, F)
    m.marker("StockGreens_1x1x1_each7", -0.9, 0.5, F)
    m.marker("StockPot_1x1x1", -1.12, 1.54, F)
    m.marker("StockMeat_1x1x1_each7", -0.6, -0.45, F)
    m.marker("SiteWood_5x1x3", 2.75, -4.2, 0)
    m.marker("SiteStone_2x1x2", 0.85, -4.1, 0)
    m.marker("SiteStraw_2x1x3", -1.35, -4.1, 0)
    m.marker("Corner1", -4.2, -4.4, 0)
    m.marker("Corner2", 4.2, 4.0, 0)
    frame.site(m, [HOUSE], [roof])


def _yard(b):
    frame.log_bench(b, 1.75, Y0 - 0.45, 0, w=1.5, high=0.4)
    yard.basket(b, 3.2, Y0 - 0.5, 0, 0.5, fill=c.LEAF[1])
    props.pot(b, 0.4, Y0 - 0.45, 0, 0.4)
    yard.block(b, -0.35, Y0 - 0.5, 0.4, 0.2)
    # Onions and herbs dry under the straw.
    for k in range(4):
        x = -0.95 + k * 0.3
        b.beam((x, Y0 - 0.16, 1.7), (x, Y0 - 0.16, 2.2), 0.025, 0.025, p.ROPE, ends=False)
        b.lathe(x, Y0 - 0.16, 1.5, [(0.03, 0), (0.09, 0.08), (0.08, 0.2), (0.02, 0.32)], (c.YELLOW, c.LEAF[0], c.LEAF[2], c.YELLOW)[k], sides=6)
    yard.field_stones(b, [(-3.6, -3.4), (3.6, -3.4), (4.2, -2.6), (-4.2, -2.6)], 5, keep=[(-1.95, -3.0, 1.0), (2.0, -3.3, 0.7)])


def _rooms(i):
    walls.partition(i, (0.35, Y0 + 0.26), (0.35, Y1 - 0.26), HOUSE.height - 0.1, [walls.gap(1.2, 0.95, 2.0, F)], [(9, p.DRY)], cut=p.TOP)
    for y in (Y0 + 0.4, Y0 + 2.05, 0.9, Y1 - 0.4):
        i.box(0.35, y, F, 0.24, 0.16, HOUSE.height - F - 0.12, c.WOOD, bevel=0.0)
    # The fire is low, and a pot hangs over it.
    frame.hearth(i, -2.6, 1.95, F, 0.46)
    for side in (-1, 1):
        i.rod((-2.6 + side * 0.68, 1.95, F), (-2.6 + side * 0.62, 1.95, 1.35), 0.04, c.BARK, sides=6)
    i.rod((-3.35, 1.95, 1.33), (-1.85, 1.95, 1.33), 0.035, c.PALE_WOOD, sides=6)
    i.beam((-2.6, 1.95, 0.95), (-2.6, 1.95, 1.33), 0.025, 0.025, p.ROPE, ends=False)
    props.pot(i, -2.6, 1.95, 0.68, 0.32, color=c.SOOT)
    furniture.table(i, -2.0, 0.0, F, 1.6, 0.7, color=c.PALE_WOOD)
    for y in (0.68, -0.68):
        frame.log_bench(i, -2.0, y, F, 1.4, high=0.38)
    for x in (-2.4, -1.75):
        props.loaf(i, x, 0.05, 0.87, 0.3)
    i.lathe(-1.4, 0.12, 0.87, [(0.08, 0), (0.14, 0.09), (0.12, 0.09), (0.09, 0.03)], c.WOOD[1], sides=9)
    furniture.shelf(i, -0.45, 2.2, F, w=1.0, h=1.5, rows=3, goods=lambda part, x, y, z: props.jar(part, x, y, z, 0.27))
    yard.basket(i, -0.05, -1.55, F, 0.6, fill=c.GRAIN)
    yard.basket(i, -3.05, -1.5, F, 0.52, fill=c.FRUIT[3])
    # The other room: two beds of wood with straw and wool, hides on the floor, and a chest.
    i.lump(2.15, 0.02, F - 0.02, (1.7, 1.15, 0.05), p.HIDE, sides=11, rough=0.12, small=True)
    furniture.bed(i, 1.25, 1.35, F, blanket=c.OCHRE, length=2.1)
    furniture.bed(i, 2.78, 1.35, F, blanket=p.OCHRE_RED, length=2.1)
    furniture.chest(i, 2.6, -1.65, F, 1.0, turn=180, color=c.PALE_WOOD)
    furniture.stool(i, 1.2, -1.45, F)
    straw.bundle(i, 3.15, -0.95, F, 0.6)
