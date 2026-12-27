"""What the ground answers: steps on stone, wood and snow, the hooves of deer and wild pigs, a wall that falls, and the winter wind."""

import numpy as np

from .craft import _hiss
from .dsp import RATE, add, bell, fade, high_pass, loop_noise, low_pass, seconds, shape_spectrum
from .nature import _tide
from .percussion import burst, join
from .work import _crumbs, _later, _struck


def step_paved(rng) -> np.ndarray:
    """A sandal on flat stones: a short, dry heel, and the leather of the sole."""
    heel = _struck(rng, [205, 418, 830, 1460], [1, 0.8, 0.45, 0.2], [85, 95, 120, 150], 0.12)
    heel = join(0.7 * heel, 0.6 * burst(rng, 0.05, 0.006, 1050, 0.9))
    sole = fade(burst(rng, 0.09, 0.016, 1350, 0.8), 0.006, 0.03)
    return fade(join(heel, _later(0.34 * sole, rng.uniform(0.055, 0.08))), 0.0015, 0.03)


def step_wood(rng) -> np.ndarray:
    """A sandal on boards with air below them. Now and then a board creaks."""
    board = _struck(rng, [98, 167, 284, 455], [1, 0.85, 0.5, 0.25], [34, 40, 52, 70], 0.3)
    total = join(board, 0.35 * burst(rng, 0.05, 0.007, 640, 0.9))
    sole = _struck(rng, [122, 201, 340], [1, 0.7, 0.4], [50, 58, 70], 0.2)
    total = join(total, _later(0.34 * sole, rng.uniform(0.06, 0.085)))
    if rng.uniform() < 0.4:
        for i in range(5):
            slip = _struck(rng, [420, 710], [1, 0.4], [90, 110], 0.05)
            add(total, 0.09 * slip * rng.uniform(0.4, 1), seconds(0.07 + i * rng.uniform(0.018, 0.026)))
    return fade(total, 0.002, 0.04)


def step_snow(rng) -> np.ndarray:
    """Dry snow breaks under a foot: many tiny grains that give way, one group for the heel and one for the sole."""
    total = np.zeros(seconds(0.42))
    second = rng.uniform(0.10, 0.13)
    for start, length, loud in ((0.0, 0.09, 1.0), (second, 0.15, 0.7)):
        for _ in range(60):
            at = start + length * rng.uniform(0, 1)
            grain = burst(rng, 0.016, rng.uniform(0.001, 0.003), rng.uniform(900, 2900), 0.5)
            add(total, fade(grain, 0.0006, 0.004) * rng.uniform(0.06, 0.4) * loud, seconds(at))
    soft = _struck(rng, [84, 133], [1, 0.5], [60, 70], 0.15)
    return fade(join(total, 0.3 * soft, 0.22 * _hiss(rng, 0.3, 1100, 0.8, 0.05, 0.05)), 0.004, 0.05)


def hooves(rng) -> np.ndarray:
    """A few deer or wild pigs run away over grass. Each jump is a quick group of beats, and they get farther."""
    total = np.zeros(seconds(3.2))
    for _ in range(4):
        at, far = rng.uniform(0.02, 0.28), 1.0
        size, stride = rng.uniform(0.9, 1.15), rng.uniform(0.40, 0.47)
        while at < 2.7:
            for beat, loud in ((0, 0.7), (0.055, 1), (0.17, 0.75), (0.215, 0.6)):
                hoof = _struck(rng, np.array([74, 121, 203]) * size, [1, 0.7, 0.35], [48, 56, 72], 0.16)
                hoof = join(hoof, 0.35 * burst(rng, 0.05, 0.007, 520, 0.9))
                add(total, fade(hoof, 0.002, 0.02) * loud * far * rng.uniform(0.5, 1), seconds(at + beat + rng.uniform(-0.01, 0.01)))
            at += stride * rng.uniform(0.94, 1.06)
            far = np.exp(-at / 1.1)
    brush = _hiss(rng, 1.6, 1900, 0.9, 0.2, 0.4)
    add(total, 0.12 * brush, 0)
    return fade(total, 0.004, 0.4)


def falling_wall(rng) -> np.ndarray:
    """A wall lets go: a first crack, stones and beams that fall over each other, then dust and the last pebbles."""
    length = 3.0
    total = np.zeros(seconds(length))
    crack = join(_struck(rng, [212, 385, 690], [1, 0.8, 0.4], [38, 48, 62], 0.3), 0.8 * burst(rng, 0.08, 0.010, 1000, 1.0))
    add(total, 0.5 * crack, 0)
    for index in range(int(rng.integers(15, 20))):
        at = 0.16 + abs(rng.normal(0.28, 0.30))
        size = rng.uniform(0.75, 1.5)
        if index % 4 == 0:
            piece = _struck(rng, np.array([118, 205, 338, 520]) * size, [1, 0.9, 0.6, 0.3], [22, 27, 36, 48], 0.5)
        else:
            piece = _struck(rng, np.array([72, 131, 420, 810]) * size, [1, 0.8, 0.35, 0.15], [30, 38, 70, 90], 0.4)
        piece = join(piece, 0.5 * burst(rng, 0.09, 0.012, rng.uniform(400, 1200), 1.0))
        add(total, fade(piece, 0.002, 0.03) * rng.uniform(0.2, 0.75) * np.exp(-at / 1.1), seconds(at))
    ground = _struck(rng, [44, 67, 103], [1, 0.8, 0.5], [9, 12, 17], 0.9)
    add(total, 0.8 * fade(ground, 0.008, 0.2), seconds(rng.uniform(0.34, 0.46)))
    count = seconds(2.4)
    time = np.arange(count) / RATE
    dust = shape_spectrum(rng.normal(0, 1, count), lambda f: bell(f, 750, 1.1) * low_pass(f, 3500))
    dust *= np.minimum(time / 0.25, 1) * np.exp(-time / 0.55)
    add(total, 0.30 * fade(dust / np.max(np.abs(dust)), 0.02, 0.3), seconds(0.2))
    add(total, 0.28 * _crumbs(rng, 34, 1.7, 700, 2600), seconds(0.6))
    return fade(total, 0.002, 0.4)


def winter_wind(rng, length: float = 26) -> np.ndarray:
    """Wind over open snow: hollow and low, a soft whistle that wanders, and dry snow that runs over the ground."""
    count = seconds(length)
    gust = _tide(rng, count, (1, 2, 3, 5))
    low = loop_noise(rng, count, lambda f: bell(f, 170, 0.8) * high_pass(f, 60))
    body = loop_noise(rng, count, lambda f: bell(f, 430, 0.45))
    total = low * (0.45 + 0.55 * gust) + 0.5 * body * gust**1.4
    # A whistle is a narrow band. Three of them take turns, so the pitch seems to move and the loop still closes.
    for center, turns in ((540, (1, 4)), (690, (2, 3)), (860, (1, 3, 5))):
        band = loop_noise(rng, count, lambda f, c=center: bell(f, c, 0.05))
        total = total + 0.20 * band * _tide(rng, count, turns) ** 2 * gust
    snow = loop_noise(rng, count, lambda f: bell(f, 3300, 0.6) * low_pass(f, 6000))
    return total + 0.09 * snow * _tide(rng, count, (3, 5, 7)) * gust**1.5
