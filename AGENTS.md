# AGENTS.md

This repository is the MarkerAmmo mod for Space Engineers 1. Use the rules in this file when making changes or reviewing work related to the mod.

## Mission

Add Marker Ammo to Space Engineers 1. Marker Ammo uses a custom projectile and magazine to highlight characters when a projectile hits them.

# Important project facts

There are two main file types you can mod in SE 1. C# scripts and .SBC XML files. The C# scripts are compiled. The .SBC XML files are data files that the game reads at runtime.

Roughly speaking, the C# scripts are the “brains” of the mod, while the SBC files are the “data” that the brains operate on.

## What the files are

### C#
- `data/Scripts/MA/HitHandler.cs` registers a projectile hit interceptor in supported local and multiplayer sessions, identifies `MA_MarkerAmmo` hits, and applies/removes character highlights for non-bot players.
- `data/Scripts/MA/MarkerAmmoTracer.cs` broadcasts confirmed marker hit endpoints from the server and draws a brief line on each connected client.
- `data/Scripts/MA/MarkerAmmoColorPicker.cs` draws five screen-space color swatches while the semi-auto pistol is held, marks the selected swatch with a slightly larger box, cycles presets with the scroll wheel, and uses the vanilla HUD background tint and opacity adjustment.
- `data/Scripts/MA/WriteToFile.cs` loads and saves world-level `settings.xml` and validates settings.
### SBC
- `data/Ammos_MarkerAmmo.sbc` defines the `MA_MarkerAmmo` projectile.
- `data/AmmoMagazines_MarkerAmmo.sbc` defines the `MA_MarkerAmmoMagazine` magazine.
- `data/Blueprints_MarkerAmmo.sbc` defines magazine crafting and registers it with the consumables assembler classes.
- `data/Weapons.sbc` adds `MA_MarkerAmmoMagazine` to the semi-auto pistol weapon definition.

- `MarkerAmmo.csproj` builds the scripts as an x64 .NET Framework 4.8 class library named `MA.dll`.

## Runtime behavior

- The session component runs after simulation with descriptor priority `-5000`, before the highlight system it relies on.
- Hit handling runs in local worlds and multiplayer sessions when the session is server-authoritative and the projectile API is available.
- A hit is accepted only when the projectile ammo subtype equals `MarkerAmmoSettings.AmmoSubtype` and the hit entity is a character.
- Confirmed marker hits broadcast the equipped weapon shoot origin (or a character/owner position fallback) and hit position to connected players; clients draw a selected-color tracer for the configured lifetime with `MySimpleObjectDraw.DrawLine`.
- Tracer drawing can be disabled or configured by world settings for lifetime and thickness; those render values are included in the server's packet so all clients use the same values.
- Tracer messages use a session-scoped secure network handler and SE's ProtoBuf-backed binary utilities; receivers accept them only from the server and unregister the handler when the session unloads.
- Tracer logging reports handler registration, server sends, client receipt, the first successful draw, and the first draw failure for troubleshooting.
- Highlights are sent individually to non-bot players; do not use `SetHighlightForAll`, because bots can cause the game's all-player highlight implementation to throw.
- Highlights are tracked by character name and expire after 60 frames per configured highlight duration second.
- Highlights are cleared from tracked entities when the session component unloads or the world ends.
- The color indicator is available in sessions while the semi-auto pistol is held. Scrolling changes the color picker’s runtime color, which is passed directly to subsequent hit highlights; it resets to red when the world is reloaded. Its panel contains five swatches and uses the `(41, 54, 62)` HUD tint, scaling RGB with `IMySession.Config.HUDBkOpacity`.

## Settings

`settings.xml` is stored in SE1 world storage by `Write.Load()` and `Write.Save()`.

- `AmmoSubtype`: projectile ammo subtype to detect. Default: `MA_MarkerAmmo`.
- `HighlightDurationSeconds`: highlight lifetime in seconds. Default: `20`; non-positive values fall back to `20`.
- `HighlightPulseTimeInFrames`: highlight pulse timing in frames. Default: `0`; negative values fall back to `0`.
- `HighlightThickness`: highlight width. Default: `10`; non-positive values fall back to `10`.
- `TracerEnabled`: whether hit tracer lines are shown. Default: `true`.
- `TracerDurationSeconds`: tracer lifetime in seconds. Default: `0.75`; values outside `(0, 60]` fall back to `0.75`.
- `TracerThickness`: tracer line width. Default: `0.025`; values outside `(0, 1]` fall back to `0.025`.

Keep custom settings in world storage rather than adding them to the repository.

# General modding references

## Game modding docs

Basic Official docs to reference can be found here:

`https://www.spaceengineersgame.com/modding-guides/`

`https://keensoftwarehouse.github.io/SpaceEngineersModAPI/api/index.html` Incomplete but still useful for some reference.

More complete other docs can be found here:

`https://spaceengineers.wiki.gg/wiki/Modding`

`https://spaceengineers.wiki.gg/wiki/Modding/Reference/Programming/Whitelist` Whitelisted API reference. This is the most important reference for modding.

`https://malforge.github.io/spaceengineers/modapi/` Full API reference


## Key game file locations

Please add to this list if you find other useful locations.

### Log files

Ingame debug log files can be found here: `C:\Users\SYSTEM_NAME\AppData\Roaming\SpaceEngineers`

Note: `SYSTEM_NAME` is a placeholder and needs to be populated with the name of the users system.

### SE SBC files:

`C:\Program Files (x86)\Steam\steamapps\common\SpaceEngineers\Content\Data`

## Core rules


### 1. Stay within the public API surface

Space Engineers has a public API surface that is whitelisted for modding. The documentation for this API is available at the links above. This is non-negotiable. Any implementation must stay compatible with the whitelisted API list.

### 2. Always Compile the C# project before shipping changes

To build the C# project from the repository root, run `dotnet build`. The Space Engineers assembly references in the project use the default Steam installation path and must be adjusted if the game is installed elsewhere.

### 3. Never use subagents.

There is nothing else I need to say here.

### 4. Document changes in the README and AGENTS files.

We need to keep the AGENTS file up to date with any changes made to the mod. This includes new features, bug fixes, and any other relevant information. This is important for both users and future maintainers of the mod. Always include a brief description of the change, the reason for the change, and any relevant links or references. Try not to override existing information in the README and AGENTS files, but if that info is outdated or incorrect, please update it. If you are unsure about what to include in the documentation, please ask for guidance.

### Shorthand Names

SE1 = Space Engineers 1
Note: Anytime you see "SE" in this document, it is referring to Space Engineers 1. This is to avoid confusion with Space Engineers 2, which is a different game. Please use "SE1" or "Space Engineers 1" in the docs.
