import { expect, test } from "bun:test";
import { TerminalScreen } from "./terminal-screen.ts";

test("a picture is whole only after its last mark, also when it comes in two pieces", () => {
  const screen = new TerminalScreen(20, 2);
  screen.write("bar\ndownload");
  expect(screen.isWhole).toBe(true);
  screen.write("\x1b[?2026h\x1b[1A\r 92%");
  expect(screen.isWhole).toBe(false);
  screen.write("\nunpack  \x1b[?20");
  expect(screen.isWhole).toBe(false);
  screen.write("26l");
  expect(screen.isWhole).toBe(true);
});
