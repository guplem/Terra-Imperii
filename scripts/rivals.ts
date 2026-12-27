// `bun run rivals`: whole games with no screen, where the computer leads every city. It needs only .NET.
//
//   bun run rivals [mayor] [other mayor]          one version, or two against each other: the table
//   bun run rivals watch <land> [first] [second]  one game day by day. `--save=<file>` also keeps its end for a picture
//   bun run rivals league [mayor]                 plays against each older version and writes its strength to league.json
//   bun run rivals skills                         each skill against the one below
//   bun run rivals robot [mayor]                  the mayor and a robot that plays like a person, in the same place
//   bun run rivals places                         one neighbor alone on each place of each real map: does it live, and does it
//                                                 still find us? `--place=latium` takes one map, `--land=large` new lands
//   bun run rivals quick                          for `bun run check`: no city dies out in three years on ten lands
//
// Options: `--lands=50`, `--from=1` (the number of the first land), `--years=5`, `--people=Rome`, `--place=athens` (a real
// place, where the number is only the luck), `--neighbors=3` (the second mayor leads them all) and `--vision=fog` (as a new
// game begins) or `--vision=explore`. Without a vision, all cities see all, as in the league.
import { join } from "node:path";
import { giveWay, programPath, toolEnvironment } from "./lib/tools.ts";

giveWay();

const project = join(import.meta.dirname, "..", "test", "rivals");
const env = {
  ...toolEnvironment(),
  // .NET waits with its fast code until no new code comes, which takes seconds here. With both lines, the quick form
  // needs a fifth less time.
  DOTNET_TC_CallCountingDelayMs: "0",
  DOTNET_GCgen0size: "0x4000000",
};
const dotnet = programPath("dotnet");
// The tests use the slow build. A game of five years needs the fast one.
const build = Bun.spawnSync([dotnet, "build", project, "-c", "Release", "-v", "quiet"], { env });
if (build.exitCode !== 0) {
  console.error(build.stdout.toString() + build.stderr.toString());
  process.exit(1);
}
const program = join(project, "bin", "Release", "net10.0", "Terra.Rivals.dll");
const words = process.argv.slice(2);
const run = Bun.spawnSync([dotnet, program, `--file=${join(project, "league.json")}`, ...words], {
  env,
  stdout: "inherit",
  stderr: "inherit",
});
// A crash of .NET ends with a signal and no number. That must not look like a success.
process.exit(run.exitCode ?? 1);
