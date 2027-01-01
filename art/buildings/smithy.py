"""The smithy: a forge with a chimney and an anvil under a roof of boards, and a floor of planks for the ready tools."""

from kit import furniture, palette as c, props, roofs, stages

SX0, SX1, SY0, SY1 = -5.2, -0.4, -0.6, 2.9  # the posts
LOW, RISE = 2.3, 0.6
FX, FY = -3.9, 2.0  # the forge
IRON = c.rgb("3F4147")
TOOLS = ("StoneAxe", "StonePick", "WoodSpade", "WoodFieldTools", "StoneFieldTools", "MetalAxe", "MetalPick", "MetalSpade", "MetalFieldTools")


def build(m):
    b = m.body
    _ground(b)
    _shed(b)
    roofs.board_roof(m.roof, SX0, SY0, SX1, SY1, LOW, RISE, eave=0.4, side=0.3)
    _forge(b)
    _anvil(b)
    _things(b, m.interior)
    m.marker("Door", 0.0, -3.2, 0)
    m.work((-2.4, -0.15, 0.02, 180))
    m.marker("Store", -0.6, -2.0, 0.02)
    m.marker("Smoke", FX, FY + 0.35, 3.75)
    for n, tool in enumerate(TOOLS):
        m.marker(f"Stock{tool}_1x1x4", 0.5 + n * 0.5, -2.2, 0.08, 90)
    for n, spear in enumerate(("WoodSpear", "StoneSpear")):
        m.marker(f"Stock{spear}_1x1x4", 1.4 + n * 2.2, 2.9, 0.02)
    m.marker("StockMetal_1x2x3", -4.9, -2.2, 0.02)
    m.marker("StockStone_2x1x2_each1", -3.2, -2.3, 0.02)
    m.marker("StockWood_3x1x2_posts", 2.4, 1.2, 0.02)
    m.marker("SiteWood_4x1x4_posts", 2.6, -4.4, 0)
    m.marker("SiteStone_3x2x2", -0.6, -4.4, 0)
    m.marker("SiteClay_4x1x2", -3.9, -4.4, 0)
    one, two, three = m.stages
    stages.marked(one, SX0, SY0, SX1, SY1, pile=False)
    for part in (two, three):
        _ground(part)
        _shed(part, beams=part is three)
    _forge(three, fire=False)


def _ground(b):
    furniture.ground(b, [(-5.6, -2.9), (0, -3.3), (5.4, -2.9), (5.6, 0.5), (5.2, 3.5), (0, 3.7), (-5.5, 3.4), (-5.8, 0.2)], 0.02)
    # Planks keep the ready tools off the wet earth.
    for n in range(3):
        b.box(2.5, -2.55 + n * 0.35, 0.012, 4.9, 0.33, 0.06, c.WOOD, bevel=0.012)


def _shed(b, beams=True):
    for x in (SX0, SX1):
        for y, high in ((SY0, LOW), (SY1, LOW + RISE)):
            furniture.post(b, x, y, 0, high - 0.12, 0.17, color=c.WOOD, stone=False)
    if beams:
        for y, z in ((SY0, LOW - 0.1), (SY1, LOW + RISE - 0.1)):
            b.beam((SX0 - 0.25, y, z), (SX1 + 0.25, y, z), 0.15, 0.16, c.WOOD, bevel=0.02)


def _forge(b, fire=True):
    """A bench of stone with hot coal, and a chimney through the roof."""
    b.box(FX, FY, 0, 1.6, 1.1, 0.8, c.STONE, bevel=0.06)
    b.box(FX, FY + 0.45, 0.8, 0.8, 0.4, 2.85, c.BRICK[1], bevel=0.04, taper=0.8)
    if fire:
        furniture.fire(b, FX, FY - 0.15, 0.8, 0.45)


def _anvil(b):
    x, y = -2.4, -0.95
    b.rod((x, y, 0), (x, y, 0.5), 0.27, c.BARK, sides=10, end_color=c.PALE_WOOD)
    b.box(x, y, 0.5, 0.26, 0.2, 0.12, IRON, bevel=0.02)
    b.box(x, y, 0.62, 0.55, 0.24, 0.13, IRON, bevel=0.03)
    b.rod((x + 0.25, y, 0.69), (x + 0.5, y, 0.69), 0.065, IRON, sides=8, radius_b=0.01)


def _things(b, i):
    furniture.table(b, -1.2, 2.3, 0.02, 1.4, 0.65)
    props.basket(i, -4.9, 0.5, 0.02, 0.6, fill=c.SOOT)
    props.barrel(b, -5.0, -0.2, 0.02, 0.6)
    for k, kind in enumerate(("hammer", "hammer", "pick")):
        props.tool(i, -2.6 + k * 0.3, 2.85, 0.02, kind, tilt=8, length=1.2)
    props.bush(b, 4.7, 3.2, 0, 0.6)
