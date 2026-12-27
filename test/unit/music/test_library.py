"""The pieces of each civilization in `MusicLibrary.cs`. The game plays them in a changing order."""

import re
import unittest

import numpy as np
import support

from perform import Clock
from score import parse

LIBRARY = support.MUSIC.parents[1] / "src" / "Game" / "Audio" / "MusicLibrary.cs"


def names() -> dict[str, list[str]]:
    rows = re.findall(r'\["([a-z]+)"\] = \[([^\]]+)\]', LIBRARY.read_text(encoding="utf-8"))
    return {name: re.findall(r'"([a-z]+)"', pieces) for name, pieces in rows}


def text(civilization: str, piece: str) -> str:
    return (support.MUSIC / "scores" / civilization / f"{piece}.score").read_text(encoding="utf-8")


class Library(unittest.TestCase):
    pieces = {name: [parse(text(name, piece)) for piece in row] for name, row in names().items()}

    def test_the_four_civilizations_have_four_pieces_each(self):
        self.assertEqual({name: len(row) for name, row in self.pieces.items()},
                         {"roman": 4, "egyptian": 4, "greek": 4, "carthaginian": 4})

    def test_each_score_writes_the_file_that_the_library_plays(self):
        for name, row in names().items():
            self.assertEqual([score.output for score in self.pieces[name]], [f"Music/{name}/{piece}" for piece in row])

    def test_no_piece_is_too_short_or_too_long(self):
        for name, row in self.pieces.items():
            # Rome came before the rule of 2.5 minutes, and its scores must not change.
            shortest = 135 if name == "roman" else 150
            for piece in row:
                length = Clock(piece, np.random.default_rng([piece.seed, 7])).times[-1] + piece.tail
                self.assertGreater(length, shortest, f"{name}: {piece.title}")
                self.assertLess(length, 240, f"{name}: {piece.title}")

    def test_no_piece_opens_with_the_instruments_of_another_civilization(self):
        openings: dict[frozenset[str], str] = {}
        for name, row in self.pieces.items():
            for piece in row:
                clock = Clock(piece, np.random.default_rng([piece.seed, 7]))
                first = next(section for section in piece.sections if section.events)
                heard = frozenset(piece.parts[part].instrument for part, line in first.events.items()
                                  if any(clock.at(event.at) < 10 for event in line))
                self.assertEqual(openings.setdefault(heard, name), name, f"{piece.title}: {sorted(heard)}")

    def test_each_theme_has_another_mode(self):
        modes = {re.search(r"^mode +[a-g] +(.+)$", text(name, row[0]), re.MULTILINE)[1] for name, row in names().items()}
        self.assertEqual(len(modes), len(self.pieces))


if __name__ == "__main__":
    unittest.main()
