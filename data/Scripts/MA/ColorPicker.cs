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
            new ColorOption(new Color(0, 0, 255, 13))// Blue
        };

        private const float PanelPositionLeft = 0.75f;
        private const float PanelPositionTop = 0.832f;
        private const float BackGroundWidth = 0.085f;
        private const float BackGroundHeight = 0.020f;
        private const float SwatchWidth = 0.012f;
        private const float SwatchHeight = 0.012f;
        private const float SwatchGap = 0.004f;
        private const float SelectorPadding = 0.001f;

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
            MyScreenSpaceSprite.Draw(square, new Vector2(PanelPositionLeft, PanelPositionTop), new Vector2(BackGroundWidth, BackGroundHeight),
                backgroundColor, layer: MyScreenSpaceLayer.BelowHud);


            float rowWidth = ColorOptions.Length * SwatchWidth + (ColorOptions.Length - 1) * SwatchGap;
            float rowLeft = PanelPositionLeft + (BackGroundWidth - rowWidth) / 2f;
            float SwatchTop = PanelPositionTop + (BackGroundHeight - SwatchHeight) / 2f;

            for (int i = 0; i < ColorOptions.Length; i++)
            {
                float SwatchLeft = rowLeft + i * (SwatchWidth + SwatchGap);

                //set the alpha color for ui
                var swatchColor = ColorOptions[i].Color;
                swatchColor.A = 255;

                //All the color boxes
                MyScreenSpaceSprite.Draw(square, new Vector2(SwatchLeft, SwatchTop), new Vector2(SwatchWidth, SwatchHeight), swatchColor,
                    layer: MyScreenSpaceLayer.AboveHud);// This needs to stay as AboveHud

                if (i == _selection)
                {   //Selecter box
                    MyScreenSpaceSprite.Draw(square, new Vector2(SwatchLeft - SelectorPadding, SwatchTop - SelectorPadding), new Vector2(SwatchWidth + SelectorPadding * 2f, SwatchHeight + SelectorPadding * 2f),
                        new Color(150, 150, 150, 255), layer: MyScreenSpaceLayer.BelowHud);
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
