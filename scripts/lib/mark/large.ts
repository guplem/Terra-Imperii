// The mark for 64 pixels and more: the coin in relief with its light.
import { coinRelief } from "./coin.ts";
import { type Color, lightOf, lightRelief } from "./metal.ts";
import { soften } from "./relief.ts";

export interface Coin {
  readonly bright: string;
  readonly dark: string;
  readonly ground: string;
  /** The color of the table under the coin. Without it, the coin has nothing around it. */
  readonly table?: string;
}

/** A picture as light. Four numbers for each place: the color times the cover, and the cover. */
export interface Light {
  readonly size: number;
  readonly values: Float32Array;
}

export function drawCoin(size: number, coin: Coin): Light {
  const reach = coin.table === undefined ? 1.02 : 1.16;
  const metal = {
    bright: lightOf(coin.bright),
    dark: lightOf(coin.dark),
    ground: lightOf(coin.ground),
  };
  const values = lightRelief(coinRelief(size, reach), metal);
  if (coin.table !== undefined) layTable(values, size, reach, lightOf(coin.table));
  return { size, values };
}

function layTable(values: Float32Array, size: number, reach: number, color: Color): void {
  const unit = (2 * reach) / size;
  const cover = Float32Array.from({ length: size * size }, (_, index) => values[index * 4 + 3]!);
  const shadow = soften(cover, size, Math.round(0.035 / unit));
  const down = Math.round(0.045 / unit);
  for (let index = 0; index < size * size; index++) {
    // The light comes from the top left, so the shadow falls to the bottom right.
    const dark = shadow[Math.max(0, index - down * size - (down >> 1))]!;
    const lit = (1 - 0.68 * dark) * (1 - cover[index]!);
    for (let part = 0; part < 3; part++) values[index * 4 + part]! += color[part]! * lit;
    values[index * 4 + 3] = 1;
  }
}

/** Makes a picture smaller by a whole number and writes it as colors of the screen. */
export function shrink({ size, values }: Light, to: number): Uint8Array {
  const step = size / to;
  if (!Number.isInteger(step)) throw new Error(`${size} is not a multiple of ${to}.`);
  const pixels = new Uint8Array(to * to * 4);
  const screen = (light: number): number => {
    const value = Math.min(1, light);
    return Math.round(255 * (value <= 0.0031308 ? value * 12.92 : 1.055 * value ** (1 / 2.4) - 0.055));
  };
  for (let index = 0; index < to * to; index++) {
    const sum = [0, 0, 0, 0];
    for (let row = 0; row < step; row++) {
      const start = ((Math.floor(index / to) * step + row) * size + (index % to) * step) * 4;
      for (let at = 0; at < step * 4; at++) sum[at % 4]! += values[start + at]!;
    }
    const cover = sum[3]!;
    if (cover === 0) continue;
    pixels.set(
      [...sum.slice(0, 3).map((light) => screen(light / cover)), Math.round((cover / step ** 2) * 255)],
      index * 4,
    );
  }
  return pixels;
}
