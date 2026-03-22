# AGENTS.md

## Scope

This repository is the RimWorld mod `PokeWorld`.

- Target RimWorld version: `1.6`
- Current local game path on this machine: `/Users/andrew/Library/Application Support/Steam/steamapps/common/RimWorld`
- Repo root: `/Users/andrew/Cursor/RimworldMod/PokeWorld`

Do not reintroduce `1.4` compatibility or multi-version `LoadFolders.xml` support unless explicitly requested.

## Repository Layout

- `About/`: mod metadata
- `Defs/`: XML defs
- `Patches/`: XML patch operations against RimWorld core defs
- `Languages/`: translations
- `Textures/`, `Sounds/`: assets
- `Assemblies/`: compiled DLLs that RimWorld actually loads
- `Source/PokeWorld/PokeWorld/`: C# source
- `Source/PokeWorld/PokeWorld.sln`: build entry point

The game loads `Assemblies/PokeWorld.dll`. A source change is not active in-game until that DLL is rebuilt.

## Build

Preferred local build command:

```sh
xbuild 'Source/PokeWorld/PokeWorld.sln' /p:Configuration=Debug /p:Platform='Any CPU'
```

Notes:

- `Debug` is intentional. The project deploys the output into `Assemblies/`.
- On this machine, `mono` and `xbuild` are available via Homebrew.
- `xbuild` emits a framework/toolset warning for `v4.7.2`; that warning is currently non-blocking.
- A successful build copies `obj/Debug/PokeWorld.dll` to `Assemblies/PokeWorld.dll`.

If Mono is missing on a similar macOS setup:

```sh
brew install mono
```

## Local Install

For live testing, symlink the repo into RimWorld's `Mods` folder:

```sh
ln -s '/Users/andrew/Cursor/RimworldMod/PokeWorld' '/Users/andrew/Library/Application Support/Steam/steamapps/common/RimWorld/RimWorldMac.app/Mods/PokeWorld'
```

If a real folder already exists at that destination, remove or rename it first.

## Codebase Guidance

### 1.6 API expectations

This repo has already been ported to the RimWorld `1.6` API. When touching related systems, keep these replacements:

- Pawn graphics:
  - Use `PawnRenderer.BodyGraphic`
  - Use `pawn.Drawer.renderer.SetAllGraphicsDirty()`
  - Do not use the removed `PawnGraphicSet.ResolveAllGraphics()`
- Drafted float menu integration:
  - Use `FloatMenuOptionProvider`
  - Do not restore the old full-menu override pattern for Pokémon drafted orders
- Invisibility checks:
  - Use `InvisibilityUtility.IsPsychologicallyInvisible(pawn)`
- Pathing:
  - Use `pathFinder.FindPathNow(...)`
- Area restriction:
  - Use `AreaRestrictionInPawnCurrentMap`
- Wildness:
  - Use `StatDefOf.Wildness` via stat access, not `RaceProps.wildness`
- Projectile APIs:
  - `projectile.stoppingPower`
  - `ShootLine.ChangeDestToMissWild(chance, flyOverhead, map)`
  - `CompApparelReloadable`, not `CompReloadable`

### XML patching

Prefer semantic xpath anchors over positional `li[n]` selectors. RimWorld updates tend to break positional patches first.

### Asset/data generation

The generated Pokémon def tooling is external to this repo. Do not assume Pokémon def generation scripts live here.

## Validation

Minimum validation after code changes:

1. Rebuild with `xbuild`.
2. Confirm `Assemblies/PokeWorld.dll` has a fresh timestamp.
3. Launch RimWorld with `Harmony` and `PokeWorld`.
4. Check startup logs for:
   - XML patch failures
   - Harmony patch failures
   - missing method/type exceptions

Useful smoke tests after gameplay-affecting changes:

- Pokémon form/shiny graphic refresh
- Drafted Pokémon right-click move/attack orders
- Poké Ball catching flow
- PC / storage system flow
- Pokémon incidents such as manhunter packs or infestations
- Save, reload, and resave

## Known Build State

As of the current porting work:

- The solution builds successfully with `xbuild` on this Mac.
- Existing warnings include obsolete API usage and a few unused XML-backed fields, but there are no compile errors.
