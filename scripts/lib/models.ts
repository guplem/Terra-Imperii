// The building models: which scripts exist, and what a finished GLB file must hold.
import { createHash } from "node:crypto";
import { basename } from "node:path";

const modelTools = ["build", "preview", "scenery"];

/** The names of the buildings: one script for each, beside the shared tools. `folder` is the set, such as `egypt/`. */
export function modelNames(files: readonly string[], folder = ""): string[] {
  return files
    .filter((file) => file.endsWith(".py"))
    .map((file) => basename(file, ".py"))
    .filter((name) => !modelTools.includes(name))
    .map((name) => folder + name)
    .sort();
}

/** No name means every model. */
export function pickModels(known: readonly string[], wanted: readonly string[]): string[] {
  const unknown = wanted.filter((name) => !known.includes(name));
  if (unknown.length > 0)
    throw new Error(`Unknown model "${unknown.join(", ")}". Choose from: ${known.join(", ")}.`);
  return wanted.length === 0 ? [...known] : known.filter((name) => wanted.includes(name));
}

type Vector = readonly [number, number, number];

interface Gltf {
  readonly nodes: readonly { name: string; mesh?: number; translation?: Vector; children?: number[] }[];
  readonly meshes: readonly {
    primitives: readonly { indices: number; attributes: Record<string, number>; material?: number }[];
  }[];
  readonly accessors: readonly {
    count: number;
    bufferView: number;
    componentType: number;
    type?: string;
    byteOffset?: number;
    min?: Vector;
    max?: Vector;
  }[];
  readonly bufferViews: readonly { byteOffset?: number }[];
  readonly scenes?: readonly { extras?: { sources?: string } }[];
  readonly materials?: readonly { doubleSided?: boolean }[];
  readonly images?: readonly unknown[];
}

export interface Piece {
  readonly triangles: number;
  readonly low: Vector;
  readonly high: Vector;
  readonly painted: boolean;
}

export interface Model {
  readonly pieces: Record<string, Piece>;
  readonly markers: Record<string, Vector>;
  readonly materials: number;
  readonly images: number;
  /** The mark of the scripts that made the file. */
  readonly sources: string;
}

/** A mark of the scripts of one model. build.py makes the same mark and saves it in the file. */
export function sourcesMark(files: Readonly<Record<string, string>>): string {
  const hash = createHash("sha256");
  for (const name of Object.keys(files).sort())
    hash.update(`${name}\n${files[name]!.replaceAll("\r\n", "\n")}\n`);
  return hash.digest("hex");
}

function openFile(bytes: Uint8Array): { gltf: Gltf; view: DataView; data: number } {
  const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
  if (view.getUint32(0, true) !== 0x46546c67) throw new Error("This is not a GLB file.");
  const end = 20 + view.getUint32(12, true);
  const gltf = JSON.parse(new TextDecoder().decode(bytes.subarray(20, end))) as Gltf;
  return { gltf, view, data: end + 8 };
}

/** The corners of all triangles of some objects: nine numbers for each triangle. */
export function trianglesOf(bytes: Uint8Array, names: readonly string[]): Float32Array {
  return facesOf(bytes, names).places;
}

/**
 * The corners of all triangles of some objects, and the colors of these corners from 0 to 1. `made` has one number for each
 * corner: what a floor is made of, as `art/buildings/kit/mesh.py` says it, or 1 for a thing with no texture.
 */
export function facesOf(
  bytes: Uint8Array,
  names: readonly string[],
): { places: Float32Array; colors: Float32Array; made: Float32Array } {
  const { gltf, view, data } = openFile(bytes);
  const start = (index: number): number => {
    const accessor = gltf.accessors[index]!;
    return data + (gltf.bufferViews[accessor.bufferView]!.byteOffset ?? 0) + (accessor.byteOffset ?? 0);
  };
  const parts = gltf.nodes.flatMap((node) =>
    node.mesh !== undefined && names.includes(node.name) ? gltf.meshes[node.mesh]!.primitives : [],
  );
  const total = parts.reduce((sum, part) => sum + gltf.accessors[part.indices]!.count, 0);
  const [places, colors, made] = [3, 3, 1].map((size) => new Float32Array(total * size)) as [
    Float32Array,
    Float32Array,
    Float32Array,
  ];
  let at = 0;
  for (const part of parts) {
    const [points, indices] = [start(part.attributes["POSITION"]!), start(part.indices)];
    const paint = part.attributes["COLOR_0"];
    const color = paint === undefined ? undefined : readColor(gltf, view, paint, start(paint));
    const { count, componentType } = gltf.accessors[part.indices]!;
    const wide = componentType === 5125; // four bytes for each index, or two
    for (let i = 0; i < count; i++) {
      const vertex = wide ? view.getUint32(indices + i * 4, true) : view.getUint16(indices + i * 2, true);
      for (let axis = 0; axis < 3; axis++, at++) {
        places[at] = view.getFloat32(points + vertex * 12 + axis * 4, true);
        colors[at] = color?.(vertex, axis) ?? 1;
      }
      made[at / 3 - 1] = color?.(vertex, 3) ?? 1;
    }
  }
  return { places, colors, made };
}

function readColor(
  gltf: Gltf,
  view: DataView,
  index: number,
  start: number,
): (vertex: number, axis: number) => number {
  const { componentType, type } = gltf.accessors[index]!;
  const count = type === "VEC4" ? 4 : 3;
  if (componentType === 5126) return (v, axis) => view.getFloat32(start + (v * count + axis) * 4, true);
  if (componentType === 5123)
    return (v, axis) => view.getUint16(start + (v * count + axis) * 2, true) / 0xffff;
  return (v, axis) => view.getUint8(start + v * count + axis) / 0xff;
}

/** Reads the header of a GLB file. It needs no vertex, because glTF stores the size of each mesh. */
export function readModel(bytes: Uint8Array): Model {
  const { gltf } = openFile(bytes);
  const pieces: Record<string, Piece> = {};
  const markers: Record<string, Vector> = {};
  for (const node of gltf.nodes) {
    if (node.mesh === undefined) {
      markers[node.name] = node.translation ?? [0, 0, 0];
      continue;
    }
    const parts = gltf.meshes[node.mesh]!.primitives;
    const places = parts.map((part) => gltf.accessors[part.attributes["POSITION"]!]!);
    const edge = (pick: (...values: number[]) => number, side: "min" | "max"): Vector => [
      pick(...places.map((place) => place[side]![0])),
      pick(...places.map((place) => place[side]![1])),
      pick(...places.map((place) => place[side]![2])),
    ];
    pieces[node.name] = {
      triangles: parts.reduce((sum, part) => sum + gltf.accessors[part.indices]!.count / 3, 0),
      low: edge(Math.min, "min"),
      high: edge(Math.max, "max"),
      painted: parts.every((part) => part.attributes["COLOR_0"] !== undefined),
    };
  }
  return {
    pieces,
    markers,
    materials: gltf.materials?.length ?? 0,
    images: gltf.images?.length ?? 0,
    sources: gltf.scenes?.[0]?.extras?.sources ?? "",
  };
}
