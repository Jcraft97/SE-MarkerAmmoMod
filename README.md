# Marker Ammo

Marker Ammo is a Space Engineers 1 mod that highlights players by a custom marker projectile. It's main purpose is for revealing a players location to other players. The hit handler should work in multiplayer, however I can't test this myself.

This mod adds a custom ammo called "Marker Ammo", this ammo only works with the semi-auto(basic) pistol. When a player is hit with the ammo, that player will get a glowing outline that is visible to all players. The glowing affect will timeout after a set amount of seconds in the config file.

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

## In-game color control

While the semi-auto pistol is held, a small screen-space indicator shows the current highlight color. Scroll the mouse wheel to cycle through eight preset RGB colors; each change saves to the world's `HighlightColorName` setting.

The indicator and scroll control are implemented in `data/Scripts/MA/MarkerAmmoColorPicker.cs`. The control is available in server-authoritative sessions and edits the existing world setting rather than adding a separate configuration file.