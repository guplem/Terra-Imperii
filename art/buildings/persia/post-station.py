"""The post station: a high gate with painted horses, three stalls with fresh horses, beds, bread and wine for the rider."""

from kit import lamps
from shared import columns, goods, ground, paint, palette as p, plants, roofs, walls

X, Y0, Y1 = 6.9, -4.7, 4.9
F = 0.14
HOUSE = walls.rectangle(0.9, 0.7, X, Y1)
H, STALL = 2.8, 2.75
FRONT = 0.95  # the open side of the stable
GX, GW, GH = -1.6, 1.25, 3.3  # the gate: its middle, half of its width and its height
POSTS = [(x, FRONT) for x in (-6.5, -4.15, -1.8, 0.55)]


def build(m):
    b = m.body
    ground.yard(b, [(-X, Y1), (-X, Y0), (GX - 1.6, Y0 - 0.3), (GX, Y0 - 1.7), (GX + 1.6, Y0 - 0.3), (X, Y0), (X, Y1)], 0.01, soft=1)
    walls.enclosure(b, HOUSE, H, [[walls.window(1.2), walls.door(2.75, right=True), walls.window(4.7)], [walls.window(1.2), walls.window(3.1)], [walls.window(1.5), walls.window(4.3)], []])
    with b.indoors():
        roofs.floor(b, 1.25, 1.05, X - 0.35, Y1 - 0.35, F, p.EARTH)
        walls.partition(b, (3.05, 1.0), (3.05, Y1 - 0.3), H - 0.012, [walls.gap(0.95, 1.0, 2.05, F)])
        walls.yard_wall(b, [(0.95, Y1 - 0.18), (-X + 0.18, Y1 - 0.18), (-X + 0.18, 0.7)], STALL, thick=0.36, cap=p.CUT)
    walls.yard_wall(b, [(-X + 0.18, 0.7), (-X + 0.18, Y0), (GX - GW - 0.4, Y0)], 1.9)
    walls.yard_wall(b, [(GX + GW + 0.4, Y0), (X - 0.18, Y0), (X - 0.18, 0.72)], 1.9)
    _gate(b)
    _stable(b)
    _yard(b)
    roofs.floor(b, -X + 0.1, Y0 + 0.1, X - 0.1, Y1 - 0.1, 0.02, p.EARTH)  # the round edge of the yard leaves the corners free
    # The gate has no flat wall for a lamp, so a bowl of fire stands before it.
    with m.porch.placed(GX + 1.45, Y0 - 0.95, 0):
        m.porch.light(*lamps.stand(m.porch, 0.95))
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", GX, Y0 - 1.0, 0)
    m.work((-2.95, 0.3, 0.02, 180), (1.65, -1.1, 0.02, 90), (2.2, 2.9, F, -90))
    m.beds((3.95, 3.65, F + 0.47), (4.95, 3.65, F + 0.47), (5.95, 3.65, F + 0.47))
    m.marker("Store", 2.0, 1.65, F)
    _site(m.stages)


def _gate(b):
    for s in (-1, 1):
        x = GX + s * (GW + 0.35)
        b.box(x, Y0, 0, 0.95, 1.05, GH, p.MUD, bevel=0.04, taper=0.96)
        b.box(x, Y0 - 0.53, 0.45, 0.4, 0.1, 2.0, p.PLASTER, bevel=0.0, bottom=True)
        b.box(x, Y0 - 0.56, 0.55, 0.22, 0.08, 1.8, p.MUD_DARK, bevel=0.0, bottom=True)
        with b.placed(GX + s * (GW - 0.12), Y0 + 0.3, 0.05, turn=90 + s * -10):
            for k in range(3):
                b.box(0.2 + k * 0.37, 0, 0, 0.36, 0.07, 2.55, p.CEDAR, bevel=0.0, bottom=True)
            for level in (0.35, 1.25, 2.1):
                b.box(0.57, 0, level, 1.08, 0.13, 0.09, p.BRONZE, bevel=0.0, bottom=True)
    b.box(GX, Y0, GH - 0.02, 2 * GW + 1.75, 0.9, 0.24, p.CEDAR, bevel=0.024, bottom=True)
    # Painted horses walk over the gate, so each rider knows from far what this house is.
    wide = 2 * GW + 1.5
    b.box(GX, Y0, GH + 0.21, wide, 0.66, 0.86, p.MUD, bevel=0.0)
    for turn in (0, 180):
        with b.placed(GX, Y0, GH + 0.27, turn=turn):
            b.box(0, -0.33, 0, wide - 0.2, 0.05, 0.74, p.PLASTER, bevel=0.0, bottom=True)
            for level in (0.0, 0.67):
                b.box(0, -0.34, level, wide - 0.18, 0.06, 0.07, p.RED, bevel=0.0, bottom=True)
            for k, coat in enumerate((p.CEDAR[1], p.SOOT, p.RED)):
                paint.horse(b, -1.2 + k * 1.22, -0.362, 0.33, 0.56, color=coat)
    roofs.flat(b, GX - wide / 2, Y0 - 0.33, GX + wide / 2, Y0 + 0.33, GH + 1.06, out=0.3, step=0.5)


def _stable(b):
    for x, y in POSTS:
        columns.column(b, x, y, 0.02, STALL - 0.24, 0.115, sides=8)
    for k in range(3):
        x = -5.33 + k * 2.35
        # A trough of mud with hay along the back wall, and a rope to tie the horse.
        b.box(x, 4.12, 0.02, 1.9, 0.6, 0.66, p.MUD_PALE, bevel=0.04)
        b.lump(x, 4.12, 0.62, (1.6, 0.46, 0.34), p.HAY, sides=8, rough=0.14, small=True)
        b.box(x, 2.4, 0.02, 2.0, 2.4, 0.045, p.HAY, bevel=0.024, jitter=0.1)
        if k:
            for level in (0.45, 0.95):
                b.beam((x - 1.175, 1.35, level), (x - 1.175, 3.9, level), 0.08, 0.17, p.PALE_WOOD)
            b.box(x - 1.175, 1.3, 0.02, 0.14, 0.14, 1.25, p.CEDAR, bevel=0.0)
            b.box(x - 1.175, 3.75, 0.02, 0.14, 0.14, 1.25, p.CEDAR, bevel=0.0)


def _yard(b):
    # Fresh water runs into a long trough.
    ground.channel(b, (-6.45, -2.2), (-4.9, -2.2))
    ground.basin(b, -3.6, -2.2, 0, 2.6, 0.95, 0.5)
    # Three saddle cloths wait on a rail for the next rider.
    for x in (2.35, 5.05):
        b.rod((x, -1.1, 0), (x, -1.1, 1.05), 0.06, p.CEDAR, sides=6)
    b.rod((2.15, -1.1, 1.05), (5.25, -1.1, 1.05), 0.055, p.CEDAR, sides=6)
    for k, (tone, rim) in enumerate(((p.RED, p.BLUE), (p.BLUE, p.YELLOW), (p.GREEN, p.CREAM))):
        x = 2.85 + k * 0.85
        for s in (-1, 1):
            b.beam((x, -1.1 + s * 0.02, 1.12), (x, -1.1 + s * 0.2, 0.5), 0.66, 0.035, tone, up=(0, s, 0.3))
            b.beam((x, -1.1 + s * 0.2, 0.52), (x, -1.1 + s * 0.23, 0.42), 0.665, 0.045, rim, up=(0, s, 0.3))
        b.box(x, -1.1, 1.095, 0.66, 0.14, 0.05, tone, bevel=0.0, bottom=True)
    b.box(-1.98, -2.2, 0, 0.44, 0.85, 0.42, p.MUD_PALE, bevel=0.04)  # a block to get on the horse
    plants.plane(b, 5.0, -3.05, 0, 0.98, tall=2.2)
    b.box(5.0, -1.95, 0, 1.9, 0.42, 0.42, p.MUD_PALE, bevel=0.05)
    goods.heap(b, 1.6, -3.95, 0.02, 1.7, 1.0, 0.75, color=p.HAY)
    goods.jar(b, 1.35, 0.4, 0.02, 0.85)
    goods.jar(b, 4.75, 0.35, 0.02, 0.8, color=p.CLAY)


def _roof(r):
    roofs.flat(r, 0.9, 0.7, X, Y1, H, (1, 1, 1, 0))
    r.box(0.98, (0.7 + Y1) / 2, H - 0.03, 0.12, Y1 - 0.74, 0.2, p.MUD, bevel=0.0)  # closes the slit between the two roofs
    roofs.flat(r, -X, FRONT - 0.15, 0.9, Y1, STALL, (1, 0, 1, 1))
    columns.beam(r, (-X + 0.05, FRONT), (0.88, FRONT), STALL - 0.235, 0.26, 0.23)
    # A small high room to watch the road. Its door opens on the roof.
    top, tower = H + roofs.UP, walls.rectangle(4.1, 2.2, 6.6, 4.7)
    plain = dict(w=0.6, h=0.7, z=0.8, bars=0)
    walls.upper(r, tower, top - 0.01, 1.85, [[walls.window(0.75, **plain), walls.window(1.75, **plain)], [walls.window(1.25, **plain)], [walls.window(1.25, **plain)], [walls.door(1.25, 0.8, 1.45, 0.02, leaf=None, step=False)]])
    roofs.flat(r, 4.1, 2.2, 6.6, 4.7, top + 1.84, out=0.34)
    ground.ladder(r, (6.35, -0.75, 0.02), (6.35, 0.38, 3.75), 0.45, 9)  # from the yard to the roof
    goods.rug(r, 2.9, 3.6, top, 1.1, 1.8, turn=90, signs=2)
    # The cloths of the horses dry in the wind.
    for x in (1.3, 3.7):
        r.rod((x, 1.5, top), (x, 1.5, top + 1.2), 0.05, p.CEDAR, sides=5)
    r.rod((1.2, 1.5, top + 1.15), (3.8, 1.5, top + 1.15), 0.03, p.CEDAR, sides=4)
    for k, tone in enumerate((p.RED, p.CREAM, p.BLUE)):
        r.box(1.8 + k * 0.7, 1.5, top + 0.4, 0.58, 0.07, 0.8, tone, bevel=0.0, bottom=True)
    for k in range(4):
        r.rod((-6.1, 1.9 + k * 0.62, STALL + roofs.UP + 0.26), (-5.0, 1.9 + k * 0.62, STALL + roofs.UP + 0.26), 0.27, p.HAY, sides=8, end_color=p.HAY[1])


def _rooms(i):
    for k, tone in enumerate((p.RED, p.BLUE, p.GREEN)):
        goods.bed(i, 3.95 + k, 3.55, F, blanket=tone, w=0.88)
    goods.chest(i, 6.0, 1.42, F, 0.8, turn=180)
    goods.rug(i, 5.3, 2.1, F, 1.7, 0.7)
    # The rider gets sealed wine, bread and flour here, and gives his tablet.
    for k in range(3):
        goods.jar(i, 1.53 + k * 0.51, 4.15, F, 0.85)
    goods.table(i, 1.6, 3.0, F, 0.55, 1.2, 0.62)
    for k in range(3):
        goods.loaf(i, 1.6, 2.65 + k * 0.33, F + 0.62, 0.27, kind=k)
    goods.sack(i, 2.65, 3.45, F, 0.6)
    goods.shelf(i, 1.49, 1.75, F, 1.1, 1.2, turn=90, goods=lambda q, x, y, z, n: goods.pot(q, x, y, z, 0.24, color=p.TABLET if n % 2 else None))


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, Y0, X, Y1, POSTS, 0.115)
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.site(part, -X, Y0, X, Y1)
        ground.brick_walls(part, HOUSE, H, share, [(0, 2.2, 3.3)])
        ground.brick_walls(part, [(0.95, Y1), (-X, Y1), (-X, FRONT)], STALL, share, closed=False)
        low = 1.9 * share
        ground.brick_walls(part, [(-X, FRONT), (-X, Y0), (GX - GW, Y0)], low, 1.0, closed=False)
        ground.brick_walls(part, [(GX + GW, Y0), (X, Y0), (X, 0.7)], low, 1.0, closed=False)
        for s in (-1, 1):
            for k in range(3 if part is two else 6):
                part.box(GX + s * (GW + 0.35), Y0 + 0.1, 0.03 + k * 0.53, 0.94, 1.0, 0.52, p.BRICKS, bevel=0.0)
        for x, y in POSTS:
            (columns.column(part, x, y, 0.03, STALL - 0.24, 0.115, sides=8) if share == 1 else columns.base(part, x, y, 0.03, 0.115))
    ground.scaffold(two, (X, 0.7), (X, Y1), 1.4)
    ground.heaps(two, 2.5, -2.6)
    ground.beams(three, 0.9, 0.7, X, Y1, H)
    ground.beams(three, -X, FRONT, 0.9, Y1, STALL, share=0)
    columns.beam(three, (-X, FRONT), (0.9, FRONT), STALL - 0.21, 0.26, 0.21)
    three.box(GX, Y0 + 0.1, 3.19, 2 * GW + 1.7, 0.8, 0.22, p.CEDAR, bevel=0.0, bottom=True)
