// What people gather and hunt, for the web page.

import { loop, type Item } from "./showcase-item.ts";

export const gather: readonly Item[] = [
  {
    ...loop,
    name: "gather",
    // The first summer. Somebody goes to a full bush, bends down and picks.
    options: ["--seed=2", "--play-for=1050", "--time=11"],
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
  {
    ...loop,
    name: "hunt",
    // A hunter of the camp comes near the deer and throws the spear. The others run away.
    options: ["--scene=hamlet", "--hunt=Deer", "--time=9"],
    steps: [
      "roofs closed",
      "speed 4",
      "until stalks:21 200",
      "speed 1",
      "until doing:Throw 60",
      "view doing:Throw 12 62 15",
      "wait 5.5",
    ],
    isMiddle: true,
    video: { seconds: 5, rate: 1300, mostKilobytes: 1300 },
  },
];
