"""The bent bar of the buildings. Both folders have a package `kit`, so this one takes the file by its path."""

from importlib.util import module_from_spec, spec_from_file_location
from pathlib import Path

_spec = spec_from_file_location("bar_of_buildings", Path(__file__).resolve().parents[2] / "buildings" / "kit" / "bar.py")
_shared = module_from_spec(_spec)
_spec.loader.exec_module(_shared)
is_flat, rings_along = _shared.is_flat, _shared.rings_along
