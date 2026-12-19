# Better Rad Pill

An Oxygen Not Included mod for the **Spaced Out!** DLC that stops duplicants from wasting Rad Pills on tiny doses of radiation.

![preview](preview.png)

## What it does

By default, a duplicant takes a Rad Pill as soon as one is available, even with only a few rads. This mod adds:

- **Rad threshold**: duplicants only take a Rad Pill once their radiation reaches a set level, from 0 to 900 rads (default 75). It is set per save in the **Radiation Overlay** legend, like the disinfect threshold in the Germ Overlay, and can be switched off there.
- **Pill swallow time**: how long duplicants spend swallowing a Rad Pill, from 1 to 10 seconds. The default is 1 second; the base game uses 10.
- **Clear errand status**: when a duplicant skips a Rad Pill because of the threshold, the pill's errands panel and its hover text say so: *"Not enough rads for a Rad Pill (threshold set in the Radiation Overlay)"*.

![Rad Pill threshold in the Radiation Overlay](workshop/radiation-overlay.png)

For reference, radiation sickness begins at:

| Rads | Effect             |
| ---- | ------------------ |
| 100  | Minor sickness     |
| 300  | Major sickness     |
| 600  | Extreme sickness   |
| 900  | Incapacitated      |

Only the basic Rad Pill is affected. Other medicine works as in the base game.

## Settings

**Rad threshold**: open the Radiation Overlay in game and use the slider or number field in its legend. The value is stored in each save. A save loaded with the mod for the first time starts at the `Rads` value in `config.json` (75 unless you changed the threshold in an earlier version).

**Pill swallow time**: open **Mods** from the main menu and click the options button next to *Better Rad Pill*. It is saved in `config.json` in the mod's folder and takes effect the next time a save is loaded.

Settings from version 1.0 are converted automatically: "Faster animation" on becomes 1 second, off becomes 10 seconds.

## Translations

Available in English, Simplified Chinese, Korean and Russian (the game's official languages, using its own terms), plus French, German, Spanish, Brazilian Portuguese, Polish and Japanese for the community language packs. To add a language, copy `translations/betterradpill.pot` to `translations/<code>.po` (for example `it.po`), fill in each `msgstr`, and set the `Language:` header to the same code. The code must match the language pack selected in the game.

## Compatibility

- Requires the Spaced Out! DLC.
- Built for game version U60 (build 766861) or later.
- Uses [Harmony](https://github.com/pardeike/Harmony) patches on the `TakeMedicineChore` constructor, `MedicinalPillWorkable.OnSpawn`, `Game.OnPrefabInit`, `SaveGame.OnPrefabInit` and `OverlayLegend.OnSpawn`, plus a prefix on `DisinfectThresholdDiagram.Start` that only skips the mod's own copy of that widget. It only adds to the base game's behaviour, so other mods that patch these should still work alongside it.
- The per-save threshold is stored as an extra component on the save. If the mod is removed, the game skips that data when loading.

## Building from source

You need:

- the [.NET SDK](https://dotnet.microsoft.com/download) (any recent version)
- a Steam install of Oxygen Not Included

The build compiles against the game's own DLLs. Everything else comes from NuGet.

```sh
dotnet build -c Release
```

A build does three things:

1. Compiles `RadPillThreshold.dll` against the game's DLLs (target: `netstandard2.1`).
2. Merges [PLib](https://github.com/peterhaneve/ONIMods) into that DLL with ILRepack, so the mod ships as a single DLL.
3. Copies the mod into the game's dev mods folder:
   - Linux: `~/.config/unity3d/Klei/Oxygen Not Included/mods/Dev/BetterRadPill`
   - Windows: `Documents\Klei\OxygenNotIncluded\mods\Dev\BetterRadPill`

After building, restart the game and enable the mod in the **Mods** menu. If the mod fails to load, look for Harmony or PLib errors in the game log:

- Linux: `~/.config/unity3d/Klei/Oxygen Not Included/Player.log`
- Windows: `%USERPROFILE%\AppData\LocalLow\Klei\Oxygen Not Included\Player.log`

### Build options

| Property                          | Purpose                                                  |
| --------------------------------- | -------------------------------------------------------- |
| `-p:GameFolder=/path/to/OxygenNotIncluded` | Game install, if it is not in the default Steam library |
| `-p:ModsFolder=/path/to/mods`     | Copy to a different mods folder                          |
| `-p:DeployMod=false`              | Build only, without copying into the mods folder         |

### Project layout

| File                   | Purpose                                         |
| ---------------------- | ----------------------------------------------- |
| `BetterRadPill.cs`     | Mod entry point, settings and Harmony patches   |
| `RadThresholdOverlay.cs` | Per-save threshold and the Radiation Overlay widget |
| `STRINGS.cs`           | Translatable text (English source)              |
| `translations/`        | `.po` translations and the `.pot` template      |
| `BetterRadPill.csproj` | Project file, game references, NuGet packages   |
| `ILRepack.targets`     | Merges PLib and copies the mod into the game    |
| `mod.yaml`             | Mod title, description and static ID            |
| `mod_info.yaml`        | Required DLC, minimum game build, API version   |
| `preview.png`          | Mod preview image                               |

## License

MIT. See [LICENSE.txt](LICENSE.txt).
