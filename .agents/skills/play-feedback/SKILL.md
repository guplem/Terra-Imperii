---
name: play-feedback
description: Turn feedback of the person about the game into good GitHub issues. Use when the person played and tells what they liked, missed or did not understand, or has an idea for the game, often several wishes in one message. It writes no code. Not for a request to change something now (make-change), and not for one issue that is already clear (create-issue).
---

# Turn feedback into issues

The person makes the game of their dreams, and other agents build it from your issues. So each issue must carry what they truly want.

1. **Understand.** What do they want, why, and how do they imagine the finished game? A solution that they name is an idea, not an order.
2. **Look at the real game first:** the code on `main`, the screen, `docs/product.md` and the open issues. Say where the game differs from what they think. A screenshot with the text of F3 has two lines of options for `bun run capture`, to see the same place in the same land at its start.
3. **Ask several agents** with different views, such as a player, the rules in the code and the balance. When a number matters, measure it in a copy. For a small wish, think alone.
4. **Propose the simplest way.** When it shows on the screen, draw a mockup or try it in a copy of the game, and send the picture.
5. **Ask only what changes the result.** Few questions, each with a concrete case and your advice. What is clear goes on without waiting.
6. **Write the issues** with the skill `create-issue`, or change the ones that exist. Keep what the person decided apart from what you assume. Put the picture in the issue.
7. **Repair the other open issues** that are now false. When an issue has the label `auto-developing`, change nothing in it, and write a comment there or in its pull request.
8. **Let another agent review** the issues against the code and the words of the person. Correct what is valid.
9. **Report in few words:** a table of the issues, what you assumed, and the questions that are left.

**A picture for an issue:** commit it to your own branch in `docs/mockups/`, push, link it by that commit, and delete it in the next commit. Never delete or force-push that branch.

## What this person likes

Use it before you ask. When an answer teaches you something new and general, add it here.

- Few systems, all with the same shape, and no exceptions.
- Simple words, and an icon always with its name.
- Real numbers and statistics that everybody understands. No hidden rule, and no abstract points.
- Begin with the least, and add only what is missed. But an exact number or a slider is better than three vague steps.
- A general value for all, and an own value for one place when the player wants it.
- Teach a small action when it becomes possible and useful. Then be quiet.
