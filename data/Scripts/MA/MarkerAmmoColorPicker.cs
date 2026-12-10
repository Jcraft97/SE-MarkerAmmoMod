using System;
using Sandbox.ModAPI;
using VRage.Utils;
using VRageMath;

namespace Jcraft97.MarkerAmmo
{
    public sealed class MarkerAmmoColorPicker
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

        private const float PanelLeft = 0.76f;
        private const float PanelTop = 0.04f;
        private const float PanelWidth = 0.2f;
        private const float PanelHeight = 0.065f;

        private readonly MarkerAmmoSettings _settings;
        private VRage.ModAPI.IMyEntity _equippedTool;
        private bool _isPistolEquipped;
        private bool _isVisible;
        private int _selection;
        private Color _currentColor;

        public MarkerAmmoColorPicker(MarkerAmmoSettings settings)
        {
            _settings = settings;
            _currentColor = Write.ParseColor(settings.HighlightColorName);
            _selection = FindColorOption(_currentColor);
        }

        public void Update()
        {
            if (MyAPIGateway.Multiplayer == null ||
                !MyAPIGateway.Multiplayer.IsServer || MyAPIGateway.Input == null)
            {
                _isVisible = false;
                return;
            }

            var player = MyAPIGateway.Session == null ? null : MyAPIGateway.Session.Player;
            var character = player == null ? null : player.Character;
            var tool = character == null ? null : character.EquippedTool;

            if (tool != _equippedTool)
            {
                _equippedTool = tool;
                _isPistolEquipped = IsSemiAutoPistol(tool);
            }

            _isVisible = _isPistolEquipped;
            if (!_isVisible)
                return;

            int scrollDelta = MyAPIGateway.Input.DeltaMouseScrollWheelValue();
            if (scrollDelta > 0)
                SelectColor(_selection < 0 ? 0 : (_selection + 1) % ColorOptions.Length);
            else if (scrollDelta < 0)
                SelectColor(_selection < 0 ? ColorOptions.Length - 1 :
                    (_selection + ColorOptions.Length - 1) % ColorOptions.Length);
        }

        public void Draw()
        {
            if (!_isVisible)
                return;

            var square = MyStringId.GetOrCompute("Square");
            MyScreenSpaceSprite.Draw(square, new Vector2(PanelLeft, PanelTop),
                new Vector2(PanelWidth, PanelHeight), new Color(12, 16, 22, 220),
                layer: MyScreenSpaceLayer.AboveHud);
            MyScreenSpaceSprite.Draw(square, new Vector2(PanelLeft + 0.012f, PanelTop + 0.015f),
                new Vector2(0.035f, 0.035f), _currentColor,
                layer: MyScreenSpaceLayer.AboveHud);

            string colorName = _selection < 0 ? "Custom" : ColorOptions[_selection].Name;
            MyScreenSpaceText.Draw("White", "Highlight: " + colorName + "  [Scroll]",
                new Vector2(PanelLeft + 0.055f, PanelTop + 0.02f), 0.65f, Color.White,
                layer: MyScreenSpaceLayer.AboveHud);
        }

        private static bool IsSemiAutoPistol(VRage.ModAPI.IMyEntity tool)
        {
            if (tool == null)
                return false;

            var objectBuilder = tool.GetObjectBuilder();
            return objectBuilder != null &&
                string.Equals(objectBuilder.SubtypeName, "SemiAutoPistolGun", StringComparison.Ordinal);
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

        private void SelectColor(int index)
        {
            _selection = index;
            _currentColor = ColorOptions[index].Color;
            _settings.HighlightColorName = ColorOptions[index].Value;
            Write.Save(_settings);
        }
    }
}
