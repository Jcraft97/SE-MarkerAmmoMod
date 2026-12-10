# Marker Ammo

Marker Ammo is a Space Engineers 1 mod that highlights player-controlled characters hit by a custom marker projectile. It is useful for identifying successful hits during combat testing or training.

## Features

- Adds a craftable Marker Ammo magazine to the semi-auto pistol.
- Adds the `MA_MarkerAmmo` projectile definition.
- Highlights hit player-controlled characters in supported local worlds and multiplayer sessions.
- Automatically removes highlights after a configured duration.
- Clears tracked highlights when the mod unloads.
- Stores configurable highlight behavior in world-level `settings.xml`.

## Ammunition

The mod adds:

- Ammo magazine: `MA_MarkerAmmoMagazine`
- Ammo definition: `MA_MarkerAmmo`

The magazine is available in the consumables and elite consumables assembler blueprint classes. Its crafting recipe requires:

- 1 Iron ingot
- 1 Nickel ingot
- 0.15 Magnesium ingots
- 1 Stone ingot

Production time is 3 seconds. The magazine is compatible with the semi-auto pistol.

## Configuration

The mod creates and reads `settings.xml` through SE1 world storage. If the file or a setting is missing, the mod uses the defaults below.

```xml
<?xml version="1.0" encoding="utf-8"?>
<MarkerAmmoSettings>
  <AmmoSubtype>MA_MarkerAmmo</AmmoSubtype>
  <HighlightDurationSeconds>20</HighlightDurationSeconds>
  <HighlightPulseTimeInFrames>0</HighlightPulseTimeInFrames>
  <HighlightThickness>10</HighlightThickness>
  <HighlightColorName>255,0,0</HighlightColorName>
</MarkerAmmoSettings>
```

- `AmmoSubtype`: projectile subtype to detect.
- `HighlightDurationSeconds`: highlight duration.
- `HighlightPulseTimeInFrames`: pulse timing in frames.
- `HighlightThickness`: highlight thickness.
- `HighlightColorName`: RGB as `R,G,B`, or RGBA as `R,G,B,A`. Values must use decimal bytes from 0 to 255.

The values are validated when loaded. Invalid colors or out-of-range numeric values use the documented defaults.

## Installation

Subscribe to or copy the mod into the Space Engineers mod directory and enable it in the world. Because the mod includes compiled C# scripts and SBC data, testing requires a complete copy of the repository folder:

```text
MarkerAmmo/
  data/
  MarkerAmmo.csproj
```

The hit handler works in local worlds and multiplayer sessions where it has server authority. Sessions should run with mods enabled and the configured ammo available to the semi-auto pistol.

## Building

The project targets .NET Framework 4.8 and is built for x64:

```powershell
dotnet build
```

The build expects the default Steam SE1 installation:

```text
C:\Program Files (x86)\Steam\steamapps\common\SpaceEngineers\Bin64
```

If SE1 is installed elsewhere, update the assembly hint paths in [MarkerAmmo.csproj](./MarkerAmmo.csproj).

## Testing

Test in a local world or multiplayer-hosted/dedicated-server world:

1. Enable the mod.
2. Craft or obtain `MA_MarkerAmmoMagazine`.
3. Load it into a semi-auto pistol.
4. Hit a player-controlled character.
5. Confirm the configured highlight appears and expires.
6. Reload or unload the session and confirm stale highlights are cleared.

## Implementation

- [MarkerAmmoHitHandler.cs](./data/Scripts/MA/MarkerAmmoHitHandler.cs) receives projectile hits and manages highlights.
- [WriteToFile.cs](./data/Scripts/MA/WriteToFile.cs) handles world-storage settings and color parsing.
- [Ammos_MarkerAmmo.sbc](./data/Ammos_MarkerAmmo.sbc) defines projectile behavior.
- [AmmoMagazines_MarkerAmmo.sbc](./data/AmmoMagazines_MarkerAmmo.sbc) defines magazine capacity and ammo linkage.
- [Blueprints_MarkerAmmo.sbc](./data/Blueprints_MarkerAmmo.sbc) defines crafting.
- [Weapons.sbc](./data/Weapons.sbc) registers the magazine with the semi-auto pistol.
