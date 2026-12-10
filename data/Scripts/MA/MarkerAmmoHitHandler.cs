using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using Sandbox.Game;
using VRage.Game.Components;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Input;
using VRage.Utils;
using VRageMath;

namespace Jcraft97.MarkerAmmo
{
    public class MarkerAmmoSettings
    {
        public string AmmoSubtype { get; set; } = "MA_MarkerAmmo";
        public int HighlightDurationSeconds { get; set; } = 20;
        public int HighlightPulseTimeInFrames { get; set; } = 0;
        public int HighlightThickness { get; set; } = 10;
        public string HighlightColorName { get; set; } = "255,0,0";
    }

    // must be lower priority number than MyHighlightSystem
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation, -5000)]
    public sealed class MarkerAmmoHitHandler : MySessionComponentBase
    {
        private struct ColorOption
        {
            public readonly string Name;
            public readonly string Value;
            public readonly Color Color;

            public ColorOption(string name, string value, Color color)
            {
                Name = name;
                Value = value;
                Color = color;
            }
        }

        private static readonly ColorOption[] ColorOptions =
        {
            new ColorOption("Red", "255,0,0", new Color(255, 0, 0)),
            new ColorOption("Orange", "255,128,0", new Color(255, 128, 0)),
            new ColorOption("Yellow", "255,255,0", new Color(255, 255, 0)),
            new ColorOption("Green", "0,255,0", new Color(0, 255, 0)),
            new ColorOption("Cyan", "0,255,255", new Color(0, 255, 255)),
            new ColorOption("Blue", "0,0,255", new Color(0, 0, 255)),
            new ColorOption("Purple", "128,0,255", new Color(128, 0, 255)),
            new ColorOption("White", "255,255,255", new Color(255, 255, 255))
        };

        private const float PickerLeft = 0.29f;
        private const float PickerTop = 0.33f;
        private const float PickerWidth = 0.42f;
        private const float PickerHeight = 0.34f;
        private const float SwatchWidth = 0.065f;
        private const float SwatchHeight = 0.05f;
        private const float SwatchXSpacing = 0.085f;
        private const float SwatchYSpacing = 0.09f;

        private sealed class HighlightTimer
        {
            public int FramesRemaining;
        }

        private readonly Dictionary<string, HighlightTimer> _highlightedEntityTimers = new Dictionary<string, HighlightTimer>();
        private readonly List<string> _expiredEntityNames = new List<string>();
        private HitInterceptor _projectileHitInterceptor;
        private IMyProjectiles _projectiles;
        private MarkerAmmoSettings _settings;
        private bool _colorPickerOpen;
        private int _colorPickerSelection = -1;
        private Color _colorPickerPreviewColor;

        public override void BeforeStart()
        {
            _settings = Write.Load();

            if (MyAPIGateway.Multiplayer == null || !MyAPIGateway.Multiplayer.IsServer)
                return;

            _projectiles = MyAPIGateway.Projectiles;
            if (_projectiles == null)
            {
                MyLog.Default.WriteLineAndConsole("Marker Ammo: projectile API is unavailable; hit marking is disabled.");
                return;
            }

            _projectileHitInterceptor = OnProjectileHit;
            _projectiles.AddOnHitInterceptor(0, _projectileHitInterceptor);
        }

        protected override void UnloadData()
        {
            if (_settings != null)
                Write.Save(_settings);

            if (_projectiles != null)
            {
                _projectiles.RemoveOnHitInterceptor(_projectileHitInterceptor);
                _projectiles = null;
            }

            ClearTrackedHighlights();
        }

        public override void UpdateAfterSimulation()
        {
            UpdateColorPicker();

            if (_projectiles == null || _highlightedEntityTimers.Count == 0)
                return;

            _expiredEntityNames.Clear();
            foreach (var highlightedEntity in _highlightedEntityTimers)
            {
                highlightedEntity.Value.FramesRemaining--;
                if (highlightedEntity.Value.FramesRemaining <= 0)
                    _expiredEntityNames.Add(highlightedEntity.Key);
            }

            foreach (var entityName in _expiredEntityNames)
            {
                MyVisualScriptLogicProvider.SetHighlightLocal(entityName, thickness: -1);
                _highlightedEntityTimers.Remove(entityName);
            }
        }

        public override void Draw()
        {
            if (!_colorPickerOpen)
                return;

            var square = MyStringId.GetOrCompute("Square");
            MyScreenSpaceSprite.Draw(square, new Vector2(PickerLeft - 0.005f, PickerTop - 0.005f),
                new Vector2(PickerWidth + 0.01f, PickerHeight + 0.01f), Color.White,
                layer: MyScreenSpaceLayer.AboveHud);
            MyScreenSpaceSprite.Draw(square, new Vector2(PickerLeft, PickerTop),
                new Vector2(PickerWidth, PickerHeight), new Color(12, 16, 22, 240),
                layer: MyScreenSpaceLayer.AboveHud);

            MyScreenSpaceText.Draw("White", "Marker Ammo - Highlight Color",
                new Vector2(PickerLeft + 0.025f, PickerTop + 0.025f), 0.8f, Color.White,
                layer: MyScreenSpaceLayer.AboveHud);
            MyScreenSpaceSprite.Draw(square, new Vector2(PickerLeft + 0.31f, PickerTop + 0.025f),
                new Vector2(0.055f, 0.035f), _colorPickerPreviewColor,
                layer: MyScreenSpaceLayer.AboveHud);

            for (int i = 0; i < ColorOptions.Length; i++)
            {
                Vector2 position = GetSwatchPosition(i);
                if (i == _colorPickerSelection)
                {
                    MyScreenSpaceSprite.Draw(square, position - new Vector2(0.004f, 0.004f),
                        new Vector2(SwatchWidth + 0.008f, SwatchHeight + 0.008f), Color.White,
                        layer: MyScreenSpaceLayer.AboveHud);
                }

                MyScreenSpaceSprite.Draw(square, position, new Vector2(SwatchWidth, SwatchHeight),
                    ColorOptions[i].Color, layer: MyScreenSpaceLayer.AboveHud);
                MyScreenSpaceText.Draw("White", ColorOptions[i].Name,
                    new Vector2(position.X, position.Y + SwatchHeight + 0.005f), 0.55f, Color.White,
                    layer: MyScreenSpaceLayer.AboveHud);
            }

            DrawPickerButton("Apply  [Enter]", new Vector2(PickerLeft + 0.025f, PickerTop + 0.275f),
                new Vector2(0.15f, 0.04f));
            DrawPickerButton("Cancel  [Esc]", new Vector2(PickerLeft + 0.205f, PickerTop + 0.275f),
                new Vector2(0.15f, 0.04f));
            MyScreenSpaceText.Draw("White", "[F6] Toggle color picker",
                new Vector2(PickerLeft + 0.025f, PickerTop + 0.32f), 0.55f, Color.LightGray,
                layer: MyScreenSpaceLayer.AboveHud);
        }

        public override MyObjectBuilder_SessionComponent GetObjectBuilder()
        // Clear highlights on unload
        {
            ClearTrackedHighlights();
            return null;
        }

        private void OnProjectileHit(ref MyProjectileInfo projectile, ref MyProjectileHitInfo hitInfo)
        {
            if (projectile.ProjectileAmmoDefinition == null ||
                !string.Equals(
                    projectile.ProjectileAmmoDefinition.Id.SubtypeName.ToString(),
                    _settings.AmmoSubtype,
                    StringComparison.Ordinal))
                return;

            var character = hitInfo.HitEntity as IMyCharacter;
            if (character == null || MyAPIGateway.Players.GetPlayerControllingEntity(character) == null)
                return;

            _highlightedEntityTimers[character.Name] = new HighlightTimer
            {
                FramesRemaining = _settings.HighlightDurationSeconds * 60
            };
            ApplyHighlight(character.Name);
        }

        private void UpdateColorPicker()
        {
            if (_settings == null || MyAPIGateway.Multiplayer == null ||
                !MyAPIGateway.Multiplayer.IsServer || MyAPIGateway.Input == null)
                return;

            var input = MyAPIGateway.Input;
            if (!_colorPickerOpen)
            {
                if (!input.IsNewKeyPressed(MyKeys.F6))
                    return;

                _colorPickerOpen = true;
                _colorPickerPreviewColor = Write.ParseColor(_settings.HighlightColorName);
                _colorPickerSelection = FindColorOption(_colorPickerPreviewColor);
                return;
            }

            if (input.IsNewKeyPressed(MyKeys.F6) || input.IsNewKeyPressed(MyKeys.Escape))
            {
                _colorPickerOpen = false;
                return;
            }

            if (input.IsNewKeyPressed(MyKeys.Left))
                SelectColor(_colorPickerSelection < 0
                    ? ColorOptions.Length - 1
                    : (_colorPickerSelection + ColorOptions.Length - 1) % ColorOptions.Length);
            else if (input.IsNewKeyPressed(MyKeys.Right))
                SelectColor((_colorPickerSelection + 1) % ColorOptions.Length);

            if (input.IsNewKeyPressed(MyKeys.Enter))
            {
                ApplySelectedColor();
                _colorPickerOpen = false;
                return;
            }

            Vector2 cursor;
            if (!input.IsNewLeftMousePressed() || !MyScreenSpace.TryGetCursorPosition(out cursor))
                return;

            for (int i = 0; i < ColorOptions.Length; i++)
            {
                if (Contains(cursor, GetSwatchPosition(i), new Vector2(SwatchWidth, SwatchHeight)))
                {
                    SelectColor(i);
                    return;
                }
            }

            if (Contains(cursor, new Vector2(PickerLeft + 0.025f, PickerTop + 0.275f),
                new Vector2(0.15f, 0.04f)))
            {
                ApplySelectedColor();
                _colorPickerOpen = false;
            }
            else if (Contains(cursor, new Vector2(PickerLeft + 0.205f, PickerTop + 0.275f),
                new Vector2(0.15f, 0.04f)))
            {
                _colorPickerOpen = false;
            }
        }

        private static int FindColorOption(Color color)
        {
            for (int i = 0; i < ColorOptions.Length; i++)
            {
                if (ColorOptions[i].Color.Equals(color))
                    return i;
            }

            return -1;
        }

        private static Vector2 GetSwatchPosition(int index)
        {
            return new Vector2(
                PickerLeft + 0.025f + (index % 4) * SwatchXSpacing,
                PickerTop + 0.09f + (index / 4) * SwatchYSpacing);
        }

        private static bool Contains(Vector2 point, Vector2 position, Vector2 size)
        {
            return point.X >= position.X && point.X <= position.X + size.X &&
                point.Y >= position.Y && point.Y <= position.Y + size.Y;
        }

        private static void DrawPickerButton(string text, Vector2 position, Vector2 size)
        {
            MyScreenSpaceSprite.Draw(MyStringId.GetOrCompute("Square"), position, size,
                new Color(45, 54, 66, 255), layer: MyScreenSpaceLayer.AboveHud);
            MyScreenSpaceText.Draw("White", text, position + new Vector2(0.008f, 0.008f),
                0.6f, Color.White, layer: MyScreenSpaceLayer.AboveHud);
        }

        private void SelectColor(int index)
        {
            _colorPickerSelection = index;
            _colorPickerPreviewColor = ColorOptions[index].Color;
        }

        private void ApplySelectedColor()
        {
            if (_colorPickerSelection < 0)
                return;

            _settings.HighlightColorName = ColorOptions[_colorPickerSelection].Value;
            Write.Save(_settings);
        }

        private void ApplyHighlight(string entityName)
        {
            MyVisualScriptLogicProvider.SetHighlightLocal(
                entityName,
                _settings.HighlightThickness,
                _settings.HighlightPulseTimeInFrames,
                Write.ParseColor(_settings.HighlightColorName),
                -1L);
        }

        private void ClearTrackedHighlights()
        {
            foreach (var entityName in _highlightedEntityTimers.Keys)
                MyVisualScriptLogicProvider.SetHighlightLocal(entityName, thickness: -1);

            _highlightedEntityTimers.Clear();
        }
    }
}