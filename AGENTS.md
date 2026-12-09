# Repository Guidelines

## Project Structure & Module Organization

`RimPoke/` is the distributable RimWorld mod. C# code lives in
`RimPoke/Source/RimPoke/`, XML definitions in `RimPoke/Defs/`, metadata and the
changelog in `RimPoke/About/About.xml`, and runtime assets in `Textures/`,
`AnimSheets/`, `AnimSheetsExt/`, and `Sounds/`. Keep language keys under
`Languages/` and browser assets under `RimPoke/Wiki/`. Versioned assemblies are
stored in `RimPoke/1.6/Assemblies/` and `RimPoke/1.7/Assemblies/`.

Development helpers under `tools/`, source data under `wiki/`, release output
under `dist/`, and notes under `.planning/` are local workspace areas currently
excluded by Git. Do not commit generated reports, packages, or live-test logs.

## Build, Test, and Development Commands

Run commands from the repository root with PowerShell 7:

```powershell
pwsh -NoProfile -File tools/build_dll_16.ps1  # RimWorld 1.6 / C# 5
pwsh -NoProfile -File tools/build_dll_17.ps1  # RimWorld 1.7 / .NET 10
node tools/verify_mod.mjs                    # XML, Def, type, and asset checks
node tools/test_full_suite.mjs               # Clean 1.7 build plus full L0/L1 suite
pwsh -NoProfile -File tools/package_dist.ps1 # Release ZIPs and checksums
```

`test_full_suite.mjs` rebuilds the 1.7 DLL before validating sources. Install or
link `RimPoke/` under RimWorld’s `Mods/` directory and enable `rimpoke.rimworld`
for manual testing. Rebuild before deploying changes because RimWorld loads the
assemblies, not the `.cs` files.

## Coding Style & Naming Conventions

Use four-space indentation and Allman braces for C#. Types and methods use
PascalCase, locals and private fields use camelCase, and RimWorld Def names use
the `PKC_` prefix. Code compiled for 1.6 must remain C# 5 compatible. XML uses
two-space indentation and descriptive `defName` values. Keep Chinese labels,
descriptions, and Wiki text synchronized with behavior.

## Testing Guidelines

There is no standalone unit-test framework. Add focused assertions to the
existing Node validators and use clear result messages. Run both
`verify_mod.mjs` and `test_full_suite.mjs` before submitting changes. Treat
static, automated, and in-game results separately. A successful build does not
replace a live RimWorld check, and claims about gameplay behavior require a
fresh `Player.log` from the intended game version.

## Commit & Pull Request Guidelines

Write all commit messages in Chinese using short, imperative subjects. Use forms
such as `修复：校正招式伤害`, `文档：补充语言支持验收`, or
`发布：v6.10.0 招式与特性判定重构`. Pull requests should describe the affected
systems and versions, list build and validation commands, link related issues,
and include screenshots for UI, texture, or animation changes. Do not include
local tools, generated distributions, or planning files.

## Release Checklist

Update `<modVersion>` and the changelog, rebuild both DLLs, run the validators,
refresh `RimPoke/Wiki/` and the full encyclopedia, then create the distribution
archives. After every version upgrade, test both Chinese and English language
modes and confirm that localized names, descriptions, UI labels, and runtime
text load from `Languages/`. Tag releases as `vMAJOR.MINOR.PATCH` and document
any platform that was only compile-checked.
