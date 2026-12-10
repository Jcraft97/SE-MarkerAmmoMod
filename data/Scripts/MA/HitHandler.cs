using System;
using System.Collections.Generic;
using System.Text;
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
        private const ushort HighlightMessageId = 0x4D37;

        private sealed class HighlightTimer
        {
            public int FramesRemaining;
        }

        private readonly Dictionary<string, HighlightTimer> _highlightedEntityTimers = new Dictionary<string, HighlightTimer>();
        private readonly List<string> _expiredEntityNames = new List<string>();
        private HitInterceptor _projectileHitInterceptor;
        private IMyProjectiles _projectiles;
        private IMyMultiplayer _multiplayer;
        private MarkerAmmoColorPicker _colorPicker;
        private MarkerAmmoSettings _settings;
        private bool _isDedicated;

        public override void BeforeStart()
        {
            _settings = Write.Load();
            _colorPicker = new MarkerAmmoColorPicker();
            _multiplayer = MyAPIGateway.Multiplayer;
            _isDedicated = MyAPIGateway.Utilities.IsDedicated;

            if (_multiplayer != null)
                _multiplayer.RegisterSecureMessageHandler(HighlightMessageId, OnHighlightMessage);

            if (_multiplayer == null || !_multiplayer.IsServer)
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

            if (_multiplayer != null)
            {
                _multiplayer.UnregisterSecureMessageHandler(HighlightMessageId, OnHighlightMessage);
                _multiplayer = null;
            }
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
                SetHighlight(entityName, false);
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
            SetHighlight(entityName, true);
        }

        private void SetHighlight(string entityName, bool enabled)
        {
            var thickness = enabled ? _settings.HighlightThickness : -1;
            var color = _colorPicker.SelectedColor;
            var pulseTimeInFrames = _settings.HighlightPulseTimeInFrames;

            if (!_isDedicated)
                MyVisualScriptLogicProvider.SetHighlightLocal(entityName, thickness, pulseTimeInFrames, color, -1L);

            if (_multiplayer == null || !_multiplayer.IsServer)
                return;

            var message = CreateHighlightMessage(entityName, enabled, thickness, pulseTimeInFrames, color);
            if (!_multiplayer.SendMessageToOthers(HighlightMessageId, message, reliable: true))
                MyLog.Default.WriteLineAndConsole("Marker Ammo: failed to broadcast a highlight update.");
        }

        private void OnHighlightMessage(ushort id, byte[] message, ulong sender, bool fromServer)
        {
            if (_multiplayer == null || _multiplayer.IsServer || !fromServer)
                return;

            string entityName;
            int thickness;
            int pulseTimeInFrames;
            VRageMath.Color color;
            if (!TryReadHighlightMessage(message, out entityName, out thickness, out pulseTimeInFrames, out color))
                return;

            MyVisualScriptLogicProvider.SetHighlightLocal(entityName, thickness, pulseTimeInFrames, color, -1L);
        }

        private static byte[] CreateHighlightMessage(string entityName, bool enabled, int thickness, int pulseTimeInFrames, VRageMath.Color color)
        {
            var nameBytes = Encoding.UTF8.GetBytes(entityName);
            if (nameBytes.Length > ushort.MaxValue)
                throw new ArgumentException("Highlight entity name is too long.", nameof(entityName));

            var message = new byte[15 + nameBytes.Length];
            message[0] = enabled ? (byte)1 : (byte)0;
            Buffer.BlockCopy(BitConverter.GetBytes((ushort)nameBytes.Length), 0, message, 1, 2);
            Buffer.BlockCopy(nameBytes, 0, message, 3, nameBytes.Length);

            var offset = 3 + nameBytes.Length;
            Buffer.BlockCopy(BitConverter.GetBytes(thickness), 0, message, offset, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(pulseTimeInFrames), 0, message, offset + 4, 4);
            message[offset + 8] = color.R;
            message[offset + 9] = color.G;
            message[offset + 10] = color.B;
            message[offset + 11] = color.A;
            return message;
        }

        private static bool TryReadHighlightMessage(byte[] message, out string entityName, out int thickness, out int pulseTimeInFrames, out VRageMath.Color color)
        {
            entityName = null;
            thickness = 0;
            pulseTimeInFrames = 0;
            color = default(VRageMath.Color);

            if (message == null || message.Length < 15 || message.Length > 1024 || message[0] > 1)
                return false;

            var nameLength = BitConverter.ToUInt16(message, 1);
            if (nameLength == 0 || message.Length != 15 + nameLength)
                return false;

            entityName = Encoding.UTF8.GetString(message, 3, nameLength);
            if (string.IsNullOrWhiteSpace(entityName))
                return false;

            var offset = 3 + nameLength;
            thickness = BitConverter.ToInt32(message, offset);
            pulseTimeInFrames = BitConverter.ToInt32(message, offset + 4);
            color = new VRageMath.Color(message[offset + 8], message[offset + 9], message[offset + 10], message[offset + 11]);

            return pulseTimeInFrames >= 0 && (message[0] == 0 ? thickness == -1 : thickness > 0);
        }

        private void ClearTrackedHighlights()
        {
            foreach (var entityName in _highlightedEntityTimers.Keys)
                SetHighlight(entityName, false);

            _highlightedEntityTimers.Clear();
        }
    }
}