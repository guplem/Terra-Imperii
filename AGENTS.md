# Terra Imperii

A calm city builder with the controls of a strategy game, set in the world before guns, from 2000 BC to AD 1500. `docs/product.md` says what the game must be and who decided each point. Read it before any decision about the game.

**Look for the wish behind the words.** The person has limited time and describes a change in few words. Find out why they want it, and where else it is true. Make what they hoped for, not only what they said.

Use the `make-change` skill for every change. `bun run next-issue` gives you the next free issue. The `work-through-issues` skill does one after another. It takes a request to a published release with no human approval.

## Map

| Path                   | Content                                                                                |
| ---------------------- | -------------------------------------------------------------------------------------- |
| `src/Sim/`             | The rules of the game, in plain C#. No Godot. One folder for each feature.             |
| `src/Game/`            | The Godot project: it draws, plays sound and reads input. One folder for each feature. |
| `src/Play/`            | What the player does and reads, with no Godot: time, selection, orders and texts.      |
| `src/Net/`             | How several computers play in one city: messages, host, guest and search. No Godot.    |
| `src/Updates/`         | The check, download and install of a new version. The game and the launcher use it.    |
| `src/Launcher/`        | The small program that starts the newest installed version.                            |
| `art/buildings/`       | The scripts that make the models, for Blender.                                         |
| `art/music/`           | The synthesizer, the scores and the recipes of all music and sounds, in Python.        |
| `art/maps/`            | The script and the recipes of the maps from the real Earth, in Python.                 |
| `art/people/`          | The Blender scripts of the people, their tools and their animations.                   |
| `art/animals/`         | The Blender scripts of the animals with four legs and their movements.                 |
| `art/installer/`       | The pixel pictures that move in the terminal during the install.                       |
| `scripts/`             | The build tools and the checks, for Bun.                                               |
| `install/`             | The install scripts of the player.                                                     |
| `site/`                | The web page of the game, in plain HTML. It is the showcase of the large features.     |
| `test/unit/`           | The tests. The folders follow `src` and `scripts`.                                     |
| `test/play/`           | The games that a robot plays with real mouse and key events.                           |
| `test/measure/`        | A city with many people, and the program that measures the rules in it.                |
| `test/rivals/`         | Whole games that the computer plays against itself, and the strength of each version.  |
| `docs/architecture.md` | How the parts of `src` work together, and each place of a new good or building.        |
| `docs/look.md`         | The style, with pictures to compare. Read it before a change that a player sees.       |
| `docs/interface.md`    | The language of the panels: ten parts, and no others. Read it before a panel.          |
| `docs/civilizations/`  | Facts and sources for thirteen civilizations. Read one before you make a thing for it. |
| `docs/setup.md`        | How to prepare a computer or a cloud machine.                                          |

Each folder with its own rules has an `AGENTS.md`, and a `CLAUDE.md` with only the line `@AGENTS.md`. Read only the one of the folder that you change.

## Commands

- `bun run setup`: installs the exact versions of .NET, Godot and Blender. Add names to install only some.
- `bun run check`: every check and test. `bun run check fast` leaves out the tests.
- `bun run play`: opens the game. `bun run capture <file.png> [options]`: saves a picture of it. `docs/pictures.md` lists the options and the trips of `motion`.
- `bun run showcase [name]`: makes the pictures and videos of the web page and the README again, from `scripts/lib/showcase-list.ts`. Open `captures/showcase/sheet.jpg` and look at each one. Then `bun run showcase --publish` opens a pull request.
- `bun run site-media`: downloads the videos of the page. They are in the release `web-media`, not in git. `--upload` adds the new ones.
- `bun run benchmark` takes the fixed camera trip and prints its speed as JSON. `--measure=8 --view=x,z,zoom,turn,tilt` measures one view instead. `--movie=trip.mp4` saves the trip as a video instead. No merge needs it.
- `bun run measure-rules [people] [--runs=5]`: the time and the new memory of each system of the rules, with 100, 300 and 1,000 people. It needs only .NET. No merge needs it.
- `bun run measure-rules --seeds=20 [--years=5] [--all] [--wood=0]`: plays 20 cities with a good and a careless player. With `--wood=0` the player wants less wood, and with 2 more. With `--materials=2` the stone is scarce. The table says who died, how much wood lay around and how long. It takes some minutes.
- `bun run measure-rules --costs=20`: compares the promised work of each building with the true work, in 20 cities. It takes two minutes.
- `bun run rivals`: the computer leads every city on 50 lands for five years, and one table says how they live. `scripts/rivals.ts` lists its other forms. `check` runs the short one. The skill `improve-rivals` uses it.
- `bun run play-test [name]`: a robot plays each game of `test/play/` with real mouse and key events. It needs a screen, so `check` leaves it out. Run it after a change of the controls or the panels.
- `bun run motion [trip]`: travels with the camera and finds things that flicker or jump.
- `bun run models [name]`: builds the models from `art/`.
- `bun run music [name]`: builds all music and sounds, or one, from `art/music/`.
- `bun run maps [name]`: builds the maps of the real Earth, or one, from `art/maps/`. It downloads 200 MB the first time.
- `bun run icon`: draws the mark of the game from `scripts/lib/mark`, and writes each icon of the programs, the web page and the README.
- `bun run installer-art`: writes `art/installer/frieze.txt` into both install scripts. Never change the copy in a script.
- `bun run people`: makes the people, their tools and their animations again.
- `bun run build`, then `bun run smoke-install`: export, install, update and start.

Use `bun run dotnet`, `bun run godot` and `bun run blender`.

## Rules

- **Push each step.** Commit and push the failing test, then the code that passes it, on your own branch. Somebody must be able to delete your copy at any moment and lose almost nothing.
- **Test first.** Write a test that fails, then the code that passes it. Test behavior, and keep each test fast. Do not test the same thing twice. `check` needs 85% of the lines in tests.
- **Keep files small.** `check` refuses a code file with more than 400 lines. Split it by concern.
- **Put a rule of play in `src/Sim`,** never in `src/Game`. Then a test can prove it with no screen.
- **Everything that we make has its source here:** the scripts of the models, the scores of the music and the synthesizer. Commit the source and the result together.
- **Never open a window in front of the person.** `capture`, `motion`, `play-test` and `bun run godot` hide theirs, so never run `play` and never set `TERRA_SHOW`. Start an installed game as `<tools>/out-of-sight/OutOfSight.exe <install>/versions/<version>/TerraImperiiGame.exe`, not by its launcher: the game ends with the launcher.
- **Look at each visual change.** Take a capture and open it. A passed test does not show if a scene looks good. Then run `bun run motion`, because a flicker or a jump shows only in motion.
- **Keep the web page in `site/` true.** A large feature, or a change of something that the page shows, updates it in the same PR.
- **Name the origin of each decision** in the issue: the person or an agent.
- **Free material only:** CC0, or a license that allows a paid game. Add the credit to `docs/credits.md`.

## Writing style

Write short sentences with simple words. Use the active voice. Give one instruction in each sentence. Explain a term at its first use. Do not use em dashes. Comments say why, not what.
