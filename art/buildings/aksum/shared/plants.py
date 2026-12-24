"""The plants of the highlands: juniper, wild olive, a flat acacia, dry grass and grain."""

import math

from . import palette as p


def juniper(part, x, y, z=0.0, tall=4.2, wide=1.9, seed=1, sides=8):
    """A dark tree with ragged steps. It is wider and rougher than the cypress of the south of Europe."""
    with part.seeded(seed):
        r = part.rng
        part.rod((x, y, z - 0.02), (x, y, z + tall * 0.3), 0.13, p.BARK, sides=6)
        for k, (size, low, high) in enumerate(((1.0, 0.16, 0.6), (0.84, 0.4, 0.82), (0.56, 0.62, 1.0))):
            grow = [r.uniform(0.8, 1.15) for _ in range(sides)]
            tones = [part.pick(p.JUNIPER, 0.06) for _ in range(sides)]
            rings = []
            for out, up in ((0.6, 0.0), (1.0, 0.16), (0.7, 0.62), (0.2, 1.0)):
                rings.append([(x + math.cos(math.tau * i / sides + k) * wide / 2 * size * out * grow[i], y + math.sin(math.tau * i / sides + k) * wide / 2 * size * out * grow[i], z + tall * (low + (high - low) * up) - (0.12 * grow[i] if out == 1.0 else 0)) for i in range(sides)])
            part.loft(rings, lambda n, s, tones=tones: tuple(v * (0.72, 0.95, 1.08, 1.1)[n] for v in tones[s]), smooth=False, bottom=True)


def acacia(part, x, y, z=0.0, tall=3.6, wide=2.2, seed=1, sides=8):
    """An umbrella of thorns. Its arms carry flat crowns."""
    with part.seeded(seed):
        r = part.rng
        fork = (x + r.uniform(-0.2, 0.2), y + r.uniform(-0.2, 0.2), z + tall * 0.45)
        part.rod((x, y, z - 0.02), fork, 0.16, p.BARK, sides=7, radius_b=0.11)
        spin = r.uniform(0, 6)
        for i in range(3):
            a = spin + i * math.tau / 3 + r.uniform(-0.3, 0.3)
            head = (fork[0] + math.cos(a) * wide * 0.5, fork[1] + math.sin(a) * wide * 0.5, z + tall * (0.8 + 0.05 * i))
            part.rod(fork, head, 0.075, p.BARK, sides=5, radius_b=0.04)
            _crown(part, head[0], head[1], head[2] - 0.06, wide * r.uniform(0.9, 1.15), tall * 0.15, sides, p.ACACIA)


def olive(part, x, y, z=0.0, tall=2.8, wide=1.9, seed=1, sides=7):
    """A gray green tree with a bent trunk."""
    with part.seeded(seed):
        r = part.rng
        bend, fork = (x + 0.16, y - 0.05, z + tall * 0.24), (x - 0.04, y + 0.06, z + tall * 0.5)
        part.bar([(x, y, z - 0.05), (x + 0.03, y, z + tall * 0.06), bend, (x + 0.09, y, z + tall * 0.38), fork], [0.18, 0.165, 0.135, 0.11, 0.085], p.BARK)
        for i in range(4):
            a, far = i * 2.2 + r.uniform(-0.3, 0.3), wide * (0.26 if i else 0.0)
            size = wide * (0.74 if i == 0 else 0.6)
            _bush(part, fork[0] + math.cos(a) * far, fork[1] + math.sin(a) * far, z + tall * (0.44 if i else 0.52), size, tall * 0.46, sides)


def _bush(part, x, y, z, wide, tall, sides):
    """A round cloud of leaves. People look up at it, so it is closed below."""
    r, rings = part.rng, []
    for up, out in ((0.0, 0.86), (0.38, 1.0), (0.75, 0.72), (1.0, 0.26)):
        spin = r.uniform(0, 0.5)
        far = [wide / 2 * out * r.uniform(0.84, 1.16) for _ in range(sides)]
        rings.append([(x + math.cos(spin + math.tau * i / sides) * far[i], y + math.sin(spin + math.tau * i / sides) * far[i], z + tall * (up + r.uniform(-0.05, 0.05))) for i in range(sides)])
    part.loft(rings, p.OLIVE, smooth=False, vary=0.07, bottom=True)


def _crown(part, x, y, z, size, thick, sides, color):
    """A flat cloud of leaves. Its under side is darker."""
    r = part.rng
    shape = ((0.55, 0.0, 0.72), (1.0, 0.35, 0.88), (0.84, 0.76, 1.03), (0.4, 1.0, 1.1))
    grow = [r.uniform(0.86, 1.12) for _ in range(sides)]
    tones = [part.pick(color, 0.06) for _ in range(sides)]
    rings = [[(x + math.cos(math.tau * i / sides) * size / 2 * k * grow[i], y + math.sin(math.tau * i / sides) * size / 2 * k * grow[i], z + thick * up) for i in range(sides)] for k, up, _ in shape]
    part.loft(rings, lambda n, s: tuple(min(1, v * shape[n][2]) for v in tones[s]), smooth=False, bottom=True)


def _blade(part, x, y, z, a, far, high, wide, tone):
    sx, sy = -math.sin(a) * wide, math.cos(a) * wide
    points = [(x - sx, y - sy, z), (x + sx, y + sy, z), (x + math.cos(a) * far, y + math.sin(a) * far, z + high)]
    with part.solid():
        part.face(points, tone)
        part.face([(q[0] - math.cos(a) * 0.014, q[1] - math.sin(a) * 0.014, q[2]) for q in points][::-1], tuple(v * 0.86 for v in tone))


def thorn(part, x, y, z, a, far, high, color):
    """One thin dry twig. It is flat, because a fence has hundreds of them."""
    _blade(part, x, y, z, a, far, high, 0.06, part.pick(color, 0.06))


def grass(part, x, y, z=0.0, size=0.5, blades=6, color=None):
    """A tuft of dry grass."""
    r = part.rng
    for i in range(blades):
        a = i * 2.4 + r.uniform(-0.3, 0.3)
        _blade(part, x + math.cos(a) * 0.04, y + math.sin(a) * 0.04, z, a, size * r.uniform(0.25, 0.5), size * r.uniform(0.7, 1.15), 0.05, part.pick(color or p.GRASS, 0.07))


def ears(part, x, y, z, size=0.45, color=p.CROP):
    """One bundle of grain: broad blades that lean out, and three heavy golden heads on their tips."""
    turn = part.rng.uniform(0, 2)
    for i in range(3):
        a = turn + i * math.tau / 3
        _blade(part, x, y, z, a, size * 0.4, size * 0.86, 0.09, part.pick(color, 0.07))
        neck, tip = ((x + math.cos(a) * size * out, y + math.sin(a) * size * out, z + size * up) for out, up in ((0.34, 0.73), (0.5, 1.12)))
        part.rod(neck, tip, size * 0.08, p.GRAIN, sides=3, radius_b=size * 0.025)


def euphorbia(part, x, y, z=0.0, tall=3.0, seed=1):
    """A tree of the dry slopes with bare green arms, like a lamp. It stands only in the pictures."""
    with part.seeded(seed):
        part.rod((x, y, z - 0.02), (x, y, z + tall * 0.4), 0.15, p.BARK, sides=6)
        for i in range(9):
            a, far = i * math.tau / 9 * 2, tall * (0.14 if i < 3 else 0.27)
            knee = (x + math.cos(a) * far, y + math.sin(a) * far, z + tall * 0.52)
            part.rod((x, y, z + tall * 0.36), knee, 0.08, p.JUNIPER[1], sides=5)
            part.rod(knee, (knee[0] + math.cos(a) * 0.1, knee[1] + math.sin(a) * 0.1, z + tall * part.rng.uniform(0.8, 1.0)), 0.085, p.JUNIPER[1], sides=5, radius_b=0.05)
