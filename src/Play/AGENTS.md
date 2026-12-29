# What the player does and reads

- **No Godot here.** This is why a test can prove a panel, a selection or a text with no screen. Put the thinking of a panel here, and only its drawing in `src/Game`.
- **All texts of the player are in `Words/`, and never in the code.** The shared ones are in `en.json` and `es.json`. The words of each people are in a file of its own, such as `en/egypt.json` and `es/egypt.json`: its name, and each word that is different in its cities, such as `building.Hut@Egypt`. Both languages need the same keys, and `WordTests` compares them. A key begins with its topic, such as `notice.Birth`.
- **How the game speaks:** short, plain and kind, as a person who helps. Spanish says "tú". Say what happens, why, and what the player can do: "25 people have no home. Build a hut". No numbers with no meaning, no words of programmers, no jokes about the suffering of people.
- **The player leads an imperium, and seldom reads "city".** "Imperium" ("imperio") is only for a sentence that needs a name for the whole. Else speak of "your people", of "you" or of the neighbor, or leave the word out: "There is enough wood". "City" is the third stage or a real place, and `ImperiumWordTests` has the list of these texts.
- **A name of a thing is the same everywhere:** in the menu, the panel and the notice.
- **A refusal always has its reason** (`refusal.*`), and a command that is not possible says why.
- **A key of the keyboard** follows Age of Empires 4, and its button shows it. `Keys/KeyActions.cs` has them all. The first keys of a selected thing come from `Selections/Commands.cs`, and those of the building menu from the cells of `Build/BuildMenu.cs`. All buildings of a cell share one key. A new action needs the moments when it works, and a test finds two that collide.
- **Never write a key in a text or in the code.** The player can change it. A text names the action, such as `[Build]`, and the code asks `Texts.KeyOf` or `Keyboard` (in `src/Game/Shell`).
