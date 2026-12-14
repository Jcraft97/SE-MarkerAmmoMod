# Marker Ammo

Marker Ammo is a Space Engineers 1 mod that highlights players by a custom marker projectile. It's main purpose is for revealing a players location to other players. The hit handler should work in multiplayer, however I can't test this myself.

This mod adds a custom ammo called "Marker Ammo", this ammo only works with the semi-auto(basic) pistol. When a player is hit with the ammo, that player will get a glowing outline that is visible to all players. The glowing affect will timeout after a set amount of seconds in the config file.

Confirmed hits on characters also show a brief tracer line from the equipped weapon's shoot origin (when exposed by the API) to the hit position. The server broadcasts the endpoints and selected marker color so every connected player can see the line; it disappears after about three quarters of a second.

Tracer diagnostics are written to the Space Engineers log, including handler setup, broadcasts, received lines, and draw failures.

## Configuration

The mod creates and reads `settings.xml` through SE1 world storage. If the file or a setting is missing, the mod uses the defaults below.

```xml
<?xml version="1.0" encoding="utf-8"?>
<MarkerAmmoSettings>
  <AmmoSubtype>MA_MarkerAmmo</AmmoSubtype>
  <HighlightDurationSeconds>20</HighlightDurationSeconds>
  <HighlightPulseTimeInFrames>0</HighlightPulseTimeInFrames>
  <HighlightThickness>10</HighlightThickness>
  <TracerEnabled>true</TracerEnabled>
  <TracerDurationSeconds>0.75</TracerDurationSeconds>
  <TracerThickness>0.025</TracerThickness>
</MarkerAmmoSettings>
```

- `AmmoSubtype`: projectile subtype to detect.
- `HighlightDurationSeconds`: highlight duration.
- `HighlightPulseTimeInFrames`: pulse timing in frames.
- `HighlightThickness`: highlight thickness.
- `TracerEnabled`: enables or disables hit tracer lines. Default: `true`.
- `TracerDurationSeconds`: tracer lifetime. Default: `0.75`; values outside `(0, 60]` use the default.
- `TracerThickness`: tracer line width. Default: `0.025`; values outside `(0, 1]` use the default.

The values are validated when loaded. Invalid colors or out-of-range numeric values use the documented defaults.

## In-game color control

While the semi-auto pistol is held, a compact screen-space panel shows five color swatches. A slightly larger box marks the selected color. Scroll the mouse wheel to cycle through the presets; the selected color is used for subsequent hit highlights and resets to red when the world is reloaded.
