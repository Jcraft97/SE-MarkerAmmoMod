using System.Collections.Generic;
using Sandbox.ModAPI;
using Sandbox.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;

namespace Jcraft97.Test
{
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation,-5000)]
    public class test : MySessionComponentBase
    {
        private static readonly List<IMyPlayer> TmpPlayers = new List<IMyPlayer>();
        public override void UpdateAfterSimulation()
        {
            if (!MyAPIGateway.Input.IsNewKeyPressed(VRage.Input.MyKeys.R))
                return;

            var localCharacter = MyAPIGateway.Session?.Player?.Character;
            if (localCharacter == null)
                return;

            SetHighlightForAllExceptBots(localCharacter.Name, true, 10, 0, VRageMath.Color.Red);
        }
        /// <summary>Because bot presence causes SetHighlightForAll() to crash</summary>
        public static void SetHighlightForAllExceptBots(string entityName, bool enabled = true, int thickness = 10, int pulseTimeInFrames = 120, VRageMath.Color color = default(VRageMath.Color), string subPartNames = null)
        {
            TmpPlayers.Clear();
            MyAPIGateway.Players.GetPlayers(TmpPlayers);
            foreach(var p in TmpPlayers)
            {
                if(p.IsBot)
                    continue;

                MyVisualScriptLogicProvider.SetHighlight(entityName, enabled, thickness, pulseTimeInFrames, color, p.IdentityId, subPartNames);
            }
            TmpPlayers.Clear();
        }
    }
}