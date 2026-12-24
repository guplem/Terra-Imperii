# The panels

Read `docs/look.md` first. The thinking and the texts of a panel are in `src/Play`.

- **Never choose a color, a font or a box here.** Take them from `Style.cs`.
- **The look is a museum** (`docs/product.md`): one calm sheet, one fine line, much room, and choices without boxes. Never put a frame in a frame. Separate two parts with room, or with one `PartLine`.
- **`MarblePlate` is the ground of each panel.** `MenuLayer.Page` (in `Saves`) makes a page of a menu, with its title and one `Ornament`. Its last part is `Footer`, with the way back. Only a page has the fine line inside. `ScrollPart` holds a part that can be longer than its room.
- **A button has a `ButtonKind`:** `Main` for the one most probable choice of a page, `Plain` for one of a few, `Quiet` for words such as "Back", `Row` for one line of a list. `ButtonGround` draws all its states. A button that is not possible says why in `Why`. The ring of the keyboard shows only after a key: give `GrabFocus` the value `!MenuLayer.IsByKey`.
- **`Style.Sentence` is for a text of two lines or more.** It balances the lines, so no word stands alone.
- **Open and close a plate with `IsOpen`,** not with `Visible`. It fades for a moment, and a plate that closes takes no click. Ask `IsOpen` too. A menu has the same property. `Fade` does it for other parts.
- **Words over the world** (a message, the pause, the keys of a led body) stand on a `WordStrip`. An outline alone is hard to read over grass. `GoTo` glides out of the way of a panel, and `WordPlace` in `src/Play/Panels` finds the place.
- **Letters:** use the names of the sizes in `Style`, never a number. The title font has thin lines, so it stays at `Name` or larger. Texts use `Ink`, and less important ones `SoftInk`. Both fonts are files in `Fonts`, and a test finds a letter that they lack. Green, amber and red come from `Style.Of(level)` for a text or a sign, and from `Style.BarOf(level)` for a bar. Use them only for a state, and always with a sign or a form.
- **Quiet first.** Show what the player needs now. Details go in a tip, which appears under the mouse. A panel never hides the middle of the screen during play.
- **Buttons in play are quiet.** Only the active one has a strong color. Buttons that belong together share one ground: `SlotStrip`, or the plate itself, with `IsBare`.
- **The top bar has one line.** Its letters, signs and pictures have the same height in each plate. A thin mark hangs below that line and moves nothing.
- **Each button** has a picture, its key and a tip, and it says why it is not possible.
- **Let the mouse through** where a panel is empty (`Style.Quiet`). Else the player cannot click the world behind it.
- **Large letters leave little room:** 1066x600 units, in Spanish too. `--letters=VeryLarge` at 1600x900 shows it. The top bar and the buttons of a selection then use two rows.
- **Look at it** at 1280x720 and at a large size, in both languages, because Spanish is longer. For a menu or a selection, write a robot game with `shot name.png` (`Play/Robot.cs` lists the steps), and open the picture.
- **Nothing here may write a file of the player** in a capture or a robot game. Ask `Session.IsForPlayer`.
