# Plan of #306 (and #319 inside it)

**Wish of the person:** before each click, know what it will do and what follows from it. With several actions, choose.

1. **Rule** (`src/Sim/Work/FirstLoad.cs`): who cuts a tree by order carries the first load: home when it lacks wood, else to the nearest site or store. The order is a `Chop` with `Good = Wood`, so saves and messages stay the same.
2. **Words** (`src/Play/Orders/DeedWords.cs`): a `Response` becomes a title, a consequence and "once / from now on / go". The words come from the orders themselves, so they cannot say another thing.
3. **When** (`src/Play/Orders/Preview.cs`): after 0.15 s on one target, at most five questions in a second.
4. **Label** in `PointerWords`, marks on the other trees in `Marks`.
5. **List** (`src/Play/Orders/DeedMenu.cs`, `src/Game/Interface/DeedList.cs`): a hold of 0.25 s. At most six rows. A row that is no longer possible turns grey.
6. **Take**: good, amount, place. The pointer says "Bring 2 logs to...".
7. A robot game, pictures, `docs/`.

Decisions of an agent: the assumptions of the two issues hold.
