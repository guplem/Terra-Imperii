"""The camp of the wood cutters: an open shed, a saw frame over a trunk, and wood in piles."""

from kit import furniture, palette as c, props, roofs, stages

X0, X1, Y0, Y1 = -3.9, 0.7, 0.2, 3.2


def build(m):
    b = m.body
    _ground(b)
    _shed(m)
    _saw(b)
    _rack(b)
    props.plank_pile(b, -3.5, -1.7, 0.02, length=2.3, width=0.95, rows=5, turn=78)
    _chop(b)
    m.marker("Door", 0.2, -3.6, 0)
    m.work((-1.55, -1.75, 0.02, 200), (1.2, -0.1, 0.02), (1.2, -2.85, 0.02, 180), (-2.3, 1.1, 0.02))
    m.marker("Store", 2.65, 0.8, 0.02)
    m.marker("StockStoneAxe_1x1x3", -0.55, 0.75, 0.02)
    m.marker("StockWood_7x1x5_posts", 2.65, 2.0, 0.14, 90)
    m.marker("SiteWood", 3.6, -4.5, 0)
    # The goods of iron.
    m.marker("StockMetalAxe_1x1x3", -0.53, 1.15, 0.02)
    _site(m.stages)


def _site(parts):
    """First the marks, then posts, then the frame and the work places."""
    one, two, three = parts
    stages.marked(one, -3.7, -2.4, 3.5, 2.7)
    _ground(two)
    _ground(three)
    for x in (X0, (X0 + X1) / 2, X1):
        for y in (Y0, Y1):
            one.lathe(x, y, 0.02, [(0.34, 0), (0.26, 0.12), (0.14, 0.12), (0.12, 0.02)], c.EARTH[0], sides=8, smooth=False)
    for part in (two, three):
        _posts(part)
    props.log_pile(two, 2.65, 2.0, 0.02, length=2.9, across=4, rows=1, radius=0.19, turn=90)
    props.plank_pile(two, -3.5, -1.7, 0.02, length=2.3, width=0.95, rows=5, turn=78)
    furniture.ladder(two, (-1.6, -0.9, 0), (-1.6, Y0 - 0.1, 2.3))
    _beams(three)
    _boards(three)
    for t in (0.1, 0.5, 0.9):
        y, z = Y0 + (Y1 - Y0) * t, 2.36 + 0.76 * t
        three.beam((X0 - 0.3, y, z), (X1 + 0.3, y, z), 0.09, 0.08, c.PALE_WOOD)
    props.log_pile(three, 2.65, 2.0, 0.02, length=2.9, across=5, rows=2, radius=0.19, turn=90)
    _trestles(three)


def _ground(b):
    furniture.ground(b, [(-4.4, -2.9), (-0.5, -3.7), (3.6, -3.1), (4.5, 0), (3.9, 3.2), (0.3, 3.5), (-4.3, 3.4), (-4.7, 0.2)], 0.02)


def _posts(b):
    for x in (X0, (X0 + X1) / 2, X1):
        furniture.post(b, x, Y0, 0, 2.2, 0.17, color=c.BARK, brace=0.45 if x == (X0 + X1) / 2 else 0)
        furniture.post(b, x, Y1, 0, 2.95, 0.17, color=c.BARK)


def _beams(b):
    for x in (X0, (X0 + X1) / 2, X1):
        b.beam((x, Y0 - 0.1, 2.2), (x, Y1 + 0.1, 2.98), 0.13, 0.15, c.BARK)
    for y, z in ((Y0, 2.22), (Y1, 2.97)):
        b.beam((X0 - 0.3, y, z), (X1 + 0.3, y, z), 0.16, 0.17, c.WOOD, bevel=0.03)


def _boards(b):
    """The back and one side are closed with rough boards."""
    count = 13
    for k in range(count):
        x = X0 + (X1 - X0) * (k + 0.5) / count
        b.box(x, Y1 + 0.09, 0.08, (X1 - X0) / count - 0.025, 0.06, 2.65 + b.rng.uniform(-0.1, 0.12), c.WOOD, bevel=0.0)
    for k in range(6):
        b.box(X0 - 0.09, (Y0 + Y1) / 2, 0.15 + k * 0.3, 0.06, Y1 - Y0 + 0.2, 0.27, c.WOOD, bevel=0.0, bottom=True)


def _shed(m):
    b, i = m.body, m.interior
    _posts(b)
    _beams(b)
    _boards(b)
    roofs.board_roof(m.roof, X0, Y0, X1, Y1, 2.3, 0.76, eave=0.55, side=0.35, board=0.38, color=c.PALE_WOOD)
    # The work bench and the tools of the camp.
    furniture.table(b, -2.4, 2.45, 0.02, 2.3, 0.75, 0.85)
    b.rod((-3.1, 2.4, 0.95), (-2.0, 2.45, 0.95), 0.08, c.PALE_WOOD, sides=7)
    i.box(-1.7, 2.35, 0.87, 0.3, 0.12, 0.12, c.WOOD, bevel=0.02)
    i.box(-2.9, 2.2, 0.87, 0.34, 0.05, 0.03, c.IRON, bevel=0.0)
    for k, kind in enumerate(("axe", "axe", "hammer", "shovel")):
        props.tool(i, -0.85 + k * 0.34, 2.8, 0.05, kind, tilt=9, length=1.35)
    for k in range(3):
        i.rod((-3.55 + k * 0.17, 0.9 + k * 0.07, 0.02), (-3.6 + k * 0.15, 2.7, 2.1), 0.055, c.PALE_WOOD, sides=5)
    props.basket(i, -3.3, 1.55, 0.02, 0.6, fill=c.PALE_WOOD)
    props.crate(b, 0.2, 1.7, 0.02, 0.65, turn=10, fill=c.STRAW[0])
    furniture.stool(i, -1.4, 1.5, 0.02)
    props.amphora(i, 0.3, 2.6, 0.02, 0.75)


def _trestles(b):
    with b.placed(1.2, -1.45, 0.02, turn=8):
        for x in (-1.05, 1.05):
            for side in (-1, 1):
                b.beam((x, -side * 0.5, 0), (x, side * 0.32, 1.12), 0.1, 0.1, c.WOOD, up=(1, 0, 0))
                b.beam((x + 0.02, side * 0.38, 0.22), (x - 0.02, -side * 0.38, 0.22), 0.06, 0.07, c.WOOD)


def _saw(b):
    """A trunk on two trestles and a frame saw in it."""
    _trestles(b)
    with b.placed(1.2, -1.45, 0.02, turn=8):
        b.rod((-1.8, 0, 1.0), (1.75, 0, 1.0), 0.23, c.BARK, sides=9, end_color=c.PALE_WOOD, radius_b=0.2)
        with b.placed(0.15, 0, 0.62, roll=8):
            b.box(0, 0, 0.1, 0.02, 1.3, 0.13, c.IRON, bevel=0.0, bottom=True)
            for y in (-0.66, 0.66):
                b.box(0, y, 0, 0.06, 0.06, 0.85, c.PALE_WOOD, bevel=0.0, bottom=True)
            b.beam((0, -0.66, 0.5), (0, 0.66, 0.5), 0.05, 0.06, c.PALE_WOOD)
            b.beam((0, -0.66, 0.82), (0, 0.66, 0.82), 0.025, 0.025, c.LINEN)
        b.lump(0.15, 0.1, 0, (1.3, 1.0, 0.13), c.STRAW, sides=8, rough=0.12)


def _rack(b):
    """Two beams keep the logs of the camp off the wet ground. They show the place also when no log is there."""
    for y in (1.35, 2.65):
        b.beam((1.5, y, 0.08), (3.8, y, 0.08), 0.14, 0.12, c.BARK)


def _chop(b):
    b.rod((-1.6, -2.4, 0), (-1.6, -2.4, 0.5), 0.3, c.BARK, sides=9, end_color=c.PALE_WOOD)
    with b.placed(-1.62, -2.42, 0.44, turn=35, tilt=-35):
        b.beam((0, 0, 0), (0, 0, 0.85), 0.05, 0.05, c.PALE_WOOD, up=(0, 1, 0))
        b.box(0.06, 0, 0.0, 0.26, 0.05, 0.18, c.IRON, bevel=0.0, bottom=True)
    r = b.rng
    for _ in range(9):
        x, y, a = -1.4 + r.uniform(-0.9, 0.9), -2.6 + r.uniform(-0.45, 0.7), r.uniform(0, 180)
        with b.placed(x, y, 0.02, turn=a):
            b.box(0, 0, 0, 0.45, 0.13, 0.11, c.PALE_WOOD, bevel=0.0)
    # Stumps at the edge, and one trunk that still waits.
    for x, y, k in ((3.6, -2.4, 0.26), (4.0, -1.1, 0.2)):
        b.rod((x, y, 0), (x, y, 0.32), k, c.BARK, sides=8, end_color=c.PALE_WOOD, radius_b=k * 0.86)
    b.rod((2.3, 0.35, 0.22), (4.3, -0.15, 0.2), 0.2, c.BARK, sides=8, end_color=c.PALE_WOOD, radius_b=0.16)
    props.bush(b, -4.35, -0.9, 0, 0.6)
