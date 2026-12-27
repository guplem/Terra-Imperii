import { expect, test } from "bun:test";
import { generateKeyPairSync } from "node:crypto";
import { assetName, launcherAsset, licensesAsset, type Platform } from "../../../scripts/lib/build-plan.ts";
import {
  checksumsText,
  releaseContent,
  signatureIsValid,
  signChecksums,
} from "../../../scripts/lib/release-files.ts";

const filesOf = (platform: Platform): string[] => [
  assetName(platform),
  launcherAsset(platform),
  licensesAsset(platform),
];

test("a release comes with each system whose files are complete, and names the others", () => {
  const all = [...filesOf("linux"), ...filesOf("macos"), ...filesOf("windows"), "release-notes.md"];
  expect(releaseContent(all).missing).toEqual([]);
  expect(releaseContent(all).signed).toHaveLength(6);
  const noLauncher = all.filter((name) => name !== launcherAsset("macos"));
  expect(releaseContent(noLauncher).missing).toEqual(["macOS"]);
  expect(releaseContent(noLauncher).signed).not.toContain(assetName("macos"));
  expect(() => releaseContent(["release-notes.md"])).toThrow(/No system/);
});

const text = checksumsText("0.2.0", [{ name: "a.zip", bytes: Buffer.from("abc") }]);

test("the checksums name the version and each file", () => {
  expect(text).toBe(
    "# version 0.2.0\nba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad  a.zip\n",
  );
});

test("a signature is valid only for its own text and key", () => {
  const [mine, other] = [0, 1].map(() => generateKeyPairSync("ec", { namedCurve: "prime256v1" }));
  const publicKey = (pair: typeof mine) =>
    pair!.publicKey.export({ format: "der", type: "spki" }).toString("base64");
  const signature = signChecksums(text, mine!.privateKey);
  expect(signatureIsValid(text, signature, publicKey(mine))).toBe(true);
  expect(signatureIsValid(`${text} `, signature, publicKey(mine))).toBe(false);
  expect(signatureIsValid(text, signature, publicKey(other))).toBe(false);
});
