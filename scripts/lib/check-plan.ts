// Each check of `bun run check`, and the part that runs it. On a computer all parts run together. GitHub gives each part
// its own machine, because the tests wait for each other on one.
export const parts = ["style", "rules", "long", "play", "cities", "scripts"] as const;
export type Part = (typeof parts)[number];

/** `windows` has only the tests that touch the system: files, programs, the network and the installer. */
export type Choice = "all" | "windows" | Part;

export interface Check {
  readonly name: string;
  readonly part: Part;
  readonly command: readonly string[];
  /** It uses the files of the build, so it starts after it. */
  readonly afterBuild?: boolean;
  /** `check fast` leaves it out. The script tests have no such mark, because they also run in a fast check. */
  readonly isTest?: boolean;
  /** The check that must end first, when it runs too. The count of the lines changes the program that both use. */
  readonly waitsFor?: string;
  /** The start of a path that can break this check. `mine` runs it when such a file changed. */
  readonly watches: RegExp;
  /** Its result can differ between systems. All other tests give the same result on each system. */
  readonly touchesSystem?: boolean;
}

export interface Programs {
  readonly dotnet: string;
  /** Python with numpy, or undefined when the computer has none. */
  readonly python: string | undefined;
  readonly platform: NodeJS.Platform;
}

const solution = "Terra.Game.sln";
const kinds = { text: /\.(tsx?|m?js|json|md|ya?ml|css|html)$/, script: /\.ts$/, sharp: /\.cs$/ };
/** A file in the root sets up all projects, such as `package.json`. The text files there are only for reading. */
const changesAll =
  /^(?![^/]*\.md$|LICENSE)[^/]+$|^scripts\/(check|lib\/check-plan)\.ts$|^\.github\/actions\//;
// Each year of a city takes seconds, and the count of the lines makes it much slower. So a test with `[Trait("Time", "Long")]`
// runs on its own machine, and counts no lines.
const [short, long] = [
  ["--filter", "Time!=Long"],
  ["--filter", "Time=Long"],
];

const textFormat = ["bunx", "prettier", "--check", "--log-level", "warn"];

export function readChoice(args: readonly string[]): { fast: boolean; choice: Choice } {
  const [name, ...others] = args.filter((arg) => arg !== "fast");
  const choices: readonly string[] = ["windows", ...parts];
  if (others.length > 0 || (name !== undefined && !choices.includes(name)))
    throw new Error(`Usage: bun run check mine | [fast] [${choices.join("|")}]`);
  return { fast: args.includes("fast"), choice: (name ?? "all") as Choice };
}

export function allChecks({ dotnet, python, platform }: Programs): readonly Check[] {
  // Only Windows can run these files. Its own check measures them.
  const windowsOnly = platform === "win32" ? [] : ["StartShortcut.cs", "ShellLink.cs", "TaskBar.cs"];
  // .NET writes the files in `obj` in each build, so nobody can test them. `%2c` is a comma for MSBuild.
  const unmeasured = ["obj/**/*.cs", ...windowsOnly].map((name) => `**/${name}`).join("%2c");
  const plain = (area: string): string[] => [dotnet, "test", `test/unit/${area}`, "--no-build"];
  const measured = (area: string, filter: readonly string[] = []): string[] => [
    ...plain(area),
    ...filter,
    "/p:CollectCoverage=true",
    "/p:Threshold=85",
    "/p:ThresholdType=line",
    `/p:ExcludeByFile=${unmeasured}`,
    `/p:Include=[Terra.${area}]*`,
  ];
  const inPython = (name: string, area: string): Check[] =>
    python === undefined
      ? []
      : [
          {
            name,
            part: "scripts",
            command: [python, "-B", "-m", "unittest", "discover", "-s", `test/unit/${area}`],
            isTest: true,
            // The bodies of people and animals share their bones, and a tool can have a part of a building.
            watches: new RegExp(
              `^(art|test/unit)/${area === "music" || area === "maps" ? area : "(people|buildings|animals)"}/`,
            ),
          },
        ];
  const built = { afterBuild: true, isTest: true } as const;
  // The rule tests also hold the parts of the measurements and of the games between computers.
  const rules = /^(src\/Sim|test\/(unit\/Sim|measure|rivals))\//;
  // The texts say what the rules do, so a change of a rule often breaks them.
  const play = /^((src|test\/unit)\/(Play|Sim)|src\/Game\/Buildings\/Models)\/|^docs\/credits\.md$/;
  return [
    { name: "types", part: "style", command: ["bunx", "tsc"], watches: kinds.script },
    { name: "text format", part: "style", command: [...textFormat, "."], watches: kinds.text },
    { name: "repository rules", part: "style", command: ["bun", "scripts/check-repo.ts"], watches: /^/ },
    { name: "commit titles", part: "style", command: ["bun", "scripts/check-commits.ts"], watches: /^/ },
    {
      name: "C# format",
      part: "style",
      command: [dotnet, "format", solution, "--verify-no-changes", "--no-restore"],
      afterBuild: true,
      watches: kinds.sharp,
    },
    {
      name: "game tests",
      part: "style",
      command: plain("Game"),
      ...built,
      watches: /^(src|test\/unit)\/Game\//,
    },
    { name: "rule tests", part: "rules", command: measured("Sim", short), ...built, watches: rules },
    {
      name: "long rule tests",
      part: "long",
      waitsFor: "rule tests",
      command: [...plain("Sim"), ...long],
      ...built,
      watches: rules,
    },
    // The saves are real files, and Windows locks a file in another way.
    {
      name: "play tests",
      part: "play",
      command: measured("Play", short),
      ...built,
      touchesSystem: true,
      watches: play,
    },
    {
      name: "long play tests",
      part: "play",
      waitsFor: "play tests",
      command: [...plain("Play"), ...long],
      ...built,
      watches: play,
    },
    {
      name: "update tests",
      part: "play",
      command: measured("Updates"),
      ...built,
      touchesSystem: true,
      watches: /^(src\/(Updates|Launcher)|test\/unit\/Updates)\//,
    },
    {
      name: "network tests",
      part: "cities",
      command: measured("Net"),
      ...built,
      touchesSystem: true,
      watches: /^(src|test\/unit)\/Net\//,
    },
    {
      name: "new food tests",
      part: "cities",
      command: plain("Goods"),
      ...built,
      watches: /^(src\/Sim\/(Goods|Buildings)|test\/unit\/Goods)\//,
    },
    {
      name: "computer players",
      part: "cities",
      command: ["bun", "scripts/rivals.ts", "quick"],
      ...built,
      watches: /^(src\/Sim\/Cities|test\/rivals)\/|^scripts\/rivals/,
    },
    // The check gives way to the person, so on a full computer a good test can wait for minutes. This limit is only for
    // a test that hangs.
    {
      name: "script tests",
      part: "scripts",
      command: ["bun", "test", "--timeout", "600000"],
      touchesSystem: true,
      // They also look at the built models and sounds, and at the texts of the credits.
      watches:
        /^(scripts|install|site|art|\.github|\.agents|test\/(unit\/(scripts|site)|play)|src\/Game\/(Buildings\/Models|People\/Models|Audio)|src\/Play\/Civilizations)\/|^src\/(Game\/(project\.godot|export_presets\.cfg)|Play\/Words\/Credits\.cs)$/,
    },
    ...inPython("music tests", "music"),
    ...inPython("map tests", "maps"),
    ...inPython("people tests", "people"),
    ...inPython("building tests", "buildings"),
    ...inPython("animal tests", "animals"),
  ];
}

/** The checks that the changed files can break. GitHub runs all of them before a merge, so nobody has to do it twice. */
export function mine(
  checks: readonly Check[],
  files: readonly string[],
  dotnet: string,
  exists: (file: string) => boolean = () => true,
): { checks: readonly Check[]; builds: readonly (readonly string[])[] } {
  if (files.some((file) => changesAll.test(file))) return { checks, builds: buildsFor("all", dotnet) };
  const here = files.filter(exists);
  const only = (check: Check): Check => {
    // A very long list does not fit in one command.
    if (here.length > 200) return check;
    if (check.name === "text format")
      return { ...check, command: [...textFormat, ...here.filter((file) => kinds.text.test(file))] };
    if (check.name === "C# format")
      return {
        ...check,
        command: [...check.command, "--include", ...here.filter((file) => kinds.sharp.test(file))],
      };
    // Only GitHub counts the lines that the tests reach. Without the count, the long tests can run together with the others.
    const command = check.command.filter((word) => !word.startsWith("/p:"));
    return {
      ...check,
      command: command.slice(0, command.includes("--filter") ? command.indexOf("--filter") : undefined),
    };
  };
  const formats = (check: Check): boolean => check.name.endsWith("format");
  const found = checks
    .filter((check) => check.waitsFor === undefined)
    .filter((check) => (formats(check) ? here : files).some((file) => check.watches.test(file)))
    .map(only);
  const builds = found.some((check) => check.afterBuild === true) ? buildsFor("all", dotnet) : [];
  return { checks: found, builds };
}

export function chosen(checks: readonly Check[], choice: Choice, fast: boolean): readonly Check[] {
  return checks.filter(
    (check) =>
      (choice === "all" || (choice === "windows" ? check.touchesSystem === true : check.part === choice)) &&
      !(fast && check.isTest === true),
  );
}

/** What the chosen checks need from the build. The whole solution also proves that each project compiles. */
export function buildsFor(choice: Choice, dotnet: string): readonly (readonly string[])[] {
  const build = (target: string): string[] => [dotnet, "build", target, "-v", "quiet"];
  const projects: Record<Exclude<Choice, "all" | "style">, readonly string[]> = {
    windows: ["test/unit/Play", "test/unit/Updates", "test/unit/Net"],
    rules: ["test/unit/Sim"],
    long: ["test/unit/Sim"],
    play: ["test/unit/Play", "test/unit/Updates"],
    cities: ["test/unit/Goods", "test/unit/Net"],
    scripts: [],
  };
  return choice === "all" || choice === "style" ? [build(solution)] : projects[choice].map(build);
}
