// `bun run measure-rules [people ...] [--ticks=5400] [--runs=1] [--fog] [--neighbors=5] [--their-people=70]`: the time and the new memory of each system of the
// rules, in a grown city of 100, 300 and 1,000 people. It needs only .NET, so a cloud machine can run it.
// With `--neighbors=5 --their-people=70`, the computer leads five cities with 70 people each.
// With `--slanted=3`, each third building stands at an angle of its own.
// With `--fog`, each city sees only a part of the land. It runs a whole day. Compare only runs on the same machine, in turns, with `--runs=5`: then each number is the middle one. The hash proves that a faster rule is still the same rule.
// `--player=none [--lands=20] [--first=1] [--years=5] [--town-years=3] [--all]` plays villages where nobody gives an order, and says pass or fail. It is the check of a change of food, wood, needs or work.
// `--reader=20 [--first=1] [--years=1] [--all]` plays villages where the player only presses the buttons of the notices, and prints what they said.
// `--seeds=20 [--first=1] [--years=4] [--all] [--wood=0] [--materials=2] [--neighbors=1] [--land=1]` plays 20 cities with a good and a careless player, and prints how their people lived.
// With coins, `--good=1` leaves out the careless player, and `--comforts=0` builds no workplace for comforts.
// `--starts=20 [--years=5]` prints the first two hours of a good player in minutes, and how long a neighbor saves for one building.
// `--patience=20 [--first=1] [--years=5] [--all]` prints how long the computer cities wait for a good of a building. Do it after a new good that buildings need.
// `--growing=60 [--first=1] [--years=6] [--all]` prints how many minutes a city needs for each number of people, with a good player, a careless one and none. The numbers that open the stages of a city come from it.
// `--pace=20 [--first=1] [--years=6] [--people=egypt]` prints the minute of each piece of knowledge, with a school, with none, with no orders and for a computer city. The numbers of the books come from it.
// `--costs=20 [--first=1] [--years=3] [--all]` plays 20 cities and compares the promised work of each building with the true work.
import { join } from "node:path";
import { programPath, toolEnvironment } from "./lib/tools.ts";

const project = join(import.meta.dirname, "..", "test", "measure");
const env = toolEnvironment();
const dotnet = programPath("dotnet");
// The tests use the slow build. Only the fast one says something about the game.
const build = Bun.spawnSync([dotnet, "build", project, "-c", "Release", "-v", "quiet"], { env });
if (build.exitCode !== 0) {
  console.error(build.stdout.toString() + build.stderr.toString());
  process.exit(1);
}
const program = join(project, "bin", "Release", "net10.0", "Terra.Measure.dll");
const run = Bun.spawnSync([dotnet, program, ...process.argv.slice(2)], {
  env,
  stdout: "inherit",
  stderr: "inherit",
});
process.exit(run.exitCode);
