"""The cookhouse: an open hut where the maize cooks with lime, goes over the grinding stones and steams in its leaves."""

from shared import goods, ground, home, outline, palette as p, thatch, walls

HX, HY, H, F = 2.75, 2.0, 2.4, 0.2
CY = 0.7
BASE = outline.rounded(HX + 0.6, HY + 0.6, 0.7, 0, CY, bend=3, step=1.6)
POSTS = [(-HX + 0.1, CY - HY + 0.1), (0, CY - HY + 0.1), (HX - 0.1, CY - HY + 0.1), (HX - 0.1, CY), (HX - 0.1, CY + HY - 0.1), (0, CY + HY - 0.1), (-HX + 0.1, CY + HY - 0.1), (-HX + 0.1, CY)]
TOP = F + H


def _roof():
    return thatch.Roof(HX, HY, 0.5, TOP + 0.12, pitch=1.3, eave=0.62, cy=CY, end=0.95, cell=0.46, bend=3)


def _beams(part):
    x0, x1, y0, y1 = -HX + 0.1, HX - 0.1, CY - HY + 0.1, CY + HY - 0.1
    for y in (y0, y1):
        part.rod((x0 - 0.25, y, TOP), (x1 + 0.25, y, TOP), 0.075, p.WOOD, sides=6, end_color=p.CUT_WOOD)
    for x in (x0, x1):
        part.rod((x, y0 - 0.2, TOP + 0.09), (x, y1 + 0.2, TOP + 0.09), 0.065, p.WOOD, sides=6, end_color=p.CUT_WOOD)


def _back(part, clay=True):
    """Only the side of the wind has a wall: clay below and bare poles above."""
    y, x0, x1 = CY + HY - 0.1, -HX + 0.22, HX - 0.22
    count = 24
    for k in range(count + 1):
        x = x0 + (x1 - x0) * k / count
        if abs(x) > 0.12:
            part.beam((x, y, F), (x, y, F + 1.95), 0.075, 0.075, p.PALE_WOOD, up=(0, 1, 0))
    for z in (F + 1.35, F + 1.8):
        part.beam((x0 - 0.1, y, z), (x1 + 0.1, y, z), 0.12, 0.05, p.ROPE)
    if clay:
        for s in (-1, 1):
            part.box(s * (x1 / 2 + 0.06), y, F, x1 - 0.14, 0.2, 1.05, p.DAUB, bevel=0.03)
            part.box(s * (x1 / 2 + 0.06), y, F, x1 - 0.13, 0.215, 0.2, p.RED, bevel=0.0)


def build(m):
    b, i = m.body, m.interior
    ground.yard(b, [(-3.2, -1.6), (-4.0, -2.8), (-2.6, -4.0), (0.4, -4.3), (3.0, -3.9), (4.1, -2.6), (3.4, -1.4), (0, -1.0)], 0.024)
    ground.platform(b, BASE, F, band=0.12)
    walls.posts(b, POSTS, F, TOP, 0.095, fork=True)
    _back(b)
    _beams(b)
    roof = _roof()
    roof.straw(m.roof, 5)
    roof.frame(m.roof, every=3, battens=2)
    _outside(b)
    _kitchen(i)
    m.marker("Door", 0, -3.3, 0)
    m.work((0.75, CY + 0.8, F, 0), (-1.35, CY + 0.62, F, 0), (-1.25, CY - 1.5, F, 180))
    m.marker("Store", 1.5, CY - 1.5, F)
    _site(m, roof)


def _outside(b):
    home.wood_pile(b, -HX - 1.28, CY + 0.2, 0.0, length=0.95, across=7, rows=5, turn=90)
    goods.jar(b, 2.2, -2.38, 0.02, 0.82)
    goods.jar(b, 2.98, -2.36, 0.02, 0.66, band=p.RED[0])
    goods.basket(b, -2.05, -2.85, 0.02, 0.62, fill=p.MAIZE, count=9)
    goods.pack(b, -2.85, -2.45, 0.02, 0.6, fill=p.MAIZE[0], turn=25)
    home.mat(b, 1.2, -3.1, 0.022, 1.2, 0.8, turn=-6)
    for k in range(3):
        goods.squash(b, 0.85 + k * 0.34, -3.1 + 0.1 * (k % 2), 0.045, 0.3 - k * 0.03, p.SQUASH[k])
    home.turkey(b, -0.75, -3.25, 0.02, turn=-60)


def _kitchen(i):
    # The maize boils with lime in the first pot. The tamales steam in the second one.
    goods.hearth(i, 0.75, CY + 0.1, F, fill=p.MAIZE[1], size=0.6)
    goods.hearth(i, 1.95, CY + 0.35, F, fill=p.HUSK[0], size=0.54)
    goods.bowl(i, 0.05, CY + 0.32, F, 0.36, color=p.CLAY[1], fill=p.BURNED[0])
    # Two people grind side by side, and the dough waits in a bowl.
    goods.metate(i, -1.35, CY + 0.0, F)
    goods.metate(i, -2.23, CY + 0.0, F)
    goods.bowl(i, -1.79, CY - 0.3, F, 0.3, fill=p.DOUGH)
    goods.pot(i, -0.72, CY + 0.15, F, 0.46, color=p.CLAY[0], fill=p.MAIZE[1])
    # The low table for the food that is ready.
    for x in (-2.0, -0.5):
        for y in (CY - 0.98, CY - 0.62):
            i.rod((x, y, F), (x, y, F + 0.42), 0.04, p.WOOD, sides=5)
    i.box(-1.25, CY - 0.8, F + 0.42, 1.8, 0.62, 0.06, p.PALE_WOOD, bevel=0.0, bottom=True)
    goods.tamales(i, -1.85, CY - 0.8, F + 0.48, 0.5, 8)
    goods.tamales(i, -1.28, CY - 0.78, F + 0.48, 0.46, 7)
    goods.vase(i, -0.82, CY - 0.7, F + 0.48, 0.28)
    goods.bowl(i, -0.62, CY - 0.96, F + 0.48, 0.19, fill=p.CHOCOLATE)
    goods.bowl(i, -0.92, CY - 0.98, F + 0.48, 0.19, fill=p.CHOCOLATE)
    home.rack(i, 1.55, CY + HY - 0.42, F, 1.5, 1.25, 0.36, 3, _shelf)
    goods.basket(i, -0.55, CY + HY - 0.48, F, 0.5, fill=p.BEANS)
    goods.basket(i, -1.15, CY + HY - 0.48, F, 0.46, fill=p.CHILI)
    goods.jar(i, -1.85, CY + HY - 0.55, F, 0.74)
    goods.jar(i, 2.2, CY - 1.25, F, 0.56, band=p.RED[0])
    # Maize hangs from a pole that lies on the beams.
    i.rod((-HX, CY + HY - 0.36, TOP + 0.19), (HX, CY + HY - 0.36, TOP + 0.19), 0.04, p.WOOD, sides=6)
    for k, x in enumerate((-2.0, -1.45, -0.9, 0.35)):
        goods.braid(i, x, CY + HY - 0.36, TOP + 0.2, 0.62 + 0.12 * (k % 2))


def _shelf(part, x, y, z, n):
    if n % 4 == 1:
        goods.squash(part, x, y, z, 0.24)
    elif n % 4 == 3:
        goods.vase(part, x, y, z, 0.2, lid=n % 8 == 3)
    else:
        goods.pot(part, x, y, z, 0.26, sides=6, fill=p.CHILI if n % 5 == 0 else None)


def _site(m, roof):
    one, two, three = m.stages
    ground.yard(one, outline.offset(BASE, -0.4, closed=True), 0.03, soft=1, stones=True)
    ground.pegs(one, BASE, every=2)
    for x, y in POSTS:
        one.lathe(x, y, 0.03, [(0.3, 0), (0.25, 0.1), (0.16, 0.1), (0.13, 0.012)], p.DARK_EARTH, sides=8, smooth=False, wobble=0.05)
    home.wood_pile(one, 0.9, CY, 0.03, length=2.2, across=5, rows=3, turn=75, radius=0.08)
    ground.stones(one, -1.2, CY + 0.1)
    ground.rubble(two, BASE, F)
    walls.posts(two, POSTS, F * 0.6, TOP, 0.095, fork=True)
    _beams(two)
    ground.plaster_pit(two, -1.4, -2.6, 0.55)
    ground.platform(three, BASE, F, band=0.12)
    walls.posts(three, POSTS, F, TOP, 0.095, fork=True)
    _beams(three)
    _back(three, clay=False)
    roof.frame(three, every=2, battens=4, color=p.PALE_WOOD)
    roof.straw(three, 5, upto=0.4)
