// `bun run next-issue`: takes the next free issue for you, and prints it. No other agent gets the same one.
// It never takes one that waits for the check of the person, also not by its number.
// `bun run next-issue 86`: takes this one, or says why not.
// `bun run next-issue --list`: shows the state of each open issue, and takes none.
// `bun run next-issue 86 --release`: gives an issue back that you do not finish.
import {
  claimMark,
  firstClaim,
  inOrder,
  isAccepted,
  owner,
  priorityOf,
  stateOf,
  type Issue,
} from "./lib/next-issue.ts";
import { github } from "./lib/github.ts";

const words = process.argv.slice(2);
const wanted = Number(words.find((word) => /^\d+$/.test(word)) ?? 0);
const taken = "auto-developing";

function openIssues(): Issue[] {
  const all: any[] = [];
  for (let page = 1; page === 1 || all.length === (page - 1) * 100; page++)
    all.push(...github(`issues?state=open&per_page=100&page=${page}`));
  const pulls = all.filter((item) => item.pull_request);
  return all
    .filter((item) => !item.pull_request)
    .map((item) => {
      const closes = new RegExp(`(close|fix|resolve)[sd]? #${item.number}\\b`, "i");
      const work = [item, ...pulls.filter((pull) => closes.test(pull.body ?? ""))];
      return {
        number: item.number,
        title: item.title,
        author: item.user?.login ?? "",
        labels: item.labels.map((label: { name: string }) => label.name),
        openBlockers: item.issue_dependencies_summary?.blocked_by ?? 0,
        blocks: item.issue_dependencies_summary?.blocking ?? 0,
        milestone: item.milestone?.number,
        lastWork: Math.max(...work.map((one) => Date.parse(one.updated_at))),
      };
    });
}

async function take(issue: Issue): Promise<boolean> {
  const path = `issues/${issue.number}`;
  const mine = github(`${path}/comments`, "POST", {
    body: `${claimMark}\nAn agent took this issue and works on it now.`,
  }).id;
  await Bun.sleep(3000);
  const since = new Date(Date.now() - 3_600_000).toISOString();
  if (firstClaim(github(`${path}/comments?per_page=100&since=${since}`), mine) !== mine) {
    github(`issues/comments/${mine}`, "DELETE");
    return false;
  }
  github(`${path}/labels`, "POST", { labels: [taken] });
  return true;
}

if (words.includes("--release")) {
  github(`issues/${wanted}/labels/${taken}`, "DELETE");
  console.log(`Issue ${wanted} is free again. Write in a comment what is done and what is left.`);
  process.exit(0);
}

const issues = inOrder(openIssues());
const state = (issue: Issue) => stateOf(issue, Date.now());
if (words.includes("--list")) {
  for (const kind of ["free", "taken", "quiet", "blocked", "later", "person", "unchecked"] as const)
    for (const issue of issues.filter((one) => state(one) === kind))
      console.log(
        `${kind.padEnd(9)} ${priorityOf(issue).padEnd(6)} #${issue.number} ${issue.title}`,
      );
  process.exit(0);
}

const list = wanted ? issues.filter((issue) => issue.number === wanted) : issues;
for (const issue of list) {
  const now = state(issue);
  if (now === "free" || (wanted && (now === "quiet" || now === "later"))) {
    if (issue.author !== owner && !isAccepted(issue, github(`issues/${issue.number}/events?per_page=100`))) {
      console.log(`Issue ${issue.number} is from another person, and the owner did not accept it yet.`);
      continue;
    }
    if (await take(issue)) {
      console.log(`You have issue ${issue.number}: ${issue.title}`);
      console.log(`Read it: gh api repos/guplem/Terra-Imperii/issues/${issue.number} --jq .body`);
      console.log(
        `Read its comments: gh api "repos/guplem/Terra-Imperii/issues/${issue.number}/comments?per_page=100"`,
      );
      if (now === "quiet")
        console.log("Another agent began it. Look for its branch or PR, and go on from there.");
      process.exit(0);
    }
    console.log(`Another agent took issue ${issue.number} at the same moment.`);
  } else if (wanted) {
    console.log(
      now === "taken"
        ? `An agent works on issue ${wanted} already. If that is you, go on. If not, take another one.`
        : now === "unchecked"
          ? `Issue ${wanted} waits for the check of the person. Never work on it. Only the person takes the label away.`
          : `Issue ${wanted} is not free: ${now}. Its page shows what it waits for.`,
    );
  }
}
if (wanted && list.length === 0) console.log(`Issue ${wanted} is closed, or it does not exist.`);
if (!wanted) {
  console.log("No issue is free now. Stop here, and tell the person.");
  for (const issue of issues.filter((one) => state(one) === "quiet"))
    console.log(`Quiet for 12 hours, so perhaps abandoned: #${issue.number} ${issue.title}`);
}
process.exit(1);
