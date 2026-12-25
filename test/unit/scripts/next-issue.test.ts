import { expect, test } from "bun:test";
import { firstClaim, inOrder, stateOf, type Issue, isOfAgent } from "../../../scripts/lib/next-issue.ts";

const issue = (number: number, more: Partial<Issue> = {}): Issue => ({
  number,
  title: `Issue ${number}`,
  labels: [],
  openBlockers: 0,
  blocks: 0,
  milestone: undefined,
  lastWork: 0,
  ...more,
});
const hour = 3_600_000;

test("an issue is free when nothing holds it, also when no person looked at it yet", () => {
  expect(stateOf(issue(1, { labels: ["waiting-for-human-check"] }), hour)).toBe("free");
});

test("a blocked, a taken, a later and a human issue are not free", () => {
  expect(stateOf(issue(1, { openBlockers: 1 }), hour)).toBe("blocked");
  expect(stateOf(issue(1, { labels: ["auto-developing"] }), hour)).toBe("taken");
  expect(stateOf(issue(1, { labels: ["later"] }), hour)).toBe("later");
  expect(stateOf(issue(1, { labels: ["requires-human-intervention"] }), hour)).toBe("person");
});

test("a taken issue with no work for twelve hours is quiet", () => {
  const taken = issue(1, { labels: ["auto-developing"], lastWork: hour });
  expect(stateOf(taken, 12 * hour)).toBe("taken");
  expect(stateOf(taken, 14 * hour)).toBe("quiet");
});

test("the first milestone comes first, then the issue that frees most others, then the oldest", () => {
  const list = [
    issue(5),
    issue(9, { milestone: 2 }),
    issue(8, { milestone: 2, blocks: 3 }),
    issue(7, { milestone: 1 }),
    issue(6, { milestone: 2 }),
  ];
  expect(inOrder(list).map((item) => item.number)).toEqual([7, 8, 6, 9, 5]);
});

test("the priority comes before everything else, and an issue with no label is in the middle", () => {
  const list = [
    issue(1, { labels: ["priority: low"], milestone: 1, blocks: 9 }),
    issue(2, { milestone: 1 }),
    issue(3, { labels: ["priority: high"], milestone: 2 }),
    issue(4, { labels: ["priority: medium"], milestone: 1, blocks: 1 }),
    issue(5, { labels: ["priority: high"], milestone: 1 }),
  ];
  expect(inOrder(list).map((item) => item.number)).toEqual([5, 3, 4, 2, 1]);
});

test("the first of two claims at the same moment wins, and an old claim does not count", () => {
  const at = (minutes: number): string => new Date(minutes * 60_000).toISOString();
  const claims = [
    { id: 1, created_at: at(0), body: "<!-- claim -->" },
    { id: 2, created_at: at(99), body: "I like this" },
    { id: 3, created_at: at(100), body: "<!-- claim --> an agent" },
    { id: 4, created_at: at(100), body: "<!-- claim --> another agent" },
  ];
  expect(firstClaim(claims, 4)).toBe(3);
  expect(firstClaim(claims, 3)).toBe(3);
});

test("an issue with the label for the human check is the idea of an agent", () => {
  expect(isOfAgent(issue(1, { labels: ["priority: high", "waiting-for-human-check"] }))).toBe(true);
  expect(isOfAgent(issue(2, { labels: ["priority: high"] }))).toBe(false);
});
