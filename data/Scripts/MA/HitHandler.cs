using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using Sandbox.Game;
using VRage.Game.Components;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Utils;

namespace Jcraft97.MarkerAmmo
{
    public class MarkerAmmoSettings
    {
        public string AmmoSubtype { get; set; } = "MA_MarkerAmmo";
        public int HighlightDurationSeconds { get; set; } = 20;
        public int HighlightPulseTimeInFrames { get; set; } = 0;
        public int HighlightThickness { get; set; } = 10;
    }

    // must be lower priority number than MyHighlightSystem
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation, -5000)]
    public sealed class MarkerAmmoHitHandler : MySessionComponentBase
    {
        private static readonly List<IMyPlayer> TmpPlayers = new List<IMyPlayer>();

        private sealed class HighlightTimer
        {
            public int FramesRemaining;
        }

        private readonly Dictionary<string, HighlightTimer> _highlightedEntityTimers = new Dictionary<string, HighlightTimer>();
        private readonly List<string> _expiredEntityNames = new List<string>();
        private HitInterceptor _projectileHitInterceptor;
        private IMyProjectiles _projectiles;
        private MarkerAmmoColorPicker _colorPicker;
        private MarkerAmmoSettings _settings;

        public override void BeforeStart()
        {
            _settings = Write.Load();
            _colorPicker = new MarkerAmmoColorPicker();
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
            if (_settings != null)
                Write.Save(_settings);

            if (_projectiles != null)
            {
                _projectiles.RemoveOnHitInterceptor(_projectileHitInterceptor);
                _projectiles = null;
            }

            ClearTrackedHighlights();
        }

        public override void UpdateAfterSimulation()
        {
            _colorPicker.Update();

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
                SetHighlightForAllExceptBots(entityName, enabled: false);
                _highlightedEntityTimers.Remove(entityName);
            }
        }

        public override void Draw()
        {
            _colorPicker.Draw();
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
                !string.Equals(projectile.ProjectileAmmoDefinition.Id.SubtypeName.ToString(), _settings.AmmoSubtype, StringComparison.Ordinal))
                return;

            var character = hitInfo.HitEntity as IMyCharacter;
            if (character == null || MyAPIGateway.Players.GetPlayerControllingEntity(character) == null)
                return;

            _highlightedEntityTimers[character.Name] = new HighlightTimer
            {
                FramesRemaining = _settings.HighlightDurationSeconds * 60
            };
            ApplyHighlight(character.Name);
        }

        private void ApplyHighlight(string entityName)
        {
            SetHighlightForAllExceptBots(entityName,true, _settings.HighlightThickness, _settings.HighlightPulseTimeInFrames, _colorPicker.SelectedColor);
        }
        ///<summary>Digi's fix: Because bot presence causes SetHighlightForAll() to crash</summary>
        private static void SetHighlightForAllExceptBots(string entityName, bool enabled = true, int thickness = 10, int pulseTimeInFrames = 120, VRageMath.Color color = default(VRageMath.Color))
        {
            TmpPlayers.Clear();
            MyAPIGateway.Players.GetPlayers(TmpPlayers);
            {
                foreach (var p in TmpPlayers)
                {
                    if (p.IsBot)
                        continue;

                    MyVisualScriptLogicProvider.SetHighlight(entityName, enabled, thickness, pulseTimeInFrames, color, p.IdentityId);
                    MyLog.Default.WriteLineAndConsole("MarkerAmmo: Highlight set for" + entityName + p.IdentityId + p.IsBot);
                }
                TmpPlayers.Clear();
            }
        }

        private void ClearTrackedHighlights()
        {
            foreach (var entityName in _highlightedEntityTimers.Keys)
                SetHighlightForAllExceptBots(entityName, false, -1, _settings.HighlightPulseTimeInFrames,  _colorPicker.SelectedColor);

            _highlightedEntityTimers.Clear();
        }
    }
}