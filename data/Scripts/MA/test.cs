using System;
using Sandbox.Game;
using Sandbox.ModAPI;
using VRage.Game.Components;
using VRageMath;

namespace Jcraft97.MarkerAmmo
{
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation,-5000)]
    public class test : MySessionComponentBase
    {
        public override void UpdateAfterSimulation()
        {
            //if (!MyAPIGateway.Input.IsNewKeyPressed(VRage.Input.MyKeys.R))
                return;

            //var localCharacter = MyAPIGateway.Session?.Player?.Character;
            //if (localCharacter == null)
            //   return;

            //MyVisualScriptLogicProvider.SetHighlightForAll(localCharacter.Name, true, 10, 0, Color.Red);
        }
    }
}