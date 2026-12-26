"""The potter: a slow wheel and a shelf under a roof of straw, a heap of clay, and a round kiln that burns wood."""

import math

from kit import furniture, palette as c, props, stages

from shared import palette as p, red, sticks, straw, yard

X, Y = -1.75, 0.8  # the middle of the roof
W, D, H = 2.15, 1.5, 2.2
KX, KY, R = 2.75, 1.0, 0.92  # the kiln


def build(m):
    b = m.body
    _ground(b)
    _frame(b)
    with m.roof.placed(X, Y, 0):
        _roof(m.roof).draw()
    _kiln(b)
    _wheel(b, m.interior)
    _shelf(b, m.interior)
    _things(b)
    m.marker("Door", 0.2, -3.7, 0)
    m.work((-1.55, 1.08, 0.02, 0), (2.75, -1.0, 0.02, 180), (0.4, -1.2, 0.02, 60))
    m.marker("Store", -0.2, -0.95, 0.02)
    m.marker("Corner1", -5, -4, 0)
    m.marker("Corner2", 5, 4, 0)
    m.marker("Smoke", KX, KY, 1.95)
    m.marker("StockClay_2x1x1", -3.35, -0.05, 0.02)
    m.marker("StockPot_3x2x1", -2.6, -1.85, 0.02)
    m.marker("StockWood_3x1x1_posts", 1.3, -2.3, 0)
    m.marker("SiteWood_2x1x2", 2.6, -4.9, 0)
    m.marker("SiteStraw_2x1x2", 0.0, -4.8, 0)
    m.marker("SiteClay_3x1x1", -2.8, -4.8, 0)
    _site(m.stages)


def _roof(part):
    return straw.Roof(part, W + 0.15, D + 0.15, H + 0.1, 1.25, eave=0.42, ridge=0.42, points=40, layers=4, power=0.6, sag=0.06)


def _site(parts):
    one, two, three = parts
    stages.marked(one, -4.2, -1.4, 3.9, 2.4, pile=False, earth=False)
    for x in (X - W, X + W):
        for y in (Y - D, Y + D):
            yard.hole(one, x, y)
    red.heap(one, 1.0, -0.4, 0.02, 1.0)
    for part in (two, three):
        _ground(part)
        _frame(part, beams=part is three)
    straw.bundle(two, -1.6, 0.4, 0.02, 0.85)
    straw.bundle(two, -2.1, 0.6, 0.02, 0.85, turn=40)
    _kiln(two, share=0.4)
    _kiln(three, share=0.75)
    red.heap(two, 1.0, -0.4, 0.02, 0.8)


def _ground(b):
    yard.field_stones(b, [(-4.5, -2.8), (-0.8, -3.7), (3.0, -3.6), (4.7, -2.4), (4.6, 2.6), (1.0, 3.6), (-4.4, 3.3), (-4.8, 0.3)], 6, keep=[(0.2, -3.2, 1.1), (X, Y, 2.8), (KX, KY, 1.6), (-2.6, -1.85, 1.2), (1.3, -2.3, 1.1), (2.75, -1.0, 0.8)])


def _frame(b, beams=True):
    for x in (X - W, X, X + W):
        for y in (Y - D, Y + D):
            if x == X and y < Y:
                continue  # the front is open to the light
            sticks.fork(b, x, y, H - 0.05, 0.085, turn=90, bend=0.012)
    if beams:
        for y in (Y - D, Y + D):
            sticks.branch(b, (X - W - 0.3, y, H), (X + W + 0.3, y, H + 0.02), 0.072, bend=0.006, sides=7)
    sticks.woven(b, (X - W + 0.12, Y + D), (X - 0.12, Y + D), 0.06, 1.35, posts=5, row=0.17)


def _kiln(b, share=1.0):
    """The fire burns below, and the pots stand above it. Broken pots close the top."""
    high = 1.5 * share
    ready = share == 1.0
    shades = red.DRY if ready else red.CLAY
    rows = [(R * 1.12, 0), (R * 1.08, 0.3), (R, 0.75), (R * 0.92, 1.2), (R * 0.84, 1.5)]
    rows = [row for row in rows if row[1] < high - 0.05] + [(R * (1.12 - 0.28 * share), high)]
    inner = rows[-1][0] - 0.16
    b.lathe(KX, KY, 0, [*rows, (inner, high), (inner, high - 0.18)], lambda ring, _side: b.pick(shades, 0.035), sides=15, top=False, wobble=0.02)
    b.lathe(KX, KY, high - 0.17, [(inner + 0.01, 0), (0.03, 0.01)], c.SOOT if ready else red.WET, sides=12)
    sticks.stones(b, [(KX + math.cos(a) * (R + 0.2), KY + math.sin(a) * (R + 0.2)) for a in (math.radians(-40 + 260 * k / 8) for k in range(9))], 0.34)
    # The mouth of the fire.
    y, wide, tall = KY - R * 1.1, 0.33, 0.5
    arch = [(KX + math.cos(a) * (wide + 0.08), y - 0.06, 0.08 + math.sin(a) * tall) for a in (math.pi * k / 7 for k in range(8))]
    if share > 0.5:
        b.bar([(KX + wide + 0.08, y - 0.06, -0.04), *arch, (KX - wide - 0.08, y - 0.06, -0.04)], 0.11, shades[2], sides=7)
        b.face([(KX + math.cos(a) * (wide + 0.05), y - 0.05, 0.03 + math.sin(a) * (tall + 0.02)) for a in (math.pi * k / 7 for k in range(8))], c.SOOT)
    if ready:
        for k in range(7):
            a = math.tau * k / 7
            with b.placed(KX + math.cos(a) * inner * 0.6, KY + math.sin(a) * inner * 0.6, high - 0.12, turn=math.degrees(a)):
                b.lump(0, 0, 0, (0.42, 0.38, 0.24), c.CLAY, sides=6, rough=0.12, small=True)
        b.lump(KX, KY, high - 0.05, (0.5, 0.5, 0.24), c.CLAY[1], sides=7, rough=0.1, small=True)
        furniture.fire(b, KX, y - 0.13, 0.03, 0.46)


def _wheel(b, i):
    """A round board turns on a stone. One hand turns it, and the other one forms the pot."""
    x, y = -1.55, 0.35
    b.lump(x, y, -0.02, (0.5, 0.5, 0.36), p.FIELD_STONE[1], sides=8, rough=0.06, small=True)
    b.lathe(x, y, 0.33, [(0.42, 0), (0.44, 0.03), (0.42, 0.07)], c.PALE_WOOD[0], sides=14, bottom=True)
    i.lathe(x, y, 0.4, [(0.12, 0), (0.2, 0.12), (0.19, 0.24), (0.11, 0.33), (0.13, 0.37), (0.09, 0.36)], red.WET, sides=10)
    props.pot(i, x + 0.62, y - 0.05, 0.02, 0.26, color=red.DRY[0], fill=c.WATER)
    yard.block(b, x, 1.42, 0.38, 0.2)


def _shelf(b, i):
    """Pots dry on boards along the back, before they go into the fire."""
    x0, x1, y = X + 0.25, X + W - 0.2, Y + D - 0.35
    for x in (x0 + 0.1, x1 - 0.1):
        b.rod((x, y, 0), (x, y, 1.02), 0.06, c.BARK, sides=6)
    for z in (0.46, 1.0):
        b.box((x0 + x1) / 2, y, z, x1 - x0, 0.36, 0.05, c.PALE_WOOD, bevel=0.0, bottom=True)
        for k in range(5):
            size = (0.24, 0.3, 0.22, 0.28, 0.25)[k]
            props.jar(i, x0 + 0.2 + k * (x1 - x0 - 0.4) / 4, y, z + 0.05, size, color=red.DRY[k % 3] if z < 0.9 else c.CLAY)


def _things(b):
    red.heap(b, -4.0, 1.25, 0.02, 0.95)
    yard.basket(b, -3.95, 0.35, 0.02, 0.5, fill=red.CLAY[1])
    # Broken pieces lie where the kiln was opened.
    r = b.rng
    for _ in range(9):
        with b.placed(KX + r.uniform(-0.2, 1.6), KY - 1.9 + r.uniform(-0.5, 0.5), 0.02, turn=r.uniform(0, 180)):
            b.box(0, 0, 0, 0.13, 0.09, 0.02, c.CLAY, bevel=0.0)
    props.amphora(b, 4.15, 0.25, 0, 0.62)
    props.pot(b, 4.2, 0.95, 0, 0.42)
    straw.bundle(b, 0.75, 2.55, 0.02, 0.8, turn=15)
