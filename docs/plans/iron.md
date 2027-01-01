# Iron: what part 2 must make

Issue #356. Part 1 made the rules, the data, the words, the tests and the numbers. Part 2 makes what the player sees and hears. Delete this file when part 2 is ready.

## The models

Each one needs a script in `art/buildings`, and then `bun run solids` and the row of its door in `src/Sim/Buildings/Doors.cs`. One cell is 2 m. A size may change: change the row too. The cost is what lies at the site.

| Building        | Cells (wide, deep) | Work places | Goods with a marker                                                                   | Cost at the site           | Look                                                                          | Row                 |
| --------------- | ------------------ | ----------- | ------------------------------------------------------------------------------------- | -------------------------- | ----------------------------------------------------------------------------- | ------------------- |
| `Mine`          | 6, 5               | 2           | `StockOre` (12), picks of stone and metal (2 of each)                                 | 12 logs, 4 stones          | A hole in a red slope with props of wood. It has a cut of 4 m (`Rock`).       | `DigKinds.Mine`     |
| `CharcoalMound` | 4, 4               | 1           | `StockWood` (8), `StockCharcoal` (12)                                                 | 4 logs, 4 straw            | A dome of earth over logs. Marker `Smoke`, and no flame.                      | `SmithKinds`        |
| `Smelter`       | 5, 5               | 1           | `StockOre` (8), `StockCharcoal` (8), `StockMetal` (6)                                 | 6 logs, 8 stones, 12 clay  | A tall oven of clay with bellows. `Flame` and `Smoke`, so it shines by night. | `SmithKinds`        |
| `Smithy`        | 6, 4               | 1           | `StockMetal`, `StockWood` and `StockStone` (4 of each), and 4 of each of the 11 tools | 10 logs, 10 stones, 6 clay | A roof with an anvil and a forge. `Flame` and `Smoke`.                        | `SmithKinds.Smithy` |

These buildings of today also need markers, because they keep the new goods:

- **Ore, charcoal and bars:** `Shelter`, `Store`, `Warehouse` and `Yard` of Rome, the `Store` of Egypt, and the place for loads of the `Square`.
- **The four tools of metal:** the same stores, the `Armory`, `WoodCamp` and `ChoppingPlace` (axe), the quarries and `BlockQuarry` (pick), `ClayPit` (spade), and `FieldChest`, `Farm` and `EstateFarm` (field tools).
- Rooms are full already. A good idea: one place for both kinds of a tool, because a better tool takes the place of the old one. The rule is then in `StockPlaces`.

## The goods

| Good              | Load of a person | Look                                    |
| ----------------- | ---------------- | --------------------------------------- |
| `Ore`             | 2, a basket      | Heavy rust red lumps.                   |
| `Charcoal`        | 6, a basket      | Light black sticks.                     |
| `Metal`           | 2, one hand      | A dark bar.                             |
| `MetalAxe`        | the tool hand    | The axe with a head of iron.            |
| `MetalPick`       | the tool hand    | The pick with a head of iron.           |
| `MetalSpade`      | the tool hand    | The spade with a blade of iron.         |
| `MetalFieldTools` | the tool hand    | A hoe and a sickle with blades of iron. |

Each one needs its form in the world, its picture for the buttons and, for a tool, its form in the hand (`art/people/bodies/tools.py`, `Motions.ToolOf`).

## Where the stand-ins are

- `src/Play/Civilizations/Rome.cs`, "STAND-INS": the mine is the large quarry, the mound the clay oven, the smelter the brick kiln and the smithy the bakery.
- `src/Sim/Buildings/Doors.cs` and `SolidRows.cs`: the rows of these four follow the stand-ins. `bun run solids` writes the second file.
- `src/Game/Goods/GoodLooks.cs`, "STAND-INS": the seven goods.
- `src/Game/Play/Motions.cs`: a tool of metal is the tool of stone in the hand.
- `src/Game/Land/LandTextures.cs` and `Meadow.cs`: the ground with ore has the color of clay. It must be darker, like rust.
- `src/Play/Maps/Drawing/PlantForms.cs`: the sign of the ore on a map is the sign of the stone in dark red. It can stay.

**Red until then:** tests of `test/unit/Game` in `StockPlaceTests` and `StackTests`. They name each missing marker and each wrong form. No test was changed to hide it.

## The rest

- **Movement and sound:** the mound and the smelter use `Deed.Shape`, and the smithy `Deed.Carve`. A smith with a hammer wants a deed of its own, such as `Forge`. Then `WorkSounds` needs the hammer and the bellows. A new deed needs no step in the saves.
- **Smoke and fire:** the mound and the smelter have no `LogTicks`, because logs and charcoal are their materials. So `Hearth` never lights them. The view must show the fire while somebody works there.
- **The robot game:** `test/play/iron.txt`. A woodcutter gets the first iron axe, and the panel says "40% faster". The command of `test/play/bricks.txt` that teaches a piece can teach `Smelting`.
- **The pictures:** the red hills, the smoke of the mound, the fire of the smelter by night, the smith at work.
- **The preview:** add the four to `STREET` in `art/buildings/preview.py`, and to `Demo.cs`.

## The numbers that must stay

A town with iron is as large as a town without it after 6 years: 3055 people against 3026 on 36 lands. So keep the costs, the work and the sizes of the four buildings. After a change of one of them, run `bun run measure-rules --seeds=36 --years=6 --good=1`.
