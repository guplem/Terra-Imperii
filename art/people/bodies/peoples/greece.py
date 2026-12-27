"""The people of Greece: pinned cloth in deep folds, patterned borders and bare arms."""

from kit.mesh import TRIM, rgb
from kit.weights import KNEE, SHOULDER

from .. import extras, hair
from ..folds import Folds
from ..limbs import add_feet
from ..people import DRESS
from . import garments as g
from . import heads

OPTIONS = {
    "Man": ["Curly", "Cropped", "Beard", "Hat", "Drape", "Cloak"],
    "Woman": ["HairCloth", "HighBun", "Bun", "Drape", "Fold"],
    "Boy": ["Curly", "Cropped", "Cloak"],
    "Girl": ["Braid", "Bun", "HairCloth", "Fold", "Shawl"],
    "OldMan": ["Curly", "Bald", "Beard", "LongBeard", "Drape", "Hat", "Cloak"],
    "OldWoman": ["HairCloth", "Bun", "Drape", "Fold"],
}
FAR = ("Hat", "HairCloth", "Drape", "Cloak", "Shawl", "Fold")
HEMS = {"Man": KNEE + 0.045, "Boy": KNEE + 0.06, "OldMan": KNEE - 0.27, "Woman": DRESS, "Girl": KNEE - 0.10, "OldWoman": DRESS}
SHOE = rgb("5B3A28")
# A line at the edge and a row of squares over it.
BORDER = [(0.0, 0.026, TRIM), (0.038, 0.064, "squares")]


def clothes(skin, name, s, wide):
    belt, hem = g.belt_of(s), HEMS[name]
    is_man = name not in ("Woman", "Girl", "OldWoman")
    g.hang(skin, s, belt - 0.005, hem, flare=0.012, folds=Folds(0.15, gather=0.05, seed=s.waist * 7 + s.hips, count=10), border=BORDER, extra=g.hip_rows(skin, s))
    # The cloth of a man hangs a little over the belt.
    g.upper(skin, s, folds=Folds(0.07, seed=s.chest * 5, count=10), edge=TRIM, loose=0.011 if is_man else 0.005)
    g.sash(skin, s, out=0.004 if is_man else 0.013, tall=0.042 if is_man else 0.044)
    if is_man and skin.level == 1:
        g.hang(skin, s, belt + 0.075, belt + 0.004, out=0.005, flare=0.007, steps=(2, 1))
    g.pins(skin, s)
    g.bare_shoulders(skin, s, wide)
    return SHOULDER + 0.055


def _fold(skin, s):
    """The upper part of a woman's cloth is folded over and hangs down to the hips. Armor has no place for it."""
    belt = g.belt_of(s)
    g.hang(skin, s, belt - 0.005, belt - 0.175, out=0.012, flare=0.026, folds=Folds(0.13, gather=0.03, seed=8, count=7), steps=(3, 2, 1, 1), long=s.hem < KNEE - 0.25, border=[(0.0, 0.022, TRIM)], extra=g.hip_rows(skin, s))


def _drape(skin, s):
    # A woman wears it over the fold at her hips. Only a young man has bare knees below it.
    g.himation(skin, s, over=0.022 if s.high_belt else 0.0, long=s.hem < KNEE)


def feet(skin, wide):
    add_feet(skin, wide, shoe=SHOE)


def option(skin, name, face, s):
    on_head = {"Curly": hair.curly, "Cropped": hair.cropped, "Bald": hair.rim, "Bun": hair.bun, "HighBun": hair.high_bun, "Braid": hair.braid, "Beard": hair.beard, "HairCloth": heads.hair_cloth, "Hat": heads.sun_hat}
    if name in on_head:
        on_head[name](skin, face)
    elif name == "LongBeard":
        hair.beard(skin, face, long=0.075)
    else:
        {"Drape": _drape, "Cloak": extras.cloak, "Shawl": extras.shawl, "Fold": _fold}[name](skin, s)
