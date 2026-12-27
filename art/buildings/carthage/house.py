"""The town house, as in the quarter of Byrsa: narrow and high, with a long entrance, a small court and a cistern."""

from shared import goods, ground, palette as p, roofs, signs, walls
from shared.line import basin, fence

X0, X1, Y0, Y1, H = -2.9, 2.9, -5.5, 5.5, 2.75
F = 0.1
FRONT, BACK = -1.25, 1.75  # the court lies between these lines
T = walls.THICK
CORNERS = walls.rectangle(X0, Y0, X1, Y1)
ONE, TWO = walls.rectangle(X0, Y0, X1, FRONT), walls.rectangle(X0, BACK, X1, Y1)  # the blocks with an upper floor
DOOR = 4.85
UP = H + roofs.UP


def build(m):
    b = m.body
    front = [walls.window(1.15), walls.window(2.75), walls.door(DOOR, 1.05, 2.05, F, sign=None)]
    side = [walls.window(2.0), walls.window(9.0)]
    walls.enclosure(b, CORNERS, H, [front, side, [walls.window(1.2), walls.window(3.9)], [walls.window(2.0)]], step=2.6, foot=2.8)
    for i, u in ((1, 4.3), (3, 6.8)):
        walls.post(b, CORNERS[i], CORNERS[(i + 1) % 4], u, H - 0.35)
    with b.indoors():
        ground.red_floor(b, X0 + 0.3, Y0 + 0.3, X1 - 0.3, Y1 - 0.3, F, chips=0.85)
        signs.floor_sign(b, X0 + DOOR, Y0 + 0.5, F, 0.75)
        walls.partition(b, (1.25, Y0 + T - 0.04), (1.25, FRONT), H - 0.01, step=2.2)
        walls.partition(b, (X0 + T - 0.04, FRONT), (1.34, FRONT), H - 0.02, [walls.gap(2.6, 1.0, 2.05, F)])
        walls.partition(b, (X0 + T - 0.04, BACK), (X1 - T + 0.04, BACK), H - 0.02, [walls.door(4.1, 1.0, 2.05, F, step=False, sign=None)])
    _court(b)
    _street(b)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", X0 + DOOR, Y0 - 1.0, 0)
    m.work((-1.95, -2.95, F, 180), (-0.9, 0.35, F, 180), (0.55, -3.6, F, 90))
    m.beds((-1.95, 4.05, F + 0.43), (-0.8, 4.05, F + 0.43))
    m.marker("Store", 0.6, -2.2, F)
    _site(m.stages)


def _court(b):
    """Rain falls from the roofs into the cistern under the court. A stair climbs to the upper floors."""
    ground.stair(b, -2.17, FRONT + 0.12, 90, 0.76, UP - 0.02, 11, run=0.255)
    basin(b, -0.85, 1.2, F, 1.15, 0.66, 0.5, level=0.16)
    goods.pot(b, -0.05, 1.42, F, 0.36)
    ground.planter(b, 2.2, 1.3, F, 0.46)


def _street(b):
    ground.yard(b, [(-2.9, Y0 + 0.3), (-3.1, Y0 - 1.0), (0, Y0 - 1.5), (3.1, Y0 - 1.1), (2.9, Y0 + 0.3)], soft=1, rings=2)
    b.box(-1.0, Y0 - 0.27, 0, 1.9, 0.44, 0.42, p.LIME, bevel=0.05)
    goods.cloth(b, -1.6, Y0 - 0.27, 0.42, 0.42, 0.32, 2)
    ground.planter(b, 0.65, Y0 - 0.42, 0.01, 0.46)
    signs.tanit(b, 0.65, Y0, 1.6, 0.6)
    goods.jar(b, 2.72, Y0 - 0.32, 0, 0.95, tilt=-9)


def _roof(r):
    top = UP - 0.1 + walls.UPPER
    shut = dict(w=0.62, h=0.95, z=0.95, shutter=p.BLUE, bars=0)
    plain = dict(w=0.5, h=0.65, z=1.25)
    walls.upper(r, ONE, H, top - H, [[walls.window(u, **shut) for u in (1.05, 2.9, 4.75)], [walls.window(2.1, **plain)], [], [walls.window(2.1, **plain)]], posts=(0, 1))
    walls.upper(r, TWO, H, top - H, [[walls.window(0.75, 0.8, 1.9, 0.25, bars=0), walls.window(3.9, **plain)], [walls.window(1.8, **plain)], [walls.window(2.9, **plain)], [walls.window(1.8, **plain)]], posts=(2, 3))
    for block in (ONE, TWO):
        low, high = block[0], block[2]
        r.face([(low[0] + 0.02, low[1] + 0.02, H + 0.02), (low[0] + 0.02, high[1] - 0.02, H + 0.02), (high[0] - 0.02, high[1] - 0.02, H + 0.02), (high[0] - 0.02, low[1] + 0.02, H + 0.02)], p.CEDAR[0])
    # A low wall keeps the people of the court out of sight.
    for x in (X0 + 0.16, X1 - 0.16):
        with r.placed(0, 0, H):
            fence(r, [(x, FRONT - 0.1), (x, BACK + 0.1)], 0.95, 0.3, step=3)
    roofs.terrace(r, ONE, top, 0.5, size=2.4, beams=0)
    roofs.terrace(r, TWO, top, 0.5, size=2.4)
    z = top + roofs.UP
    roofs.canopy(r, -2.4, -4.95, 0.7, -2.0, z, 1.75, 0.2)
    goods.rug(r, -0.9, -3.4, z, 1.7, 1.2)
    goods.stool(r, 0.2, -3.1, z, turn=60)
    ground.planter(r, 2.2, -4.8, z, 0.5)
    goods.jar(r, 2.45, -1.75, z, 0.8, tilt=-6)
    # The small room at the head of the stair.
    head = walls.rectangle(0.45, 2.9, X1 - 0.24, Y1 - 0.24)
    walls.upper(r, head, z, 1.95, [[walls.window(0.7, 0.8, 1.65, 0.0, bars=0)]], posts=())
    roofs.terrace(r, head, z + 1.95, 0.16)
    goods.jar(r, -2.35, 5.0, z, 0.9, tilt=-7)
    goods.jar(r, -1.95, 5.0, z, 0.85, tilt=-7)
    for x in (-2.4, -0.2):
        roofs.pole(r, x, 3.2, z, 1.4, 0.04)
    r.rod((-2.5, 3.2, z + 1.36), (-0.1, 3.2, z + 1.36), 0.025, p.PALE_WOOD, sides=5)
    roofs.curtain(r, -2.2, -1.4, 3.2, z + 1.36, 0.95, p.PURPLE)
    roofs.curtain(r, -1.2, -0.5, 3.2, z + 1.36, 0.8, p.LINEN[0], folds=4)


def _rooms(i):
    # The kitchen: the oven, a table and jars.
    goods.tannur(i, -1.95, -2.0, F, 0.85, burns=True)
    goods.table(i, -0.55, -2.0, F, 0.95, 0.6)
    for k in range(3):
        goods.loaf(i, -0.75 + k * 0.08, -2.0 + k * 0.04, F + 0.72 + k * 0.05, 0.3)
    goods.bowl(i, -0.3, -2.05, F + 0.72, 0.26, fill=p.FIG[0])
    goods.shelf(i, -2.37, -3.9, F, w=1.2, h=1.4, turn=90, goods=lambda q, x, y, z, n: goods.pot(q, x, y, z, 0.26))
    goods.rack(i, -1.55, -4.95, F, count=4, size=0.9)
    # A loom leans on the wall, with a cloth that grows from its top.
    with i.placed(0.98, -3.6, F, turn=-90, tilt=-5):
        for x in (-0.7, 0.7):
            i.box(x, 0, 0, 0.08, 0.08, 1.75, p.CEDAR, bevel=0.0)
        i.box(0, 0, 1.6, 1.6, 0.09, 0.09, p.CEDAR, bevel=0.0, bottom=True)
        i.box(0, 0, 0.95, 1.2, 0.03, 0.65, p.PURPLE, bevel=0.0, bottom=True)
        for k in range(9):
            i.box(-0.52 + k * 0.13, 0, 0.42, 0.02, 0.02, 0.53, p.LINEN[0], bevel=0.0, bottom=True)
            i.box(-0.52 + k * 0.13, 0, 0.32, 0.07, 0.07, 0.1, p.CLAY[0], bevel=0.0, bottom=True)
    goods.basket(i, 0.75, -4.8, F, 0.45, fill=[p.PURPLE, p.LINEN[0]])
    # The room where the family lives and sleeps, and its red bath behind a low wall.
    goods.bed(i, -1.95, 4.05, F, blanket=p.BLUE)
    goods.bed(i, -0.8, 4.05, F, blanket=p.PURPLE)
    walls.partition(i, (0.55, 3.3), (0.55, Y1 - T + 0.04), 1.5, thick=0.16)
    goods.bath(i, 1.75, 4.45, F, turn=90)
    goods.pot(i, 0.95, 4.85, F, 0.42, fill=p.WATER[0])
    goods.rug(i, -0.9, 2.45, F, 1.5, 0.9)
    goods.chest(i, -2.1, 2.3, F, 0.8, turn=90)
    goods.stool(i, 0.2, 2.4, F, turn=15)


def _site(parts):
    one, two, three = parts
    ground.marked(one, X0, Y0, X1, Y1)
    doors = [(0, DOOR - 0.6, DOOR + 0.6)]
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, [(X0 - 0.4, Y0 - 0.5), (X1 + 0.4, Y0 - 0.5), (X1 + 0.4, Y1 + 0.4), (X0 - 0.4, Y1 + 0.4)], 0.03)
        ground.post_walls(part, CORNERS, H, share, doors)
    ground.heaps(two, -0.4, -3.4)
    ground.scaffold(two, CORNERS[1], CORNERS[2], 1.4)
    ground.stair(three, -2.17, FRONT + 0.12, 90, 0.76, UP - 0.02, 11, run=0.255)
    ground.beams(three, X0, Y0, X1, FRONT, H)
    ground.beams(three, X0, BACK, X1, Y1, H)
    # The posts of the upper floor stand first.
    for x in (X0 + 0.17, 0, X1 - 0.17):
        for y in (Y0 + 0.17, FRONT - 0.17):
            three.box(x, y, H + 0.155, 0.3, 0.3, 1.7, p.SANDSTONE, bevel=0.0)
