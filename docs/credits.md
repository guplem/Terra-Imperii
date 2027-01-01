# Credits

**Idea, direction and game design:** [Guillem Poy](https://triunitystudios.com/).

**Studio:** [Triunity Studios](https://triunitystudios.com/). The logo, its movement and its melody belong to the studio.

The page of credits in the start menu shows the same sources. Its list is `src/Play/Words/Credits.cs`. A test checks that each of its links is also here, with the same name.

An installed game also has the file `LICENSES.txt` beside the program, and the page of credits opens it. It has the license of the game, the sections below, and the full license notices of Godot, .NET and their libraries. `scripts/lib/licenses.ts` makes it in each `bun run build`, so never write in the file itself. When the game gets another library, change `scripts/lib/licenses.ts` so that it adds the notices of that library.

## Maps of real places

We changed all three sources: the maps are smaller, the coasts of the small map have fewer points, the heights are stretched, some coasts are corrected, and rivers and hills are added by hand.

- **Height map:** [ETOPO 2022](https://doi.org/10.25921/fd45-gt74) ([its page](https://www.ncei.noaa.gov/products/etopo-global-relief-model)). NOAA National Centers for Environmental Information. 2022: ETOPO 2022 15 Arc-Second Global Relief Model. <https://doi.org/10.25921/fd45-gt74>. Accessed 23 December 2026. It is free for all uses.
- **Map of forests and plants:** [RESOLVE Ecoregions 2017](https://ecoregions.appspot.com/), by Dinerstein et al., "An Ecoregion-Based Approach to Protecting Half the Terrestrial Realm" (<https://doi.org/10.1093/biosci/bix014>). License: [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
- **Coasts of the small map:** [Natural Earth](https://www.naturalearthdata.com/), land at 1:50 million, version 4.1.0. It is in the [public domain](https://www.naturalearthdata.com/about/terms-of-use/), and it is free for all uses.

## People

- **Some movements of the people** begin with clips of [Universal Animation Library 1](https://quaternius.itch.io/universal-animation-library) and [2](https://quaternius.itch.io/universal-animation-library-2) (Standard) by Quaternius. License: [CC0](https://creativecommons.org/publicdomain/zero/1.0/).

## Letters

Both fonts come with the game, with no change. The web page has a smaller file of each one, with only the letters of Europe. License: [SIL OFL](https://openfontlicense.org/) 1.1 (SIL Open Font License).

- **Titles:** [Cormorant Garamond](https://github.com/CatharsisFonts/Cormorant) by the Cormorant Project Authors.
- **Texts:** [Alegreya Sans](https://github.com/huertatipografica/Alegreya-Sans) by the Alegreya Sans Project Authors.

## Technology

- **Game engine:** [Godot Engine](https://godotengine.org/). License: [MIT](https://godotengine.org/license/). Its macOS version contains MoltenVK, under the Apache License 2.0.
- **The rules of the game and its people** run on [.NET](https://dotnet.microsoft.com/). License: [MIT, .NET Library License](https://github.com/dotnet/core/blob/main/license-information.md). Only the Windows game has files with the second one: `coreclr.dll` and `Microsoft.DiaSymReader.Native.amd64.dll`.
- **3D models of buildings and people:** our own scripts make them with [Blender](https://www.blender.org/).
- **Music and sounds:** our own synthesizer makes them with [NumPy](https://numpy.org/).
