# AGENTS.md

This repository is the MarkerAmmo mod for Space Engineers 1. Use the rules in this file when making changes or reviewing work related to the mod.

## Mission

Add Marker Ammo support to Space Engineers 1. Marker Ammo uses a custom projectile and magazine to highlight player-controlled characters when a projectile hits them. The highlight is intended to help players identify successful hits on other players.

## Important project facts

There are two main file types you can mod in SE 1. C# scripts and .SBC XML files. The C# scripts are compiled. The .SBC XML files are data files that the game reads at runtime.

Roughly speaking, the C# scripts are the “brains” of the mod, while the SBC files are the “data” that the brains operate on.

### C#
- `data/Scripts/MA/HitHandler.cs` registers a projectile hit interceptor in supported local and multiplayer sessions, identifies `MA_MarkerAmmo` hits, and distributes reliable secure highlight updates so all online players see only the hit character outlined.
- `data/Scripts/MA/HitHandler.cs` updates the in-game color control and passes its selected color to hit highlights.
- `data/Scripts/MA/MarkerAmmoColorPicker.cs` draws five screen-space color swatches while the semi-auto pistol is held, marks the selected swatch with a slightly larger box, cycles presets with the scroll wheel, and uses the vanilla HUD background tint and opacity adjustment.
- `data/Scripts/MA/WriteToFile.cs` loads and saves world-level `settings.xml` and validates settings.
### SBC
- `data/Ammos_MarkerAmmo.sbc` defines the `MA_MarkerAmmo` projectile.
- `data/AmmoMagazines_MarkerAmmo.sbc` defines the `MA_MarkerAmmoMagazine` magazine.
- `data/Blueprints_MarkerAmmo.sbc` defines magazine crafting and registers it with the consumables assembler classes.
- `data/Weapons.sbc` adds `MA_MarkerAmmoMagazine` to the semi-auto pistol weapon definition.

- `MarkerAmmo.csproj` builds the scripts as an x64 .NET Framework 4.8 class library named `MA.dll`.
- Settings are serialized through `MyAPIGateway.Utilities` into world storage; default settings are used when no file exists or values are invalid.

## Runtime behavior

- The session component runs after simulation with descriptor priority `-5000`, before the highlight system it relies on.
- Hit handling runs in local worlds and multiplayer sessions when the session is server-authoritative and the projectile API is available. It exits when the multiplayer or projectile API is unavailable.
- A hit is accepted only when the projectile ammo subtype equals `MarkerAmmoSettings.AmmoSubtype` and the hit entity is a player-controlled character. The server distributes reliable secure highlight messages; each client applies the local highlight to that specific character. Do not use `SetHighlightForAll`: its per-player acceptance bookkeeping can throw a `KeyNotFoundException` for these server-side hit requests.
- Highlights are tracked by character name and expire after 60 frames per configured highlight duration second.
- Highlights are cleared from tracked entities for all online players when their timer expires, the session component unloads, or the world ends.
- The color indicator is available in server-authoritative sessions while the semi-auto pistol is held. Scrolling changes the color picker’s runtime color, which is passed directly to subsequent hit highlights; it resets to red when the world is reloaded. Its panel contains five swatches and uses the `(41, 54, 62)` HUD tint, scaling RGB with `IMySession.Config.HUDBkOpacity`.
- The ammo subtype setting is the connection between runtime hit detection and the SBC ammo definition. Change both together if renaming it.

## Settings

`settings.xml` is stored in SE1 world storage by `Write.Load()` and `Write.Save()`.

- `AmmoSubtype`: projectile ammo subtype to detect. Default: `MA_MarkerAmmo`.
- `HighlightDurationSeconds`: highlight lifetime in seconds. Default: `20`; non-positive values fall back to `20`.
- `HighlightPulseTimeInFrames`: highlight pulse timing in frames. Default: `0`; negative values fall back to `0`.
- `HighlightThickness`: highlight width. Default: `10`; non-positive values fall back to `10`.
- Highlight color is owned by the runtime color picker, defaults to red, and is not serialized to `settings.xml`.

Keep custom settings in world storage rather than adding them to the repository. The save helper writes settings only when the current session reports itself as server-authoritative.

## Repository layout

```text
data/
  Scripts/MA/              Compiled C# session component and settings helpers
  Ammos_MarkerAmmo.sbc     Projectile definition
  AmmoMagazines_MarkerAmmo.sbc
                           Magazine definition
  Blueprints_MarkerAmmo.sbc
                           Crafting blueprint and assembler registrations
  Weapons.sbc              Pistol magazine compatibility
MarkerAmmo.csproj           .NET Framework 4.8 build project
```

# General modding references

## Game modding docs

Basic Official docs to reference can be found here:

`https://www.spaceengineersgame.com/modding-guides/`

`https://keensoftwarehouse.github.io/SpaceEngineersModAPI/api/index.html` Incomplete but still useful for some reference.

More complete other docs can be found here:

`https://spaceengineers.wiki.gg/wiki/Modding`

`https://spaceengineers.wiki.gg/wiki/Modding/Reference/Programming/Whitelist` Whitelisted API reference. This is the most important reference for modding.

`https://malforge.github.io/spaceengineers/modapi/` API reference


## Key game file locations

Please add to this list if you find other useful locations.

### Log files

Ingame debug log files can be found here: `C:\Users\SYSTEM_NAME\AppData\Roaming\SpaceEngineers`

Note: `SYSTEM_NAME` is a placeholder and needs to be populated with the name of the users system.

### SE SBC files:

`C:\Program Files (x86)\Steam\steamapps\common\SpaceEngineers\Content\Data`

## Core rules


### 1. Stay within the public API surface

Space Engineers has a public API surface that is whitelisted for modding. The documentation for this API is available at the links above.

The Space Engineers modding environment rejects direct access to `MySessionComponentResearch` and similar prohibited members. This is non-negotiable. Any implementation must stay compatible with the whitelisted API list.


### 2. Always Compile the C# project before shipping changes

To build the C# project from the repository root, run `dotnet build`. The Space Engineers assembly references in the project use the default Steam installation path and must be adjusted if the game is installed elsewhere.

### 3. Preserve the server-authoritative hit interceptor

Projectile hit handling must remain behind the multiplayer/server-authority check. The check still permits local worlds that report themselves as server-authoritative. The mod may inspect hit entities and apply highlights only through the available public API.

### 4. Keep SBC identifiers synchronized

Do not change `MA_MarkerAmmo` or `MA_MarkerAmmoMagazine` in one file without checking:

- `data/Ammos_MarkerAmmo.sbc`
- `data/AmmoMagazines_MarkerAmmo.sbc`
- `data/Blueprints_MarkerAmmo.sbc`
- `data/Weapons.sbc`
- `data/Scripts/MA/MarkerAmmoHitHandler.cs`
- `data/Scripts/MA/WriteToFile.cs`

### 5. Validate settings defensively

Settings loaded from world storage must retain defaults for missing or invalid values. Do not assume `settings.xml` exists or contains every property.

### 6. Never use subagents.

There is nothing else I need to say here.

### 7. Always document changes in the README and AGENTS files.

We need to keep the README and AGENTS files up to date with any changes made to the mod. This includes new features, bug fixes, and any other relevant information. This is important for both users and future maintainers of the mod. Always include a brief description of the change, the reason for the change, and any relevant links or references. Try not to override existing information in the README and AGENTS files, but if that info is outdated or incorrect, please update it. If you are unsure about what to include in the documentation, please ask for guidance.

### Shorthand Names

SE1 = Space Engineers 1
Note: Anytime you see "SE" in this document, it is referring to Space Engineers 1. This is to avoid confusion with Space Engineers 2, which is a different game. Please use "SE1" or "Space Engineers 1" in the docs.
