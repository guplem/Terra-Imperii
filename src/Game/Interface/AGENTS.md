# The panels

Read `docs/look.md` and `docs/interface.md` first. The thinking and the texts of a panel are in `src/Play`.

- **Each new panel uses the ten parts of `docs/interface.md`, and no others:** `StateLine`, `Meter`, `Tile`, `Steps`, `CommandRow` and the rest. Never draw a new form for an amount, a choice or a link.
- **Never choose a color, a font or a box here.** Take them from `Style.cs`.
- **The look is a museum** (`docs/product.md`): one calm sheet, one fine line, much room, and choices without boxes. Never put a frame in a frame. Separate two parts with room, or with one `PartLine`.
- **`MarblePlate` is the ground of each panel.** `MenuLayer.Page` (in `Saves`) makes a page of a menu, with its title and one `Ornament`. Its last part is `Footer`, with the way back. Only a page has the fine line inside. `ScrollPart` holds a part that can be longer than its room.
- **A button has a `ButtonKind`:** `Main` for the one most probable choice of a page, `Plain` for one of a few, `Quiet` for words such as "Back", `Row` for one line of a list. `ButtonGround` draws all its states. A button that is not possible says why in `Why`. The ring of the keyboard shows only after a key: give `GrabFocus` the value `!MenuLayer.IsByKey`.
- **`Style.Sentence` is for a text of two lines or more.** It balances the lines, so no word stands alone.
- **Open and close a plate with `IsOpen`,** not with `Visible`. It fades for a moment, and a plate that closes takes no click. Ask `IsOpen` too. A menu has the same property. `Fade` does it for other parts.
- **Words over the world** (a message, the pause, the keys of a led body) stand on a `WordStrip`. An outline alone is hard to read over grass. `GoTo` glides out of the way of a panel, and `WordPlace` in `src/Play/Panels` finds the place.
- **Letters:** use the names of the sizes in `Style`, never a number. The title font has thin lines, so it stays at `Name` or larger. Texts use `Ink`, and less important ones `SoftInk`. Both fonts are files in `Fonts`, and a test finds a letter that they lack. Green, amber and red come from `Style.Of(level)` for a text or a sign, and from `Style.BarOf(level)` for a bar. Use them only for a state, and always with a sign or a form.
- **A panel of a selection** comes from `Card` in `PanelCard.cs`: the head, the now line, the parts, and what the arrow opens. `BuildingNow` in `src/Play/Panels` gives the now line of a building. A new `state.<name>` gets its few words in `brief.<name>`, or none when all goes well.
- **A page over the city** (a neighbor, a deal, the knowledge, the life of the city, the chest) comes from `PageFrame`: `Head`, `Tell` for the now line, and `Rest` for what the arrow opens. `PageNow` in `src/Play/Panels` is its now line.
- **A new notice** gets at most five words, `short.<kind>`, for its line (`RuleNotices`). News that asks nothing of the player has none: `NoticeBoard` makes a small sign of it.
- **Quiet first.** Show what the player needs now. Details go in a tip, which appears under the mouse. A panel never hides the middle of the screen during play.
- **Buttons in play are quiet.** Only the active one has a strong color. Buttons that belong together share one ground: `SlotStrip`, or the plate itself, with `IsBare`.
- **The top bar has one line.** Its letters, signs and pictures have the same height in each plate. A thin mark hangs below that line and moves nothing. A number there is a `Figure`: it keeps its room, so nothing beside it jumps.
- **The top bar shows groups and never each good** (`GoodsPlate`). `BarGroups` in `src/Play/Goods` gives each good its group, and `GoodsSheet` says what is short. The mouse opens the `GroupList`, and a click there pins a good. A good that is short takes the place of the picture of its group. So a new good changes nothing here.
- **Goods are signs with numbers, never a sentence.** `GoodLines` in `src/Play/Goods` makes the lines of a price, a recipe, a stock or a trade, and `GoodTable` draws them. In a price, a missing good shows what the city has, such as "2/8", and a warning sign. On a site, the meter "2/8" is what lies there, and the now line has what the city lacks. A good that is hard to know at 24 pixels has its own form in `GoodSigns`. `Tip.Goods` puts lines in a tip. The sentence stays as the name of the line for a screen reader.
- **The work of a building ends its price,** with a hammer and a time: "1 hour" (`GoodLine.Work`). `GoodLines.Offer` is the line of the build menu: the price, an arrow and the product. The coins of the work stand behind it, with a coin (`GoodLine.Coins`).
- **Coins are a `CoinRow`:** the coin, what is there, and what came and went yesterday. `CoinWords` in `src/Play/Money` has all numbers and words of the money. Each of them is empty in a city that does not pay, so ask it and not the rules.
- **An order of a place** is only its meter (`AskTable`), and a click opens its choices below all orders. The plus for a new one stands beside the workers.
- **At the pointer,** the player reads a name, one line that says if it is good here, and counts. The worst thing wins the line. The keys show only in the first uses, with `Lesson.Take`.
- **The top bar has numbers and no words.** The food has whole days, or hours below one day, and its tip has the exact number. A lack is a "!" on the corner of its sign (`BarSign`, `GroupSign`), and the tip says why.
- **A new building** needs one short sentence for the menu, `about.<building>`, of at most seven words.
- **Each button** has a picture, its key and a tip, and it says why it is not possible. A command of the selection also has a verb, `verb.<command>` in the texts. `CommandLine` in `src/Play/Selections` gives its place, so a new command gets a row there.
- **Let the mouse through** where a panel is empty (`Style.Quiet`). Else the player cannot click the world behind it.
- **Large letters leave little room:** 1066x600 units, in Spanish too. `--letters=VeryLarge` at 1600x900 shows it. The top bar then uses two rows.
- **Look at it** at 1280x720 and at a large size, in both languages, because Spanish is longer. For a menu or a selection, write a robot game with `shot name.png` (`Play/Robot.cs` lists the steps), and open the picture.
- **Nothing here may write a file of the player** in a capture or a robot game. Ask `Session.IsForPlayer`.
