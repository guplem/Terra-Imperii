"""The home of a family: round ends, clay on poles, and a steep roof of palm leaves, on a low white platform with a small patio."""

from shared import goods, ground, home, outline, palette as p, thatch, walls

HX, HY, H, F = 3.9, 2.15, 2.35, 0.3
CY = 1.35  # the middle of the house
CLAY = 1.62  # above this height the poles are bare, so the smoke goes out and the light comes in
THICK = 0.24
WALL = outline.rounded(HX, HY, HY, 0, CY, bend=6, step=1.2)
POLES = outline.offset(WALL, THICK / 2, closed=True)
BASE = outline.rounded(HX + 0.62, 3.05, 2.4, 0, CY - 0.5, bend=4, step=2.4)
AROUND = outline.length([*WALL, WALL[0]])
DOOR = walls.Hole(0, 1.15, 0, 2.05)
BACK = walls.Hole(AROUND / 2, 1.0, 0, 2.0)
# The poles stand inside the clay, on a shorter line. So the door at the back has another distance on it.
POLE_DOORS = [DOOR, walls.Hole(outline.length([*POLES, POLES[0]]) / 2, BACK.w, BACK.low, BACK.high)]


def _roof():
    return thatch.Roof(HX, HY, HY, F + H, pitch=1.36, eave=0.42, cy=CY, end=0.86, cell=0.5)


def _walls(b, clay=CLAY):
    walls.poles(b, POLES, F + (clay and clay - 0.1), F + H, POLE_DOORS, every=0.4, size=0.05, ties=(0.86,), sides=4)
    if clay:
        doors = [walls.Hole(o.s, o.w, 0, 9) for o in (DOOR, BACK)]
        walls.wall(b, WALL, F, F + clay, doors, THICK, bands=[(F + 0.34, p.RED), (99, p.DAUB)], smooth=True)


def _frames(b):
    for o, turn in ((DOOR, 0), (BACK, 180)):
        y = CY + (HY if turn else -HY)
        with b.placed(0, y, F, turn=turn):
            walls.door_frame(b, o.w, o.high, THICK)


def build(m):
    b = m.body
    ground.yard(b, [(-4.4, -1.4), (-4.6, -3.4), (-2.6, -4.6), (0.6, -4.8), (3.4, -4.4), (4.8, -3.0), (4.4, -1.2), (0, -0.8)], 0.024, soft=1)
    ground.platform(b, BASE, F, rings=3)
    b.box(0, CY - 3.72, 0, 1.7, 0.42, 0.15, p.LIME, bevel=0.03)
    _walls(b)
    _frames(b)
    walls.light(b, WALL, F, walls.Hole(2.3, 0.9, CLAY + 0.04, H - 0.12), THICK)
    walls.light(b, WALL, F, walls.Hole(AROUND - 2.3, 0.9, CLAY + 0.04, H - 0.12), THICK)
    roof = _roof()
    roof.straw(m.roof, 5)
    _patio(b)
    _room(m.interior)
    m.marker("Door", 0, -3.4, 0)
    m.work((1.72, CY + 0.42, F, 0), (-2.35, -2.5, 0.02, 0))
    m.beds((-2.55, CY + 0.35, F + 0.4), (-1.35, CY + 0.75, F + 0.4))
    m.marker("Store", 0.55, CY + 0.6, F)
    _site(m, roof)


def _patio(b):
    goods.metate(b, -2.35, -3.05, 0.02)
    goods.basket(b, -3.1, -3.0, 0.02, 0.44, fill=p.MAIZE)
    goods.bowl(b, -1.8, -3.2, 0.02, 0.3, fill=p.DOUGH)
    goods.jar(b, 1.35, -1.17, F, 0.72)
    goods.jar(b, 1.98, -1.1, F, 0.56, band=p.RED[0])
    home.hive(b, 3.35, -2.75, 0.02, turn=-24)
    home.turkey(b, 1.5, -3.6, 0.02, turn=50)
    home.dog(b, -1.35, -1.2, F, turn=65)
    home.wood_pile(b, -2.75, CY - HY - 0.33, F, length=0.7, across=4, rows=3, turn=90)


def _room(i):
    home.bed(i, -2.55, CY + 0.35, F, blanket=p.RED[0], stripe=p.CREAM)
    home.bed(i, -1.35, CY + 0.75, F, blanket=p.BLUE_GREEN, stripe=p.CREAM)
    goods.hearth(i, 2.75, CY + 0.1, F, fill=p.DOUGH)
    goods.metate(i, 1.72, CY - 0.2, F)
    goods.bowl(i, 1.25, CY - 0.45, F, 0.3, fill=p.MAIZE[0])
    home.rack(i, 1.55, CY + 1.62, F, 1.25, 1.2, 0.36, 3, _pots)
    goods.basket(i, 0.6, CY + 1.55, F, 0.5, fill=p.SQUASH, small=0.4, count=4)
    goods.jar(i, 3.0, CY - 0.72, F, 0.56)
    home.mat(i, 0.0, CY - 0.55, F, 1.5, 0.9)
    goods.tamales(i, 0.0, CY - 0.5, F + 0.02, 0.4)
    # A pole from wall to wall, over the heads, keeps the maize of the year away from the mice.
    i.rod((1.0, CY - HY - 0.08, F + 2.22), (1.0, CY + HY + 0.08, F + 2.22), 0.045, p.WOOD, sides=6)
    for k, v in enumerate((-0.2, 0.35, 0.9)):
        goods.braid(i, 1.0, CY + v, F + 2.2, 0.55 + 0.1 * (k % 2))


def _pots(part, x, y, z, n):
    if n % 3 == 0:
        goods.bowl(part, x, y, z, 0.26)
    elif n % 3 == 1:
        goods.pot(part, x, y, z, 0.25, sides=6)
    else:
        goods.squash(part, x, y, z, 0.24)


def _site(m, roof):
    one, two, three = m.stages
    ground.yard(one, [(x * 1.12, y * 1.12) for x, y in BASE], 0.03, soft=1, stones=True)
    ground.pegs(one, BASE, every=2)
    ground.stones(one, -1.6, CY - 0.4)
    home.wood_pile(one, 1.3, CY, 0.03, length=2.4, across=6, rows=3, turn=80, radius=0.075)
    ground.plaster_pit(one, 3.2, CY - 0.9, 0.6)
    ground.rubble(two, BASE, F)
    walls.poles(two, POLES, F * 0.7, F + H, POLE_DOORS, every=0.4, size=0.05, ties=(0.3, 0.62, 0.95), sides=5)
    ground.plaster_pit(two, 1.6, -3.0, 0.6)
    ground.platform(three, BASE, F)
    _walls(three, 0.95)
    _frames(three)
    roof.frame(three, every=2, battens=4, color=p.PALE_WOOD)
    roof.straw(three, 5, upto=0.4)
