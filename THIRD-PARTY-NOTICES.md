# Third-party notices

The game itself is proprietary (see `LICENSE`). The components listed here are
not ours; they are redistributed under their own terms, which are reproduced in
full in the repository.

## Shippori Mincho B1

- Files: `src/Game/Fonts/ShipporiMinchoB1-{Regular,Medium,SemiBold}.ttf`
- Copyright: the Shippori Mincho Project Authors
- Licence: SIL Open Font License 1.1 — `src/Game/Fonts/OFL-ShipporiMinchoB1.txt`
- Source: https://github.com/google/fonts/tree/main/ofl/shipporiminchob1

The display face: screen names, figures, the acts on a sheet.

## Zen Kaku Gothic New

- Files: `src/Game/Fonts/ZenKakuGothicNew-{Regular,Medium}.ttf`
- Copyright: the Zen Kaku Gothic New Project Authors
- Licence: SIL Open Font License 1.1 — `src/Game/Fonts/OFL-ZenKakuGothicNew.txt`
- Source: https://github.com/google/fonts/tree/main/ofl/zenkakugothicnew

The body face: the lines under a name, notes, the log.

## Both faces are subsetted

The shipped files are not the upstream ones byte for byte. Each was reduced to
the glyphs this game prints — ASCII, the punctuation the screens use and a
handful of CJK marks — which takes the five files from 50 MB to about 120 KB.
Subsetting is a modification, and the OFL allows it: the files keep their
reserved names, are distributed under the same licence, and are never sold on
their own.

## Godot Engine

- Shipped as: the game's executable and `GodotSharp.dll` in every export
- Copyright: Godot Engine contributors; Juan Linietsky, Ariel Manzur
- Licence: MIT (Expat) — `licenses/godot-engine.txt`
- Source: https://godotengine.org

The engine carries its own third-party components (FreeType, HarfBuzz, mbed TLS,
zlib and the rest). Their copyright lines and licence texts are in the same file,
taken from the engine binary itself (`Engine.get_copyright_info()` and
`Engine.get_license_info()`), so they match the version that is shipped. The file
is regenerated whenever the engine version changes.

## .NET runtime

- Shipped as: the runtime assemblies in the export's `data_*` folder
  (`Microsoft.NETCore.App` 8.0.29, self-contained)
- Copyright: .NET Foundation and Contributors
- Licence: MIT — `licenses/dotnet-runtime-LICENSE.txt`
- Third-party notices: `licenses/dotnet-runtime-THIRD-PARTY-NOTICES.txt`
- Source: https://github.com/dotnet/runtime

Both texts are copied from the runtime pack the export takes its assemblies from
(`microsoft.netcore.app.runtime.win-x64` 8.0.29).

## Shipping the notices

`scripts/export-windows.ps1` copies the `licenses/` folder and this file next to
the executable, so every build that leaves the machine carries them.
