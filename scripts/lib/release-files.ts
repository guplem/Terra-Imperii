// The files of a release. SHA256SUMS names the version and the hash of each file. SHA256SUMS.sig
// signs it (ECDSA P-256, because .NET has no Ed25519). `Terra.Updates` reads the same format.
import { createHash, createPublicKey, sign, verify, type KeyObject } from "node:crypto";
import { assetName, launcherAsset, licensesAsset, type Platform } from "./build-plan.ts";

const systems: Record<Platform, string> = { linux: "Linux", macos: "macOS", windows: "Windows" };

/**
 * The files that a release signs, and the systems that it leaves out because their build failed. A system comes with all
 * its files or not at all. A release with no system is an error.
 */
export function releaseContent(files: readonly string[]): { signed: string[]; missing: string[] } {
  const signed: string[] = [];
  const missing: string[] = [];
  for (const platform of Object.keys(systems) as Platform[]) {
    const own = [assetName(platform), launcherAsset(platform)];
    if ([...own, licensesAsset(platform)].every((name) => files.includes(name))) signed.push(...own);
    else missing.push(systems[platform]);
  }
  if (signed.length === 0) throw new Error("No system has all its files.");
  return { signed: signed.sort(), missing };
}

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
