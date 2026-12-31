// `bun run solids`: writes the solid parts of the building models into src/Sim/Buildings/SolidRows.cs. Run it after a
// change of a model. The test that compares both also writes the file, so there is only one way to read a model.
import { join } from "node:path";
import { programPath, toolEnvironment } from "./lib/tools.ts";

const project = join(import.meta.dirname, "..", "test", "unit", "Game", "Terra.Game.Tests.csproj");
const result = Bun.spawnSync(
  [programPath("dotnet"), "test", project, "--filter", "FullyQualifiedName~SolidTests"],
  {
    stdout: "inherit",
    stderr: "inherit",
    env: { ...toolEnvironment(), TERRA_WRITE_SOLIDS: "1" },
  },
);
process.exit(result.exitCode);
