import { expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import {
  creditSections,
  licensesFile,
  licensesText,
  outputOf,
  runtimePackageOf,
  windowsLicense,
  withMacLibraries,
} from "../../../scripts/lib/licenses.ts";

const notices = {
  game: "Terms of the game",
  credits: "Maps by somebody",
  engine: {
    license: "Terms of Godot\r\n",
    copyright: [
      {
        name: "Bullet",
        parts: [
          { copyright: ["2011, Ole Kniemeyer", "2014, Godot"], license: "Expat and Zlib" },
          { copyright: ["2003, Erwin Coumans"], license: "Zlib" },
        ],
      },
    ],
    licenses: { Expat: "Text of Expat", Zlib: "Text of Zlib" },
  },
  runtime: { license: "Terms of .NET", notices: "Notices of .NET" },
};
const text = licensesText(notices);

test("the file has each license, each owner of a library and each notice, with the game first", () => {
  const parts = [
    "Terms of the game",
    "Maps by somebody",
    "Terms of Godot",
    "Bullet",
    "Copyright 2011, Ole Kniemeyer",
    "Copyright 2014, Godot",
    "License: Expat and Zlib",
    "Copyright 2003, Erwin Coumans",
    "Text of Expat",
    "Text of Zlib",
    "Terms of .NET",
    "Notices of .NET",
  ];
  const places = parts.map((part) => text.indexOf(part));
  expect(places).not.toContain(-1);
  expect(places).toEqual(places.toSorted((a, b) => a - b));
});

test("the file has one kind of line end, also with texts from Windows", () => {
  expect(text).not.toContain("\r");
});

test("the notices of .NET come from the package that the export contains", () => {
  const libraries = {
    "Terra.Game/1.0.0": {},
    "runtimepack.Microsoft.NETCore.App.Runtime.win-x64/10.0.16": {},
  };
  expect(runtimePackageOf(JSON.stringify({ libraries }))).toBe(
    "microsoft.netcore.app.runtime.win-x64/10.0.16",
  );
  expect(() => runtimePackageOf('{"libraries":{}}')).toThrow(/runtime/);
});

test("the page of credits opens the file that the build writes", () => {
  const credits = readFileSync(join(import.meta.dirname, "../../../src/Play/Words/Credits.cs"), "utf8");
  expect(credits).toContain(`"${licensesFile}"`);
});

test("on Windows, the file names the two files of .NET that are not under the MIT license", () => {
  const terms = "MICROSOFT SOFTWARE LICENSE TERMS\r\nMICROSOFT .NET LIBRARY \r\nThese terms";
  const windows = licensesText({
    ...notices,
    runtime: { ...notices.runtime, windows: windowsLicense(terms) },
  });
  for (const part of ["coreclr.dll", "Microsoft.DiaSymReader.Native.amd64.dll", "MICROSOFT .NET LIBRARY"]) {
    expect(windows).toContain(part);
    expect(text).not.toContain(part);
  }
  // Another version of .NET can bring another text. Then a person must look at it.
  expect(() => windowsLicense("The MIT License")).toThrow(/Library/);
});

test("on macOS, the file names the library that turns Vulkan into Metal, with its license", () => {
  const engine = { ...notices.engine, licenses: { "Apache-2.0": "Text of Apache" } };
  const mac = licensesText({ ...notices, engine: withMacLibraries(engine) });
  expect(mac).toContain("MoltenVK\n  Copyright 2015-2026, The Brenwill Workshop Ltd.\n  License: Apache-2.0");
  expect(mac).toContain("Text of Apache");
  expect(text).not.toContain("MoltenVK");
  expect(() => withMacLibraries(notices.engine)).toThrow(/Apache/);
});

test("the credits of the maps and the people come from the document, without its notes for us", () => {
  expect(creditSections("# Credits\n\nIts list is in src.\n\n## Maps\n\nRESOLVE\n")).toBe(
    "## Maps\n\nRESOLVE\n",
  );
  expect(() => creditSections("# Credits")).toThrow(/section/);
});

test("a tool that never ends is an error", () => {
  expect(() => outputOf([process.execPath, "-e", "setInterval(() => {}, 1000)"], 300)).toThrow(/did not end/);
});
