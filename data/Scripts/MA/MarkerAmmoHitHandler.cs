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
    public class MarkerAmmoSettings
    {
        public string AmmoSubtype { get; set; } = "MA_MarkerAmmo";
        public int HighlightDurationSeconds { get; set; } = 20;
        public int HighlightPulseTimeInFrames { get; set; } = 0;
        public int HighlightThickness { get; set; } = 10;
        public byte HighlightColorRed { get; set; } = 255;
        public byte HighlightColorGreen { get; set; } = 0;
        public byte HighlightColorBlue { get; set; } = 0;
        public byte HighlightColorAlpha { get; set; } = 255;

        [System.Xml.Serialization.XmlIgnore]
        public Color HighlightColor
        {
            get { return new Color(HighlightColorRed, HighlightColorGreen, HighlightColorBlue, HighlightColorAlpha); }
        }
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
        private MarkerAmmoSettings _settings;

        public override void BeforeStart()
        {
            _settings = Write.Load();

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
                    _settings.AmmoSubtype,
                    StringComparison.Ordinal))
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
            MyVisualScriptLogicProvider.SetHighlightLocal(
                entityName,
                _settings.HighlightThickness,
                _settings.HighlightPulseTimeInFrames,
                _settings.HighlightColor,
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