# The maps of the real Earth

`bun run maps [name]` turns each recipe into `src/Sim/Terrain/Maps/<name>.map`. The game holds the file, so the player downloads nothing. Then the game draws the pictures of all maps into `src/Play/Maps/Pictures`, for the page of a new game. Run `bun run maps --pictures` after each change in `src/Play/Maps/Drawing`: it only draws, and it needs no Python. A new place needs a recipe, and its name and one sentence in `src/Play/Words` (`place.<name>`, `place.<name>.help`). It also needs a row with the colors of its ground in `src/Play/Maps/LandCharacter.cs`, and one with the colors of its water in `src/Play/Maps/WaterLook.cs`. Else it looks like the middle of Italy. On another tile of ETOPO, it also needs the hash of that tile.

- **The large sources are never in git.** The script keeps them in `~/.terra-imperii/sources` and checks the hash of each one. A new tile of ETOPO needs its hash in `sources.py`.
- **The same recipe gives the same bytes on each computer.** Use only plus, minus, times, divide and the square root. A sine, a power or packed data can differ. Do not pack the file: it is small.
- **The file has whole numbers only,** because the rules use nothing else. `RealMap.cs` reads it, and `build.py` writes it. Change both together, and raise the number of the format in both.
- **Look at the result:** `bun run capture <file.png> --map=<name> --view=768,768,900,0,80`. The coast, the rivers and the large hills must be easy to recognize.

## A recipe

All places are `[longitude, latitude]`. All lengths and heights of the game are metres.

| Key                              | Meaning                                                                                                                                                                                                                                |
| -------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `west`, `east`, `south`, `north` | The rectangle in degrees. North is up. For a square, `east - west` is `(north - south) / cos(latitude)`.                                                                                                                               |
| `cells`                          | The cells of 2 m on each side. It must divide by 4.                                                                                                                                                                                    |
| `seed`                           | The small shapes, the forest and the first people come from it.                                                                                                                                                                        |
| `city`                           | The first village looks for flat ground near here, 40 to 120 m from a river.                                                                                                                                                           |
| `famous`                         | The famous quarries or mines: a `name`, a `material` (a row of `MaterialKinds.cs`) and a place on land, away from each river. The other zones come by themselves.                                                                      |
| `lens`                           | Optional. It makes the ground around a place larger, `magnify` times in its middle, up to `radius`.                                                                                                                                    |
| `stretch`                        | Pairs of the real height and the height in the game. Between two pairs, it goes in a straight line.                                                                                                                                    |
| `rivers`                         | Each one has a `name` and a `course` from the source, or from outside the map, into the sea. Between two places it takes the low ground. `fords` is optional: the number of places where people cross on foot. It is 2 with no number. |
| `dry`, `wet`                     | Optional. Each `ring` of places makes the ground inside it land or sea. People have drained lakes and marshes.                                                                                                                         |
| `hills`                          | Hills that ETOPO is too coarse to show, or a landmark that must stand out. It is added to the ground.                                                                                                                                  |

- **Each river must end in the sea.** It cannot end in another river, and the game has no lakes yet.
- **Between two rivers, give each one more fords.** With two fords on each river of Barcelona, messengers of the neighbors died on the long way around. With four or five, almost nobody did.
- **Look where the neighbors begin.** A city needs fresh water between 24 and 220 m away, so a coast with no river near it stays empty. A player can take any of the places, so each one must feed a city.
- **Trees need 2 m of height in the game.** On a low coast, let the stretch begin above 2 m, or the first village has no wood.
- **Play the new village for two years with no player** and compare it with a land from a number. `RealPlaceTests` plays each map with some buildings.
- **Keep the ground flat around the city.** Real hills are steep after the stretch, and a field needs a slope below about 20%.
