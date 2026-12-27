"""The movements of the animals with four legs: feet that stand still, legs that reach, and no jump. No Blender is necessary."""

import sys
import unittest
from pathlib import Path

import numpy as np

ART = Path(__file__).resolve().parents[3] / "art"
sys.path[:0] = [str(ART / "animals"), str(ART / "people")]

from kinds import KINDS, measures_of  # noqa: E402
from moves import all_clips  # noqa: E402
from moves.keys import missed, slide, tip  # noqa: E402
from moves.pose import LEGS, Skeleton  # noqa: E402

CLIPS = {name: {clip.name: clip for clip in all_clips(Skeleton(measures_of(name)), name)} for name in KINDS}
PETS = [name for name in KINDS if measures_of(name).pet]
SEATED = ("SitDown", "Sit", "GetUp", "LieDown", "Rest", "StandUp", "Wash")
WILD = {name: clips for name, clips in CLIPS.items() if name not in PETS}
ALL = [(f"{name} {clip.name}", clip) for name, clips in CLIPS.items() for clip in clips.values()]


def places(pose):
    return np.array([pose.place(bone) for bone in pose.s.names])


class Moves(unittest.TestCase):
    def test_a_foot_on_the_ground_does_not_slide(self):
        for name, clip in ALL:
            if clip.name == "Fall":
                continue  # a hunter hit it, so its legs give way
            with self.subTest(name):
                self.assertLess(slide(clip), 0.005 if clip.loop else 0.025)  # a hoof that lifts or lands may move a little

    def test_each_foot_that_stands_reaches_its_place(self):
        for name, clip in ALL:
            with self.subTest(name):
                self.assertLess(missed(clip), 0.0125 if clip.poses[0].s.tall > 1 else 0.025)

    def test_no_foot_goes_into_the_ground(self):
        for name, clip in ALL:
            with self.subTest(name):
                self.assertGreater(min(tip(pose, leg)[2] for pose in clip.poses for leg in LEGS), -0.016 * clip.poses[0].s.tall)

    def test_no_bone_jumps(self):
        """Between two frames, a bone moves a little more than the ground below the animal."""
        for name, clip in ALL:
            with self.subTest(name):
                frames = np.array([places(pose) for pose in clip.poses])
                far = np.linalg.norm(np.diff(frames, axis=0), axis=2).max()
                self.assertLess(far, 0.20 * clip.poses[0].s.tall + clip.stride / (len(clip.poses) - 1))

    def test_the_thigh_does_not_fold_over_the_back(self):
        """The hip of a rabbit is near its back, so its knee stays below the hip. A larger animal has more room."""
        for name, clip in ALL:
            if any(name.startswith(pet) for pet in PETS) and clip.name in SEATED:
                continue  # the hips of a dog that sits are on the ground, so its knees are higher
            with self.subTest(name):
                over = max(pose.place("HLower" + side)[2] - pose.place("HUpper" + side)[2] for pose in clip.poses for side in "LR")
                self.assertLess(over, (0.0 if name.startswith(("Rabbit", "Kit")) else 0.13) * clip.poses[0].s.tall)

    def test_a_foot_in_the_air_goes_up_and_down_only_once(self):
        for name, clips in CLIPS.items():
            for clip in {"Gallop", "Leap"} & clips.keys():
                for leg in ("HL", "HR"):
                    with self.subTest(f"{name} {clip} {leg}"):
                        high = np.array([tip(pose, leg)[2] for pose in clips[clip].poses]) / clips[clip].poses[0].s.tall
                        top = int(high.argmax())
                        again = max((high[j] - high[i] for i in range(top, len(high)) for j in range(i, len(high))), default=0)
                        self.assertLess(again, 0.15)  # the body carries the stretched legs up a little

    def test_a_movement_begins_where_the_one_before_ends(self):
        for name, clips in CLIPS.items():
            pairs = (("SitDown", "Sit"), ("GetUp", "Stand"), ("LieDown", "Rest"), ("StandUp", "Sit")) if name in PETS else (("Lower", "Eat"), ("Raise", "Stand"), ("LieDown", "Rest"), ("StandUp", "Stand"))
            for before, after in pairs:
                with self.subTest(f"{name}: {before} and {after}"):
                    end_of = clips[before].poses[-1]
                    end, start = places(end_of), places(clips[after].poses[0])
                    self.assertLess(np.linalg.norm(end - start, axis=1).max(), 0.05 * end_of.s.tall)

    def test_a_movement_of_a_pet_begins_in_the_pose_that_it_has(self):
        """A dog or a cat sits before it lies, and it washes itself while it sits."""
        for name in PETS:
            clips = CLIPS[name]
            for after, before in (("SitDown", "Stand"), ("GetUp", "Sit"), ("LieDown", "Sit"), ("StandUp", "Rest"), ("Wash", "Sit"), ("Jump", "Stand")):
                if after in clips:
                    with self.subTest(f"{name}: {before} and {after}"):
                        start = clips[after].poses[0]
                        self.assertLess(np.linalg.norm(places(start) - places(clips[before].poses[0]), axis=1).max(), 0.05 * start.s.tall)

    def test_a_pet_that_sits_or_lies_is_on_the_ground_and_not_in_it(self):
        for name in PETS:
            for clip in ("Sit", "Rest"):
                pose = CLIPS[name][clip].poses[0]
                tall = pose.s.tall
                with self.subTest(f"{name} {clip}"):
                    self.assertGreater(min(at[2] for at in places(pose)), 0.0)
                    self.assertLess(pose.place("Tail")[2], (0.30 if clip == "Sit" else 0.62) * tall)

    def test_an_animal_that_eats_reaches_the_grass(self):
        for name, clips in WILD.items():
            with self.subTest(name):
                pose = clips["Eat"].poses[0]
                nose = pose.on("Head", pose.s.rest["Head"] + np.array((0, -0.86, -0.51)) * 0.338 * pose.s.m.head * pose.s.tall)
                self.assertLess(nose[2], 0.15 * pose.s.tall)
                self.assertGreater(nose[2], 0)

    def test_the_gallop_leaves_the_ground(self):
        for name, clips in CLIPS.items():
            for clip, share in (("Gallop", 0.15), ("Jump", 0.25)) if name in PETS else (("Gallop", 0.15), ("Leap", 0.35)):
                if clip not in clips:
                    continue
                with self.subTest(f"{name} {clip}"):
                    free = [min(tip(pose, leg)[2] for leg in LEGS) > 0.02 * min(1, 2 * pose.s.tall) for pose in clips[clip].poses]
                    self.assertGreater(np.mean(free), share)


if __name__ == "__main__":
    unittest.main()
