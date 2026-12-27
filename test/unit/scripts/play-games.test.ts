import { expect, test } from "bun:test";
import { endOf, playedWell, playTestOf, robotArguments } from "../../../scripts/lib/play-games.ts";

test("a line `restart` begins another game", () => {
  const { games } = playTestOf("key B\nrestart\nkey H\nrestart # no step\n");
  expect(games).toEqual(["key B\n", "\nkey H\nrestart # no step\n"]);
  expect(playTestOf("key B").games).toEqual(["key B"]);
});

test("a script can have options of the game", () => {
  expect(playTestOf("# A test.\n# options: --save-every=600 --size=1280x720\nkey B").options).toEqual([
    "--save-every=600",
    "--size=1280x720",
  ]);
  expect(playTestOf("key B").options).toEqual([]);
});

test("a robot plays the same game on each computer, so the time of its pictures is fixed", () => {
  const words = robotArguments({ project: "Game", script: "a.txt", options: ["--menu=1"], isShared: false });
  const split = words.indexOf("--");
  expect(words.slice(0, split)).toContain("--fixed-fps");
  expect(words.slice(split + 1)).toEqual(["--robot=a.txt", "--menu=1", "--steady=1"]);
});

test("two programs talk to each other in real time", () => {
  const words = robotArguments({ project: "Game", script: "a.txt", options: [], isShared: true });
  expect(words).not.toContain("--fixed-fps");
  expect(words).not.toContain("--steady=1");
});

test("a game is good only when it ends with no error", () => {
  expect(playedWell(0, "ROBOT done")).toBe(true);
  expect(playedWell(1, "ROBOT done")).toBe(false);
  expect(playedWell(0, "ROBOT expect menu")).toBe(false);
  expect(playedWell(0, "ERROR: System.Exception\nROBOT done")).toBe(false);
});

test("a crash is not the same as a game that takes too long", () => {
  expect(endOf(null, 40, 900)).toBe("");
  expect(endOf("SIGSEGV", 40, 900)).toBe("The game ended by SIGSEGV after 40 seconds.");
  expect(endOf("SIGTERM", 40, 900)).toBe("The game ended by SIGTERM after 40 seconds.");
  expect(endOf("SIGTERM", 900.2, 900)).toBe("The game was stopped, because it needed more than 900 seconds.");
});
