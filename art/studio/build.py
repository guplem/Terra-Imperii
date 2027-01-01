"""Builds the opening of the studio. `bun run studio` starts it.

`logo.svg` and `score.json` become `studio.json`, which the picture reads. `melody.py` makes the sound of the same score.
"""

import json
import re
import subprocess
import sys
from pathlib import Path

import numpy as np

import melody

HERE = Path(__file__).parent
SOURCE = HERE.parents[1] / "src"
# The pieces of the symbol, in the order of the file. The name of each one is its place.
SYMBOL = ["left", "brow", "right", "band", "dome", "eye"]
NUMBERS = {"M": 2, "L": 2, "C": 6}


def rings(data: str) -> list[np.ndarray]:
    """Each closed line of an SVG path, as points. The steps are so small that no screen shows a corner."""
    found: list[np.ndarray] = []
    for text in data.split("M")[1:]:
        words = re.findall(r"[MLCZ]|-?\d+\.?\d*", "M" + text)
        points, command, i = [], "M", 0
        while i < len(words):
            if words[i] in "MLCZ":
                command, i = words[i], i + 1
                continue
            step = np.array([float(w) for w in words[i : i + NUMBERS[command]]]).reshape(-1, 2)
            i += NUMBERS[command]
            if command == "C":
                a, (b, c, d) = points[-1], step
                long = sum(np.hypot(*side) for side in (b - a, c - b, d - c))
                for t in np.linspace(0, 1, max(2, int(long / 7)) + 1)[1:]:
                    points.append((1 - t) ** 3 * a + 3 * (1 - t) ** 2 * t * b + 3 * (1 - t) * t * t * c + t**3 * d)
            else:
                points.append(step[0])
        ring = [points[0]]
        for point in points[1:]:
            if np.hypot(*(point - ring[-1])) > 0.2:
                ring.append(point)
        found.append(np.array(ring[:-1] if np.hypot(*(ring[0] - ring[-1])) < 0.2 else ring))
    return found


def area(ring: np.ndarray) -> float:
    x, y = ring.T
    return float(np.sum(x * np.roll(y, -1) - np.roll(x, -1) * y) / 2)


def half(ring: np.ndarray, x: float, side: int) -> np.ndarray:
    """The part of a round line on one side of x, from its upper cut to its lower one."""
    points = []
    for a, b in zip(ring, np.roll(ring, -1, axis=0)):
        if (a[0] - x) * side >= 0:
            points.append(a)
        if (a[0] - x) * (b[0] - x) < 0:
            points.append(a + (b - a) * (x - a[0]) / (b[0] - a[0]))
    line = np.array(points)
    # The line begins after its jump along the cut.
    cuts = np.flatnonzero(np.abs(line[:, 0] - x) < 1e-6)
    first = next(i for i in cuts if abs(line[i - 1][0] - x) < 1e-6)
    line = np.roll(line, -first, axis=0)
    return line if line[0][1] < line[-1][1] else line[::-1]


def solid(outer: np.ndarray, hole: np.ndarray | None) -> list[np.ndarray]:
    """The engine fills only a shape with no hole. So a letter with a hole becomes two halves that touch."""
    if hole is None:
        return [outer]
    x = float((hole[:, 0].min() + hole[:, 0].max()) / 2) + 0.013
    return [np.concatenate([half(outer, x, side), half(hole, x, side)[::-1]]) for side in (-1, 1)]


def box(shapes: list[np.ndarray]) -> list[float]:
    points = np.concatenate(shapes)
    return [*points.min(axis=0), *points.max(axis=0)]


def letters(lines: list[np.ndarray]) -> list[list[np.ndarray]]:
    """Joins a letter with its hole or with its dot, from left to right."""
    found: list[list[np.ndarray]] = []
    for line in sorted(lines, key=lambda ring: -abs(area(ring))):
        left, _, right, _ = box([line])
        for letter in found:
            a, _, b, _ = box(letter)
            if min(b, right) - max(a, left) > 0.5 * min(b - a, right - left):
                letter.append(line)
                break
        else:
            found.append([line])
    return sorted(found, key=lambda letter: box(letter)[0])


def shapes_of(letter: list[np.ndarray]) -> list[np.ndarray]:
    first, *others = letter
    _, top, _, low = box([first])
    inside = [line for line in others if box([line])[1] > top and box([line])[3] < low]
    return solid(first, inside[0] if inside else None) + [line for line in others if not any(line is hole for hole in inside)]


def lid(eye: np.ndarray, count: int = 72) -> dict:
    """The eye opens across its long axis: for each step along the axis, its upper and its lower side."""
    far = ((eye[:, None] - eye[None]) ** 2).sum(-1)
    a, b = (eye[i] for i in np.unravel_index(far.argmax(), far.shape))
    a, b = (a, b) if a[0] < b[0] else (b, a)
    along = (b - a) / np.hypot(*(b - a))
    across = np.array([-along[1], along[0]])
    flat = np.stack([(eye - a) @ along, (eye - a) @ across], axis=1)
    low, high = flat[:, 0].min(), flat[:, 0].max()
    rows = []
    for x in low + (high - low) * (1 - np.cos(np.linspace(0, np.pi, count))) / 2:
        x = min(max(x, low + 1e-3), high - 1e-3)
        cuts = [p[1] + (q[1] - p[1]) * (x - p[0]) / (q[0] - p[0])
                for p, q in zip(flat, np.roll(flat, -1, axis=0)) if (p[0] <= x) != (q[0] <= x)]
        rows.append([x, min(cuts), max(cuts)])
    return {"from": a, "along": along, "rows": rows}


def plain(value):
    """Short numbers: a tenth of a unit is a twentieth of a pixel."""
    if isinstance(value, dict):
        return {key: plain(part) for key, part in value.items()}
    if isinstance(value, (list, tuple, np.ndarray)):
        return [plain(part) for part in value]
    return round(float(value), 5 if abs(value) < 1.01 else 2)


def studio() -> dict:
    lines = rings(re.search(r' d="([^"]+)"', (HERE / "logo.svg").read_text(encoding="utf-8"))[1])
    symbol, others = lines[: len(SYMBOL)], lines[len(SYMBOL) :]
    # The word "Studios" stands below this line.
    below = [line for line in others if line[:, 1].min() > 50]
    above = [line for line in others if line[:, 1].min() <= 50]
    times = melody.seconds(json.loads((HERE / "score.json").read_text(encoding="utf-8")))
    return {
        "times": {name: times[name] for name in ("eye", "pieces", "blink", "name", "end")},
        "box": box(lines),
        "symbolBox": box(symbol),
        "symbol": dict(zip(SYMBOL, symbol)),
        "lid": lid(symbol[-1]),
        "name": [shapes_of(letter) for letter in letters(above)],
        "studios": [shapes_of(letter) for letter in letters(below)],
    }


def picture(data: str, left: float, top: float, wide: float, high: float) -> str:
    """A white picture, which the game colors. Its pixels are enough for the largest place of it."""
    size = f'width="{wide * 0.6:.0f}" height="{high * 0.6:.0f}"'
    return (f'<svg xmlns="http://www.w3.org/2000/svg" {size} viewBox="{left:.1f} {top:.1f} {wide:.1f} {high:.1f}">'
            f'<path fill="#fff" fill-rule="evenodd" d="{data}"/></svg>\n')


def pictures(result: dict) -> dict[str, str]:
    """The symbol and the name as two pictures of one height, so the name can come out from behind the symbol."""
    lines = re.search(r' d="([^"]+)"', (HERE / "logo.svg").read_text(encoding="utf-8"))[1].split("M")[1:]
    symbol, name = ("M" + "M".join(part) for part in (lines[: len(SYMBOL)], lines[len(SYMBOL) :]))
    (left, top, right, low), middle = result["box"], result["symbolBox"][2]
    return {"symbol": picture(symbol, left - 2, top - 2, middle - left + 4, low - top + 4),
            "name": picture(name, middle + 2, top - 2, right - middle, low - top + 4)}


def main() -> None:
    result = plain(studio())
    (SOURCE / "Play" / "Opening" / "studio.json").write_text(json.dumps(result, separators=(",", ":")) + "\n", encoding="utf-8")
    sound = melody.play(json.loads((HERE / "score.json").read_text(encoding="utf-8")))
    for name, text in pictures(result).items():
        (SOURCE / "Game" / "Interface" / "Studio" / f"{name}.svg").write_text(text, encoding="utf-8")
    target = SOURCE / "Game" / "Curtains" / "Studio" / "melody.ogg"
    # The same flags as the music, so the same sound gives the same bytes.
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(melody.RATE), "-ac", "2", "-i", "-",
                    "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact",
                    "-c:a", "libvorbis", "-q:a", "6", str(target)], input=sound.astype("<f4").tobytes(), check=True)
    if "--wav" in sys.argv:
        melody.save(sound, HERE / "melody.wav")
    count = sum(len(ring) for part in (*result["name"], *result["studios"]) for ring in part)
    print(f"studio.json: {len(result['name'])} + {len(result['studios'])} letters with {count} points. melody.ogg: {len(sound) / melody.RATE:.1f} s")


if __name__ == "__main__":
    main()
