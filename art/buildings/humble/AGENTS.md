# The buildings of the first village

These are the first buildings of Rome: mud, bark, branches and straw. A people with no first buildings of its own can use them too. The rules in `../AGENTS.md` count here.

- **No board from a saw, no tile, no cut stone and no metal.** A smith, a potter and a saw come with later stages. A stone comes from the field, and rope, hide and wool are fine.
- **Nothing is straight and nothing is equal.** `shared/sticks.py` bends each branch. `shared/mud.py` makes a wall that is wide at its foot and dark where the rain comes back from the ground. `shared/straw.py` makes the roofs.
- One model unit is one metre in the game, because each script has `Corner1` and `Corner2` at the true size of its site. Only `hut.py` keeps the numbers of `../hut.py`, so that the family finds its places in both.
- `bun run blender -b --factory-startup -P art/buildings/humble/preview.py -- <name> outside open near stages` makes the pictures.
