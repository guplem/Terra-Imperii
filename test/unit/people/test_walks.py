"""The feet of each walk stand still on the ground, and the versions are really different. No Blender is necessary."""

import sys
import unittest
from itertools import combinations
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "art" / "people"))

from kit import measure  # noqa: E402
from kit.pose import BALL  # noqa: E402
from moves import daily  # noqa: E402

CLIPS = daily.clips()
WALKS = [clip for clip in CLIPS if clip.facts.get("kind") in ("Walk", "WalkTool", "CarryShoulder", "CarryArms", "Pull")]
BRISK = [clip for clip in CLIPS if clip.facts.get("kind", "").startswith("Brisk")]
STANDS = [clip for clip in CLIPS if clip.facts.get("kind", clip.name) in ("Idle", "IdleFold", "Talk", "IdleTool", "HoldArms", "HoldShoulder", "HoldPoles", "HoldRope")]


def figure(clip):
    """Where the head, the hands and the feet are in each of ten moments, from the hips."""
    poses = [clip.poses[round(i * (len(clip.poses) - 1) / 10)] for i in range(10)]
    return np.array([[pose.place(bone) - pose.hips for bone in ("Head", "HandL", "HandR", "FootL", "FootR")] for pose in poses])


class Walks(unittest.TestCase):
    def test_a_foot_on_the_ground_does_not_slide(self):
        for clip in WALKS + BRISK:
            with self.subTest(clip.name):
                self.assertGreater(measure.stands(clip), 0.65 if clip in BRISK else 0.85)  # or `slide` would look at nothing
                self.assertLess(measure.slide(clip), 0.5)

    def test_no_foot_goes_into_the_ground_or_floats(self):
        for clip in WALKS + BRISK + STANDS:
            with self.subTest(clip.name):
                self.assertAlmostEqual(min(pose.place("Toes" + side)[2] for pose in clip.poses for side in "LR"), BALL[2], delta=0.003)

    def test_a_hand_reaches_its_load(self):
        for clip in WALKS + BRISK + STANDS:
            with self.subTest(clip.name):
                self.assertLess(max(pose.miss for pose in clip.poses), 0.02)

    def test_a_walk_and_its_brisk_one_have_the_same_foot_in_front(self):
        # The game mixes them, so the left foot must be before the right one at the start of both.
        for clip in WALKS + BRISK:
            with self.subTest(clip.name):
                start, middle = clip.poses[0], clip.poses[(len(clip.poses) - 1) // 2]
                self.assertLess(start.place("FootL")[1], start.place("FootR")[1] - 0.2)
                self.assertLess(middle.place("FootR")[1], middle.place("FootL")[1] - 0.2)

    def test_no_bone_turns_over_between_two_poses(self):
        for clip in CLIPS:
            for a, b in zip(clip.poses, clip.poses[1:]):
                least = float(np.min(np.abs((a.turn * b.turn).sum(1))))
                self.assertGreater(least, 0.90, clip.name)

    def test_the_versions_of_a_walk_are_not_copies(self):
        walks = [clip for clip in WALKS if clip.facts["kind"] == "Walk"]
        self.assertEqual(len(walks), 8)
        for a, b in combinations(walks, 2):
            far = np.linalg.norm(figure(a) - figure(b), axis=2).mean()
            self.assertGreater(far, 0.03, f"{a.name} and {b.name}")


if __name__ == "__main__":
    unittest.main()
