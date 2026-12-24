"""The workshop of a potter: a wheel in the shade, pots that dry on boards, a round kiln, and black and orange vases."""

import math

from shared import columns, goods, palette as g, plants, roofs, site, walls

X, Y0, Y1 = 5.4, -4.2, 4.2
WALL, PORCH, ROOM = 1.5, -0.9, 1.0  # the right end of the house, its posts, and the front of the closed rooms
H, F = 2.7, 0.12
PITCH = 0.27
KILN = (3.65, 1.35)
WHEEL = (-3.55, -0.42)


def build(m):
    b = m.body
    _shell(b)
    _kiln(b)
    _yard(b)
    with b.indoors():
        _wheel(b)
    roofs.pent(m.roof, -X, PORCH, WALL, Y1, H, PITCH, eave=0.4, tile=(0.68, 1.05))
    _rooms(m.interior)
    m.marker("Door", 0.4, Y0 - 1.0, 0)
    m.work((WHEEL[0], WHEEL[1] + 0.86, F, 0), (-0.35, 1.9, F, 90), (KILN[0], -1.55, 0.03, 180))
    m.marker("Store", -3.4, 2.3, F)
    _site(m.stages)
    # The kiln belongs on the left, where the first camera of the game looks.
    m.mirror()


def _shell(b):
    w = walls.window
    line = [(WALL, PORCH), (WALL, Y1), (-X, Y1), (-X, PORCH)]
    walls.run(b, line, H, [[], [w(1.7), w(5.2)], [w(1.6), walls.gap(3.9, 1.0, 0.95, 1.05)]])
    walls.worn(b, line[1], line[2], 3.4, 0.95)
    with b.indoors():
        site.floor(b, -X + 0.3, PORCH - 0.1, WALL - 0.3, Y1 - 0.3, F, size=1.8)
        b.box((WALL - X) / 2, PORCH - 0.05, 0, WALL + X - 0.72, 0.4, F + 0.006, g.LIMESTONE, bevel=0.0)
        doors = [walls.door(1.9, 1.1, 2.05, F, leaves=0, step=False), walls.door(5.0, 1.1, 2.05, F, leaves=0, step=False)]
        walls.inner(b, (-X + 0.3, ROOM), (WALL - 0.3, ROOM), H - 0.015, doors, walls.COURT)
    for x in (-2.75, -0.45):
        columns.post(b, x, PORCH, F, H - F - 0.17, 0.17)
    b.box((WALL - X) / 2, PORCH, H - 0.17, WALL + X - 0.7, 0.18, 0.18, g.WOOD, bevel=0.0, bottom=True)


def _wheel(b):
    """A heavy wheel near the ground. A helper turns it while the potter pulls the wall of the pot up."""
    x, y = WHEEL
    b.lathe(x, y, F, [(0.16, 0), (0.1, 0.05), (0.1, 0.36)], g.LIMESTONE, sides=8, smooth=False)
    b.lathe(x, y, F + 0.36, [(0.5, 0), (0.52, 0.04), (0.5, 0.09)], g.WOOD[0], sides=14, smooth=False, bottom=True)
    b.lathe(x, y, F + 0.45, [(0.15, 0), (0.24, 0.16), (0.25, 0.32), (0.15, 0.45), (0.19, 0.52), (0.15, 0.5)], g.WET_CLAY[0], sides=10)
    goods.stool(b, x + 0.35, y - 1.0, 0.03, turn=10)
    b.lump(x - 0.95, y + 0.35, F, (0.75, 0.6, 0.45), g.WET_CLAY[1], sides=8, rough=0.1)
    b.lathe(x - 0.9, y - 0.3, F, [(0.18, 0), (0.27, 0.22)], g.JAR[1], sides=8, top=False)
    goods.disc(b, x - 0.9, y - 0.3, F + 0.17, 0.24, g.WATER)
    # Boards on the wall carry the pots that dry in the shade.
    goods.shelf(b, -1.65, ROOM - 0.32, F, w=1.5, h=1.35, rows=3, goods=lambda p, px, py, z, n: goods.vase(p, px, py, z, 0.33, ("jug", "oil", "amphora")[n % 3], wet=True), step=0.45)


def _kiln(b):
    """A room for the fire below, a floor with holes, and over it a dome of clay with the pots. The wood goes in at -y."""
    x, y = KILN
    b.lathe(x, y, 0, [(1.42, 0), (1.38, 0.72), (1.3, 0.76)], lambda *_: b.pick(g.LIMESTONE + g.BRICKS[:1], 0.04), sides=14, smooth=False)
    b.lathe(x, y, 0.74, [(1.24, 0), (1.22, 0.45), (1.06, 0.95), (0.74, 1.35), (0.36, 1.56), (0.3, 1.6)], lambda r, _s: b.pick(g.BRICKS[2] if r % 2 else g.MUD_DARK, 0.04), sides=14)
    b.lathe(x, y, 2.3, [(0.33, 0), (0.3, 0.3), (0.2, 0.3), (0.2, 0.2)], g.MUD_DARK, sides=9, smooth=False)
    goods.disc(b, x, y, 2.52, 0.22, g.SOOT)
    # The tunnel for the wood, with the fire at its mouth.
    b.box(x, y - 1.7, 0, 1.15, 1.1, 0.82, g.BRICKS[1], bevel=0.05)
    b.box(x, y - 2.24, 0, 0.62, 0.1, 0.56, g.SOOT, bevel=0.0)
    for k, (dx, tone) in enumerate(((-0.14, g.EMBER), (0.12, g.FLAME), (0.0, g.EMBER))):
        b.lathe(x + dx, y - 2.33, 0.03, [(0.07, 0), (0.1, 0.1), (0.01, 0.36 - k * 0.05)], tone, sides=5, smooth=False)
    # The door for the pots is closed with broken pieces while the kiln burns.
    with b.placed(x, y, 0, turn=-62):
        b.box(0, -1.17, 0.86, 0.72, 0.24, 0.84, g.WET_CLAY[2], bevel=0.05)
        for k in range(5):
            b.box(-0.22 + (k % 3) * 0.2, -1.3, 0.98 + (k // 3) * 0.3, 0.14, 0.05, 0.16, g.CLAY[k % 3], bevel=0.0, bottom=True)
    # A small mask on the dome keeps bad luck away from the fire.
    with b.placed(x, y - 1.14, 1.42, tilt=68):
        b.lathe(0, 0, 0, [(0.17, 0), (0.12, 0.07)], g.BAND, sides=7)


def _yard(b):
    # One patch, and a part of it lies under the house. Two patches would flicker where they meet.
    site.earth(b, [(-X + 0.3, 0), (-X + 0.1, Y0 + 0.2), (-1.5, Y0 - 0.5), (0.4, Y0 - 1.4), (2.4, Y0 - 0.5), (X, Y0 + 0.4), (X + 0.1, 1.2), (4.7, 3.1), (0, 2.9)], 0.03, rings=2)
    # Pots dry in the sun on long boards.
    for n, y in enumerate((-2.35, -3.35)):
        for s in (-1, 1):
            b.box(-3.1 + s * 1.3, y, 0, 0.3, 0.42, 0.32, g.LIMESTONE, bevel=0.0)
        b.box(-3.1, y, 0.32, 3.4, 0.5, 0.06, g.PALE_WOOD, bevel=0.0, bottom=True)
        for k in range(6):
            goods.vase(b, -4.5 + k * 0.56, y, 0.38, (0.52, 0.42)[n], ("amphora", "krater")[n] if k % 2 else ("jug", "amphora")[n], wet=k > 1 - n or n == 0)
    # The finished vases stand at the street, where the buyers come.
    b.box(-0.78, Y0 + 0.55, 0, 1.1, 0.7, 0.36, g.LIMESTONE, bevel=0.03)
    goods.vase(b, -1.03, Y0 + 0.55, 0.36, 0.85)
    goods.vase(b, -0.5, Y0 + 0.6, 0.36, 0.6, "jug")
    goods.vase(b, 1.75, Y0 + 0.55, 0.03, 1.05, "krater")
    goods.vase(b, 2.55, Y0 + 0.75, 0.03, 0.95)
    # Wood for the fire, and the pit where the clay rests in water.
    for k in range(9):
        row = 0 if k < 5 else 1
        x = 4.6 + (k if row == 0 else k - 4.5) * 0.19 - 0.2
        b.rod((x, -2.5, 0.12 + row * 0.17), (x + 0.02, -1.35, 0.12 + row * 0.17), 0.095, g.BARK, sides=6, end_color=g.PALE_WOOD)
    b.lathe(2.0, -2.2, 0.02, [(0.72, 0), (0.66, 0.2), (0.54, 0.2), (0.5, 0.1)], g.LIMESTONE, sides=10, smooth=False, top=False)
    goods.disc(b, 2.0, -2.2, 0.15, 0.54, g.WET_CLAY[1], 10)
    plants.olive(b, 4.6, 3.3, 0.0, 0.95, seed=6)
    plants.laurel(b, WALL + 0.4, PORCH - 0.35, 0.03, 0.95)


def _rooms(i):
    walls.inner(i, (-1.75, ROOM + 0.1), (-1.75, Y1 - 0.3), H - 0.02, [], walls.PLAIN, thick=0.2)
    # A painter works on a large vase, with the black in a small bowl.
    goods.table(i, 0.35, 1.95, F, 0.62, 0.62, 0.46)
    goods.vase(i, 0.35, 1.95, F + 0.46, 0.62)
    goods.stool(i, -0.4, 2.55, F, turn=80)
    goods.cup(i, 0.5, 2.55, F + 0.0, 0.24)
    goods.shelf(i, -0.3, 3.62, F, w=2.4, h=1.75, rows=4, goods=lambda p, x, y, z, n: goods.vase(p, x, y, z, 0.31, ("jug", "oil", "amphora")[n % 3]) if n % 4 else goods.cup(p, x, y, z, 0.26), step=0.5)
    # The store: vases in straw, and the clay in blocks.
    goods.shelf(i, -3.6, 3.62, F, w=2.6, h=1.75, rows=3, goods=lambda p, x, y, z, n: goods.vase(p, x, y, z, 0.42, "amphora" if n % 2 else "jug"), step=0.55)
    for x, y, z in ((-4.65, 1.5, 0), (-4.29, 1.5, 0), (-4.65, 1.8, 0), (-4.29, 1.8, 0), (-4.47, 1.65, 0.22)):
        i.box(x, y, F + z, 0.32, 0.26, 0.22, g.WET_CLAY, bevel=0.03)
    goods.vase(i, -2.25, 1.75, F, 0.85, "krater")
    goods.basket(i, -4.65, 2.9, F, 0.6, fill=g.STRAW)


def _site(parts):
    one, two, three = parts
    lines = [((WALL, PORCH), (WALL, Y1)), ((WALL, Y1), (-X, Y1)), ((-X, Y1), (-X, PORCH))]
    inside = [((-X + 0.4, ROOM - 0.13), (WALL - 0.4, ROOM - 0.13))]
    site.marked(one, -X, Y0 + 0.8, X, Y1)
    site.stones(one, [*lines, ((-X, PORCH), (WALL, PORCH))])
    x, y = KILN
    one.lathe(x, y, 0.02, [(1.55, 0), (1.45, 0.14), (1.25, 0.14), (1.2, 0.02)], g.EARTH[2], sides=12, smooth=False)
    for part, share in ((two, 0.5), (three, 1.0)):
        site.earth(part, [(-X - 0.3, PORCH - 1.4), (X + 0.3, PORCH - 1.4), (X + 0.3, Y1 + 0.3), (-X - 0.3, Y1 + 0.3)], 0.03, soft=0)
        site.walls(part, lines, H, share)
        site.walls(part, inside, H - 0.05, share, [(0, 1.3, 2.3), (0, 4.4, 5.4)], thick=0.26)
        part.lathe(x, y, 0.03, [(1.42, 0), (1.38, 0.7), (1.1, 0.7), (1.1, 0.1)], g.LIMESTONE + g.BRICKS[:1], sides=14, smooth=False)
        part.box(x, y - 1.7, 0.03, 1.15, 1.1, 0.4 if part is two else 0.78, g.BRICKS, bevel=0.0)
    # The floor of the kiln has holes for the heat, and a frame of branches gives the dome its form.
    three.lathe(x, y, 0.66, [(1.12, 0), (0.1, 0.02)], g.WET_CLAY[2], sides=14)
    for k in range(8):
        a = math.tau * k / 8
        goods.disc(three, x + math.cos(a) * 0.65, y + math.sin(a) * 0.65, 0.70, 0.11, g.SOOT, 6)
        points = [(x + math.cos(a) * r, y + math.sin(a) * r, 0.7 + up) for r, up in ((1.22, 0), (1.18, 0.5), (0.95, 1.02), (0.55, 1.37), (0.05, 1.5))]
        three.bar(points, (0.05, 0.05), g.PALE_WOOD, up=(-math.sin(a), math.cos(a), 0))
    site.scaffold(two, (WALL, Y1), (-X, Y1), H * 0.5)
    site.bricks(two, -2.0, 2.6)
    for px in (-2.75, -0.45):
        columns.post(three, px, PORCH, 0.03, H - 0.2, 0.17)
    three.box((WALL - X) / 2, PORCH, H - 0.17, WALL + X - 0.7, 0.18, 0.18, g.WOOD, bevel=0.0, bottom=True)
    plane = roofs.Pitch((-X, PORCH), 90, PITCH, H + 0.1)
    site.rafters(three, plane, [(-X - 0.2, PORCH - 0.4), (WALL + 0.2, PORCH - 0.4), (WALL + 0.2, Y1 + 0.2), (-X - 0.2, Y1 + 0.2)], battens=3, wall=H)
