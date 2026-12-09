using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using Sandbox.Game;
using VRage.Game.Components;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Utils;
using VRageMath;

namespace Jcraft97.MarkerAmmo
{
    internal static class MarkerAmmoSettings
    {
        public const string AmmoSubtype = "MA_MarkerAmmo";
        public const int HighlightDurationSeconds = 20;
        public const int HighlightPulseTimeInFrames = 0;
        public const int HighlightThickness = 10;
        public static readonly Color HighlightColor = Color.Red;
    }
    
    // must be lower priority number than MyHighlightSystem
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation, -5000)]
    public sealed class MarkerAmmoHitHandler : MySessionComponentBase
    {
        private sealed class HighlightTimer
        {
            public int FramesRemaining;
        }

        private readonly Dictionary<string, HighlightTimer> _highlightedEntityTimers = new Dictionary<string, HighlightTimer>();
        private readonly List<string> _expiredEntityNames = new List<string>();
        private HitInterceptor _projectileHitInterceptor;
        private IMyProjectiles _projectiles;

        public override void BeforeStart()
        {
            if (MyAPIGateway.Multiplayer == null || !MyAPIGateway.Multiplayer.IsServer)
                return;

            _projectiles = MyAPIGateway.Projectiles;
            if (_projectiles == null)
            {
                MyLog.Default.WriteLineAndConsole("Marker Ammo: projectile API is unavailable; hit marking is disabled.");
                return;
            }

            _projectileHitInterceptor = OnProjectileHit;
            _projectiles.AddOnHitInterceptor(0, _projectileHitInterceptor);
        }

        protected override void UnloadData()
        {
            if (_projectiles != null)
            {
                _projectiles.RemoveOnHitInterceptor(_projectileHitInterceptor);
                _projectiles = null;
            }

            ClearTrackedHighlights();
        }

        public override void UpdateAfterSimulation()
        {
            if (_projectiles == null || _highlightedEntityTimers.Count == 0)
                return;

            _expiredEntityNames.Clear();
            foreach (var highlightedEntity in _highlightedEntityTimers)
            {
                highlightedEntity.Value.FramesRemaining--;
                if (highlightedEntity.Value.FramesRemaining <= 0)
                    _expiredEntityNames.Add(highlightedEntity.Key);
            }

            foreach (var entityName in _expiredEntityNames)
            {
                MyVisualScriptLogicProvider.SetHighlightLocal(entityName, thickness: -1);
                _highlightedEntityTimers.Remove(entityName);
            }
        }

        public override MyObjectBuilder_SessionComponent GetObjectBuilder()
        // Clear highlights on unload
        {   
            ClearTrackedHighlights();
            return null;
        }

        private void OnProjectileHit(ref MyProjectileInfo projectile, ref MyProjectileHitInfo hitInfo)
        {
            if (projectile.ProjectileAmmoDefinition == null ||
                !string.Equals(
                    projectile.ProjectileAmmoDefinition.Id.SubtypeName.ToString(),
                    MarkerAmmoSettings.AmmoSubtype,
                    StringComparison.Ordinal))
                return;

            var character = hitInfo.HitEntity as IMyCharacter;
            if (character == null || MyAPIGateway.Players.GetPlayerControllingEntity(character) == null)
                return;

            _highlightedEntityTimers[character.Name] = new HighlightTimer
            {
                FramesRemaining = MarkerAmmoSettings.HighlightDurationSeconds * 60
            };
            ApplyHighlight(character.Name);
        }

        private static void ApplyHighlight(string entityName)
        {
            MyVisualScriptLogicProvider.SetHighlightLocal(
                entityName,
                MarkerAmmoSettings.HighlightThickness,
                MarkerAmmoSettings.HighlightPulseTimeInFrames,
                MarkerAmmoSettings.HighlightColor,
                -1L);
        }

        private void ClearTrackedHighlights()
        {
            foreach (var entityName in _highlightedEntityTimers.Keys)
                MyVisualScriptLogicProvider.SetHighlightLocal(entityName, thickness: -1);

            _highlightedEntityTimers.Clear();
        }
    }
}