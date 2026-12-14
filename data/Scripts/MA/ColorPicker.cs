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
            new ColorOption(new Color(255, 0, 0, 13)),// Red
            new ColorOption(new Color(255, 128, 0, 13)),// Orange
            new ColorOption(new Color(255, 255, 0, 13)),// Yellow
            new ColorOption(new Color(0, 255, 0, 13)),// Green
            new ColorOption(new Color(0, 255, 255, 13)),// Teal
            new ColorOption(new Color(0, 0, 255, 13))// Blue
        };

        private const int PanelPositionLeft = 1742;
        private const int PanelPositionTop = 1205;
        private const int BackGroundWidth = 190;
        private const int BackGroundHeight = 35;
        private const int SwatchWidth = 20;
        private const int SwatchHeight = 20;
        private const int SwatchGap = 10;
        private const int SelectorPadding = 3;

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

        public void Draw()// gets called 60 times a second after all other update methods, regardless of framerate, game pause or MyUpdateOrder.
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
            var BOX2 = new Rectangle(PanelPositionLeft, PanelPositionTop, BackGroundWidth, BackGroundHeight);
            
            MyScreenSpaceSprite.DrawPixels(square, BOX2, null, backgroundColor, layer: MyScreenSpaceLayer.BelowHud);

            int rowWidth = ColorOptions.Length * SwatchWidth + (ColorOptions.Length - 1) * SwatchGap;
            int rowLeft = PanelPositionLeft + (BackGroundWidth - rowWidth) / 2;
            int SwatchTop = PanelPositionTop + (BackGroundHeight - SwatchHeight) / 2;

            for (int i = 0; i < ColorOptions.Length; i++)
            {
                int SwatchLeft = rowLeft + i * (SwatchWidth + SwatchGap);

                //set the alpha color for ui
                var swatchColor = ColorOptions[i].Color;
                swatchColor.A = 255;

                //All the color boxes
                var BOX1 = new Rectangle(SwatchLeft, SwatchTop, SwatchWidth, SwatchHeight);

                MyScreenSpaceSprite.DrawPixels(square, BOX1, null, swatchColor, layer: MyScreenSpaceLayer.AboveHud);// This needs to stay as AboveHud

                if (i == _selection)
                {   //Selecter box
                    var BOX3 = new Rectangle(SwatchLeft - SelectorPadding, SwatchTop - SelectorPadding, SwatchWidth + SelectorPadding*2, SwatchHeight + SelectorPadding*2);

                    MyScreenSpaceSprite.DrawPixels(square, BOX3, null, new Color(150, 150, 150, 255), layer: MyScreenSpaceLayer.BelowHud);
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

        private void SelectColor(int index)
        {
            _selection = index;
            SelectedColor = ColorOptions[index].Color;
        }
    }
}
