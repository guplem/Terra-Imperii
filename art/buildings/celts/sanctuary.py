"""The holy place: a ditch, a wall of clay, a gate on eight posts, and a roof over the pit where the arms of the war lie."""

import math

from kit import props
from kit.mesh import EARTH

from shared import goods, ground, paint, palette as p, thatch, walls

HX, HY = 7.4, 6.6  # half of the space inside the wall: a square with round corners, about 190 square metres. The real one had 250 and two ditches: a smaller one fits the street of the game
GATE = 1.75
PIT = (0.0, 1.9)  # its middle. It is 4 x 3 m
POSTS = [(x, y) for x in (-2.75, 0.0, 2.75) for y in (PIT[1] - 2.2, PIT[1] + 2.2)]
H = 2.7


def _line(hx, hy, r, gap=0.0):
    """The rounded square, from the right side of the gate around to its left side."""
    points = [(gap, -hy)] if gap else []
    for cx, cy, start in ((hx - r, -hy + r, -90), (hx - r, hy - r, 0), (-hx + r, hy - r, 90), (-hx + r, -hy + r, 180)):
        points += [(cx + math.cos(math.radians(start + k * 30)) * r, cy + math.sin(math.radians(start + k * 30)) * r) for k in range(4)]
    return points + ([(-gap, -hy)] if gap else [])


def build(m):
    b = m.body
    ground.yard(b, _line(HX - 0.1, HY - 0.1, 2.4), 0.02, color=p.GRASS, soft=0)
    ground.yard(b, [(-1.2, -HY - 2.6), (1.2, -HY - 2.6), (1.4, -HY), (4.0, -2.5), (4.2, 4.6), (0, 5.4), (-4.2, 4.6), (-4.0, -2.5), (-1.4, -HY)], 0.035, over=True)
    painted = [(0.45, p.DAUB_DARK), (1.12, p.DAUB), (1.34, p.RED), (9, p.CREAM)]
    walls.screen(b, _line(HX, HY, 2.6, GATE), 1.6, outside=painted, inside=painted, every=2.2)
    _ditch(b)
    _gate(b, m.roof)
    _pit(b)
    _grove(b)
    roof = _main()
    r = m.roof
    roof.straw(r, 0.72)
    roof.cap(r)
    roof.rafters(r, step=1.3)
    roof.boards(r, p.BLUE, cross=0.6, wide=0.24, tip=p.YELLOW)
    for x, way in ((-2.75, -1), (2.75, 1)):
        roof.gable(r, x, way, p.CREAM, thick=0.14, hole=False)
        with r.placed(x, PIT[1], 0, turn=90 * way):
            paint.rosette(r, 0, H + 0.98, 0.62, y=-0.02, rim=p.YELLOW)
    _offerings(m.interior)
    m.marker("Door", 0, -HY - 2.2, 0)
    m.work((1.2, -0.15, 0.035, 180), (-2.5, -5.35, 0.035, 180), (4.35, 0.2, 0.035, 90))
    m.marker("Store", 3.6, PIT[1] + 0.4, 0.035)
    _site(m.stages, roof)


def _main():
    return thatch.Roof(-2.75, PIT[1] - 2.2, 2.75, PIT[1] + 2.2, H, pitch=1.15, eave=0.7, side=0.7)


def _ditch(b):
    """Dark earth outside the wall and a low bank behind it. The model cannot go under the ground."""
    inner, outer = _line(HX + 0.22, HY + 0.22, 2.7, GATE + 0.35), _line(HX + 1.0, HY + 1.0, 3.2, GATE + 0.35)
    for (a, c), (d, e) in zip(zip(inner, inner[1:]), zip(outer, outer[1:])):
        with b.floor_of(EARTH):
            b.face([(*a, 0.012), (*d, 0.012), (*e, 0.012), (*c, 0.012)], b.pick(p.DARK_EARTH, 0.03))
    ground.bank(b, _line(HX + 1.4, HY + 1.4, 3.4, GATE + 0.35), 0.42, 0.95)


def _gate(b, r):
    """Eight posts, two and two, with a painted front and two horns of war."""
    y0 = -HY
    for x in (-1.75, 1.75):
        for y in (y0 - 1.15, y0 - 0.38, y0 + 0.38, y0 + 1.15):
            b.rod((x, y, 0), (x, y, H), 0.15, p.OAK, sides=7)
        for z, tall, tone in ((1.35, 0.3, p.RED), (1.65, 0.1, p.YELLOW)):
            b.rod((x, y0 - 1.15, z), (x, y0 - 1.15, z + tall), 0.165, tone, sides=7)
        b.beam((x, y0 - 1.4, H + 0.04), (x, y0 + 1.4, H + 0.04), 0.18, 0.18, p.OAK)
        paint.shield(b, x, y0 - 1.36, 0.0, 1.3, p.BLUE if x < 0 else p.RED, p.YELLOW if x < 0 else p.CREAM, tilt=-4)
        goods.carnyx(b, x * 1.42, y0 - 1.5, 0, 1.8)
    b.beam((-1.84, y0 - 1.15, H + 0.2), (1.84, y0 - 1.15, H + 0.2), 0.18, 0.2, p.OAK)
    b.beam((-1.84, y0 + 1.15, H + 0.2), (1.84, y0 + 1.15, H + 0.2), 0.18, 0.2, p.OAK)
    top = thatch.Roof(-1.35, -1.75, 1.35, 1.75, H + 0.06, pitch=1.1, eave=0.5, side=0.42, thick=0.26)
    with r.placed(0, y0, 0, turn=90):
        top.straw(r, 0.65)
        top.cap(r, 0.5, rods=False)
        top.gable(r, -1.2, -1, p.CREAM, thick=0.12, hole=False)
        top.gable(r, 1.2, 1, p.CREAM, thick=0.12, hole=False)
        top.boards(r, p.RED, cross=0.5, wide=0.22, tip=p.YELLOW)
    with r.placed(0, y0 - 1.2, 0):
        paint.frieze(r, -1.35, 1.35, H + 0.32, 0.24, y=-0.02, colors=(p.BLUE, p.YELLOW))
        paint.flat(r, paint._circle(0, H + 1.0, 0.42), -0.02, p.BLUE)
        paint.arms(r, 0, H + 1.0, 0.38, y=-0.028, color=p.CREAM)


def _pit(b):
    x, y = PIT
    for px, py in POSTS:
        b.rod((px, py, 0), (px, py, H), 0.17, p.OAK, sides=8, end_color=p.PALE_OAK[0])
        for z, tall, tone in ((1.1, 0.35, p.BLUE), (1.45, 0.12, p.YELLOW)):
            b.rod((px, py, z), (px, py, z + tall), 0.185, tone, sides=8)
    for py in (y - 2.2, y + 2.2):
        b.beam((-3.05, py, H + 0.05), (3.05, py, H + 0.05), 0.2, 0.2, p.OAK)
    for px in (-2.75, 0, 2.75):
        b.beam((px, y - 2.4, H + 0.13), (px, y + 2.4, H + 0.13), 0.18, 0.2, p.OAK)
    # The edge of the pit: trunks around dark earth.
    with b.indoors():
        for side in (-1, 1):
            b.beam((x - 2.15, y + side * 1.5, 0.16), (x + 2.15, y + side * 1.5, 0.16), 0.24, 0.3, p.OAK, bevel=0.03)
            b.beam((x + side * 2.0, y - 1.38, 0.15), (x + side * 2.0, y + 1.38, 0.15), 0.24, 0.27, p.OAK, bevel=0.03)
        for i in range(4):
            for j in range(3):
                with b.floor_of(EARTH):
                    b.face([(x - 1.9 + i * 0.95, y - 1.4 + j * 0.934, 0.06), (x - 0.95 + i * 0.95, y - 1.4 + j * 0.934, 0.06), (x - 0.95 + i * 0.95, y - 1.4 + (j + 1) * 0.934, 0.06), (x - 1.9 + i * 0.95, y - 1.4 + (j + 1) * 0.934, 0.06)], b.pick(p.SOOT, 0.06))


def _oak(b):
    """The old tree. It stood here before the builders came, so each step of the site has it."""
    x, y = -5.2, 3.9
    b.lathe(x, y, 0, [(0.62, 0), (0.36, 0.35), (0.3, 1.5), (0.36, 2.2)], p.BARK, sides=8, wobble=0.08, top=False)
    for dx, dy, z in ((-1.0, -0.3, 3.3), (0.9, 0.35, 3.5), (0.1, -0.9, 3.2)):
        b.rod((x, y, 2.0), (x + dx, y + dy, z), 0.2, p.BARK, sides=6, radius_b=0.12)
    for dx, dy, z, s in ((-1.1, -0.35, 2.7, 2.3), (1.0, 0.4, 2.9, 2.3), (0.1, -1.0, 2.6, 2.1), (0.05, 0.75, 3.1, 2.1), (0.0, 0.0, 3.7, 2.5)):
        b.lump(x + dx, y + dy, z, (s, s, s * 0.8), p.LEAF, sides=8, rough=0.15, vary=0.06)
    for tone, dx, dy in ((p.MADDER, -0.55, -0.16), (p.WOOL, 0.5, 0.19), (p.WOAD, 0.05, -0.5)):
        # Strips of cloth on the branches: a wish of a visitor.
        b.box(x + dx, y + dy, 1.9, 0.13, 0.03, 0.8, tone, bevel=0.0, bottom=True)


def _grove(b):
    """The oak, a carved post, and the arms that hang on frames."""
    _oak(b)
    _idol(b, -2.5, -4.35)
    _trophy(b, 4.95, 0.2, -90, (p.RED, p.BLUE, p.YELLOW))
    _trophy(b, -5.9, -1.2, 90, (p.BLUE, p.CREAM, p.RED))
    props.bush(b, 5.7, 4.6, 0.02, 0.8, color=p.LEAF)
    props.bush(b, 4.9, 5.2, 0.02, 0.6, color=p.LEAF)


def _idol(b, x, y):
    """A post of oak with a calm face, a gold ring at its neck, and gifts at its foot."""
    with b.placed(x, y, 0.03):
        b.lathe(0, 0, 0, [(0.24, 0), (0.22, 1.25), (0.13, 1.4), (0.14, 1.46), (0.2, 1.6), (0.19, 1.85), (0.1, 1.98)], p.PALE_OAK[1], sides=8)
        b.lathe(0, 0, 1.36, [(0.15, 0), (0.2, 0.03), (0.15, 0.07)], p.GOLD, sides=8, top=False)
        for side in (-1, 1):
            b.box(side * 0.075, -0.18, 1.72, 0.07, 0.05, 0.04, p.SOOT, bevel=0.0, bottom=True)
            b.beam((side * 0.02, -0.21, 1.6), (side * 0.13, -0.17, 1.55), 0.05, 0.04, p.OAK)
        b.box(0, -0.2, 1.62, 0.05, 0.08, 0.13, p.PALE_OAK[1], bevel=0.0, bottom=True)
        b.lathe(0, 0, 1.87, [(0.2, 0), (0.17, 0.1), (0.05, 0.16)], p.OAK[0], sides=8)
        goods.pot(b, 0.35, -0.42, 0, 0.3, fill=p.GRAIN[0])
        goods.basket(b, -0.35, -0.45, 0, 0.4, fill=[p.MADDER, p.LEAF[2]], lumps=4)


def _trophy(b, x, y, turn, colors):
    """Shields and spears of a won war on a frame. They belong to the god."""
    with b.placed(x, y, 0.02, turn=turn):
        for u in (-1.15, 1.15):
            b.rod((u, 0.18, 0), (u, 0.18, 1.75), 0.08, p.OAK, sides=6, end_color=p.PALE_OAK[0])
        b.rod((-1.35, 0.12, 1.5), (1.35, 0.12, 1.5), 0.055, p.OAK, sides=5)
        for k, tone in enumerate(colors):
            paint.shield(b, -0.72 + k * 0.72, -0.065, 0.3, 1.3, tone, p.CREAM if tone != p.CREAM else p.RED, tilt=-5)
        for u in (-1.02, 1.02):
            goods.spear(b, u, -0.08, 0, 2.35, tilt=5)


def _offerings(i):
    """Swords that somebody bent, so that no man uses them again, shields, and a cauldron of gold."""
    x, y = PIT
    for k, (dx, dy, turn) in enumerate(((-1.3, -0.5, 20), (-0.85, 0.35, 75), (-0.35, -0.8, -35), (0.05, 0.05, 50), (0.45, 0.95, -10))):
        with i.placed(x + dx, y + dy, 0.1 + k * 0.006, turn=turn):
            i.bar([(-0.42, 0, 0.0), (0.05, 0, 0.0), (0.18, 0.02, 0.035), (0.4, 0.12, 0.2)], [(0.12, 0.035), (0.12, 0.035), (0.115, 0.035), (0.09, 0.025)], p.IRON, up=(0, 0, 1))
            i.beam((-0.45, -0.14, 0.0), (-0.45, 0.14, 0.0), 0.05, 0.06, p.GOLD)
            i.beam((-0.66, 0, 0.0), (-0.45, 0, 0.0), 0.05, 0.05, p.OAK)
            i.box(-0.68, 0, -0.03, 0.08, 0.12, 0.08, p.GOLD, bevel=0.0)
    for k, (dx, dy, tone, sign) in enumerate(((-1.35, 0.75, p.RED, p.YELLOW), (0.62, -0.88, p.BLUE, p.CREAM))):
        with i.placed(x + dx, y + dy, 0.13, turn=30 + k * 100, tilt=-82):
            paint.shield(i, 0, 0, -0.6, 1.2, tone, sign, tilt=0)
    i.lathe(x + 1.15, y, 0.07, [(0.5, 0), (0.42, 0.14), (0.3, 0.17)], p.GRANITE, sides=8, smooth=False)
    goods.cauldron(i, x + 1.15, y, 0.2, 0.95, p.GOLD)
    for k in range(5):
        a = k * 1.26
        i.lathe(x + 1.15 + math.cos(a) * 0.24, y + math.sin(a) * 0.24, 0.77, [(0.09, 0), (0.1, 0.04), (0.05, 0.05)], p.GOLD, sides=7)
    goods.amphora(i, x - 0.35, y + 0.95, 0.06, 0.8)
    goods.carnyx(i, x + 1.65, y + 1.05, 0.06, 1.8)


def _site(parts, roof):
    one, two, three = parts
    for part in parts:
        _oak(part)
    ground.bank(three, _line(HX + 1.4, HY + 1.4, 3.4, GATE + 0.35), 0.36, 0.95)
    gate = [(x, -HY + dy) for x in (-1.75, 1.75) for dy in (-1.15, -0.38, 0.38, 1.15)]
    ground.marked(one, -HX, -HY, HX, HY, POSTS + gate)
    ground.timber(one, 3.9, -1.5, 3.4, 5, 82)
    line = _line(HX, HY, 2.6, GATE)
    for part, rows in ((two, 0.75), (three, 1.55)):
        ground.yard(part, _line(HX - 0.1, HY - 0.1, 2.4), 0.03, soft=0)
        for x, y in POSTS + gate:
            part.rod((x, y, 0), (x, y, H), 0.15, p.OAK, sides=6, end_color=p.PALE_OAK[0])
        walls.fence(part, line if part is three else line[:9], rows, bay=1.1, row=0.26)
        x, y = PIT
        for side in (-1, 1):
            part.beam((x - 2.15, y + side * 1.5, 0.16), (x + 2.15, y + side * 1.5, 0.16), 0.24, 0.3, p.OAK)
            part.beam((x + side * 2.0, y - 1.38, 0.15), (x + side * 2.0, y + 1.38, 0.15), 0.24, 0.27, p.OAK)
    ground.clay_pit(two, -4.6, -2.6, 0.9)
    ground.timber(two, 4.4, -2.0, 3.2, 4, 85)
    for py in (PIT[1] - 2.2, PIT[1] + 2.2):
        three.beam((-3.05, py, H + 0.05), (3.05, py, H + 0.05), 0.2, 0.2, p.PALE_OAK)
    roof.rafters(three, step=1.2, color=p.PALE_OAK, battens=4)
    roof.straw(three, 1.0, upto=0.35)
