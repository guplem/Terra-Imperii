// The files of a release. SHA256SUMS names the version and the hash of each file. SHA256SUMS.sig
// signs it (ECDSA P-256, because .NET has no Ed25519). `Terra.Updates` reads the same format.
import { createHash, createPublicKey, sign, verify, type KeyObject } from "node:crypto";
import { assetName, launcherAsset } from "./build-plan.ts";

export const releaseAssets = [
  assetName("linux"),
  assetName("macos"),
  assetName("windows"),
  launcherAsset("linux"),
  launcherAsset("macos"),
  launcherAsset("windows"),
] as const;
export const installScripts = ["install.ps1", "install.sh"] as const;

export function checksumsText(
  version: string,
  files: readonly { name: string; bytes: Uint8Array }[],
): string {
  const lines = files.map(
    ({ name, bytes }) => `${createHash("sha256").update(bytes).digest("hex")}  ${name}`,
  );
  return `# version ${version}\n${lines.join("\n")}\n`;
}

export function signChecksums(text: string, key: KeyObject): string {
  return sign("sha256", Buffer.from(text), key).toString("base64");
}

export function signatureIsValid(text: string, signature: string, publicKey: string): boolean {
  const key = createPublicKey({ key: Buffer.from(publicKey, "base64"), format: "der", type: "spki" });
  return verify("sha256", Buffer.from(text), key, Buffer.from(signature, "base64"));
}
