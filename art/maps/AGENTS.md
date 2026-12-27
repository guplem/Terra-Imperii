# The maps of the real Earth

`bun run maps [name]` turns each recipe into `src/Sim/Terrain/Maps/<name>.map`. The game holds the file, so the player downloads nothing. It also turns each file of `regions/` into `src/Play/Maps/Regions/<name>.region`, for the small map that shows where a place is. Then the game draws the pictures of all maps into `src/Play/Maps/Pictures`, for the page of a new game. Run `bun run maps --pictures` after each change in `src/Play/Maps/Drawing`: it only draws, and it needs no Python. A new place needs a recipe with its `region`, and three texts in `src/Play/Words`: its name (`place.<name>`), a short line that says where it is and why it is famous (`place.<name>.famous`), and one sentence for the tip (`place.<name>.help`). The line must be true, and it does not repeat the facts of the page. It also needs a row with the colors of its ground in `src/Play/Maps/LandCharacter.cs`, else it looks like the middle of Italy. On another tile of ETOPO, it also needs the hash of that tile.

- **The large sources are never in git.** The script keeps them in `~/.terra-imperii/sources` and checks the hash of each one. A new tile of ETOPO needs its hash in `sources.py`.
- **The same recipe gives the same bytes on each computer.** Use only plus, minus, times, divide and the square root. A sine, a power or packed data can differ. Do not pack the file: it is small.
- **The file has whole numbers only,** because the rules use nothing else. `RealMap.cs` reads it, and `build.py` writes it. Change both together, and raise the number of the format in both.
- **Look at the result:** `bun run capture <file.png> --map=<name> --view=768,768,900,0,80`. The coast, the river and the large hills must be easy to recognize.

## A recipe

All places are `[longitude, latitude]`. All lengths and heights of the game are metres.

| Key                              | Meaning                                                                                                                                                          |
| -------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `west`, `east`, `south`, `north` | The rectangle in degrees. North is up. For a square, `east - west` is `(north - south) / cos(latitude)`.                                                         |
| `region`                         | A file of `regions/`, such as `mediterranean`: the small map in the corner. The rectangle must lie inside it, and the middle of the rectangle gets the mark.     |
| `cells`                          | The cells of 2 m on each side. It must divide by 4.                                                                                                              |
| `seed`                           | The small shapes, the forest and the first people come from it.                                                                                                  |
| `city`                           | The first village looks for flat ground near here, 40 to 120 m from the river.                                                                                   |
| `famous`                         | The famous quarries or mines: a `name`, a `material` (a row of `MaterialKinds.cs`) and a place on land, away from the river. The other zones come by themselves. |
| `lens`                           | Optional. It makes the ground around a place larger, `magnify` times in its middle, up to `radius`.                                                              |
| `stretch`                        | Pairs of the real height and the height in the game. Between two pairs, it goes in a straight line.                                                              |
| `river`                          | The course from the source, or from outside the map, into the sea. Between two places it takes the low ground.                                                   |
| `dry`, `wet`                     | Optional. Each `ring` of places makes the ground inside it land or sea. People have drained lakes and marshes.                                                   |
| `hills`                          | Hills that ETOPO is too coarse to show, or a landmark that must stand out. It is added to the ground.                                                            |

- **A map has one river, and it must end in the sea.** The game has no lakes yet.
- **Trees need 2 m of height in the game.** On a low coast, let the stretch begin above 2 m, or the first village has no wood.
- **Play the new village for two years with no player** and compare it with a land from a number. `RealPlaceTests` plays each map with some buildings.
- **Keep the ground flat around the city.** Real hills are steep after the stretch, and a field needs a slope below about 20%.
- **Leave a corner with open sea,** when the coast allows it. The small map lies there, over the border: about a third of the width and a tenth of the height of the land. `bun run maps` finds the corner and writes it into `src/Play/Maps/Regions/corners.txt`. `RegionTests` checks that the small map hides no river, stone, place of a city, ship or rose.
- **A place in another part of the world needs a new region:** a file in `regions/` with its `west`, `east`, `south` and `north`, and the sentence `region.<name>` in `src/Play/Words`. Take a part of the Earth that everybody knows by its form, about twice as wide as it is high. The mark is large, so give the region at least ten times the width of the place. The coasts come from Natural Earth and cover the whole Earth, but a region cannot cross 180 degrees. A true strait is thinner than the pen, so give each famous one a row in `straits`: the line in its middle (`at`), its new width (`open`), and how far around it the coasts move (`reach`), all in degrees.
