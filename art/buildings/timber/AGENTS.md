# The buildings of timber

These are the second buildings of Rome, between `../humble/` and the town of brick. A carpenter cuts straight beams, so the people build larger rooms. The rules in `../AGENTS.md` count here.

- **Posts and beams carry the house, mud fills the walls, and straw covers it.** `craft/frame.py` makes the rooms and their three stages. Only the temple has a roof of boards and a base of stones.
- **No brick, no tile, no plaster, no cut stone and no metal.** A stone comes from the field.
- A wall is straight now, because a beam is. The mud, the straw and the small things still show the hand: take them from `../humble/shared/`.
- `../school.py`, `../mill.py`, `../weaver.py`, `../sheepfold.py`, `../store.py` and `../farm-house.py` are the same buildings for a town of brick. Egypt uses them today, but not the store. The places of the workers and of the goods are the same in both.
- `bun run blender -b --factory-startup -P art/buildings/timber/preview.py -- <name> outside open near inside stages` makes the pictures.
