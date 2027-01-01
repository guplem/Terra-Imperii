# Improve the computer players

A rival must be interesting to live beside, not only strong. It uses the orders of a player, gets no goods as a gift, and knows nothing secret. A stronger version never means "attacks more".

## Prepare

`bun run setup dotnet godot`. The games need only .NET, and the pictures of step 6 also need Godot. On a cloud machine, read "Cloud machine" in `docs/setup.md`.

## The parts

- **A version of the intelligence is a row** in `src/Sim/Cities/Mayor.cs`, such as `mayor-3`. The last four rows are the skills that a player can choose, from easy to very hard. `Mayors.Now` is the normal one.
- **How a city plans** is in `src/Sim/Cities/Planning`. `PlanTable` has the points of each wish. `Plans` has the numbers of the skill. `Prospect` says what the city fears, `CityPlanner` chooses the order, and `Places`, `StrawGround` and `Paving` find the place. `CityPlannerBetter` makes the old town better, and `Treasurer` leads the money. `mayor-3` and `mayor-4` are older and have their own code in `MayorSystem.cs`.
- **The skills must stay apart.** After a change, `bun run rivals skills --lands=100 --from=<number>` must give each skill at least 70 wins of 100 against the one below. When you make one better, move the others too.
- **`bun run rivals robot <version>`** puts the mayor and a robot that plays like a person in the same place. "Very hard" must grow at least as well.
- **A land** is a map from a number. A city has place 1 (the one of the player) or place 2 (the one of the neighbor). Only place 2 sends messengers today.
- **A year of `rivals` is a round of four days,** one hour at normal speed. It does not follow the seasons.
- **`bun run rivals`** plays the games. All its commands stand at the top of `scripts/rivals.ts`. 50 lands of five years take about 3 minutes on 4 cores, and two versions against each other take about 6.
- **A new game begins with fog,** and the games of the tool do not. Before the PR, play also with `--vision=fog`, and on the dry real places with `--place=athens`.
- **`bun run rivals places`** puts one neighbor alone on each place of each real map, with fog. It says if the city lives there, and when it finds the player. Run it for a new map, and after a change of `NeighborSite`.
- **The points** of a city are its people on an average day, a fifth of its mean mood and its knowledge, minus 3 for each early death (`Story.Points` in `test/rivals`). Do not change them in the same PR as a version.
- **A rival stays a small town** of about 70 people, or nearly 90 when its huts are houses, because `docs/product.md` says so. More people bring no points. Do not raise `MostBeds` without a decision about the game.
- **The table of the towns** stands below the first table. It says for some years what the towns are made of: their homes, their other buildings, their coins and their pay. The points do not see it: a town of huts can win.

## One round

1. **Watch first.** Run `bun run rivals`. Its last lines name three lands with bad cities and one from the middle, with the command to watch each. Run these commands. Read the days before the trouble. Write one sentence for each: _why_ this city did badly. Do not begin with the numbers of the table.
2. **Choose one cause** that you saw more than once, and one change that would stop it. Write down what you expect.
3. **Add a new row** in `Mayors.All`, just before the four skills, such as `new("mayor-5-hard") { ... }`. `Mayors.Skills` always takes the last four rows. Copy the numbers of the skill that you want to improve, and change one thing.
   - **An old row never changes,** and neither does what it does. When the change needs new code, add a number to `Mayor` whose usual value leaves the old rows as they were. Write a test for the new code first.
   - **Prove it:** `bun run rivals mayor-3` gives the same table as before your change.
4. **Play on the lands of the work:** `bun run rivals mayor-7-hard mayor-6-hard`. The tool plays each land two times, with the places changed, and says if the result is better by more than chance.
   - Read the whole table too. The row "No new family" says what kept the town small: beds, food, wood or mood. More people with more hunger, more messages or more quiet days is not better.
5. **Play on lands that nobody used:** the same command with `--from=<number>`. Take a new number for each try, such as the number of your issue times 1,000 plus 100 for each try. Never look for a cause on these lands. Without this step, the version only learns the test by heart.
6. **Look at one game in pictures.** Run `bun run rivals watch <land> mayor-5-hard --save=captures/<file>.terra`. It prints a `capture` command for each place. On a cloud machine, begin it with `xvfb-run -s "-screen 0 1920x1080x24"`. A message that the scene is too heavy does not matter here: the picture is there. Open both. Does it look like a city that people planned?
7. **Decide.**
   - **Keep it** only when both step 4 and step 5 say "better by more than chance", and the table and the pictures are not worse.
   - **One exception:** the change makes the town better for the eyes of the player, such as houses in the place of huts. Then equal points are enough, when the table of the towns shows the gain and no row of it is worse.
   - **Else take the row and its code out.** Write in your notes what you tried and what came out.
8. **Go to step 1,** with the new version as the one to beat. Stop after two ideas in a row that bring nothing.

## Before the PR

1. Take out the versions that never led the game, except the best one. Give that one the next free number.
2. Write its name in `Mayors.Now`. `bun run rivals quick` must pass: no city dies out in three years on ten lands. `bun run check` runs it too.
3. Run `bun run rivals league <version>`. It plays against each older version on lands of its own and writes the strength to `test/rivals/league.json`. `mayor-3`, the oldest one, has 1000. 100 more mean 64 wins of 100. Commit the file. With `--lands`, `--years` or `--from` it is only a try, and the file stays as it is.
4. Follow `make-change`. The PR has the table on the unused lands, the strength, the pictures, and **every idea that you tried, also the ones that failed**, with their numbers. Then the next agent does not try them again.

## Traps

- **A better place is not a better version.** Compare only two versions on the same lands, never the tables of two different days with other lands.
- **The lines about the time come from a clock.** They change with the computer, and the table above it does not. When the same command gives two different tables, a rule of the game has an error: find it first.
- **A change of a rule of the game changes all versions.** Then the old numbers of the league say less. Say so in the PR.
