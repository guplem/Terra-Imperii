// `bun run icon`: draws the mark of the game and writes each file that holds it. Run it after a change in `lib/mark`.
import { writeFileSync } from "node:fs";
import { join } from "node:path";
import { markFiles } from "./lib/mark/files.ts";

for (const { path, bytes } of markFiles()) {
  writeFileSync(join(import.meta.dirname, "..", path), bytes);
  console.log(`Wrote ${path} (${Math.ceil(bytes.length / 1024)} KB).`);
}
