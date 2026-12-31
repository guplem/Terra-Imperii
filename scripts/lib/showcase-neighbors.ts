// The other cities, the fights and the other players on the web page.

import { loop, panels, picture, quiet, type Item } from "./showcase-item.ts";

export const neighbors: readonly Item[] = [
  {
    ...picture,
    name: "neighbors",
    // More than one year, so the towns met each other. A longer time would win the game and show another page.
    options: ["--scene=town", "--citizens=60", "--neighbor=3", "--play-for=5400", "--time=16.5"],
    steps: [
      // The town can finish a branch of the achievements in this time.
      "wins off",
      "wait 1",
      "key N",
      "wait 0.5",
      "click part:SeeCity",
      "wait 1.5",
      // The houses go to the right, beside the page.
      "hold A 0.45",
      "wait 0.6",
      "key N",
      "wait 1",
    ],
    width: 1400,
    quality: 72,
    languages: ["en", "es"],
  },
  {
    ...loop,
    name: "neighbor",
    // The first messenger of the neighbor waits at our square. A click opens the page with the answers. The small window makes the words larger.
    options: [
      "--scene=town",
      "--also=Square",
      "--citizens=60",
      "--play-for=60",
      "--time=16.8",
      "--size=1440x810",
    ],
    steps: [
      "speed 40",
      "until coming:30 200",
      "speed 1",
      "lessons known",
      "wait 1",
      "move 800,740",
      "picture off",
      "until messenger:Greet 120",
      "picture on",
      // Where the messenger stands is not the same in each version, so the camera looks for the person.
      "view messenger 11 0 20",
      "wait 4",
      "move messenger",
      "click messenger",
      // Else a ring around the square shows that the mouse is on it.
      "move 800,740",
      "expect part:AnswerWelcome",
      "wait 8",
    ],
    video: { seconds: 10, rate: 1000, mostKilobytes: 1700 },
    languages: ["en", "es"],
  },
  {
    ...picture,
    name: "deal",
    // Wood for peace. The window says before the click what they will answer.
    options: [
      "--scene=hamlet",
      "--also=Square",
      "--citizens=30",
      "--play-for=60",
      "--time=16.5",
      "--size=1280x720",
    ],
    steps: [
      ...quiet,
      "speed 40",
      "until messenger:Greet 90",
      "speed 1",
      "key N",
      "wait 0.3",
      "click part:TalkButton",
      "wait 1",
      "click part:AnswerWelcome",
      "speed 40",
      "until trust:4 60",
      "speed 1",
      "key N",
      "wait 0.3",
      "click part:DealsButton",
      "wait 0.5",
      "click part:AddGive",
      "wait 0.3",
      "click part:PutWood",
      "wait 0.3",
      "click part:MoreGiveWood",
      "wait 0.3",
      "click part:AddGet",
      "wait 0.3",
      "click part:PutPeace",
      "wait 0.3",
      // The talk took the camera to the square. The picture shows the town.
      "view ground:0,0 55 0 40",
      "move 900,600",
      "wait 6",
    ],
    width: 1400,
    quality: 72,
    languages: ["en", "es"],
  },
  {
    ...loop,
    name: "battle",
    // Soldiers of the neighbor cross the river, and ours meet them on the bank.
    options: ["--raid=6", "--neighbors=30", "--citizens=30", "--time=17"],
    steps: [
      "picture off",
      "wait 1.5",
      "speed 20",
      "until raid:Gather 60",
      "speed 1",
      "recruit 8",
      "key Z",
      "until soldiers:5 5",
      "speed 5",
      "until armed:4 60",
      "key V",
      "click Store",
      "until raid:March 200",
      "speed 5",
      "until foes:5 200",
      "speed 1",
      "army",
      "attack 40",
      // Else a circle lies around each of our soldiers.
      "key Esc",
      "until doing:Strike 60",
      "picture on",
      "view doing:Strike 13 40 26",
      "wait 10",
    ],
    // It ends before somebody falls, because the page is calm.
    video: { seconds: 9, rate: 2000, mostKilobytes: 2600 },
  },
  {
    ...picture,
    name: "defend",
    // Two people fight with the rules of the game, and one of them holds up the shield.
    options: ["--duel=Fight", "--time=17.2", "--size=1280x720"],
    steps: ["wait 2.7"],
  },
  {
    ...panels,
    name: "together",
    // From the street up to the whole land, with the cities of two neighbors.
    options: [
      "--scene=town",
      "--citizens=100",
      "--play-for=60",
      "--time=17",
      "--neighbor=2",
      "--shared=yes",
      "--player=Livia",
      "--size=1280x720",
    ],
    steps: [
      "until players:2 240",
      ...quiet,
      // The names of the players show the address of this computer when the mouse lies on them.
      // The middle of the view is a street, so no ring lies around a house.
      "move 640,360",
      "view ground:-8,2 30 40 26",
      "wait 4",
      "glide ground:0,0 700 40 65 9",
      "wait 2.5",
    ],
    guest: {
      options: ["--menu=1", "--player=Marcus"],
      steps: ["click menu.together", "until cities:1 120", "click together.join-row", "reload", "wait 300"],
    },
    video: { seconds: 13, rate: 1800, mostKilobytes: 3200 },
  },
];
