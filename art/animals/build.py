"""Writes the models of the animals for the game: `bun run animals`. `bun run animals Doe` writes only that one.

Each animal has a file with its levels of detail, its skeleton and its movements.
"""

import json
import sys
import time
from pathlib import Path

import bpy
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent / "people")]
sys.dont_write_bytecode = True
from kinds import KINDS, LEVELS, make, measures_of  # noqa: E402
from kit.clip import FPS  # noqa: E402
from kit.model import add_clip, add_skin, armature, export  # noqa: E402
from kit.turns import back, times, unit  # noqa: E402
from moves import all_clips  # noqa: E402
from moves.pose import LEGS, Skeleton  # noqa: E402

OUTPUT = HERE.parents[1] / "src" / "Game" / "Animals" / "Models"


def frame(pose):
    """The turn of each bone from its parent, and the place of the hips."""
    turns = [unit(times(back(pose.turn[parent]), turn)) if parent >= 0 else unit(turn) for turn, parent in zip(pose.turn, pose.s.parent)]
    places = np.array(pose.s.offset)
    places[0] = pose.root
    return np.array(turns), places


def write(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FPS
    skeleton = Skeleton(measures_of(name))
    rig = armature(skeleton.names, skeleton.parent, [skeleton.rest[bone] for bone in skeleton.names])
    for level in range(LEVELS):
        add_skin(rig, f"{name}{level}", make(name, level))
    clips = all_clips(skeleton, name)
    for clip in clips:
        add_clip(rig, skeleton.names, clip.name, [frame(pose) for pose in clip.poses], (len(clip.poses) - 1) / FPS, ("Hips",))
    rig["clips"] = json.dumps({clip.name: {"loop": clip.loop, "stride": round(clip.stride, 4)} for clip in clips})
    # The height at the withers, and the point of each foot that stands on the ground, in the axes of the game.
    rig["tall"] = skeleton.tall
    rig["feet"] = json.dumps({leg: [round(float(x), 4), 0, round(float(-y), 4)] for leg in LEGS for x, y, _ in [skeleton.tips[leg]]})
    export(OUTPUT / f"{name.lower()}.glb", True)


started = time.time()
wanted = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
for name in wanted or KINDS:
    write(name)
print(f"DONE in {time.time() - started:.0f} s")
