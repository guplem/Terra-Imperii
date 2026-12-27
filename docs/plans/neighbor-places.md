# Issue 497: where each neighbor lives

**The wish:** the place of a neighbor is a discovery. A player who wants to can see it, or decide it.

## Rules

- `NeighborSite.Find` gives all places of a land, in a fixed order. Place 1 is the best one.
- `NeighborChoice` gets `Place` (0 is chance), `Luck` and `IsSecret`. With no luck, the first free place counts, as before. So old saves, tests and the league stay the same.
- `NeighborSeats` gives each neighbor its place: first the numbers, then the known ones, then the secret ones. So a secret one never moves a mark that the player sees.
- Chance takes only places that people can walk to for trade, while one of these is free. Measure how far that is.
- Step 39 of the saves.

## The page

- One row for each neighbor in `GameSetup.OfNeighbor`: unknown, known, 1 to 5. More than five options, so it has arrows.
- A land offers only its own places. A number that it does not have counts as "known" there.
- Two neighbors change places. A number that the player only passes by changes nobody.
- The page keeps the luck of each neighbor, also when another one goes away. The secret luck is not the known luck.
- Marks: the same places of the marks for each choice, so nothing moves and nothing tells a secret.
- Numbers stand on the map while a neighbor has a number. A click on one does the same as the arrows.
- On a map to explore, the marks do not avoid what the player cannot see.

## Proof

- Ten games on Latium, robot games, three years on each place of each real map, times before and after, pictures.
