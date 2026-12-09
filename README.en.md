# RimPoke — Pokémon Colony for RimWorld

A full National Pokédex colony mod for **RimWorld 1.6 / 1.7**: **1,025** species, **248** alternate forms, **849** moves, **314** abilities, and a complete in-game wiki.

Current version **v7.0.0**

## Contents

- **1,025** species covering the full National Pokédex
- **248** alternate forms (Mega Evolution, regional forms, Gigantamax, legendaries, and more)
- **849** moves implemented as native RimWorld `AbilityDef`s
- **314** abilities with real-time combat effects
- **2,618** animated sprites (Walk / Idle / Sleep / Attack) at 512×1024 and 1024×2048
- **129** League stages, endless battle tower, 8 legendary expeditions
- **25** natures, **19** trainer outfits, **11** camps, **9** boss dens

## English support

The mod ships with an English localization:

- English names and descriptions for species, moves, abilities, items, buildings, recipes, hediffs, research, factions, scenarios, and thoughts.
- English UI text for the Pokédex, move manager, day care, storage, expedition board, squad dialogs, settings, combat messages, and letters.
- The original Simplified Chinese text is unchanged. Set RimWorld's language to **English** to use the English localization.

## Installation

1. Copy the `RimPoke` folder into:
   ```text
   RimWorld/Mods/RimPoke
   ```
2. Enable **RimPoke** in the mod list.

The wiki is included in `RimPoke/Wiki`. No extra installation is required.

## In-game wiki

- **Options → Mod settings → RimPoke → Open Wiki**
- Or open `RimPoke/Wiki/index.html` directly.

## Ecology and the National Pokédex

Research Ecology Observation and build an ecology station. Open **Ecology** from the Pokédex, survey a region, and assign a colonist to Research. A tracking report can direct a caravan to a temporary habitat or support a targeted lure or capture expedition at home.

Artificial habitats require suitable terrain, power and feed. Special species have dedicated investigations, events, gifts, and evolution routes. The 25 fossil species are obtained through fossil restoration and evolution. See the [ecology guide and default costs](./RimPoke/Wiki/ECOLOGY.md#ecology-guide).

## Repository layout

```text
RimPoke/
  About/          Mod metadata and preview images
  AnimSheets/     512×1024 animated sprite atlases
  AnimSheetsExt/  Extended animation atlases
  Defs/           RimWorld XML defs
  Languages/      Localization (ChineseSimplified / English)
  Patches/        XML patches
  Sounds/         Cries, SFX, and BGM
  Source/         C# source
  Textures/       All textures
  Wiki/           Offline Wiki
  1.6/ 1.7/       Version-specific assemblies
```

Prebuilt DLLs are provided for 1.6 and 1.7. C# source is in `RimPoke/Source`.

## Status and feedback

The mod is under active development. Some sprites or edge cases may still be missing or imperfect. Please report issues on GitHub:

https://github.com/passer238/rimworld-rimpoke/issues

## Credits and trademarks

This is a non-commercial fan project.

- Pokémon and Pokémon character names are trademarks of **Nintendo / Creatures / GAME FREAK / The Pokémon Company**.
- Some sprites and animation assets come from **PMDCollab / SpriteCollab** under **CC BY-NC 4.0**.
- Data references include **PokéAPI** (BSD 3-Clause).

See [`RimPoke/CREDITS.md`](./RimPoke/CREDITS.md) for details.
