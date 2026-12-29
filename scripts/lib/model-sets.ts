// The sets of building models. Rome came first, so its scripts have no folder. Each later civilization has one, and its
// name starts the name of the model: `egypt/well` never meets `well`.
import { readdirSync } from "node:fs";
import { join } from "node:path";
import { modelNames } from "./models.ts";

/** For each set, the folders with the shared tools. A change there makes the models of the set old. */
const sets: Readonly<Record<string, readonly string[]>> = {
  "": ["kit/"],
  "aksum/": ["aksum/shared/", "kit/"],
  "celts/": ["celts/shared/", "kit/"],
  "china/": ["china/shared/", "kit/"],
  "egypt/": ["egypt/shared/", "kit/"],
  "carthage/": ["carthage/shared/", "kit/"],
  "greece/": ["greece/shared/", "kit/"],
  "humble/": ["humble/shared/", "kit/"],
  "india/": ["india/shared/", "kit/"],
  "kush/": ["kush/shared/", "kit/"],
  "maya/": ["maya/shared/", "kit/"],
  "persia/": ["persia/shared/", "kit/"],
  "timber/": ["timber/craft/", "humble/shared/", "kit/"],
};

const setOf = (name: string): string => name.slice(0, name.lastIndexOf("/") + 1);

/** The names of the models of all sets. `art` is the folder with the scripts. */
export function allModels(art: string): string[] {
  return Object.keys(sets).flatMap((folder) => modelNames(readdirSync(join(art, folder)), folder));
}

/** The script that builds a model. Each set has its own, so a change of one leaves the other sets alone. */
export function buildScript(name: string): string {
  return `${setOf(name)}build.py`;
}

/** The files that make a model, for its mark. */
export function sourceFiles(art: string, name: string): string[] {
  const tools = sets[setOf(name)]!.flatMap((folder) =>
    readdirSync(join(art, folder))
      .filter((file) => file.endsWith(".py"))
      .map((file) => folder + file),
  );
  return [`${name}.py`, buildScript(name), ...tools];
}
