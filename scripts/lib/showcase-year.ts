// The pictures of the section "The same town, another light" of the web page.

import { picture, town, type Item } from "./showcase-item.ts";

export const year: readonly Item[] = [
  {
    ...picture,
    name: "autumn",
    options: [...town, "--time=17.6", "--season=0.62", "--look=-20,0,55,110,22"],
    steps: ["wait 3"],
  },
  {
    ...picture,
    name: "dawn",
    // The mist is strong at sunrise.
    options: ["--time=6.3", "--look=0,0,58,340,16"],
    steps: ["wait 3"],
  },
  {
    ...picture,
    name: "bakery",
    options: ["--scene=town", "--citizens=100", "--play-for=200", "--time=16.5"],
    steps: ["speed 4", "until doing:Bake 240", "speed 1", "view doing:Bake 11.5 292 42", "wait 3"],
  },
  {
    ...picture,
    name: "people",
    options: [...town, "--time=9.5"],
    steps: ["roofs closed", "wait 24", "view ground:0,-1.5 12.4 60 13", "wait 3"],
  },
  {
    ...picture,
    name: "night",
    options: [...town, "--time=21.8", "--look=0,0,50,20,32"],
    steps: ["wait 3"],
  },
  {
    ...picture,
    name: "winter",
    options: [...town, "--time=11", "--season=0.87", "--look=-10,-2,38,30,18"],
    steps: ["wait 3"],
  },
];
