// `TERRA_RELEASE_SIGNING_KEY=<pem> bun scripts/sign-release.ts <folder> <version>`: writes SHA256SUMS
// and SHA256SUMS.sig for the release files. It fails when the key does not match the key in the game.
// The release notes name each system that the release leaves out.
import { createPrivateKey } from "node:crypto";
import { appendFileSync, readdirSync, readFileSync, writeFileSync } from "node:fs";
import { join } from "node:path";
import { checksumsText, releaseContent, signatureIsValid, signChecksums } from "./lib/release-files.ts";

const [folder, version] = process.argv.slice(2);
const pem = process.env["TERRA_RELEASE_SIGNING_KEY"];
if (folder === undefined || version === undefined || !pem) {
  console.error("Usage: TERRA_RELEASE_SIGNING_KEY=<pem> bun scripts/sign-release.ts <folder> <version>");
  process.exit(2);
}
const source = readFileSync(join(import.meta.dirname, "..", "src", "Updates", "ReleaseKey.cs"), "utf8");
const publicKey = /const string Public = "([^"]+)"/.exec(source)?.[1];
if (publicKey === undefined) throw new Error("src/Updates/ReleaseKey.cs has no public key.");
const { signed, missing } = releaseContent(readdirSync(folder));
const text = checksumsText(
  version,
  signed.map((name) => ({ name, bytes: readFileSync(join(folder, name)) })),
);
const signature = signChecksums(text, createPrivateKey(pem));
if (!signatureIsValid(text, signature, publicKey)) {
  throw new Error("The signing key does not match the public key in the game.");
}
writeFileSync(join(folder, "SHA256SUMS"), text);
writeFileSync(join(folder, "SHA256SUMS.sig"), `${signature}\n`);
if (missing.length > 0) {
  const names = missing.join(" and ");
  appendFileSync(
    join(folder, "release-notes.md"),
    `\n\nThis version has no files for ${names}. Players there keep the version before.\n`,
  );
  console.log(`::warning title=A system is missing::This release has no files for ${names}.`);
}
console.log(`Signed version ${version}.`);
