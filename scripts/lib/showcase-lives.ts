// The lives of the people on the web page, and how the player leads them.

import { loop, panels, quiet, workTown, type Item } from "./showcase-item.ts";

// The harvest of the first summer. The robot selects a woman in the field, and it is the same one in each clip.
const harvest = [...workTown, "--play-for=1020", "--size=1280x720"];
const farmer = [
  ...quiet,
  "click part:WishClose",
  "until doing:Harvest 60",
  "view doing:Harvest 7.5 120 34",
  "key Space",
  "wait 0.5",
  "click doing:Harvest",
  "expect some:1",
  // Away from the houses, else a ring lies around one of them.
  "move 380,600",
];
// Nobody looks at the hours between two clips, so they need no picture.
const evening = ["key Space", "picture off", "speed 20", "until does:Eat 120"];
const atHome = ["speed 1", "picture on"];

// She fetches an axe first. Without it, the hint says that the work is slow.
const cutter = {
  options: ["--scene=village", "--citizens=16", "--time=16.5", "--size=1280x720"],
  steps: [
    "key Space",
    "wheel -4",
    "wait 1",
    "notices closed",
    "click free-hands",
    "key T",
    "expect leading",
    "wait 1",
    "walk door:Store 0.5",
    "choose Take:StoneAxe",
    "key E",
    "wait 2.5",
    "walk my-tree 1.1",
    "expect offer:Chop",
    "wait 1.6",
    "key E",
  ],
};

// Two huts of the village are not ready, so the builders stand near the wood.
const builders = {
  options: ["--scene=village", "--citizens=30", "--time=16.5", "--play-for=55", "--size=1280x720"],
  steps: [...quiet, "click part:GoalClose", "wait 3", "view ground:-34,0 32 100 38", "wait 1"],
};

export const lives: readonly Item[] = [
  {
    ...panels,
    name: "follow",
    options: harvest,
    steps: farmer,
    clips: [
      { seconds: 7.6, options: harvest, steps: [...farmer, "key F", "key Space", "wait 7.7"] },
      {
        seconds: 4,
        options: harvest,
        steps: [...farmer, ...evening, ...atHome, "view selected 6.5 216 60", "wait 4"],
      },
      {
        seconds: 4.4,
        options: harvest,
        steps: [
          ...farmer,
          ...evening,
          "until does:Sleep 60",
          ...atHome,
          "view selected 6.5 300 60",
          "wait 4.4",
        ],
      },
    ],
    video: { seconds: 13.8, rate: 1300, mostKilobytes: 2500 },
  },
  {
    ...loop,
    name: "family",
    // The children sleep. The last one comes home, lies down, and the light goes out.
    options: ["--scene=town", "--citizens=100", "--play-for=1629"],
    steps: ["view ground:65,-7.6 6 200 62", "wait 17"],
    video: { seconds: 13, rate: 1500, mostKilobytes: 2000 },
  },
  {
    ...panels,
    name: "control",
    ...cutter,
    clips: [
      { seconds: 7.6, ...cutter, steps: [...cutter.steps, "wait 2.6"] },
      { seconds: 6, ...cutter, steps: [...cutter.steps, "until falls 90", "wait 6.4"] },
    ],
    video: { seconds: 12, rate: 1500, mostKilobytes: 2400 },
  },
  {
    ...panels,
    name: "send",
    options: builders.options,
    steps: [
      ...builders.steps,
      "drag 250,250 1000,560",
      "wait 0.8",
      "move tree",
      "wait 2",
      "right tree",
      "wait 11",
    ],
    video: { seconds: 13, rate: 1200, mostKilobytes: 2200 },
  },
  {
    ...panels,
    name: "job",
    options: builders.options,
    steps: [
      ...builders.steps,
      // The builder at the hut that no panel covers.
      "click 763,462",
      "wait 1.2",
      "move WoodCamp",
      "wait 2.4",
      "right WoodCamp",
      "wait 8.5",
    ],
    video: { seconds: 11, rate: 1200, mostKilobytes: 1900 },
  },
];
