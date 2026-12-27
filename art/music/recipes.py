"""The sounds of nature and work: how many variations of each, how far away, and how loud."""

import zlib
from collections.abc import Callable

import numpy as np

from synth import craft, creatures, fight, ground, nature, voices, work
from synth.dsp import fade, gain, level, shape_spectrum, high_pass
from synth.master import limit
from synth.room import convolve, impulse

Recipe = Callable[[], list[np.ndarray]]


def _rng(name: str) -> np.random.Generator:
    return np.random.default_rng(zlib.crc32(name.encode()))


def _finish(sound: np.ndarray, loud: float) -> np.ndarray:
    """One channel, because the game gives each of these sounds a place in the world."""
    return limit(np.atleast_2d(level(shape_spectrum(sound, lambda f: high_pass(f, 35)), loud)))


def loop(name: str, make, loud: float) -> tuple[str, Recipe]:
    def cook() -> list[np.ndarray]:
        # No filter and no limiter here: they would open a seam where the end meets the start.
        sound = make(_rng(name))
        return [np.atleast_2d(level(sound, loud))]

    return name, cook


def single(name: str, make, count: int, loud: float, air: float) -> tuple[str, Recipe]:
    def cook() -> list[np.ndarray]:
        rng = _rng(name)
        place = impulse(rng, 0.7, 2600, 0.7)[0]
        result = []
        for _ in range(count):
            dry = make(rng)
            long = np.pad(dry, (0, 22050))
            wet = convolve(long, place)
            sound = long + wet * air
            heard = np.flatnonzero(np.abs(sound) > np.max(np.abs(sound)) * gain(-55))[-1]
            # The first loud moment stays within 3 dB in all variations.
            result.append(_finish(fade(sound[: heard + 1], 0.0005, 0.06), loud + rng.uniform(-1.5, 1.5)))
        return result

    return name, cook


def placed(name: str, make, count: int, loud: float, air: float) -> tuple[str, Recipe]:
    """The same as `single`, with clean ends: the filter of the last step can leave a small jump there."""
    _, cook = single(name, make, count, loud, air)
    return name, lambda: [fade(sound, 0.0015, 0.02) for sound in cook()]


RECIPES: dict[str, Recipe] = dict([
    loop("wind-in-trees", nature.wind, -4),
    loop("river", nature.river, -3),
    single("blackbird", nature.blackbird, 4, -2, 0.35),
    single("sparrow", nature.sparrow, 3, -5, 0.25),
    single("dove", nature.dove, 2, -4, 0.35),
    loop("sea", creatures.sea, -3),
    loop("crickets", creatures.crickets, -9),
    single("owl", creatures.owl, 2, -6, 0.5),
    single("gull", creatures.gull, 3, -6, 0.45),
    single("wings", creatures.wings, 2, -5, 0.2),
    single("splash", creatures.splash, 2, -1, 0.2),
    single("small-splash", lambda rng: creatures.splash(rng, 0.35), 3, -6, 0.15),
    single("axe", work.axe, 5, 3, 0.18),
    placed("stone-on-trunk", work.stone_on_trunk, 5, 1, 0.16),
    single("pick", work.pick, 5, 2, 0.18),
    single("hammer", work.hammer, 5, 2, 0.16),
    single("footstep", work.footstep, 6, -3, 0.06),
    single("falling-tree", work.falling_tree, 2, 4, 0.25),
    placed("sickle", craft.sickle, 5, -7, 0.08),
    placed("seeds", craft.seeds, 5, -8, 0.06),
    loop("ripe-grain", craft.ripe_grain, -8),
    loop("millstone", craft.millstone, -4),
    placed("dough", craft.dough, 5, -4, 0.10),
    placed("rope", craft.rope, 5, -6, 0.12),
    placed("bucket", craft.bucket, 4, -3, 0.25),
    placed("jar-fills", craft.jar_fills, 4, -6, 0.12),
    placed("log-down", craft.log_down, 5, 0, 0.14),
    placed("stone-down", craft.stone_down, 5, 0, 0.14),
    placed("sack-down", craft.sack_down, 5, -3, 0.10),
    placed("jar-down", craft.jar_down, 5, -4, 0.12),
    placed("basket-down", craft.basket_down, 4, -8, 0.10),
    placed("tool", craft.tool, 5, -5, 0.12),
    placed("swing", fight.swing, 5, -12, 0.05),
    placed("blow", fight.blow, 5, -2, 0.12),
    placed("shield-blow", fight.shield_blow, 5, 0, 0.16),
    placed("step-paved", ground.step_paved, 6, -4, 0.10),
    placed("step-wood", ground.step_wood, 6, -4, 0.12),
    placed("step-snow", ground.step_snow, 6, -5, 0.03),
    placed("hooves", ground.hooves, 4, -2, 0.08),
    placed("falling-wall", ground.falling_wall, 4, 1, 0.22),
    loop("winter-wind", ground.winter_wind, -6),
    loop("hearth", voices.fire, -8),
    loop("oven", voices.oven, -5),
    loop("murmur", voices.murmur, -10),
    loop("market", voices.market, -7),
    loop("town", voices.town, -3),
    loop("school", voices.school, -8),
    placed("baby", voices.baby, 4, -8, 0.15),
    placed("bark", voices.bark, 4, -4, 0.20),
    placed("meow", voices.meow, 4, -10, 0.12),
    placed("purr", voices.purr, 4, -12, 0.04),
])
