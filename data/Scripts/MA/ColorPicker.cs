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
            public readonly Color Color;

            public ColorOption(Color color)
            {
                Color = color;
            }
        }

        private static readonly ColorOption[] ColorOptions =
        {
            new ColorOption(new Color(255, 0, 0, 0.05f)),// Red
            new ColorOption(new Color(255, 128, 0, 0.05f)),// Orange
            new ColorOption(new Color(255, 255, 0, 0.05f)),// Yellow
            new ColorOption(new Color(0, 255, 0, 0.05f)),// Green
            new ColorOption(new Color(0, 0, 255, 0.05f))// Blue
        };

        private const float PanelPositionLeft = 0.84f;
        private const float PanelPositionTop = 0.852f;
        private const float PanelWidth = 0.085f;
        private const float PanelHeight = 0.020f;
        private const float SwatchWidth = 0.012f;
        private const float SwatchHeight = 0.012f;
        private const float SwatchGap = 0.004f;
        private const float SelectionPadding = 0.001f;

        private VRage.ModAPI.IMyEntity _equippedTool;
        private bool _isPistolEquipped;
        private bool _isVisible;
        private int _selection;

        public Color SelectedColor { get; private set; }

        public MarkerAmmoColorPicker()
        {
            _selection = 0;
            SelectedColor = ColorOptions[_selection].Color;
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
            // Digi's code: convert opacity
            float hudBackgroundOpacity = Math.Max(0f, Math.Min(1f,
                MyAPIGateway.Session.Config.HUDBkOpacity));
            Color backgroundColor = new Color(41, 54, 62);
            backgroundColor *= hudBackgroundOpacity * (hudBackgroundOpacity * 1.075f);
            backgroundColor.A = (byte)(hudBackgroundOpacity * 255f);

            var square = MyStringId.GetOrCompute("Square");
            //background box
            MyScreenSpaceSprite.Draw(square, new Vector2(PanelPositionLeft, PanelPositionTop), new Vector2(PanelWidth, PanelHeight),
            backgroundColor, MyGuiDrawAlignEnum.HORISONTAL_RIGHT_AND_VERTICAL_BOTTOM, layer: MyScreenSpaceLayer.BelowHud);


            float rowWidth = ColorOptions.Length * SwatchWidth + (ColorOptions.Length - 1) * SwatchGap;
            float rowLeft = PanelPositionLeft - PanelWidth + (PanelWidth - rowWidth) / 2f;
            float rowTop = PanelPositionTop - PanelHeight + (PanelHeight - SwatchHeight) / 2f;

            for (int i = 0; i < ColorOptions.Length; i++)
            {
                float swatchLeft = rowLeft + i * (SwatchWidth + SwatchGap);
                
                //set the alpha color for ui
                Color swatchColor = ColorOptions[i].Color;
                swatchColor.A = 255;
                
                //All the color boxes
                MyScreenSpaceSprite.Draw(square, new Vector2(swatchLeft, rowTop), new Vector2(SwatchWidth, SwatchHeight), swatchColor, 
                MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP, layer: MyScreenSpaceLayer.AboveHud);// This needs to stay as AboveHud
                
                if (i == _selection)
                {   //Selecter box
                    MyScreenSpaceSprite.Draw(square, new Vector2(swatchLeft - SelectionPadding, rowTop - SelectionPadding), new Vector2(SwatchWidth + SelectionPadding * 2f, SwatchHeight + SelectionPadding * 2f), 
                    new Color(150, 150, 150, 255), MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP, layer: MyScreenSpaceLayer.BelowHud);
                }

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
            SelectedColor = ColorOptions[index].Color;
        }
    }
}
