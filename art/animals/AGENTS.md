# The animals with four legs

- `bun run animals` writes the models of the game. `bun run animals Doe` writes only one.
- All kinds have one skeleton. The rabbits hop (`moves/hop.py`), and all others have the movements of a deer. A new kind has other `Measures` in `kinds/sizes.py`, and its coat and small parts in its own file. Its feet, its long tail and its tables of the body can also be different.
- The dogs and the cat are `pet` in their `Measures`. They have the movements of `moves/pet.py`: trot, sit, bark, greet, wash, creep and jump. The game moves the body in a jump between 0.28 and 0.72 seconds (`PetBody.Leaves` and `Lands`): change both together.
- The ox and the donkey are `works` in their `Measures`: no gallop and no leap. `pace` there makes their walk slow and heavy.
- The body is a melt of round tubes (`shapes/beast.py`). The color, the light and the bones of a point come only from its place, so two parts that overlap look like one.
- All lengths of a movement are shares of the height at the withers. `moves/pose.py` puts each foot on a point of the ground, and the bones follow.
- `Lower`, `Raise`, `LieDown` and `StandUp` begin and end in the first moment of another movement. Keep that when you change one. The tests check it, and they check that no foot slides.
- Look at each change: `bun run blender -b --factory-startup -P art/animals/preview.py -- sheet`. The other views are `head`, `levels` and `move Walk Eat --who=Stag --side=60`. The pictures go to `captures/`.
- `kit/` of `art/people` has the tools that the people and the animals share.
