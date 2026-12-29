"""Builds the GLB files of timber: `bun run models timber/<name>`. Each script beside this one is one building.

It is not a part of `../build.py`, because the mark of each Roman model covers that file: one change there makes all of
them old.
"""

import hashlib
import importlib
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
ART = HERE.parent
sys.path[:0] = [str(HERE), str(ART / "humble"), str(ART)]
sys.dont_write_bytecode = True

from kit.model import Model, export  # noqa: E402

OUTPUT = ART.parents[1] / "src" / "Game" / "Buildings" / "Models"


def sources(name):
    """A mark of all scripts of one model. `sourceFiles` in scripts/lib/model-sets.ts lists the same files."""
    files = [ART / f"{name}.py", HERE / "build.py", *(HERE / "craft").glob("*.py"), *(ART / "humble" / "shared").glob("*.py"), *(ART / "kit").glob("*.py")]
    mark = hashlib.sha256()
    for file in sorted(f.relative_to(ART).as_posix() for f in files):
        mark.update(f"{file}\n{(ART / file).read_text(encoding='utf8')}\n".encode())
    return mark.hexdigest()


def build(name):
    started = time.time()
    model = Model(name)
    importlib.import_module(name.split("/")[-1]).build(model)
    model.finish()
    file = OUTPUT / f"{name}.glb"
    file.parent.mkdir(parents=True, exist_ok=True)
    export(model, file, sources(name))
    counts = ", ".join(f"{key} {part.triangles}" for key, part in model.parts().items())
    print(f"MODEL {name}: {counts} ({time.time() - started:.1f} s)")


for one in sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []:
    build(one)
