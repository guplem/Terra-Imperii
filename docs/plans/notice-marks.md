# Plan: remove a notice, pin it, and give each one its time (#544)

1. `NoticeList` (`src/Play`) keeps one record for each row: its played seconds, its pin and its ✕.
2. Time of play comes from the game as seconds with no pause. So the speed of the time changes nothing.
3. The list keeps a row when the rules stop to offer it by age. It drops it when an event takes it back.
4. A problem has a stable identity (its kind), so a ✕ holds while the problem goes on.
5. The header of the save keeps the pins and the ✕ (`SaveHeader.Notices`).
6. The plate gets a pale ✕ and a pin (`NoticeStack`).

Decisions of an agent:

- A problem that ended returns after one minute at the earliest. This is the margin against blinking. A danger returns at once.
- After a load, a row with a time that nobody pinned or removed starts its time again.
