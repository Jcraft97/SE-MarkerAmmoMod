using System;
using System.Collections.Generic;
using ProtoBuf;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Utils;
using VRageMath;
using VRageRender;

namespace Jcraft97.MarkerAmmo
{
    /// <summary>
    /// Broadcasts confirmed marker hits and draws their short-lived tracer on each client.
    /// This code was fully made by Codex, I haven't cleaned it up yet.
    /// </summary>
    internal static class MarkerAmmoTracer
    {
        private const ushort NetworkChannel = 0x6D3A;

        private sealed class TracerLine
        {
            public Vector3D Start;
            public Vector3D End;
            public Vector4 Color;
            public float Thickness;
            public int FramesRemaining;
        }

        private static readonly List<TracerLine> ActiveLines = new List<TracerLine>();
        private static readonly List<IMyPlayer> Players = new List<IMyPlayer>();
        private static readonly Action<ushort, byte[], ulong, bool> MessageHandler = OnMessageReceived;
        private static bool _handlerRegistered;
        private static bool _isServer;
        private static bool _drawLogged;
        private static bool _drawErrorLogged;
        private static MarkerAmmoSettings _settings;

        public static void Load(MarkerAmmoSettings settings)
        {
            _settings = settings;
            var multiplayer = MyAPIGateway.Multiplayer;
            if (multiplayer == null)
                return;

            _isServer = multiplayer.IsServer;
            multiplayer.RegisterSecureMessageHandler(NetworkChannel, MessageHandler);
            _handlerRegistered = true;
            MyLog.Default.WriteLineAndConsole(
                "Marker Ammo tracer: secure network handler registered; server=" + _isServer +
                "; enabled=" + (_settings != null && _settings.TracerEnabled) +
                "; durationSeconds=" + (_settings == null ? 0f : _settings.TracerDurationSeconds) +
                "; thickness=" + (_settings == null ? 0f : _settings.TracerThickness));
        }

        public static void AddAndBroadcast(MyProjectileInfo projectile, Vector3D end, Color color)
        {
            if (!_isServer || MyAPIGateway.Multiplayer == null || _settings == null || !_settings.TracerEnabled)
                return;

            string startSource;
            var start = GetWeaponStart(projectile, out startSource);
            var durationFrames = (int)Math.Round(_settings.TracerDurationSeconds * 60f);
            var line = new TracerLine
            {
                Start = start,
                End = end,
                Color = color.ToVector4(),
                Thickness = _settings.TracerThickness,
                FramesRemaining = durationFrames
            };

            // A listen-server host also needs a local render; dedicated servers do not render.
            if (MyAPIGateway.Utilities == null || !MyAPIGateway.Utilities.IsDedicated)
                ActiveLines.Add(line);

            MyLog.Default.WriteLineAndConsole(
                "Marker Ammo tracer: marker character hit; start=" + start + "; startSource=" + startSource + "; hit=" + end +
                "; length=" + Vector3D.Distance(start, end) + "m" +
                "; dedicated=" + (MyAPIGateway.Utilities != null && MyAPIGateway.Utilities.IsDedicated));

            var packet = MyAPIGateway.Utilities.SerializeToBinary(new MarkerAmmoTracerPacket
            {
                StartX = line.Start.X,
                StartY = line.Start.Y,
                StartZ = line.Start.Z,
                EndX = line.End.X,
                EndY = line.End.Y,
                EndZ = line.End.Z,
                Red = (byte)(line.Color.X * 255f),
                Green = (byte)(line.Color.Y * 255f),
                Blue = (byte)(line.Color.Z * 255f),
                Alpha = (byte)(line.Color.W * 255f),
                DurationFrames = durationFrames,
                Thickness = line.Thickness
            });
            Players.Clear();
            MyAPIGateway.Multiplayer.Players.GetPlayers(Players);
            var enumeratedPlayerCount = Players.Count;
            var skippedLocalCount = 0;
            var recipientCount = 0;
            var sendFailureCount = 0;
            foreach (var player in Players)
            {
                if (player == null)
                    continue;
                if (player.SteamUserId == MyAPIGateway.Multiplayer.MyId)
                {
                    skippedLocalCount++;
                    continue;
                }

                if (MyAPIGateway.Multiplayer.SendMessageTo(NetworkChannel, packet, player.SteamUserId, reliable: true))
                    recipientCount++;
                else
                    sendFailureCount++;
            }
            Players.Clear();
            MyLog.Default.WriteLineAndConsole(
                "Marker Ammo tracer: broadcast attempted; players=" + enumeratedPlayerCount +
                "; skippedLocal=" + skippedLocalCount + "; sent=" + recipientCount +
                "; failed=" + sendFailureCount);
        }

        public static void Update()
        {
            for (var i = ActiveLines.Count - 1; i >= 0; i--)
            {
                ActiveLines[i].FramesRemaining--;
                if (ActiveLines[i].FramesRemaining <= 0)
                    ActiveLines.RemoveAt(i);
            }
        }

        public static void Draw()
        {
            for (var i = 0; i < ActiveLines.Count; i++)
            {
                var line = ActiveLines[i];
                var color = line.Color;
                try
                {
                    MySimpleObjectDraw.DrawLine(
                        line.Start,
                        line.End,
                        MyStringId.GetOrCompute("WeaponLaser"),
                        ref color,
                        line.Thickness,
                        MyBillboard.BlendTypeEnum.Standard);

                    if (!_drawLogged)
                    {
                        _drawLogged = true;
                        MyLog.Default.WriteLineAndConsole("Marker Ammo tracer: DrawLine called successfully.");
                    }
                }
                catch (Exception exception)
                {
                    if (!_drawErrorLogged)
                    {
                        _drawErrorLogged = true;
                        MyLog.Default.WriteLineAndConsole("Marker Ammo tracer: DrawLine failed: " + exception);
                    }
                }
            }
        }

        public static void Unload()
        {
            var multiplayer = MyAPIGateway.Multiplayer;
            if (_handlerRegistered && multiplayer != null)
                multiplayer.UnregisterSecureMessageHandler(NetworkChannel, MessageHandler);

            _handlerRegistered = false;
            _isServer = false;
            _settings = null;
            _drawLogged = false;
            _drawErrorLogged = false;
            ActiveLines.Clear();
            Players.Clear();
        }

        private static void OnMessageReceived(ushort channel, byte[] data, ulong senderSteamId, bool isFromServer)
        {
            if (channel != NetworkChannel || _isServer || !isFromServer || data == null || data.Length == 0)
                return;

            MarkerAmmoTracerPacket packet;
            try
            {
                packet = MyAPIGateway.Utilities.SerializeFromBinary<MarkerAmmoTracerPacket>(data);
            }
            catch (Exception)
            {
                return;
            }

            if (packet == null)
                return;

            var start = new Vector3D(packet.StartX, packet.StartY, packet.StartZ);
            var end = new Vector3D(packet.EndX, packet.EndY, packet.EndZ);
            if (!IsFinite(start) || !IsFinite(end))
                return;

            var color = new Vector4(packet.Red / 255f, packet.Green / 255f, packet.Blue / 255f, packet.Alpha / 255f);
            if (packet.DurationFrames <= 0 || packet.DurationFrames > 3600 ||
                float.IsNaN(packet.Thickness) || float.IsInfinity(packet.Thickness) ||
                packet.Thickness <= 0f || packet.Thickness > 1f)
                return;
            MyLog.Default.WriteLineAndConsole(
                "Marker Ammo tracer: received server line; sender=" + senderSteamId + "; origin=" + start + "; hit=" + end);

            // Network callbacks may run outside the simulation thread; queue state changes safely.
            MyAPIGateway.Utilities.InvokeOnGameThread(() => ActiveLines.Add(new TracerLine
            {
                Start = start,
                End = end,
                Color = color,
                Thickness = packet.Thickness,
                FramesRemaining = packet.DurationFrames
            }));
        }

        private static bool IsFinite(Vector3D vector)
        {
            return !double.IsNaN(vector.X) && !double.IsInfinity(vector.X) &&
                   !double.IsNaN(vector.Y) && !double.IsInfinity(vector.Y) &&
                   !double.IsNaN(vector.Z) && !double.IsInfinity(vector.Z);
        }

        private static Vector3D GetWeaponStart(MyProjectileInfo projectile, out string source)
        {
            var shooterCharacter = projectile.OwnerEntityAbsolute as IMyCharacter;
            if (shooterCharacter == null)
                shooterCharacter = projectile.OwnerEntity as IMyCharacter;

            if (shooterCharacter != null)
            {
                var equippedTool = shooterCharacter.EquippedTool;
                var shootOrigin = equippedTool as IMyShootOrigin;
                if (shootOrigin != null)
                {
                    source = "equipped weapon shoot origin";
                    return shootOrigin.ShootOrigin;
                }

                if (equippedTool != null)
                {
                    source = "equipped weapon world matrix";
                    return equippedTool.WorldMatrix.Translation;
                }

                source = "shooter head matrix";
                return shooterCharacter.GetHeadMatrix(true).Translation;
            }

            if (projectile.OwnerEntity != null)
            {
                source = "owner entity world matrix";
                return projectile.OwnerEntity.WorldMatrix.Translation;
            }

            if (projectile.OwnerEntityAbsolute != null)
            {
                source = "absolute owner world matrix";
                return projectile.OwnerEntityAbsolute.WorldMatrix.Translation;
            }

            source = "projectile origin fallback";
            return projectile.Origin;
        }
    }

    [ProtoContract]
    public sealed class MarkerAmmoTracerPacket
    {
        [ProtoMember(1)] public double StartX;
        [ProtoMember(2)] public double StartY;
        [ProtoMember(3)] public double StartZ;
        [ProtoMember(4)] public double EndX;
        [ProtoMember(5)] public double EndY;
        [ProtoMember(6)] public double EndZ;
        [ProtoMember(7)] public byte Red;
        [ProtoMember(8)] public byte Green;
        [ProtoMember(9)] public byte Blue;
        [ProtoMember(10)] public byte Alpha;
        [ProtoMember(11)] public int DurationFrames;
        [ProtoMember(12)] public float Thickness;
    }
}
