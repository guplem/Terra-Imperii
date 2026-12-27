"""Downloads the large source files, checks them, and keeps them outside the repository."""

import hashlib
import os
import sys
import urllib.request
from pathlib import Path

ETOPO = "https://www.ngdc.noaa.gov/mgg/global/relief/ETOPO2022/data/15s/15s_surface_elev_gtif/"
ECOREGIONS = "https://storage.googleapis.com/teow2016/Ecoregions2017.zip"
COASTS = "https://naciscdn.org/naturalearth/50m/physical/ne_50m_land.zip"

# The hash of each source. A recipe for a place on another tile needs a line here: the script prints it.
KNOWN = {
    "ETOPO_2022_v1_15s_N45E000_surface.tif": "86f7ba59e904807fee7e035ada1ad8e761fd89d658574e91efa9e0e727f8d5d0",
    "ETOPO_2022_v1_15s_N45E015_surface.tif": "b4983c653eeb75a5a88d0dd5887192f3416aefa211e147e17a0298404cf2d5ea",
    "ETOPO_2022_v1_15s_N45E030_surface.tif": "f4d1005d3c43defc9e33260e119e4d36ad5fc18f7d452febf13f3d6223fb4c73",
    "Ecoregions2017.zip": "be36d6209e443038d02e309f0447c6e7f2a62f5fe60c605ffe90d064952f2a60",
    # Natural Earth 4.1.0. Its address has no version, so a new version stops the script here.
    "ne_50m_land.zip": "0b8e670cf80dce9cbebe2a193bc44ba5602758c22e1fa603980553646d7ff162",
}


def folder() -> Path:
    return Path(os.environ.get("TERRA_SOURCES") or Path.home() / ".terra-imperii" / "sources")


def digest(file: Path) -> str:
    found = hashlib.sha256()
    with file.open("rb") as data:
        while block := data.read(1 << 20):
            found.update(block)
    return found.hexdigest()


def check(name: str, found: str, known: dict[str, str]) -> None:
    if name not in known:
        raise SystemExit(f"{name} is new. Look at the file, then add its hash to art/maps/sources.py: {found}")
    if known[name] != found:
        raise SystemExit(f"{name} is not the file that the maps come from. Its hash is {found}.")


def fetch(url: str) -> Path:
    """The file on this computer. It downloads it only once, and checks it each time."""
    name = url.rsplit("/", 1)[-1]
    file = folder() / name
    if not file.exists():
        file.parent.mkdir(parents=True, exist_ok=True)
        print(f"downloading {url}", file=sys.stderr)
        part = file.with_suffix(".part")
        with urllib.request.urlopen(url, timeout=120) as answer, part.open("wb") as out:
            while block := answer.read(1 << 20):
                out.write(block)
        part.replace(file)
    check(name, digest(file), KNOWN)
    return file


def tile_name(north: int, west: int) -> str:
    """The name of ETOPO for the tile of 15 degrees whose north-west corner is here."""
    across = f"{'E' if west >= 0 else 'W'}{abs(west):03d}"
    return f"ETOPO_2022_v1_15s_{'N' if north >= 0 else 'S'}{abs(north):02d}{across}_surface.tif"
