---
name: create-issue
description: Create a clear GitHub issue that an agent can implement later. Use when the person asks to create, file or open an issue, or when work on a change meets something larger that must wait.
---

# Create an issue

An issue states a goal, and it shows which parts the person decided and which parts an agent chose. An agent that knows only this repository must be able to do it.

## 1. Does it earn an issue?

A request of the person always does. The person wants a short list with only work that is worth the time. So for each thing that you found yourself, take the first line that fits:

1. **You can repair it in the change that you make now,** in less than about an hour: repair it there. A failing check always belongs here, also a test that fails by chance.
2. **A player would not notice it,** or it helps only the tools: leave it. Say it in one line in the PR.
3. **A small fault that a player sees:** add one line to the open list of small faults (search for "one cleaning round"), with the place and how to see it. When no such list is open, create one.
4. **It belongs to the goal of an open issue:** add it there, as an assumption of an agent. Never add what comes from a waiting issue.
5. **Only the rest gets an issue:** it needs some hours or a decision, and a player gains much by it, or the game stops or loses work.

When more than 60 issues are open, join or close one before you create one.

## 2. Prepare

1. Read the code, the docs and the issues that it touches. Look for a duplicate by meaning, also in the closed ones. Read their comments too.
2. Find the wish behind the words, and the other places where it is true.
3. Sort each open choice:
   - **The code or the product brief answers it:** decide it, and name the source.
   - **It changes what the person gets:** ask, when somebody can answer. Ask one question at a time, as a concrete case: "X happens. Should Y happen?" Offer real answers. Stop when the answers no longer surprise you. When nobody can answer, choose what the person most likely wants.
   - **The goal is reached either way:** leave it to the implementer, and do not write it.
4. Make one issue for each result that somebody can check alone. Two wishes that need the same system are one issue. A piece that is too large for one agent becomes two.

## 3. Write

**Title:** `Bug:`, `Feature:`, `Improvement:` or `Task:`, and then the result in plain words.

**Body,** without the parts that have nothing in them:

- One line that says what the player gets.
- **Context:** what happens now and why it matters, with true files and issues. A bug has the steps to see it. A cause that you did not prove is a guess, and you say so.
- **What the person decided:** only what the person said, in their meaning.
- **Assumptions, written by an agent. Check them:** each choice that you made.
- **Notes for the implementer:** what in the code would break the goal.
- **Done when:** what somebody can see at the end, not steps of the work. Cover each decision.

## 4. Labels and order

- **Origin:** `waiting-for-human-check` on each issue that the person did not ask for, from its first moment. Leave it out only when the person asked for the issue, also when an agent wrote the text. `make-change` never takes an issue with this label, and only the person takes it away. A report of a player from the game gets it by itself.
- **One priority,** by what the game loses without it:
  - `priority: high`: only what can change how the game plays at its core, such as pay, work, needs and the growth of the city.
    Deals and diplomacy with the neighbors are high too, but later: give them the milestone "Neighbors, after the core".
    Each other high issue gets the milestone "One deep city" or "Version 1".
    `next-issue` takes the milestones in the order of their numbers, and an issue with no milestone comes after all of them.
  - `priority: medium`: it adds something for the player, but the core stays the same.
  - `priority: low`: looks, small visual faults, new civilizations, and what a player would hardly miss.
  - About a quarter is high. When all are high, none is. The words of the person win over this.
- `requires-human-intervention` when only the person can do the next step. `later` when it must wait for a later time of the project.
- **A real block** goes into GitHub, not only into the text: `gh api -X POST repos/guplem/Terra-Imperii/issues/<n>/dependencies/blocked_by -F issue_id=$(gh api repos/guplem/Terra-Imperii/issues/<blocker> --jq .id)`. Two issues that touch the same file do not block each other.

## 5. Check it

Read the issue again against the code and the words of the person. For a large one, let one sub-agent read only the issue and the code. It looks for a missing or wrong decision, an assumption that looks like a decision of the person, and a false claim about the code. Correct what is valid. Then tell the person the assumptions that matter most.

## 6. Keep the other issues true

A new decision of the person can make an older open issue wrong or unclear. Look for these issues by meaning, not only by their words.

- **The issue now says something false:** correct its description. Say there what changed, and who decided it.
- **It is only less clear:** add a short comment with the new direction and a link.
- **An agent works on it now** (`auto-developing`): leave the description, and write a comment on its PR, or on the issue when it has no PR.
