// Which issue can an agent take now?

export const claimMark = "<!-- claim -->";
/** The person. Everybody else can only propose an issue. */
export const owner = "guplem";
const waiting = "waiting-for-human-check";
const quietAfter = 12 * 3_600_000;
const claimsMeet = 10 * 60_000;

export type Issue = {
  readonly number: number;
  readonly title: string;
  readonly author: string;
  readonly labels: readonly string[];
  /** The open issues that must close before this one. */
  readonly openBlockers: number;
  readonly blocks: number;
  readonly milestone: number | undefined;
  /** The last change of the issue or of its pull request, in milliseconds. */
  readonly lastWork: number;
};

export type State = "free" | "blocked" | "taken" | "quiet" | "later" | "person" | "unchecked";

export function stateOf(issue: Issue, now: number): State {
  // Before all others: no agent works on an issue that the person did not accept.
  if (issue.labels.includes(waiting)) return "unchecked";
  if (issue.labels.includes("auto-developing")) return now - issue.lastWork > quietAfter ? "quiet" : "taken";
  if (issue.labels.includes("requires-human-intervention")) return "person";
  if (issue.labels.includes("later")) return "later";
  return issue.openBlockers > 0 ? "blocked" : "free";
}

/**
 * The person wrote it, or took the label away. An issue of a stranger can lack the label for another reason, such as a
 * workflow that failed, so its history decides.
 */
export function isAccepted(
  issue: Issue,
  events: readonly { event: string; actor?: { login: string } | null; label?: { name: string } }[],
): boolean {
  return (
    issue.author === owner ||
    events.some(
      ({ event, actor, label }) =>
        event === "unlabeled" && label?.name === waiting && actor?.login === owner,
    )
  );
}

export type Priority = "high" | "medium" | "low";
const ranks: readonly Priority[] = ["high", "medium", "low"];

/** From the labels "priority: high" and "priority: low". Everything else is in the middle. */
export function priorityOf(issue: Issue): Priority {
  return ranks.find((rank) => issue.labels.includes(`priority: ${rank}`)) ?? "medium";
}

/** The most important first. Inside one priority: the milestones in their order, then what frees most other work, then the oldest. */
export function inOrder(issues: readonly Issue[]): Issue[] {
  return [...issues].sort(
    (a, b) =>
      ranks.indexOf(priorityOf(a)) - ranks.indexOf(priorityOf(b)) ||
      (a.milestone ?? Infinity) - (b.milestone ?? Infinity) ||
      b.blocks - a.blocks ||
      a.number - b.number,
  );
}

/** Two agents can take one issue at the same moment. The comment that GitHub numbered first wins. */
export function firstClaim(
  comments: readonly { id: number; created_at: string; body: string }[],
  mine: number,
): number {
  const now = Date.parse(comments.find((comment) => comment.id === mine)!.created_at);
  const claims = comments.filter(
    ({ body, created_at }) => body.includes(claimMark) && now - Date.parse(created_at) < claimsMeet,
  );
  return Math.min(...claims.map((claim) => claim.id));
}
