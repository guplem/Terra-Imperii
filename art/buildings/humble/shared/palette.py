"""The colors of the first village: mud from the ground of the site, bark, and straw of three ages."""

from kit.palette import rgb

MUD = [rgb(code) for code in ("BF9364", "C79C6C", "B68A5C", "CBA277")]
WET = rgb("8D6844")  # the foot of a wall, where the rain comes back from the ground
DRY = rgb("D9B688")  # the top of a wall, where the sun dries it first
INNER = rgb("CDA677")
TOP = rgb("9A7148")  # the top of a wall, seen when the roof is open

# New straw is gold, and old straw is gray and brown.
NEW = [rgb(code) for code in ("D9BC78", "E0C687", "CFAF6B")]
OLD = [rgb(code) for code in ("BFA36C", "B5985F", "C8AE7A")]
GRAY = [rgb(code) for code in ("A08A60", "93805A", "AB9669")]
MOSS = [rgb(code) for code in ("8E9458", "7F8A4E", "9A9C62")]

ROPE = rgb("C9AE78")
HIDE = [rgb(code) for code in ("9C6B44", "86583A", "B1825A")]
LIME = rgb("EDE3CC")  # white earth, for the signs that a hand paints on the mud
OCHRE_RED = rgb("A8492F")
FIELD_STONE = [rgb(code) for code in ("C2B296", "B3A387", "CFC0A4", "A5957B")]
FLINT = [rgb(code) for code in ("77706A", "8A8178", "635C58")]
