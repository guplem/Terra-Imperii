// What people gather by hand, for the web page.

import { type Item } from "./showcase-item.ts";

export const gather: readonly Item[] = [
  {
    kind: "loop",
    width: 1280,
    quality: 74,
    mostKilobytes: 200,
    name: "gather",
    // The first summer. Somebody goes to a full bush, bends down and picks.
    options: ["--seed=2", "--play-for=700", "--time=11"],
    steps: [
      "click free-hands",
      "view wild:BerryBush 16 30 35",
      "right wild:BerryBush",
      "until doing:Gather 90",
      "key Esc",
      "view wild:BerryBush 6 50 20",
      // Away from the bush, else a ring lies around it.
      "move 60,60",
      "wait 1",
      "glide wild:BerryBush 5 34 18 7",
    ],
    video: { seconds: 6, rate: 1000, mostKilobytes: 1300 },
  },
];
