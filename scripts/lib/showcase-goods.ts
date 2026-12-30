// The way of the bread and of the clothes on the web page, from the land to the finished thing.

import { flock, loop, quiet, workTown, type Item } from "./showcase-item.ts";

const day = [...workTown, "--time=10.5"];
const street = (stage: string): string[] => [
  `--scene=${stage}`,
  "--citizens=30",
  "--neighbor=0",
  "--time=10.5",
];

export const goods: readonly Item[] = [
  {
    ...loop,
    name: "bread",
    options: day,
    steps: [],
    clips: [
      {
        // One person cuts the last wheat, and another one sows the new.
        seconds: 5,
        options: [...day, "--play-for=960"],
        steps: ["roofs closed", "until doing:Harvest 60", "view doing:Harvest 6 120 26", "wait 5.5"],
      },
      {
        // The roof of the mill stays closed, because the miller does not stand at the beam. Somebody brings the flour out.
        seconds: 3.4,
        options: [...day, "--play-for=1050"],
        steps: [
          "roofs closed",
          "picture off",
          "speed 4",
          "until carries:Flour 200",
          "speed 1",
          "picture on",
          "view carrier:Flour 11 40 22",
          "wait 2.8",
        ],
      },
      {
        seconds: 5,
        options: [...day, "--play-for=200"],
        steps: [
          "picture off",
          "until doing:Bake 60",
          "wait 2",
          "picture on",
          "view doing:Bake 9 36 48",
          "wait 5",
        ],
      },
    ],
    video: { seconds: 11, rate: 1500, mostKilobytes: 2100 },
  },
  {
    ...loop,
    name: "wool",
    options: flock,
    steps: [],
    clips: [
      {
        seconds: 6,
        options: flock,
        steps: ["roofs closed", "wait 1", "view flock 10.5 60 14", "wait 6.5"],
      },
      {
        seconds: 5.7,
        options: [...day, "--play-for=1050"],
        steps: ["until doing:Weave 60", "view doing:Weave 6.5 36 48", "wait 5.5"],
      },
    ],
    video: { seconds: 10, rate: 1300, mostKilobytes: 1700 },
  },
  {
    // The same street in the village, in the town and with roofs of red tiles. The camera stays, so only the houses change.
    ...loop,
    name: "street",
    options: street("mud"),
    steps: [],
    clips: ["mud", "timber", "brick"].map((stage) => ({
      seconds: 4,
      options: street(stage),
      steps: [...quiet, "roofs closed", "view ground:2,0 44 28 34", "wait 5"],
    })),
    video: { seconds: 9, rate: 1300, mostKilobytes: 1700 },
  },
];
