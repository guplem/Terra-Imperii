"""The better home, on a winding lane: a stone front that goes in and out, and an upper room on the roof of earth.

A ladder leads from the large room through a hatch to the roof.

Its side walls have no windows, because the next house can touch them.
"""

from shared import goods, ground, palette as p, roofs, walls

H, F = 2.72, 0.3
X, Y0, Y1 = 4.4, -2.7, 3.2
IN = 0.32  # how far the middle of the front goes back
CORNERS = [(-X, Y0), (-1.75, Y0), (-1.75, Y0 + IN), (1.55, Y0 + IN), (1.55, Y0), (X, Y0), (X, Y1), (-X, Y1)]
ROOMS = [(-X, Y0, -1.75, Y1), (-1.75, Y0 + IN, 1.55, Y1), (1.55, Y0, X, Y1)]
FOOT = [(0.36, 0.15), (0.17, 0.3)]
UPPER = [(0.55, 0.1), (X - 0.12, 0.1), (X - 0.12, Y1 - 0.12), (0.55, Y1 - 0.12)]
UH = 1.95
HATCH = (1.05, -1.1)
HOLES = [[walls.window(1.3)], [], [walls.door(1.65, z=F)], [], [walls.window(1.45)], [], [walls.window(2.2), walls.window(6.6)], []]


def build(m):
    b = m.body
    walls.foot(b, CORNERS, FOOT, stone=1.5)
    walls.enclosure(b, CORNERS, H, HOLES, low=F, stone=0.78, course=0.3, heads=1.6)
    with b.indoors():
        roofs.floor(b, -X + 0.35, Y0 + 0.35, X - 0.35, Y1 - 0.35, F, p.FLOOR)
        walls.partition(b, (1.4, Y0 + 0.35), (1.4, Y1 - 0.3), H - 0.012, [walls.gap(2.95, 1.05, 2.05, F)])
    _lane(b)
    _roof(m.roof)
    _rooms(m.interior)
    m.marker("Door", -0.1, Y0 - 1.5, 0)
    m.work((-2.45, 0.85, F, -90), (-0.15, 2.15, F, 0), (2.85, -1.2, F, 0))
    m.beds((2.35, 1.9, F + 0.37), (3.5, 1.9, F + 0.37))
    m.marker("Store", 2.2, -1.1, F)
    _site(m.stages)


def _lane(b):
    ground.yard(b, [(-X - 0.3, Y0 - 0.2), (-3.8, Y0 - 1.25), (-0.4, Y0 - 1.7), (3.2, Y0 - 1.35), (X + 0.3, Y0 - 0.3), (X + 0.4, Y1 + 0.3), (-X - 0.4, Y1 + 0.3)], 0.02, soft=1)
    b.box(-0.1, Y0 + 0.02, 0, 1.7, 0.62, 0.15, p.PALE_GRAY, bevel=0.03)
    # A bench of stone for the neighbors, and the water of the day.
    b.box(-3.1, Y0 - 0.62, 0, 1.75, 0.42, 0.42, p.GRAY, bevel=0.03)
    b.box(-3.1, Y0 - 0.63, 0.415, 1.85, 0.48, 0.07, p.SLATE, bevel=0.0, bottom=True)
    goods.jar(b, 2.05, Y0 - 0.72, 0.02, 0.86, sides=7)
    goods.jar(b, 2.72, Y0 - 0.68, 0.02, 0.68, sides=6)
    b.box(3.5, Y0 - 0.75, 0, 0.62, 0.5, 0.36, p.WOOD, bevel=0.0)
    b.box(3.5, Y0 - 0.75, 0.35, 0.54, 0.42, 0.03, p.LENTILS, bevel=0.0)


def _roof(r):
    roofs.flat(r, ROOMS, CORNERS, H, heads=1.1, slab=1.4, spouts=((4, 2.2),))
    top = H + roofs.UP
    with r.placed(0, 0, top):
        _upper(r)
    roofs.flat(r, [(*UPPER[0], *UPPER[2])], UPPER, top + UH, heads=0.8, slab=1.25, ceiling=False)
    # A ladder leads from the yard of the roof to the high roof.
    ground.ladder(r, (-0.55, 2.5, top), (0.29, 2.5, top + UH + 0.55), 0.42, 5)
    _hatch(r, top)
    # Life on the roof: grain dries on a mat, cloth hangs from a line, and a gourd of water waits.
    goods.mat(r, -2.85, 1.55, top, 1.7, 1.5, stripe=p.RED)
    goods.heap(r, -2.85, 1.55, top + 0.02, 1.2, 0.95, 0.13, p.TEFF)
    for x in (-3.9, -1.0):
        r.rod((x, -1.5, top - 0.02), (x, -1.5, top + 1.5), 0.045, p.BEAM, sides=5)
    r.beam((-3.9, -1.5, top + 1.45), (-1.0, -1.5, top + 1.45), 0.025, 0.025, p.ROPE, ends=False)
    for k, (x, w, tone) in enumerate(((-3.2, 0.95, p.COTTON[0]), (-2.2, 0.7, p.RED), (-1.45, 0.5, p.STRAW_CLOTH))):
        r.box(x, -1.5, top + 0.62 - k * 0.08, w, 0.035, 0.84 + k * 0.08, tone, bevel=0.0, bottom=True)
        r.box(x, -1.5, top + 0.72, w - 0.01, 0.05, 0.07, p.BLUE if k == 0 else p.COTTON[0], bevel=0.0, bottom=True)
    goods.jar(r, -0.3, -1.6, top, 0.6, sides=6)


def _hatch(r, top):
    """The way from the large room to the roof. Its cover of boards lies beside it."""
    x, y = HATCH
    for s in (-1, 1):
        r.box(x + s * 0.54, y, top - 0.02, 0.16, 1.1, 0.2, p.SLATE, bevel=0.0)
        r.box(x, y + s * 0.47, top - 0.02, 0.92, 0.16, 0.19, p.SLATE, bevel=0.0)
    r.box(x, y, top, 0.93, 0.79, 0.02, p.SOOT, bevel=0.0)
    ground.ladder(r, (1.27, y, top + 0.01), (1.42, y, top + 0.75), 0.42, 1)
    r.box(x + 1.25, y, top, 0.9, 0.9, 0.06, p.WOOD, bevel=0.0)


def _upper(r):
    """The outside of the upper room. The game hides it with the roof, so its holes are dark."""
    holes = [[walls.window(2.55, 0.62, 0.74, 0.72)], [], [], [walls.gap(1.55, 0.85, 1.7, 0.0)]]
    walls.enclosure(r, UPPER, UH, holes, stones=p.SANDSTONE, beams=(0.5,), heads=1.6, stone=0.85, course=0.34, thick=0.2, inside=False)
    x0, y0, x1, y1 = *UPPER[0], *UPPER[2]
    r.face([(x0 + 0.21, y1, 0), (x0 + 0.21, y0, 0), (x0 + 0.21, y0, UH), (x0 + 0.21, y1, UH)], p.SOOT)
    r.face([(x0, y0 + 0.21, 0), (x1, y0 + 0.21, 0), (x1, y0 + 0.21, UH), (x0, y0 + 0.21, UH)], p.SOOT)
    y = y1 - 1.55
    for s in (-1, 1):
        r.box(x0, y + s * 0.47, 0, 0.3, 0.13, 1.72, p.BEAM, bevel=0.0)
    r.box(x0, y, 1.7, 0.34, 1.3, 0.17, p.BEAM, bevel=0.0, bottom=True)


def _rooms(i):
    goods.griddle(i, -3.3, 0.85, F, turn=90, size=0.6, high=0.36)
    goods.breads(i, -3.45, -0.35, F, 4, 0.52)
    goods.stool(i, -2.35, -0.2, F, turn=30)
    goods.shelf(i, -3.78, 2.2, F, 1.0, 1.35, goods=lambda q, x, y, z, n: goods.pot(q, x, y, z, 0.25, color=p.CLAY if n % 3 else None), turn=90)
    goods.jar(i, -3.0, 2.4, F, 0.78, lid=True)
    goods.table(i, -0.15, 1.35, F, 1.15, 0.7, 0.5)
    goods.pot(i, -0.45, 1.32, F + 0.5, 0.24, color=p.CLAY)
    goods.breads(i, 0.1, 1.38, F + 0.5, 2, 0.4)
    goods.mat(i, -0.15, 2.28, F, 1.4, 0.8)
    goods.chest(i, -1.35, 2.5, F, 0.8)
    goods.stool(i, 0.55, 0.45, F, turn=80)
    ground.ladder(i, (0.5, HATCH[1], F), (1.2, HATCH[1], H - 0.02), 0.42, 7)  # it leans on the wall between the rooms
    for x, tone in ((2.35, p.RED), (3.5, p.BLUE)):
        goods.bed(i, x, 1.93, F, blanket=tone, w=0.88, length=1.8)
    goods.chest(i, 3.55, 0.25, F, 0.7, turn=-90)
    goods.cloth(i, 3.55, 0.25, F + 0.49)
    # The store at the front window.
    goods.jar(i, 3.55, -1.8, F, 0.85, lid=True)
    goods.sack(i, 2.85, -1.9, F, 0.6, open_top=p.TEFF[1])
    goods.basket(i, 3.6, -0.95, F, 0.5, lid=True)


def _site(parts):
    one, two, three = parts
    ground.marked(one, -X, Y0, X, Y1, pile=(1.9, 0.9), beams=(-1.9, 0.2))
    ground.fill(one, ROOMS)
    walls.foot(one, CORNERS, FOOT[:1], stone=1.0, open=True)
    doors = [(2, 1.05, 2.25)]
    for part, share in ((two, 0.5), (three, 1.0)):
        ground.yard(part, ground.around(-X, Y0, X, Y1, 0.5), 0.02)
        walls.foot(part, CORNERS, FOOT, stone=1.0)
        ground.fill(part, ROOMS, 0.03)
        ground.layers(part, CORNERS, H, share, doors, low=0.3, bay=1.6, row=0.42)
        ground.layers(part, [(1.4, Y0 + 0.4), (1.4, 0.6)], H, share, closed=False, thick=0.26, row=0.5, wood=())
    ground.scaffold(two, (X + 0.35, Y0), (X + 0.35, Y1), 1.4)
    ground.heaps(two, -1.6, 0.4)
    three.box(-0.1, Y0 + IN + 0.21, H - 0.3, 1.9, 0.42, 0.29, p.BEAM, bevel=0.0, bottom=True)
    ground.beams(three, -X, Y0 + IN, X, Y1, H)
