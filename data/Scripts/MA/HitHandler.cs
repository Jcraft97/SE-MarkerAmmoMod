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
    public class MarkerAmmoSettings // Everything put here will go to the config file
    {
        public int HighlightDurationSeconds { get; set; } = 60;// 60 should be default
        public int HighlightPulseTimeInFrames { get; set; } = 0;
        public int HighlightThickness { get; set; } = 10;// Needs to stay at 10
        public bool TracerEnabled { get; set; } = true;
        public float TracerDurationSeconds { get; set; } = 2.0f;
        public float TracerThickness { get; set; } = 0.025f;
    }

    // must be lower priority number than MyHighlightSystem
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation, -5000)]
    public sealed class MarkerAmmoHitHandler : MySessionComponentBase
    {
        public static MarkerAmmoHitHandler Instance; // the only way to access session comp from other classes and the only accepted static field.
        private static readonly List<IMyPlayer> TmpPlayers = new List<IMyPlayer>();

        private sealed class HighlightTimer
        {
            public int FramesRemaining;
            public VRageMath.Color SavedColor;
        }

        private readonly Dictionary<string, HighlightTimer> _highlightedEntityTimers = new Dictionary<string, HighlightTimer>();
        private readonly List<string> _expiredEntityNames = new List<string>();
        private HitInterceptor _projectileHitInterceptor;
        private IMyProjectiles _projectiles;
        private MarkerAmmoColorPicker _colorPicker;
        private MarkerAmmoSettings _settings;
        private readonly string AmmoSubtype = "MA_MarkerAmmo";

        public override void BeforeStart()// executed before the world starts updating
        {
            _settings = MarkerAmmoWrite.Load();
            _colorPicker = new MarkerAmmoColorPicker();
            MarkerAmmoTracer.Load(_settings);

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
            // HIGHLY recommended to always catch errors here because the game will catch them anyway
            //  and consequently will prevent other mods' UnloadData() from triggering when that happens.
            try
            {
                // executed when world is exited to unregister events and stuff.
                if (_settings != null)
                MarkerAmmoWrite.Save(_settings);

                MarkerAmmoTracer.Unload();

                if (_projectiles != null)
                {
                    _projectiles.RemoveOnHitInterceptor(_projectileHitInterceptor);
                    _projectiles = null;
                }

                ClearTrackedHighlights();
            }
            catch(Exception e)
            {
                MyLog.Default.Error(e.ToString());
            }
            finally
            {
                Instance = null; // important for avoiding this instance and all its references to remain allocated in memory
            }
        }

        public override void UpdateAfterSimulation()// executed every tick, 60 times a second, after physics simulation and only if game is not paused.
        {
            _colorPicker.Update();
            MarkerAmmoTracer.Update();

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

        public override void Draw()// gets called 60 times a second after all other update methods, regardless of framerate, game pause or MyUpdateOrder.
        {
            _colorPicker.Draw();
            MarkerAmmoTracer.Draw();
        }

        public override MyObjectBuilder_SessionComponent GetObjectBuilder()
        // HACK: Highlights are saved to Sandbox.sbc. Temporarily remove them while
        // the game is saving, then restore them on the next game thread tick.
        {
            if (_settings == null || _colorPicker == null)
                return null;

            var highlightColors = new Dictionary<string, VRageMath.Color>();
            foreach (var highlightedEntity in _highlightedEntityTimers)
                highlightColors.Add(highlightedEntity.Key, highlightedEntity.Value.SavedColor);

            foreach (var entityName in highlightColors.Keys)//unload
            {
                SetHighlightForAllExceptBots(entityName, false, -1);
                MyLog.Default.WriteLineAndConsole(">>>MarkerAmmo: Temporarily removed set highlight for " + entityName);
            }

            MyAPIGateway.Utilities.InvokeOnGameThread(() =>//reload
            {
                foreach (var highlightedEntity in highlightColors)
                {
                    if (_highlightedEntityTimers.ContainsKey(highlightedEntity.Key))
                        SetHighlightForAllExceptBots(highlightedEntity.Key, true, _settings.HighlightThickness, _settings.HighlightPulseTimeInFrames, highlightedEntity.Value);
                    MyLog.Default.WriteLineAndConsole(">>>MarkerAmmo: Reloaded set highlight for " + highlightedEntity.Key + " " + highlightedEntity.Value);
                }
            });

            return null;
        }

        private void OnProjectileHit(ref MyProjectileInfo projectile, ref MyProjectileHitInfo hitInfo)
        {
            if (projectile.ProjectileAmmoDefinition == null ||
                !string.Equals(projectile.ProjectileAmmoDefinition.Id.SubtypeName.ToString(), AmmoSubtype, StringComparison.Ordinal))
                return;

            var character = hitInfo.HitEntity as IMyCharacter;
            if (character == null)
                return;

            MarkerAmmoTracer.AddAndBroadcast(projectile, hitInfo.HitPosition, _colorPicker.SelectedColor);
            SetHighlightForAllExceptBots(character.Name, false, -1);// clear any highlights the player has so they dont stack
            _highlightedEntityTimers[character.Name] = new HighlightTimer
            {
                FramesRemaining = _settings.HighlightDurationSeconds * 60,
                SavedColor = _colorPicker.SelectedColor
            };
            SetHighlightForAllExceptBots(character.Name, true, _settings.HighlightThickness, _settings.HighlightPulseTimeInFrames, _colorPicker.SelectedColor);
            MyLog.Default.WriteLineAndConsole(">>>MarkerAmmo: Highlight set for " + character.Name);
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
                    MyLog.Default.WriteLineAndConsole(">>>MarkerAmmo: SetHighlightForAllExceptBots Called " + entityName + " " + p.IdentityId + " Is player Bot:" + p.IsBot);
                }
                TmpPlayers.Clear();
            }
        }

        private void ClearTrackedHighlights()
        {
            foreach (var entityName in _highlightedEntityTimers.Keys)
                SetHighlightForAllExceptBots(entityName, false, -1, _settings.HighlightPulseTimeInFrames, _colorPicker.SelectedColor);
            MyLog.Default.WriteLineAndConsole(">>>MarkerAmmo: Removed Highlight set");

            _highlightedEntityTimers.Clear();
        }
    }
}
