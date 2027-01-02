# Terra Imperii

A calm city builder with the controls of a strategy game, set in the world before guns, from 2000 BC to AD 1500. This file says why the game exists and how to judge your work. `docs/product.md` has each decision, and who made it. Read the parts that your change touches.

There are three procedures: the skill `make-change` for every change, the skill `create-issue`, and the skill `play-feedback` for what the person says after playing. They are in `.agents/skills`. When your tool does not show them, read the file there. A change goes from the request to a published release with no human approval.

## Why this game exists

One person makes the game of their dreams, with agents that do the work. No game on the market joins the things that they love: people whose lives you know (The Sims), the control of a strategy game (Age of Empires 4), goods that you see travel (Transport Fever), work that depends on water and ways (Timberborn), and the beauty of a Roman city (Anno, Imperium Civitas). It must feel like the work of a professional studio, and it must be fun in every way of playing.

**The player should think:** "this is my town, I know these people, and it became beautiful because of me."

**The person describes a change in few words, and has no time to list everything.** Find out why they want it, and where else it is true. Make what they hoped for, not only what they said. A solution that they name is an idea: when you know a better way to the same wish, take it, and say so in the PR. A decision with [P] in `docs/product.md` stays.

**The person plays an installed version, which can be old.** When they report a fault, first look if `main` still has it.

## How the person judges

**Must. A change that breaks one of these does not merge:**

- **Calm.** No hurry, no punishment, no surprise that destroys the work of an hour. War is a tool and never the goal. A careless player has problems, and always a way out.
- **Everything makes physical sense.** Each thing comes from somewhere, somebody carries it, and it lies somewhere. Nothing appears, jumps, floats, flickers or goes through another thing. People walk around walls and use doors.
- **Each citizen is somebody.** What a person does has a reason, and the player can see it.
- **The words on the screen are true,** each time. A game that says something false is worse than one that says nothing.
- **Fair.** The computer cities have the rules of the player, and know only what they saw.
- **Fluid.** At least 30 pictures each second at 2560x1600 on Intel Arc graphics, and never under 15. A panel opens at once, and heavy work never stops the picture.
- **One design.** A new good, building or people is a row of data in the systems that exist. Few systems, no special case.
- **Never publish a secret,** and never lose the work of another agent.

**Should. Do it unless you have a good reason, and name the reason in the PR:**

- **Easy to understand.** Little text, the most important thing first, and the same sign for the same thing in each place. A player who understands one panel understands the next one. Before each click, the player can know what will happen.
- **Start humble, grow slowly.** A town begins with mud, straw and hands. Better tools and houses are earned by work, not by a gate. The one exception is the stages of the city: the number of people opens them. Knowledge still opens single buildings.
- **Everything is possible by hand** that the game does by itself. A player who changes no number still has a good city.
- **Shapes look made by hand:** soft curves, no round thing from a few straight pieces, no village in a perfect grid.
- **Leave the place a little more beautiful** than you found it, at the same speed.
- **Joy in small things:** a gesture, a sound, a light in a window, a dog at the door.

**Nice to have. Only when it costs little:** more variety of small things, rare events, more peoples than Rome before Rome is finished, a larger world.

**The person does not want:** guns, a rush to win, timers, long lists of notices, many equal circles of light, fast movements that each have their own beat (they make the person dizzy), pictures that copy another game, systems that only an expert understands, and work on things that no player notices.

**When two wishes meet,** the order is: calm, clear, true, beautiful, deep. The rules of play come before polish, and polish before more content. Rome comes before the other peoples, and one deep town before many places. When the brief has no answer, ask how the games above solve it, and choose the calm way.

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
| `art/studio/`          | The logo of the studio, its melody and the script that prepares both, in Python.       |
| `art/installer/`       | The pixel pictures that move in the terminal during the install.                       |
| `scripts/`             | The build tools and the checks, for Bun.                                               |
| `install/`             | The install scripts of the player.                                                     |
| `site/`                | The web page of the game, in plain HTML. Its guide says what belongs there.            |
| `test/unit/`           | The tests. The folders follow `src` and `scripts`.                                     |
| `test/play/`           | The games that a robot plays with real mouse and key events.                           |
| `test/measure/`        | A city with many people, and the program that measures the rules in it.                |
| `test/rivals/`         | Whole games that the computer plays against itself, and the strength of each version.  |
| `docs/architecture.md` | How the parts of `src` work together, and each place of a new good or building.        |
| `docs/look.md`         | The style, with pictures to compare. Read it before a change that a player sees.       |
| `docs/interface.md`    | The language of the panels: eleven parts, and no others. Read it before a panel.       |
| `docs/civilizations/`  | Facts and sources for thirteen civilizations. Read one before you make a thing for it. |
| `docs/speed.md`        | How to make the game faster, with measurements.                                        |
| `docs/setup.md`        | How to prepare a computer or a cloud machine.                                          |

Each folder with its own rules has an `AGENTS.md`, and a `CLAUDE.md` with only the line `@AGENTS.md`. Read those of the folders that you change, and of the folders above them.

## Commands

- `bun run setup`: installs the exact versions of .NET, Godot and Blender. Add names to install only some.
- `bun run check mine`: the checks that your change breaks most easily. Use this one. `bun run check` runs every check and test in seven minutes or more, and GitHub does it before each merge. `bun run check fast` leaves out the tests. `bun run check rules` runs one part. `scripts/lib/check-plan.ts` lists the parts and what each check watches.
- `bun run play`: opens the game. `bun run capture <file.png> [options]`: saves a picture of it. `docs/pictures.md` lists the options and the trips of `motion`.
- `bun run showcase [name]`: makes the pictures and videos of the web page and the README again, from `scripts/lib/showcase-list.ts`. Open `captures/showcase/sheet.jpg` and look at each one. Then `bun run showcase --publish` uploads the videos and opens a pull request.
- `bun run site-media`: downloads the videos of the page. They are in the release `web-media`, not in git. `--upload` adds the new ones.
- `bun run benchmark` takes the fixed camera trip and prints its speed as JSON. `--measure=8 --view=x,z,zoom,turn,tilt` measures one view instead. `--movie=trip.mp4` saves the trip as a video instead. No merge needs it.
- `bun run next-issue --list`: the open issues, and which ones are free.
- `bun run measure-rules --player=none`: says in one or two minutes if the first people live well when nobody gives an order. Run it after a change of needs, food, wood or work. `docs/speed.md` lists its other forms. `bun run rivals` plays cities that the computer leads: see `test/rivals/AGENTS.md`.
- `bun run play-test [name]`: a robot plays each game of `test/play/` with real mouse and key events. It needs a screen, so `check` leaves it out. Run it after a change of the controls or the panels.
- `bun run motion [trip]`: travels with the camera and finds things that flicker or jump.
- `bun run models [name]`: builds the models from `art/`.
- `bun run solids`: writes the solid parts of the building models for the rules. Run it after a change of a building model.
- `bun run music [name]`: builds all music and sounds, or one, from `art/music/`.
- `bun run studio`: makes the opening of Triunity Studios again, from `art/studio/`.
- `bun run maps [name]`: builds the maps of the real Earth, or one, from `art/maps/`. It downloads 200 MB the first time.
- `bun run icon`: draws the mark of the game from `scripts/lib/mark`, and writes each icon of the programs, the web page and the README.
- `bun run installer-art`: writes `art/installer/frieze.txt` into both install scripts. Never change the copy in a script.
- `bun run people` and `bun run animals`: make the people, their tools, the animals and all their movements again.
- `bun run build`, then `bun run smoke-install`: export, install, update and start.

Use `bun run dotnet`, `bun run godot` and `bun run blender`.

## Rules

- **Push each step.** Commit and push the failing test, then the code that passes it, on your own branch. Somebody must be able to delete your copy at any moment and lose almost nothing.
- **Test first.** Write a test that fails, then the code that passes it. Test behavior, and keep each test fast. Do not test the same thing twice. When a test of `Sim` or `Play` takes more than ten seconds, write `[Fact, Trait("Time", "Long")]`: it then runs on another machine and counts no lines. `check` needs 85% of the lines in tests.
- **Keep files small.** `check` refuses a code file with more than 400 lines. Split it by concern.
- **Put a rule of play in `src/Sim`,** never in `src/Game`. Then a test can prove it with no screen.
- **Everything that we make has its source here:** the scripts of the models, the scores of the music and the synthesizer. Commit the source and the result together.
- **Never open a window in front of the person.** `capture`, `motion`, `play-test` and `bun run godot` hide theirs, so never run `play` and never set `TERRA_SHOW`. On a Mac nothing hides them: read "macOS" in `docs/setup.md`. Start an installed game as `<tools>/out-of-sight/OutOfSight.exe <install>/versions/<version>/TerraImperiiGame.exe`, not by its launcher: the game ends with the launcher.
- **Look at each visual change.** Take a capture and open it. A passed test does not show if a scene looks good. Then run `bun run motion`, because a flicker or a jump shows only in motion.
- **Name the origin of each decision** in the issue: the person or an agent.
- **Never work on an issue with the label `waiting-for-human-check`,** and never take this label away by yourself. Only the person decides it, on GitHub or with clear words in the chat.
- **Free material only:** CC0, or a license that allows a paid game. Add the credit to `docs/credits.md`.

## Writing style

Write short sentences with simple words. Use the active voice. Give one instruction in each sentence. Explain a term at its first use. Do not use em dashes. Comments say why, not what.
