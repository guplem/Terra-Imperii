import { expect, test } from "bun:test";
import { assetName, launcherAsset, platformOf, withVersion } from "../../../scripts/lib/build-plan.ts";

test("the asset names are the ones that installed games look for", () => {
  expect([assetName("windows"), assetName("linux"), assetName("macos")]).toEqual([
    "terra-imperii-windows-x64.zip",
    "terra-imperii-linux-x64.zip",
    "terra-imperii-macos-arm64.zip",
  ]);
  expect([launcherAsset("windows"), launcherAsset("linux"), launcherAsset("macos")]).toEqual([
    "terra-imperii-launcher-windows-x64.exe",
    "terra-imperii-launcher-linux-x64",
    "terra-imperii-launcher-macos-arm64",
  ]);
});

test("a Mac builds for macOS, and not for Linux", () => {
  expect([platformOf("win32"), platformOf("linux"), platformOf("darwin")]).toEqual([
    "windows",
    "linux",
    "macos",
  ]);
});

test("the build version goes into the project settings", () => {
  expect(withVersion('a=1\nconfig/version="0.0.0"\nb=2', "1.4.0")).toBe('a=1\nconfig/version="1.4.0"\nb=2');
});

test("project settings with no version line are an error", () => {
  expect(() => withVersion("a=1", "1.4.0")).toThrow(/config\/version/);
});
