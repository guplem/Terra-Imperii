# The building models

- `kit/` holds the shared tools. `build.py` writes the files, `preview.py` makes the pictures, and `scenery.py` holds the land and the trees of the pictures. Each `road-*.py` is a road. `grave.py` is a grave, with the pieces `Mound`, `Stone` and `Far`. The first visitor stands 1.35 m before its middle. Each other script is one building.
- This folder is the Roman set. Each other civilization has a folder with its own `AGENTS.md`, such as `egypt/`, `carthage/` and `celts/`. The rules below count for all of them.
- `bun run models [name]` writes `src/Game/Buildings/Models/<name>.glb`. The same script always gives the same file. Commit both.
- **Look at each change.** Run `bun run blender -b --factory-startup -P art/buildings/preview.py -- <name> outside open near inside stages`. Open the pictures in `captures/`. The view `street` shows all buildings together.
- **Begin humble.** The first building of each work is small, and of mud, straw and wood: see `humble/`. Stone, great size and rich ornament belong to later stages, so that the player sees the progress.
- **Each thing in a room has a use there.** Draw no bed where nobody sleeps, and no tool that nobody takes. The player goes in and tries to use what is there.
- In a script, the front looks to -y and z is up. In Godot, the front looks to +Z.
- **Objects:** `Body`, `Roof` (the game hides it to show the rooms), `Interior`, `Flame` (each flame of a fire: the game hides it while the fire is out) and `Stage1` to `Stage3`. The end walls of a roof belong to `Roof`. `Interior` holds only small things, so the game can hide it from far away. Put a part that shows through an opening into `Body`, inside `with b.indoors():`.
- **Markers:** `Door`, `Store`, `Work1` and up, `Bed1` and up. A person at a marker looks to its +Z. `Window1` and up are the middles of the windows. The scale is the size of the hole, and the game lights it at night. The test walks from `Door` to each marker except the beds. Its steps are 0.35 m at most, and a person has no room beside a bench that is higher than 0.4 m.
- **Beds and seats:** the marker `Bed1` is at the top of the mattress, because the body lies there. `Mat1` and up are places on the floor for those who have no bed. `Seat1` and up are the stools and benches of the family. `Smoke` is where the smoke of the fire comes out. Without it, the smoke goes through the top of the roof.
- **Lights:** no marker, no light. A fire of `furniture.fire`, `furniture.hearth` or the `flames` of a people gives `Fire1` and up, or `YardFire1` under the open sky. Draw other flames inside `with part.burning(x, y, z) as fire:`, and hot coal inside `with part.glowing() as coal:`. A stand of the furniture gives `RoomLamp1`: it has no flame of its own, because the game draws it in the evening. `kit/lamps.py` hangs `Lamp1` at the door of each house with windows or beds, and a lamp in each room that has none. When it finds no free wall, it stops with an error: then draw a lamp into `m.porch`, or a stand into the room.
- **Places for goods:** one marker for each good, such as `StockGrain_6x3x2_each3`. The numbers are the pieces side by side, one behind the other, and on top of each other. After them, in this order: `_posts` (posts hold the logs), `_apart120` (120% of a log from one log to the next one), `_each3` (a piece stands for 3 units), `_bend138` (on a circle with a radius of 1.38 m) and `_blocks4` (4 such blocks in a row). A name with no numbers takes the usual pile of the people who built it (`GoodLooks`). A marker at height 0 stands on the land, and a higher one on a floor. `SiteWood` and `SiteStone` are the places while people build. A model needs them only when its work covers the usual place at the front. When the game makes the model smaller, their distance to the right front corner of the walls stays the same. Each kind of tool has its own marker and never shares it: a store has five beside each other. A market has a place for bread, grain, flour, the axe, the field tools and water on its tables. `StockPlaceTests` finds a stack that is too small or goes through a thing.
- **A free strip beside the walls:** `Corner1` and `Corner2` are two opposite corners of the site. Without them, the model fills its site.
- **Banners:** `Banner1` and `Banner2` are the middles of the bars that hold a cloth of the city, 0.12 m before a wall or a pole of `Body`. The game hangs the cloth there, 1.2 m long. Only the store, the temple, the market and the training ground have them.
- `m.mirror()` also moves the markers before it.
- **Places for people:** they are all `Work1` and up. First come the people who work there, then the guests or the pupils. The marker of a person who sits is at the feet: on the floor, 0.3 m before the middle of the seat. The movement `Sit` needs it so. In a pool, the marker lies under the water. `models.test.ts` holds the number of places that the rules use.
- **Colors:** the vertex colors are sRGB numbers. In Godot, use a material with `VertexColorUseAsAlbedo` and `VertexColorIsSrgb`. The material inside the file shows no color in Godot.
- **Flicker:** two faces that look the same way need 5 mm between them, else they flicker from far away. `kit/settle.py` moves solid pieces apart for you. It never moves a single `part.face`: draw a loose one inside `with part.solid():`. `flicker.test.ts` names each place that stays.
- **A curve is one shape:** draw a thing that bends without a joint (a rim, a handle, a rope, a horn, a branch) with one `part.bar` along its path, never with a chain of `rod` or `beam`. The chain shows cracks and costs more. Keep separate pieces for real joints: stones, boards, tiles, beams.
- **Limits:** `test/unit/scripts/models.test.ts` holds the triangle limits. A tiled roof is the most expensive part. Larger tiles or `join` make it cheaper.
- **Old files:** each file holds a mark of its scripts. After a change in `kit/` or `build.py`, build all models again.

## How the game lays a road

`road-paved` is the Roman road, 4.4 m wide. `road-dirt` is a path, 2.4 m wide. Each file has `Near1` to `Near3`, `Far` and `End`. A piece goes from z = 0 to z = 4, and x = 0 is its middle. Any piece fits after any other one.

1. Make a smooth curve for the path. The turn radius is at least 5 m for the paved road and 3 m for the path.
2. Divide the length of the curve by 4 and round it: this is the number of pieces. Stretch z, so that the pieces fill the curve exactly.
3. Move each vertex `(x, y, z)` of a piece. Take the point `p` and the direction `d` of the curve at the distance `start + z * stretch`. The new place is `p + x * up.Cross(d)`, with the height `land(new place) + y`.
4. Compute flat normals again. Join the pieces of about 32 m into one mesh, for few draw calls.
5. Put `End` at each open end. At the start of the road, turn it around: use `-d`.
6. Use `Far` from far away. It bends in the same way.

Start a side road under the kerb of the main road. `lay` in `preview.py` is a working example, and the view `road` shows it.
