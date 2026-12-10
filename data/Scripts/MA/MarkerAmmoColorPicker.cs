using Sandbox.ModAPI;
using VRage.Input;
using VRage.Utils;
using VRageMath;

namespace Jcraft97.MarkerAmmo
{
    private sealed class MarkerAmmoColorPicker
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

        private readonly MarkerAmmoSettings _settings;
        private bool _isOpen;
        private int _selection = -1;
        private Color _previewColor;

        public MarkerAmmoColorPicker(MarkerAmmoSettings settings)
        {
            _settings = settings;
        }

        public void Update()
        {
            if (MyAPIGateway.Multiplayer == null ||
                !MyAPIGateway.Multiplayer.IsServer || MyAPIGateway.Input == null)
                return;

            var input = MyAPIGateway.Input;
            if (!_isOpen)
            {
                if (!input.IsNewKeyPressed(MyKeys.F6))
                    return;

                _isOpen = true;
                _previewColor = Write.ParseColor(_settings.HighlightColorName);
                _selection = FindColorOption(_previewColor);
                return;
            }

            if (input.IsNewKeyPressed(MyKeys.F6) || input.IsNewKeyPressed(MyKeys.Escape))
            {
                _isOpen = false;
                return;
            }

            if (input.IsNewKeyPressed(MyKeys.Left))
                SelectColor(_selection < 0
                    ? ColorOptions.Length - 1
                    : (_selection + ColorOptions.Length - 1) % ColorOptions.Length);
            else if (input.IsNewKeyPressed(MyKeys.Right))
                SelectColor((_selection + 1) % ColorOptions.Length);

            if (input.IsNewKeyPressed(MyKeys.Enter))
            {
                ApplySelectedColor();
                _isOpen = false;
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
                _isOpen = false;
            }
            else if (Contains(cursor, new Vector2(PickerLeft + 0.205f, PickerTop + 0.275f),
                new Vector2(0.15f, 0.04f)))
            {
                _isOpen = false;
            }
        }

        public void Draw()
        {
            if (!_isOpen)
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
                new Vector2(0.055f, 0.035f), _previewColor,
                layer: MyScreenSpaceLayer.AboveHud);

            for (int i = 0; i < ColorOptions.Length; i++)
            {
                Vector2 position = GetSwatchPosition(i);
                if (i == _selection)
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
            _selection = index;
            _previewColor = ColorOptions[index].Color;
        }

        private void ApplySelectedColor()
        {
            if (_selection < 0)
                return;

            _settings.HighlightColorName = ColorOptions[_selection].Value;
            Write.Save(_settings);
        }
    }
}
