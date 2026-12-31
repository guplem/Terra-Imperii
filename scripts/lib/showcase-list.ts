// Everything that the web page and the README show. `bun run showcase` makes these files again from the real game.
//
// A new feature of the page is one new entry. The game runs in a town, a robot does the `steps` (see
// src/Game/Play/Robot.cs), and Godot writes a video with a fixed step for each picture. A picture is the last moment of
// that video. A loop is its last `seconds`, and its end fades into its start.

import { flock, loop, picture, town, type Item } from "./showcase-item.ts";
import { gather } from "./showcase-gather.ts";
import { goods } from "./showcase-goods.ts";
import { lives } from "./showcase-lives.ts";
import { neighbors } from "./showcase-neighbors.ts";
import { pets } from "./showcase-pets.ts";
import { year } from "./showcase-year.ts";

const crossing = ["--scene=crossing", "--bridge=350", "--citizens=16", "--time=16"];
// The work of the day is over, so people come from the whole town.
const market = ["--scene=town", "--citizens=100", "--seed=1", "--play-for=540", "--time=16.5"];
// The plate of the first steps covers the town.
const noPlate = ["click part:HintSkip", "wait 1", "click part:GoalClose"];

export const showcase: readonly Item[] = [
  {
    name: "trailer",
    kind: "trailer",
    // The trip of the benchmark. src/Play/Benchmark holds its places and hours.
    options: ["--benchmark=1"],
    steps: [],
    // The trip sees no work from near, so these scenes show it. The camera of each one moves a little, as in the trip.
    scenes: [
      {
        at: 25,
        seconds: 4.5,
        options: crossing,
        steps: [
          "roofs closed",
          "view bridge 16 292 20",
          "until doing:Build 200",
          "wait 4",
          "glide bridge 12.5 306 18 6.3",
        ],
      },
      {
        at: 29,
        seconds: 6,
        options: flock,
        steps: ["roofs closed", "wait 6", "view flock 13 52 13", "wait 1", "glide flock 10 66 13 7"],
      },
      {
        at: 34.5,
        seconds: 5,
        options: market,
        steps: [
          "roofs closed",
          "view Market 15.5 332 17",
          "until guests:6 200",
          "wait 1",
          "glide Market 12.5 345 18 6",
        ],
      },
      {
        at: 39,
        seconds: 5,
        options: ["--scene=town", "--citizens=100", "--play-for=200", "--time=17.4"],
        steps: [
          "speed 4",
          "until doing:Bake 240",
          "speed 1",
          "view doing:Bake 12 48 43",
          "wait 1",
          "glide doing:Bake 9.6 60 46 5.5",
        ],
      },
      {
        at: 50,
        seconds: 5,
        // The family of the film `family`, in the snow.
        options: ["--scene=town", "--citizens=100", "--play-for=1630", "--season=0.87"],
        steps: ["view ground:65,-7 7.6 188 58", "wait 1", "glide ground:65,-7 6.2 202 62 6"],
      },
    ],
    width: 1280,
    quality: 78,
    mostKilobytes: 200,
    video: { seconds: 60, rate: 1500, mostKilobytes: 14_000 },
  },
  {
    ...loop,
    name: "hero",
    // The low sun lights the trees at the river and the whole town behind them.
    options: [...town, "--time=17.3"],
    steps: ["view ground:-48,-30 67 303 14", "wait 11"],
    width: 1920,
    quality: 80,
    mostKilobytes: 600,
    // The first thing that a visitor sees must be sharp on a large screen. It loads after the page.
    video: { seconds: 10, rate: 3600, mostKilobytes: 5000 },
    isWide: true,
    isShared: true,
  },
  {
    ...picture,
    name: "citizen",
    options: ["--scene=town", "--citizens=100", "--play-for=110", "--time=16.5", "--look=0,-4,20,60,22"],
    steps: [
      ...noPlate,
      // The time stands still for the click, so the person cannot walk away from the mouse.
      "pause on",
      "wait 1",
      "click person",
      "expect some:1",
      "pause off",
      // Else a ring around a house shows that the mouse is on it.
      "move 700,560",
      "wait 7",
      // The person walks, so the camera goes there at the end.
      "view selected 12 330 30",
      "wait 1",
    ],
    width: 1400,
    quality: 66,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "grave",
    // The oldest people die at the end, so their graves tell what they did in the city.
    options: ["--scene=town", "--citizens=60", "--deaths=8", "--play-for=250", "--time=16.5"],
    steps: [
      ...noPlate,
      // The news and the line about the sound would lie over the calm picture.
      "notices closed",
      "wait 6",
      "until meets:grave 60",
      "view grave 11 25 25",
      "wait 1",
      "click grave",
      "wait 2",
    ],
    width: 1400,
    quality: 66,
    languages: ["en", "es"],
  },
  {
    ...loop,
    name: "body",
    options: ["--scene=crossing", "--bridge=1000", "--citizens=16", "--play-for=500", "--time=16.8"],
    // A person walks over the bridge, first with the camera behind them and then through their eyes.
    steps: [
      "wait 1",
      "view ground:0,8 40 0 50",
      "click free-hands",
      "key T",
      "expect leading",
      "wait 1.2",
      "walk bridge:0,12 0.6",
      "aim bridge:0,-14",
      "wait 0.5",
      "hold W 8 V 3.6",
      "expect first-person",
    ],
    video: { seconds: 7, rate: 1500, mostKilobytes: 1700 },
  },
  {
    ...loop,
    name: "market",
    options: market,
    steps: ["roofs closed", "view Market 13.5 340 18", "until guests:6 200", "wait 9"],
    video: { seconds: 9, rate: 1000, mostKilobytes: 1300 },
  },
  {
    ...loop,
    name: "bridge",
    options: crossing,
    // A man stands a long pile up in the river and hits it in.
    steps: ["roofs closed", "view bridge:0,1.5 12 300 20", "until doing:Build 200", "wait 12.7"],
    video: { seconds: 8, rate: 1700, mostKilobytes: 1800 },
  },
  {
    ...loop,
    name: "land",
    options: ["--scene=hamlet", "--hunt=Deer", "--life=now", "--time=8.5"],
    // Deer eat between the wood and the village. The hunters are still far from them.
    steps: ["until stalks:75 60", "view game 19 62 13", "wait 11"],
    isMiddle: true,
    video: { seconds: 9, rate: 1000, mostKilobytes: 1300 },
  },
  {
    ...picture,
    name: "lands",
    // The page of a new game. The large map and its marks need a moment.
    options: ["--menu=1", "--time=16"],
    steps: [
      "click menu.new",
      "wait 2",
      "click menu.neighbors.add",
      "wait 0.3",
      "click menu.neighbors.add",
      "wait 0.3",
      // In the fog, the map does not tell where the neighbors start.
      "wheel -8",
      "wait 0.3",
      "click setup.more",
      "wait 0.3",
      "wheel -20",
      "wait 0.3",
      "click menu.setup.sight.all",
      "wheel 40",
      "click menu.place.athens",
      "wait 12",
    ],
    width: 1400,
    quality: 72,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "zones",
    // A quarry in the hand over the rich heart of a zone, so the ground shines and the plate says the speed.
    options: ["--time=16", "--neighbor=0", "--size=1280x720"],
    steps: [
      "wait 1",
      "key B",
      "key Tab",
      "key Tab",
      "key W",
      "view ground:256,152 100 20 46",
      "move ground:256,152",
      "wait 3",
    ],
    width: 1400,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "canal",
    // The village of a dry land. Its canal goes from the river to the field, and only the ground near the water is green.
    options: ["--map=alexandria", "--time=16.8", "--season=0.3", "--play-for=100"],
    steps: ["view ground:57,0 45 118 21", "wait 3"],
  },
  {
    ...picture,
    name: "explore",
    // The river and the woods end where nobody was yet.
    options: ["--vision=explore", "--scene=town", "--citizens=60", "--play-for=300", "--time=16"],
    steps: ["view ground:0,0 160 330 27", "wait 6"],
  },
  {
    ...picture,
    name: "wish",
    // The first wish of the town, just after its goals.
    options: ["--scene=town", "--citizens=60", "--play-for=630", "--time=16.5"],
    steps: [
      "click part:HintSkip",
      "until wishes:3 60",
      "click part:Wish0",
      "expect wish:1",
      "view ground:0,0 45 20 20",
      "wait 8",
    ],
    width: 1400,
    quality: 66,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "achievements",
    options: [...town.slice(0, 2), "--play-for=2250", "--time=16.5", "--look=-8,2,40,40,24"],
    steps: ["wait 1", "key Esc", "click menu.achievements", "wait 0.5"],
    width: 1400,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "life",
    // One year, so the charts have a harvest and a winter.
    options: [...town.slice(0, 2), "--play-for=3750", "--time=16.5", "--look=-8,2,40,40,24"],
    steps: ["wait 8", "key L", "click part:LifeFood", "click part:TimeYear", "wait 1"],
    width: 1400,
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "knowledge",
    // A young city that works, so the page has known pieces, some that are half done, and a choice for the school.
    options: [
      "--scene=hamlet",
      "--citizens=30",
      "--knows=Mortar,Millstones,Wedges",
      "--play-for=600",
      "--time=16.5",
      "--size=1280x720",
    ],
    steps: [
      "notices closed",
      "wait 1",
      "key K",
      "wait 0.5",
      "click part:PieceBricks",
      "expect piece:Bricks",
      "wait 0.5",
      "click part:Practice",
      "move 1100,400",
      // The words about the music key go away.
      "wait 5",
      "expect study:ClayDug",
    ],
    width: 1400,
    languages: ["en", "es"],
  },
  ...gather,
  ...goods,
  ...lives,
  ...neighbors,
  ...pets,
  ...year,
];
