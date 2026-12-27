"""The home of a family: four oak posts carry a steep roof of straw, and the clay walls between them are low."""

from kit import furniture

from shared import goods, ground, paint, palette as p, thatch, walls

W, D, H, F = 2.4, 2.9, 2.15, 0.05
CORNERS = walls.rectangle(-W, -D, W, D)
POSTS = [(-0.95, -0.95), (0.95, -0.95), (0.95, 0.75), (-0.95, 0.75)]


def build(m):
    b = m.body
    door = walls.door(W, 1.1, 1.98, F, color=p.BLUE, trim=p.OAK, step=False, open=80)
    holes = [[door], [walls.shutter(4.3)], [], [walls.shutter(1.7)]]
    walls.daub(b, CORNERS, H, holes, every=1.45)
    walls.bare(b, CORNERS[1], CORNERS[2], 2.2, 0.5, 0.9)
    walls.bare(b, CORNERS[0], CORNERS[1], 0.72, 0.42, 0.7, rows=4)
    with b.indoors():
        ground.floor(b, CORNERS, F)
        for x, y in POSTS:
            b.rod((x, y, 0), (x, y, H + 0.03), 0.11, p.OAK, sides=7, end_color=p.PALE_OAK[0])
    _yard(b)
    roof = thatch.Roof(-D, -W, D, W, H, pitch=1.28, eave=0.9, side=0.75, form="half", share=0.72)
    r = m.roof
    with r.placed(0, 0, 0, turn=90):
        roof.straw(r, 0.72)
        roof.cap(r)
        roof.rafters(r, step=1.25)
        roof.gable(r, -D, -1, p.DAUB)
        roof.gable(r, D, 1, p.DAUB)
    top = roof.under(0.95) - 0.16
    for x in (-0.95, 0.95):
        # The posts go on up to a long beam that carries the poles.
        r.beam((x, -D + 0.1, top), (x, D - 0.1, top), 0.15, 0.16, p.OAK)
        for y in (-0.95, 0.75):
            r.rod((x, y, H + 0.04), (x, y, top - 0.05), 0.105, p.OAK, sides=6)
    with r.placed(0, -D, 0):
        paint.frieze(r, -1.45, 1.45, H + 0.16, 0.26, y=-0.02)
    _room(m.interior)
    m.marker("Door", 0, -D - 0.95, 0)
    m.work((0, -0.9, F, 180), (-2.35, -4.4, 0, 0))
    m.beds((-1.62, 1.72, F + 0.35), (1.62, 1.72, F + 0.35))
    m.marker("Store", 0.0, 1.75, F)
    ground.house_site(m, CORNERS, H, roof, turn=90, door=(0, W, 1.3), inner=POSTS, pit=(0.1, -1.6), trunks=(0.2, 0.9))


def _yard(b):
    ground.yard(b, [(-2.4, -D + 0.3), (-3.6, -4.0), (-3.0, -5.6), (-0.6, -5.9), (1.8, -5.5), (3.0, -4.2), (2.4, -D + 0.3)])
    goods.quern(b, -2.35, -5.2, 0.0)
    goods.basket(b, -3.05, -5.0, 0, 0.45, fill=p.GRAIN)
    goods.pot(b, -1.75, -5.35, 0, 0.36, fill=p.GRAIN[0])
    # Wood keeps dry under the straw.
    goods.wood_pile(b, -W - 0.42, -1.3, 0, length=0.5, across=6, rows=4, turn=90)
    goods.wood_pile(b, W + 0.42, 1.6, 0, length=0.5, across=5, rows=2, turn=90)
    b.rod((2.35, -4.45, 0), (2.35, -4.45, 0.46), 0.25, p.BARK, sides=8, end_color=p.PALE_OAK[0])
    goods.stuck_axe(b, 2.35, -4.45, 0.4)
    goods.pot(b, 1.6, -D - 0.42, 0, 0.7, band=p.CREAM)
    walls.fence(b, [(-3.75, -3.2), (-3.95, -4.6), (-3.55, -5.7)], 0.75, bay=0.6, row=0.18)


def _room(i):
    furniture.hearth(i, 0, -0.1, F, 0.42, stones=8)
    goods.tripod(i, 0, -0.1, F, high=1.3, wide=0.58, pan=0.5, fill=p.GRAIN[0])
    goods.bed(i, -1.62, 1.72, F, blanket=p.MADDER, stripe=p.WELD)
    goods.bed(i, 1.62, 1.72, F, blanket=p.WOAD, stripe=p.WOOL, fur=True)
    goods.shelf(i, 0.0, 2.48, F, w=1.25, h=1.15)
    goods.chest(i, -1.85, 0.15, F, 0.8, turn=90)
    goods.hides(i, 0, 0.95, F, 1.2, 1.0, turn=14)
    goods.log_seat(i, -1.6, -0.75, F, 0.38, 0.38)
    goods.log_seat(i, 1.55, -0.2, F, 0.38, 0.36)
    # The corner beside the door: pots, bread and meat from the last winter.
    goods.pot(i, 1.75, -2.3, F, 0.6, band=p.CREAM)
    goods.pot(i, 1.2, -2.42, F, 0.4)
    goods.basket(i, -1.8, -2.25, F, 0.5, fill=[p.STRAW[1], p.GRAIN[1]], lumps=4)
    i.rod((-2.19, -1.6, 1.95), (-0.95, -0.95, 1.95), 0.03, p.OAK, sides=5)
    for k in range(3):
        t = 0.2 + k * 0.28
        (goods.ham if k % 2 else goods.herbs)(i, -2.1 + 1.15 * t, -1.55 + 0.6 * t, 1.95)
