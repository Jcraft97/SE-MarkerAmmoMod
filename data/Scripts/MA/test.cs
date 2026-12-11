using System.Collections.Generic;
using Sandbox.Game;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Game.Components;
using VRageMath;
using VRage.Utils;

namespace Jcraft97.MarkerAmmo
{
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation,-5000)]
    public class Test : MySessionComponentBase
    {
        public static readonly List<IMyPlayer> TmpPlayers = new List<IMyPlayer>();
        public override void UpdateAfterSimulation()
        {
            var localCharacter = MyAPIGateway.Session?.Player?.Character;
            if (localCharacter == null)
                return;

            if (MyAPIGateway.Input.IsNewKeyPressed(VRage.Input.MyKeys.R))
            {
                SetHighlightForNonBotPlayers(localCharacter.Name, true, 10, 0, Color.Red);
                MyLog.Default.WriteLineAndConsole("Set Highlight for " + localCharacter.Name);
            }
            else if (MyAPIGateway.Input.IsNewKeyPressed(VRage.Input.MyKeys.Y))
            {
                SetHighlightForNonBotPlayers(localCharacter.Name, false, 0, 0, Color.Red);
                MyLog.Default.WriteLineAndConsole("Removed Highlight for " + localCharacter.Name);
            }
            return;
        }
        public static void SetHighlightForNonBotPlayers(string entityName, bool enabled = true, int thickness = 10, int pulseTimeInFrames = 120, VRageMath.Color color = default(VRageMath.Color), string subPartNames = null)
        {
            TmpPlayers.Clear();
            MyAPIGateway.Players.GetPlayers(TmpPlayers);
            foreach (var player in TmpPlayers)
            {
                if (player.IsBot)
                    continue;

                MyVisualScriptLogicProvider.SetHighlight(entityName, enabled, thickness, pulseTimeInFrames, color, player.IdentityId, subPartNames);
            }

            TmpPlayers.Clear();
        }
    }
}