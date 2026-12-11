using System;
using Sandbox.ModAPI;
using Sandbox.Game;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using System.Collections.Generic;

namespace Jcraft97.Test
{
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation)]
    public class Test : MySessionComponentBase
    {
        private static readonly List<IMyPlayer> TmpPlayers = new List<IMyPlayer>();
        public override void UpdateAfterSimulation()
        {
            if (!MyAPIGateway.Input.IsNewKeyPressed(VRage.Input.MyKeys.R))
                return;

            var localCharacter = MyAPIGateway.Session?.Player?.Character;
            if (localCharacter == null)
                return;

            MyVisualScriptLogicProvider.SetHighlightForAll(localCharacter.Name, true, 10, 0, VRageMath.Color.Red);
        }
        ///<summary>Digi's fix: Because bot presence causes SetHighlightForAll() to crash</summary>
        //public static void SetHighlightForAllExceptBots(string entityName, bool enabled = true, int thickness = 10, int pulseTimeInFrames = 120, VRageMath.Color color = default(VRageMath.Color), string subPartNames = null)
        //{
        //    TmpPlayers.Clear();
        //    MyAPIGateway.Players.GetPlayers(TmpPlayers);
        //    foreach(var p in TmpPlayers)
        //    {
        //        if(p.IsBot)
        //            continue;
        //
        //      MyVisualScriptLogicProvider.SetHighlight(entityName, enabled, thickness, pulseTimeInFrames, color, p.IdentityId, subPartNames);
        //    }
        //    TmpPlayers.Clear();
        //}
        
        
        // Clear highlights on unload
        public override MyObjectBuilder_SessionComponent GetObjectBuilder()
        {
            ClearHighlight();
            return null;
        }
        private void ClearHighlight()
        {
            var localCharacter = MyAPIGateway.Session?.Player?.Character;
            if (localCharacter == null)
                return;
            MyVisualScriptLogicProvider.SetHighlightForAll(localCharacter.Name, false, -1, 0,  VRageMath.Color.Red);
        }
    }   
}