// The moving picture of the installers. Each install script must be one complete file, so it holds a copy of the art.

/** The marks around the copy in each script. */
const marks = {
  "install.ps1": ["$art = @'\n", "\n'@\n"],
  "install.sh": ["cat << 'ART'\n", "ART\n"],
} as const;

export type InstallScript = keyof typeof marks;

export function withArt(name: InstallScript, script: string, art: string): string {
  const [before, after] = marks[name];
  const start = script.indexOf(before);
  const end = script.indexOf(after, start + before.length - 1);
  if (start < 0 || end < 0) throw new Error(`${name} has no place for the art.`);
  const drawn = art
    .split("\n")
    .filter((line) => line !== "" && !line.startsWith("#"))
    .join("\n");
  const text = name === "install.sh" ? `${drawn}\n` : drawn;
  return script.slice(0, start + before.length) + text + script.slice(end);
}

/** The faults in the art that would show as a hole, or as a sprite that jumps into the picture. */
export function artProblems(art: string): string[] {
  const colors = new Set([...art.matchAll(/^color (\S) /gm)].map((match) => match[1]));
  const widths = new Map<string, number>();
  const problems: string[] = [];
  let sprite = "";
  for (const line of art.split("\n")) {
    if (line === "" || line.startsWith("#")) continue;
    const words = line.split(" ");
    if (words[0] === "sprite") {
      sprite = words[1] ?? "";
      continue;
    }
    if (words[0] === "place" || words[0] === "end") {
      const name = words[1] ?? "";
      const width = widths.get(name);
      if (width === undefined) problems.push(`${line}: there is no sprite with this name.`);
      // The scripts begin 60 pixels left of the window and draw at most 120 columns.
      else if (width > 60) problems.push(`${name}: ${width} pixels. More than 60 would appear in one jump.`);
      // Each period divides the next one, so a slow step always falls together with the fast ones.
      if (words[0] === "place" && !["0", "1", "2", "4", "8"].includes(words[2] ?? ""))
        problems.push(`${line}: the beats for one step must be 0, 1, 2, 4 or 8.`);
      if (words[0] === "place" && Number(words[3]) < 180)
        problems.push(`${line}: under 180 pixels it disappears before the right side of a wide window.`);
      continue;
    }
    if (words[0] === "color") continue;
    const pixels = words[0] === "rows" ? (words[1] ?? "") : line;
    for (const letter of pixels)
      if (letter !== "." && !colors.has(letter) && line !== "-")
        problems.push(`${sprite}: the color ${letter} is missing.`);
    if (words[0] === "rows") {
      if (pixels.length % 2 !== 0)
        problems.push("rows: one letter holds two lines, so their number is even.");
      continue;
    }
    if (line === "-") continue;
    const width = widths.get(sprite) ?? line.length;
    if (width !== line.length) problems.push(`${sprite}: a line has ${line.length} pixels, not ${width}.`);
    widths.set(sprite, width);
  }
  return problems;
}
