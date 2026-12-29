"""Renders the models of timber with the tools of `../preview.py`.

`bun run blender -b --factory-startup -P art/buildings/timber/preview.py -- house outside open near inside stages`.
"""

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent), str(HERE)]  # the tools have the name of this file, so their folder comes first
sys.dont_write_bytecode = True
words = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
sys.argv = sys.argv[:1]  # the tools read the same words and would draw too

import preview as tools  # noqa: E402

for name in [word for word in words if word not in tools.VIEWS]:
    for view in [word for word in words if word in tools.VIEWS] or ["outside", "open"]:
        tools.one(f"timber/{name}", view)
