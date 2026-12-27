// `bun run installer-art`: writes art/installer/frieze.txt into both install scripts.
import { join } from "node:path";
import { artProblems, withArt } from "./lib/installer-art.ts";

const root = join(import.meta.dirname, "..");
const art = await Bun.file(join(root, "art", "installer", "frieze.txt")).text();
const problems = artProblems(art);
if (problems.length > 0) throw new Error(problems.join("\n"));
for (const name of ["install.ps1", "install.sh"] as const) {
  const file = join(root, "install", name);
  await Bun.write(file, withArt(name, await Bun.file(file).text(), art));
}
