# The web page

The page is the showcase of the game: it makes somebody want to play. It is no manual and no list of all features.

## What belongs here

A feature gets a place when it passes at least one of these, and a player understands it in one picture and two sentences:

- **It makes this game special:** each citizen is a person, you live as one of them, each log has a carrier.
- **It is new or curious:** a canal that you draw, a grave that tells a life.
- **It is what somebody looks for** in a calm city builder: seasons, trade, a happy town.

Stay out: a better panel, a repaired fault, a rule of balance, an option, and everything that each game has.

**The page tells themes, and not single features.** It has at most 12 themes, and each one has at most five pictures in a carousel. A new feature is a new picture in its theme, or it takes the place of the weakest one.

- The most important themes stand at the top, and the most striking picture of a theme comes first.
- The words of a theme say what the game can do at large. They are for calm players, builders, people who like numbers and people who like some war.
- The line below a picture is one short sentence about what the player can do or feel. It is never an instruction for the mouse.
- Write the Spanish as a Spanish person says it. A translation word by word is a fault.

**Films.** The film behind the title has no control, so it moves slowly. The trailer has its large play button. Each other film is its own button: a click on it pauses it, and no button stands outside it. Only one film moves at a time. For a visitor who asks for less movement, none starts alone.

The page never promises what the game cannot do today. A plan carries `data-soon`, and it goes away with the feature.

## How it is made

- `index.html` has the English texts and `spanish.js` the Spanish ones. Change both.
- **All pictures, films and the trailer come from the real game with one command.** `scripts/lib/showcase-list.ts` has one entry for each: how the game starts, what the robot does, where the camera stands. Nobody records by hand.
- An entry with `clips` shows some moments one after the other, such as the wheat, the mill and the oven.
- Look at ten pictures of a film in a row. It must show what its line says, also with no words.
- `bun run showcase <name>` makes one again, and `bun run showcase` makes all of them. It needs ffmpeg and a graphics card. Then open `captures/showcase/sheet.jpg` and look at each one: nobody stands before the camera, nothing floats or crosses, and the light is good.
- **In the PR of a change:** `bun run showcase <name>`, look, then `bun run site-media --upload`, and commit the pictures and `site/media.json` in the same PR.
- **After a merge, for all of them:** `bun run showcase` in a fresh copy of `main`, look, then `bun run showcase --publish`. It uploads the films and opens its own PR.

## When to record again

- **What the page shows is wrong now,** such as a panel that has another look: record that entry in the same PR.
- **The look of the whole game changed** (light, trees, people, interface): record all, after the merge, in a fresh copy of `main`.
- **Else leave the films as they are.** A film that is a little old but true is good.
- **No graphics card:** add or change the entry in the list, and put the label `needs-recording` on the PR. A part that exists keeps its old film. A new part waits: the page gets it together with its film. An agent on a computer with a graphics card finds them with `gh pr list --state all --label needs-recording`, records all at once, adds the new parts to the page, and takes the labels off.
- The trailer changes only when a scene is false, or when a new feature is one of the five best of the game.

After a publication, open the live page once in the size of a computer and of a phone, in both languages.
