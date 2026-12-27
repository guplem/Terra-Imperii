// The picture of the dogs and cats on the web page.

import { picture, type Item } from "./showcase-item.ts";

export const pets: readonly Item[] = [
  {
    ...picture,
    name: "pets",
    // A Roman strokes the dog that follows her. The dog comes to the hand first.
    // Earlier, the carriers of the first day stand before the camera.
    options: ["--scene=village", "--play-for=120", "--time=10"],
    steps: [
      "until pet:WatchDog:friend 60",
      "key Space",
      "view dog-friend 12 40 50",
      "wait 0.5",
      "click dog-friend",
      "key Space",
      "key T",
      "wait 2",
      "until pet:friend 60",
      "wait 3",
      "walk pet:friend 1.1",
      "aim pet:friend",
      "choose Pet",
      "key E",
      "until pet:Greet 8",
      "wait 1.6",
    ],
    width: 1400,
  },
];
