// Each check of `bun run check`, and the part that runs it. On a computer all parts run together. GitHub gives each part
// its own machine, because the tests wait for each other on one.
export const parts = ["style", "rules", "play", "scripts"] as const;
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

export function readChoice(args: readonly string[]): { fast: boolean; choice: Choice } {
  const [name, ...others] = args.filter((arg) => arg !== "fast");
  const choices: readonly string[] = ["windows", ...parts];
  if (others.length > 0 || (name !== undefined && !choices.includes(name)))
    throw new Error(`Usage: bun run check [fast] [${choices.join("|")}]`);
  return { fast: args.includes("fast"), choice: (name ?? "all") as Choice };
}

export function allChecks({ dotnet, python, platform }: Programs): readonly Check[] {
  // Only Windows can run these files. Its own check measures them.
  const windowsOnly = platform === "win32" ? [] : ["StartShortcut.cs", "ShellLink.cs", "TaskBar.cs"];
  // .NET writes the files in `obj` in each build, so nobody can test them. `%2c` is a comma for MSBuild.
  const unmeasured = ["obj/**/*.cs", ...windowsOnly].map((name) => `**/${name}`).join("%2c");
  const plain = (area: string): string[] => [dotnet, "test", `test/unit/${area}`, "--no-build"];
  const measured = (area: string): string[] => [
    ...plain(area),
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
          },
        ];
  const built = { afterBuild: true, isTest: true } as const;
  return [
    { name: "types", part: "style", command: ["bunx", "tsc"] },
    {
      name: "text format",
      part: "style",
      command: ["bunx", "prettier", "--check", "--log-level", "warn", "."],
    },
    { name: "repository rules", part: "style", command: ["bun", "scripts/check-repo.ts"] },
    { name: "commit titles", part: "style", command: ["bun", "scripts/check-commits.ts"] },
    {
      name: "C# format",
      part: "style",
      command: [dotnet, "format", solution, "--verify-no-changes", "--no-restore"],
      afterBuild: true,
    },
    { name: "game tests", part: "style", command: plain("Game"), ...built },
    { name: "rule tests", part: "rules", command: measured("Sim"), ...built },
    { name: "new food tests", part: "play", command: plain("Goods"), ...built },
    // The saves are real files, and Windows locks a file in another way.
    { name: "play tests", part: "play", command: measured("Play"), ...built, touchesSystem: true },
    { name: "update tests", part: "play", command: measured("Updates"), ...built, touchesSystem: true },
    { name: "network tests", part: "play", command: measured("Net"), ...built, touchesSystem: true },
    { name: "computer players", part: "play", command: ["bun", "scripts/rivals.ts", "quick"], ...built },
    // The check gives way to the person, so on a full computer a good test can wait for minutes. This limit is only for
    // a test that hangs.
    {
      name: "script tests",
      part: "scripts",
      command: ["bun", "test", "--timeout", "600000"],
      touchesSystem: true,
    },
    ...inPython("music tests", "music"),
    ...inPython("map tests", "maps"),
    ...inPython("people tests", "people"),
    ...inPython("building tests", "buildings"),
    ...inPython("animal tests", "animals"),
  ];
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
    play: ["test/unit/Goods", "test/unit/Play", "test/unit/Updates", "test/unit/Net"],
    scripts: [],
  };
  return choice === "all" || choice === "style" ? [build(solution)] : projects[choice].map(build);
}
