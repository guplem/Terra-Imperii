import shutil
import unittest
from functools import cache

import numpy as np
import support

from measure import clicks, read, spectrum
from recipes import RECIPES
from synth.dsp import RATE, loudest

LOOPS = ("ripe-grain", "millstone", "winter-wind", "hearth", "oven", "murmur", "market", "town", "school")
SINGLES = ("sickle", "seeds", "dough", "rope", "bucket", "jar-fills", "log-down", "stone-down", "sack-down", "jar-down",
           "basket-down", "tool", "step-paved", "step-wood", "step-snow", "hooves", "falling-wall", "baby", "bark", "meow", "purr",
           "stone-on-trunk", "swing", "blow", "shield-blow")  # fmt: skip

OLDER = ("wind-in-trees", "river", "blackbird", "sparrow", "dove", "sea", "crickets", "owl", "gull", "wings", "splash",
         "small-splash", "axe", "pick", "hammer", "footstep", "falling-tree")  # fmt: skip


def bands(sound: np.ndarray, low: float, high: float) -> float:
    """The part of the power between two frequencies, in decibels."""
    freqs, power = spectrum(sound)
    return 10 * np.log10(np.sum(power[(freqs >= low) & (freqs < high)]) / np.sum(power) + 1e-12)


@cache
def made() -> dict[str, list[np.ndarray]]:
    return {name: RECIPES[name]() for name in LOOPS + SINGLES}


class Town(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.made = made()

    def test_the_end_of_a_loop_meets_its_start(self):
        for name in LOOPS:
            (sound,) = self.made[name]
            wave = sound[0]
            # The seam in the middle: it must look like any other place of the wave.
            seam = np.concatenate([wave[-RATE // 2 :], wave[: RATE // 2]])
            self.assertEqual(clicks(seam), 0, name)
            jump = np.abs(np.diff(np.concatenate([wave[-3:], wave[:3]]))).max()
            self.assertLess(jump, 1.5 * np.abs(np.diff(wave)).max(), name)

    def test_a_sound_that_repeats_has_variations_of_almost_one_loudness(self):
        for name in SINGLES:
            sounds = self.made[name]
            self.assertTrue(4 <= len(sounds) <= 6, name)
            loud = [20 * np.log10(loudest(sound)) for sound in sounds]
            self.assertLess(max(loud) - min(loud), 4, name)
            for first, second in zip(sounds, sounds[1:], strict=False):
                count = min(first.shape[-1], second.shape[-1])
                self.assertLess(abs(np.corrcoef(first[0, :count], second[0, :count])[0, 1]), 0.9, name)

    def test_a_sound_starts_and_ends_in_silence_and_has_no_click(self):
        for name in SINGLES:
            for sound in self.made[name]:
                self.assertLess(np.abs(sound[0, [0, -1]]).max(), 0.002, name)
                self.assertLess(np.abs(sound).max(), 0.85, name)
                self.assertEqual(clicks(sound[0]), 0, name)

    def test_a_murmur_has_no_consonants_and_so_no_words(self):
        # The sharp sounds of speech are over 2 kHz. Without them, nobody can hear a word.
        for name in ("murmur", "market", "town", "school"):
            self.assertLess(bands(self.made[name][0][0], 2000, 20000), -30, name)

    def test_a_class_answers_its_teacher_with_higher_voices(self):
        # The teacher speaks alone and low. Then the children fill a band that a family at home has almost empty.
        children = {name: bands(self.made[name][0][0], 240, 420) for name in ("school", "murmur")}
        self.assertGreater(children["school"], children["murmur"] + 2)

    def test_the_new_work_is_not_louder_than_the_axe(self):
        axe = max(loudest(sound) for sound in RECIPES["axe"]())
        for name in SINGLES:
            if name != "falling-wall":
                self.assertLess(max(loudest(sound) for sound in self.made[name]), axe, name)

    def test_the_materials_differ(self):
        steps = {name: bands(self.made[name][0][0], 800, 20000) for name in ("step-wood", "step-paved", "step-snow")}
        self.assertLess(steps["step-wood"] + 6, steps["step-paved"])
        self.assertLess(steps["step-paved"], steps["step-snow"])


class Files(unittest.TestCase):
    def test_this_test_knows_each_sound_of_the_town(self):
        self.assertEqual(sorted(RECIPES), sorted(LOOPS + SINGLES + OLDER))

    @unittest.skipIf(shutil.which("ffmpeg") is None, "no ffmpeg")
    def test_each_file_is_the_newest_result_of_its_recipe(self):
        folder = support.MUSIC.parents[1] / "src" / "Game" / "Audio" / "Sounds"
        for name in LOOPS + SINGLES:
            sounds = made()[name]
            files = [folder / (f"{name}-{i}.ogg" if len(sounds) > 1 else f"{name}.ogg") for i in range(1, len(sounds) + 1)]
            for sound, file in zip(sounds, files, strict=True):
                # ffmpeg takes 3 dB away when it makes two channels of one.
                saved = read(file) * np.sqrt(2)
                # The file ends at the end of a block of 1024 steps of time.
                self.assertAlmostEqual(saved.shape[-1], sound.shape[-1], delta=1024, msg=file.name)
                louder = 20 * np.log10(loudest(saved) / loudest(sound))
                self.assertLess(abs(louder), 1, file.name)


if __name__ == "__main__":
    unittest.main()
