"""The smith of iron and of red enamel. The front is open, so that the light shows the color of the hot iron."""

import math

from kit import walls as kit

from shared import goods, ground, paint, palette as p, thatch, walls

X, Y0, Y1, H, F = 3.4, -2.5, 2.6, 2.75, 0.04
CORNERS = walls.rectangle(-X, Y0, X, Y1)
POSTS = [(-X, Y0), (-1.15, Y0), (1.15, Y0), (X, Y0)]


def build(m):
    b = m.body
    ground.yard(b, [(-4.4, Y0 + 0.5), (-4.6, -4.2), (-2.4, -5.2), (1.6, -5.2), (4.4, -4.3), (4.4, Y0 + 0.5)], 0.02, color=p.DARK_EARTH)
    # Three walls. The fourth side has only posts.
    line = [(X, Y0), (X, Y1), (-X, Y1), (-X, Y0)]
    foot = [(0.4, p.DAUB_DARK), (9, p.DAUB)]
    holes = [[walls.shutter(3.5, 0.6, 0.6, 1.2)], [], [walls.shutter(1.5, 0.6, 0.6, 1.2)]]
    _three_walls(b, line, holes, foot)
    for x, y in POSTS:
        b.rod((x, y, 0), (x, y, H - 0.03), 0.14, p.OAK, sides=8, end_color=p.PALE_OAK[0])
    for x, k in ((-1.15, -1), (1.15, 1), (-X, 1), (X, -1)):
        b.beam((x, Y0, H - 0.62), (x + k * 0.6, Y0, H - 0.02), 0.1, 0.11, p.OAK)
    b.beam((-X - 0.2, Y0, H + 0.06), (X + 0.2, Y0, H + 0.06), 0.2, 0.2, p.OAK)
    with b.indoors():
        ground.floor(b, CORNERS, F, inset=0.05, color=p.DARK_EARTH)
    roof = _main()
    roof.straw(m.roof, 0.62)
    roof.cap(m.roof, gap=(-2.25, -0.65))
    _smoke(m.roof, roof)
    roof.rafters(m.roof, step=1.15)
    for x, way in ((-X, -1), (X, 1)):
        roof.gable(m.roof, x, way, p.DAUB)
    _front(b)
    _works(m.interior)
    m.marker("Door", 0, Y0 - 1.0, 0)
    m.work((-1.85, -3.2, 0.02, 0), (-1.75, 0.3, F, 180), (2.05, 0.45, F, 90))
    m.marker("Store", 0.65, 1.65, F)
    ground.house_site(m, CORNERS, H, roof, door=(0, X, 6.0), inner=POSTS[1:3], pit=(0.4, -0.9), trunks=(-0.4, 0.9))
    furnace = m.stages[2]
    _hearth(furnace, fire=False)


def _main():
    return thatch.Roof(-X, Y0, X, Y1, H, pitch=1.12, eave=0.5, side=0.6, form="half", share=0.6)


def _three_walls(b, line, holes, foot):
    for n, (a, c) in enumerate(zip(line, line[1:])):
        length = math.dist(a, c)
        with b.along(a, c):
            kit._side(b, 0, 0, length, H, holes[n], foot, 0.95, True)
            with b.indoors():
                low, high = (0.0 if n == 0 else 0.24), length - (0.0 if n == 2 else 0.24)
                kit._side(b, 0.24, low, high, H, holes[n], [(9, p.DAUB)], 1.2, False)
                b.face([(0, 0, H), (length, 0, H), (high, 0.24, H), (low, 0.24, H)], b.pick(p.CUT))
            for o in holes[n]:
                kit._reveal(b, o, 0.24, p.DAUB)
                kit._dress(b, o, 0.24)
            for u in ([0] if n else []) + [length / 2 - 0.35 * (n != 1)]:
                b.rod((u, 0.05, 0), (u, 0.05, H + 0.045), 0.105, p.OAK, sides=6, end_color=p.PALE_OAK[0])
    # The ends of the side walls, where the open front begins.
    for x, k in ((X, -1), (-X, 1)):
        b.box(x + k * 0.12, Y0 + 0.02, 0, 0.23, 0.04, H, p.DAUB, bevel=0.0)


def _hearth(i, fire=True):
    """A block of dark clay with a bed of coal, a black wall behind it, and a hood that takes the smoke up."""
    x, y = -1.75, 1.72
    i.box(x, y, F, 1.8, 1.15, 0.6, p.DAUB_DARK, bevel=0.05)
    for dx, dy, w, d in ((0, -0.47, 1.8, 0.2), (-0.8, 0.0, 0.2, 0.75), (0.8, 0.0, 0.2, 0.75)):
        i.box(x + dx, y + dy, F + 0.6, w, d, 0.12, p.GRANITE, bevel=0.03)
    i.box(x, y + 0.48, F + 0.6, 1.8, 0.18, 1.0, p.SOOT, bevel=0.0)
    i.box(x, y - 0.0, F + 0.6, 1.4, 0.74, 0.05, p.CHARCOAL[2], bevel=0.0)
    # The hood narrows from the wall to the straw.
    low, high = ([(x - a, y - f, z), (x + a, y - f, z), (x + a, y + 0.57, z), (x - a, y + 0.57, z)] for a, f, z in ((0.95, 0.1, F + 1.6), (0.3, -0.15, 2.72)))
    i.loft([low, high], p.DAUB_DARK, smooth=False, bottom=True, top=True)
    i.box(x, y + 0.235, F + 1.5, 1.98, 0.7, 0.12, p.SOOT, bevel=0.0, bottom=True)
    if not fire:
        return
    for k in range(9):
        a = k * 2.4
        d = 0.13 * math.sqrt(k)
        i.lump(x + math.cos(a) * d * 1.5, y - 0.05 + math.sin(a) * d * 0.8, F + 0.62, (0.24, 0.22, 0.16), p.EMBER if k < 6 else p.CHARCOAL, sides=5, small=True)
    goods.flames(i, x, y, F + 0.72, 0.4)
    # The hot iron in the coal.
    i.beam((x + 0.12, y - 0.95, F + 0.86), (x + 0.03, y - 0.3, F + 0.8), 0.05, 0.05, p.IRON)
    i.beam((x + 0.03, y - 0.32, F + 0.8), (x, y - 0.1, F + 0.79), 0.055, 0.055, p.EMBER)


def _anvil(part, x, y, z):
    """The anvil stands in a trunk, with hot iron and a hammer on it."""
    part.rod((x, y, z), (x, y, z + 0.52), 0.32, p.BARK, sides=9, end_color=p.PALE_OAK[1])
    part.box(x, y, z + 0.52, 0.42, 0.26, 0.24, p.IRON, bevel=0.03, taper=1.12)
    part.beam((x + 0.2, y, z + 0.69), (x + 0.45, y, z + 0.7), 0.1, 0.1, p.IRON)
    part.beam((x - 0.3, y - 0.02, z + 0.79), (x + 0.1, y - 0.02, z + 0.79), 0.05, 0.045, p.EMBER)
    part.beam((x - 0.62, y - 0.05, z + 0.79), (x - 0.3, y - 0.02, z + 0.79), 0.045, 0.045, p.IRON)
    part.beam((x + 0.05, y - 0.38, z + 0.83), (x + 0.12, y + 0.1, z + 0.83), 0.04, 0.04, p.PALE_OAK)
    part.box(x + 0.12, y + 0.1, z + 0.77, 0.22, 0.1, 0.11, p.IRON, bevel=0.0, bottom=True)


def _smoke(r, roof):
    """A small raised roof lets the smoke out over the hearth. Soot makes the straw around it dark."""
    x, z = -1.45, roof.top
    for face in r.faces:
        middle = sum(face.points[1:], face.points[0].copy()) / len(face.points)
        near = max(0.0, 1 - math.hypot((middle.x - x) / 1.9, (middle.z - z) / 1.5))
        if near:
            shade = 1 - 0.55 * min(1.0, near * 1.5)
            face.colors = [tuple(v * shade for v in tone[:3]) + tuple(tone[3:]) for tone in face.colors]
    r.box(x, roof.cy, z - 0.25, 1.5, 0.5, 0.62, p.SOOT, bevel=0.0)
    for dx in (-0.75, 0.75):
        for dy in (-0.42, 0.42):
            r.rod((x + dx, roof.cy + dy, z - 0.6), (x + dx, roof.cy + dy, z + 0.42), 0.065, p.OAK, sides=5)
    top = thatch.Roof(x - 0.8, roof.cy - 0.42, x + 0.8, roof.cy + 0.42, z + 0.36, pitch=0.95, eave=0.42, side=0.3, thick=0.17)
    top.straw(r, 0.6)
    top.cap(r, 0.35, rods=False)


def _works(i):
    _hearth(i)
    # Two bellows of leather blow through the wall of the hearth.
    for y in (1.42, 1.97):
        with i.placed(-2.9, y - 0.05, F + 0.62, turn=90):
            i.lathe(0, 0, -0.62, [(0.17, 0), (0.17, 0.5)], p.OAK[0], sides=6)
            i.lathe(0, 0, -0.12, [(0.23, 0), (0.25, 0.04), (0.17, 0.13), (0.25, 0.22), (0.17, 0.31), (0.23, 0.38)], p.LEATHER, sides=8, smooth=False)
        i.rod((-2.82, y - 0.05, F + 0.62), (-2.6, y - 0.05, F + 0.66), 0.045, p.IRON, sides=5)
    _anvil(i, -0.25, 0.45, F)
    # Half of a wine jar holds the water for the hot iron.
    i.lathe(-0.4, 1.75, F, [(0.12, 0), (0.27, 0.2), (0.33, 0.5), (0.3, 0.66)], p.CLAY[2], sides=9, top=False, bottom=True)
    i.lathe(-0.4, 1.75, F + 0.55, [(0.31, 0), (0.05, 0.01)], p.WATER, sides=9)
    # The bench for enamel: bronze horse gear with red glass, and a small oven.
    i.box(2.72, 0.35, F + 0.72, 0.66, 2.0, 0.08, p.PALE_OAK, bevel=0.025, bottom=True)
    for y in (-0.5, 1.2):
        i.box(2.72, y, F, 0.5, 0.1, 0.72, p.OAK, bevel=0.0)
    for k, (dx, dy, tone) in enumerate(((-0.12, -0.7, p.RED), (0.12, -0.45, p.GOLD), (-0.1, -0.2, p.RED), (0.1, 0.05, p.BLUE), (-0.12, 0.3, p.RED))):
        i.lathe(2.72 + dx, 0.35 + dy, F + 0.8, [(0.11, 0), (0.1, 0.025)], p.BRONZE, sides=8)
        i.lathe(2.72 + dx, 0.35 + dy, F + 0.825, [(0.07, 0), (0.03, 0.03)], tone, sides=7)
    goods.pot(i, 2.75, 1.1, F + 0.8, 0.24, fill=p.RED)
    i.lathe(2.75, 1.95, F, [(0.36, 0), (0.38, 0.35), (0.24, 0.62), (0.1, 0.7)], p.CLAY[1], sides=9)
    i.box(2.55, 1.66, F + 0.08, 0.24, 0.1, 0.24, p.EMBER, bevel=0.0)
    goods.log_seat(i, 1.35, 0.85, F, 0.36, 0.38)
    # Swords and tools on the back wall.
    i.beam((-0.55, Y1 - 0.29, 1.95), (2.2, Y1 - 0.29, 1.95), 0.07, 0.1, p.OAK)
    for k in range(5):
        goods.sword(i, -0.35 + k * 0.32, Y1 - 0.35, 0.96, 1.0)
    for k, kind in enumerate(("axe", "hammer")):
        goods.tool(i, 1.55 + k * 0.4, Y1 - 0.46, F, kind, tilt=8, length=1.35)
    for k in range(4):
        i.beam((1.2 + (k % 2) * 0.09, 1.95 + k * 0.06, F + 0.04 + (k // 2) * 0.07), (2.15 + (k % 2) * 0.06, 1.95 + k * 0.05, F + 0.04 + (k // 2) * 0.07), 0.06, 0.06, p.IRON)


def _front(b):
    # A wheel with an iron tire, an idea of the Celts that Rome took over.
    for x, y, turn, tilt in ((-3.75, -2.95, 14, -14), (-3.81, -3.22, 14, -14)):
        with b.placed(x, y, 0.0, turn=turn, tilt=tilt):
            _wheel(b, 0.6)
    # One anvil stands in the light before the house, so that the street sees the work.
    _anvil(b, -1.85, -4.0, 0.02)
    goods.wood_pile(b, -1.6, Y1 + 0.42, 0, length=0.5, across=7, rows=3)
    b.lump(3.4, -3.5, 0.0, (1.4, 1.15, 0.4), p.CHARCOAL, sides=9, rough=0.12, vary=0.12)
    for k in range(11):
        a, d = k * 2.4, 0.19 * math.sqrt(k)
        b.lump(3.4 + math.cos(a) * d * 1.2, -3.5 + math.sin(a) * d, max(0.0, 0.34 - d * 0.62), (0.27, 0.24, 0.2), p.CHARCOAL, sides=5, vary=0.15, small=True)
    goods.basket(b, 2.3, -3.75, 0.02, 0.55, fill=p.CHARCOAL)
    goods.tool(b, 3.36, -2.91, 0.0, "shovel", turn=0, tilt=12, length=1.3)
    # A shield waits for its owner, and the sign of the smith stands before the straw, where the street sees it.
    paint.shield(b, 1.62, Y0 - 0.42, 0.02, 1.25, p.BLUE, p.YELLOW, turn=6, tilt=-14)
    b.rod((1.6, Y0 - 0.06, 0), (1.62, Y0 - 0.06, 1.3), 0.045, p.OAK, sides=5)
    goods.barrel(b, 2.65, Y0 - 0.45, 0, 0.9)
    b.rod((-2.75, -3.4, 0), (-2.75, -3.4, 2.1), 0.065, p.OAK, sides=6, end_color=p.PALE_OAK[0])
    with b.placed(-2.75, -3.48, 1.68):
        b.box(0, 0.0, -0.33, 0.86, 0.06, 0.72, p.RED, bevel=0.0, bottom=True)
        paint.arms(b, 0, 0.03, 0.31, y=-0.045)


def _wheel(b, r):
    """It stands on the ground and looks to -y."""
    for far, wide, tone, deep in ((r - 0.075, 0.11, p.PALE_OAK, 0.1), (r - 0.012, 0.028, p.IRON, 0.125)):
        ring = [(math.cos(math.tau * i / 16) * far, 0, r + math.sin(math.tau * i / 16) * far) for i in range(16)]
        b.bar(ring, (wide, deep), tone, closed=True, up=(0, 1, 0))
    for i in range(8):
        a = math.tau * i / 8
        b.beam((0, 0, r), (math.cos(a) * (r - 0.12), 0, r + math.sin(a) * (r - 0.12)), 0.05, 0.05, p.OAK, up=(0, 1, 0), ends=False)
    with b.placed(0, 0.13, r, tilt=90):
        b.lathe(0, 0, 0, [(0.09, 0), (0.11, 0.06), (0.11, 0.2), (0.08, 0.27)], p.BRONZE, sides=8, bottom=True)
