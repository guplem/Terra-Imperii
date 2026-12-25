# The picture of the installer

The install in the terminal is the first thing that a player sees. It must look like the work of a studio, and calm the player who does not trust a terminal.

- **Change only `frieze.txt`,** whose first lines explain its format. Then run `bun run installer-art`. Commit both install scripts with it.
- **Everything moves on one slow common beat of 200 ms.** The person chose it, because other movement made them dizzy. A thing takes a step at each 1, 2, 4 or 8 beats. Never give a thing its own clock.
- **Far things are slow and near things are fast.** All move from left to right, as the progress does.
- **The bar and the words are true.** They say what the installer does now, and never invent progress.
- **Both scripts draw the same picture.** After a change of the drawing code in one, change the other. `installer.test.ts` compares each one with `scripts/lib/installer-frame.ts`.
- **Look at it in motion,** also in a narrow window and with few colors. A single picture does not show an unquiet movement.
