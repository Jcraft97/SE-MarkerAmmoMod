# Marker Ammo

Marker Ammo is a Space Engineers 1 mod that highlights players by a custom marker projectile. It's main purpose is for revealing a players location to other players. The hit handler should work in multiplayer, however I can't test this myself.

This mod adds a custom ammo called "Marker Ammo", this ammo only works with the semi-auto(basic) pistol. When a player is hit with the ammo, that hit player gets a glowing outline visible to all players. The glowing affect will timeout after a set amount of seconds in the config file.

The server distributes highlight updates with reliable secure messages, and each client applies the local outline to the hit character. This avoids a `KeyNotFoundException` in Space Engineers' `SetHighlightForAll` bookkeeping.

## Configuration

The mod creates and reads `settings.xml` through SE1 world storage. If the file or a setting is missing, the mod uses the defaults below.

```xml
<?xml version="1.0" encoding="utf-8"?>
<MarkerAmmoSettings>
  <AmmoSubtype>MA_MarkerAmmo</AmmoSubtype>
  <HighlightDurationSeconds>20</HighlightDurationSeconds>
  <HighlightPulseTimeInFrames>0</HighlightPulseTimeInFrames>
  <HighlightThickness>10</HighlightThickness>
</MarkerAmmoSettings>
```

- `AmmoSubtype`: projectile subtype to detect.
- `HighlightDurationSeconds`: highlight duration.
- `HighlightPulseTimeInFrames`: pulse timing in frames.
- `HighlightThickness`: highlight thickness.

The values are validated when loaded. Invalid colors or out-of-range numeric values use the documented defaults.

## In-game color control

While the semi-auto pistol is held, a compact screen-space panel shows five color swatches. A slightly larger box marks the selected color. Scroll the mouse wheel to cycle through the presets; the selected color is used for subsequent hit highlights and resets to red when the world is reloaded.