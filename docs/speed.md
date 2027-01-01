# Optimize the game

The goal is 30 FPS on Intel Arc integrated graphics, and never under 15 FPS in the heaviest scene. The game must look and play the same.

## Scope

- This work changes no feature and no rule of play. When a gain needs such a change, stop and ask the person.
- No merge needs the benchmark. Other work does not wait for it.

## Steps

1. **Check the machine.** Stop when it has no real graphics card, such as a cloud machine. Ask the person to close heavy programs and to connect the charger.
2. **Measure the start point.** Run `bun run benchmark` on the newest `main` three times. Use the result with the middle `fps`. Repeat a run when `disturbedBy` is not empty. Compare only results with the same `computer` and `size`.
3. **Find the most expensive part.** Take the part of the trip with the lowest `slowest1`. Read its numbers, and do not guess:
   - `gpuMs` is larger than `cpuMs`: the graphics card is the limit. Look at pixels, shadows, `triangles` and materials. Run `bun run benchmark --size=1280x800`. When the speed rises much, the cost is in the pixels.
   - `cpuMs` is larger: the processor is the limit. Look at `drawCalls` and the code of each picture in `src/Game`.
   - `rulesMs` is near 100: the rules are too slow, because one tick has 100 ms. Run `bun run measure-rules`, which shows the time and the memory of each system of `src/Sim`.
   - `slowest1` is far below `fps`: some pictures stop the game. Look for loading and for memory cleaning with `--measure=8`.
4. **Change one thing.** Measure again three times in the same way.
5. **Keep it only when it is better.** The gain must be larger than the difference between equal runs. If not, take the change back.
6. **Prove that it looks and plays the same.** The tests pass and the state hash is the same. Take `bun run capture` pictures of the same views before and after, and look at both.
7. **Repeat** from step 3 until the goal is reached, or until two ideas in a row bring nothing.
8. **Publish** each gain that you kept with the `make-change` skill and a `perf:` commit. Give the numbers before and after, and the machine, in the PR.

## Measure the rules

- `bun run measure-rules [people] [--runs=5]`: the time and the new memory of each system of the rules, with 100, 300 and 1,000 people. It needs only .NET. No merge needs it.
- **A "year" of `--years` and of the tables of these tools and of `rivals` is a round of four days,** which is one hour at normal speed, whatever the length of the seasons. So the old numbers still compare. The first winter begins on day nine, in the third round.
- `bun run measure-rules --hours=8 [--lands=40] [--first=1] [--town]`: villages with no orders, hour by hour: the people, the deaths with their cause, the food and the wood. Run it after a change of `Calendar.DaysPerSeason`. 40 lands take about four minutes.
- `bun run measure-rules --player=none [--first=21] [--all]`: the check of a change of food, wood, needs or work. On 20 lands, the first village lives for 20 days with no order. The last line says pass or fail, and the lines above it say why. `--all` shows each land. Then a table shows a town of a good player: how long places wait for goods, how far a load travels, how long a site takes, and how often people change their work. That table decides nothing. To compare it on `main` and on your branch, read "Compare two versions" below.
- `bun run measure-rules --reader=20 [--first=1] [--years=3] [--all]`: a player who only presses the buttons of the notices, in 20 villages. A second player leaves out wood and food, and two more also build many huts. Below the table stands what the notices said on the first land. Run it after a change of a notice about wood or food. It takes about two minutes.
- **To find a cause:** `bun run measure-rules --seeds=20 [--years=5] [--all] [--wood=0]`: plays 20 cities with a good and a careless player. With `--wood=0` wood has a low importance for the player, and with 2 a high one. With `--materials=2` the stone is scarce. With `--coins=1` the good player gets the market early, and a table shows the coins of each year. `--food=125 --fuel=125` are its prices in percent of the usual ones, and `--tax=3` is the step of its tax. `--pay=80` pays 80 % of the usual number for each work, and `--day=1` pays all work for the day. The table says who died, how much wood lay around and how long. It takes some minutes, and no change needs it.
- `bun run measure-rules --patience=20 [--years=5]`: how long the computer cities wait for each good of a building. A wait of more than a year is a fault. Run it after a new good that buildings need.
- `bun run measure-rules --growing=60 [--years=6]`: how many minutes a city needs for each number of people, with a good player, a careless one and none. A second table shows the minute of the first brick house and of the other steps. The numbers that open the stages of a city (`CityStage`) come from it, so run it after a change of the growth. It takes about ten minutes.
- `bun run measure-rules --pace=20 [--first=1] [--years=6] [--people=egypt]`: the minute in which each piece of knowledge comes, with a school, with none, with no orders and for a computer city. A second table shows the numbers of the statistics until each half hour. The numbers of the books come from it. A good player gets something new about every 13 minutes, so run it after a change of a book, of `Practice.OfLesson` or of the growth. Four lands of five years take about five minutes.
- `bun run measure-rules --costs=20`: compares the promised work of each building with the true work, in 20 cities. It takes two minutes.

### Compare two versions

One group of 20 lands can mislead: a number changes from group to group, also when the game is the same. An issue once reported more buildings that nobody finished, and on 120 lands that was only luck.

1. Take the `main` that you joined into your branch, in a second clone. An older `main` mixes the changes of other people with yours.
2. Run this in both clones. Together they take about eight minutes: `for l in 1 21 41 61 81 101; do bun run measure-rules --player=none --first=$l; done`. The same version on the same lands always gives the same numbers, so a second run proves nothing.
3. Compare each group with the same group of the other version. **A difference is real when at least five of the six groups move the same way.** Else say that the runs show no real difference.
4. When something is really worse and the issue did not ask for it, look for the cause and repair it. When it is the price of what the person wants, say so at the top of the PR.
5. Run it again after a repair that changes the rules, and when you join a `main` with other rules. The numbers in the PR belong to the version that merges.

While you work, use as many smaller runs as you need. Only the comparison at the end decides.
