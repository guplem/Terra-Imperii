"""Renders the models of the first village with the tools of `../preview.py`.

`bun run blender -b --factory-startup -P art/buildings/humble/preview.py -- hut outside open near inside stages`.
`street` shows the first village beside two buildings of the next stage.
"""

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent), str(HERE)]  # the tools have the name of this file, so their folder comes first
sys.dont_write_bytecode = True
words = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
sys.argv = sys.argv[:1]  # the tools read the same words and would draw too

import preview as tools  # noqa: E402

NAMES = [word for word in words if word not in tools.VIEWS]
for name in NAMES:
    for view in [word for word in words if word in tools.VIEWS] or ["outside", "open"]:
        tools.one(name if name in ("gatherers-camp", "tool-bench") else f"humble/{name}", view)
