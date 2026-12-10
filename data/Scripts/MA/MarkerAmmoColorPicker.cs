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
            public readonly string Value;
            public readonly Color Color;

            public ColorOption(string value, Color color)
            {
                Value = value;
                Color = color;
            }
        }

        private static readonly ColorOption[] ColorOptions =
        {
            new ColorOption("255,0,0", new Color(255, 0, 0)),
            new ColorOption("255,128,0", new Color(255, 128, 0)),
            new ColorOption("255,255,0", new Color(255, 255, 0)),
            new ColorOption("0,255,0", new Color(0, 255, 0)),
            new ColorOption("0,0,255", new Color(0, 0, 255))
        };

        private const float PanelPositionLeft = 0.84f;
        private const float PanelPositionTop = 0.852f;
        private const float PanelWidth = 0.085f;
        private const float PanelHeight = 0.020f;
        private const float SwatchWidth = 0.012f;
        private const float SwatchHeight = 0.012f;
        private const float SwatchGap = 0.004f;
        private const float SelectionPadding = 0.001f;

        private readonly MarkerAmmoSettings _settings;
        private VRage.ModAPI.IMyEntity _equippedTool;
        private bool _isPistolEquipped;
        private bool _isVisible;
        private int _selection;

        public MarkerAmmoColorPicker(MarkerAmmoSettings settings)
        {
            _settings = settings;
            _selection = FindColorOption(Write.ParseColor(settings.HighlightColorName));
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
            // Convert opacity
            float hudBackgroundOpacity = Math.Max(0f, Math.Min(1f,
                MyAPIGateway.Session.Config.HUDBkOpacity));
            Color backgroundColor = new Color(41, 54, 62);
            backgroundColor *= hudBackgroundOpacity * (hudBackgroundOpacity * 1.075f);
            backgroundColor.A = (byte)(hudBackgroundOpacity * 255f);

            var square = MyStringId.GetOrCompute("Square");
            //background box
            MyScreenSpaceSprite.Draw(square, new Vector2(PanelPositionLeft, PanelPositionTop), new Vector2(PanelWidth, PanelHeight),
            backgroundColor, MyGuiDrawAlignEnum.HORISONTAL_RIGHT_AND_VERTICAL_BOTTOM, layer: MyScreenSpaceLayer.AboveHud);


            float rowWidth = ColorOptions.Length * SwatchWidth + (ColorOptions.Length - 1) * SwatchGap;
            float rowLeft = PanelPositionLeft - PanelWidth + (PanelWidth - rowWidth) / 2f;
            float rowTop = PanelPositionTop - PanelHeight + (PanelHeight - SwatchHeight) / 2f;

            for (int i = 0; i < ColorOptions.Length; i++)
            {
                float swatchLeft = rowLeft + i * (SwatchWidth + SwatchGap);
                if (i == _selection)
                {   //Selecter box
                    MyScreenSpaceSprite.Draw(square, new Vector2(swatchLeft - SelectionPadding, rowTop - SelectionPadding), new Vector2(SwatchWidth + SelectionPadding * 2f, SwatchHeight + SelectionPadding * 2f), 
                    Color.White, MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP, layer: MyScreenSpaceLayer.AboveHud);
                }
                //All the color boxes
                MyScreenSpaceSprite.Draw(square, new Vector2(swatchLeft, rowTop), new Vector2(SwatchWidth, SwatchHeight), ColorOptions[i].Color, 
                MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP, layer: MyScreenSpaceLayer.AboveHud);
            }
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
            _settings.HighlightColorName = ColorOptions[index].Value;
            Write.Save(_settings);
        }
    }
}
