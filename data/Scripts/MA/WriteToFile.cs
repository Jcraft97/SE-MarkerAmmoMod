using System;
using Sandbox.ModAPI;
using VRage.Utils;
using VRageMath;

namespace Jcraft97.MarkerAmmo
{
    public class Write
    {
        public static MarkerAmmoSettings Load()
        {
            MarkerAmmoSettings s = Utilities.DeserializeFromWorldStorage<MarkerAmmoSettings>("settings.xml", typeof(MarkerAmmoSettings));
            if (s == null)
                s = new MarkerAmmoSettings();

            if (string.IsNullOrWhiteSpace(s.AmmoSubtype))
                s.AmmoSubtype = "MA_MarkerAmmo";
            if (s.HighlightDurationSeconds <= 0)
                s.HighlightDurationSeconds = 20;
            if (s.HighlightPulseTimeInFrames < 0)
                s.HighlightPulseTimeInFrames = 0;
            if (s.HighlightThickness <= 0)
                s.HighlightThickness = 10;
            Color parsedColor;
            if (!TryParseColor(s.HighlightColorName, out parsedColor))
            {
                MyLog.Default.WriteLineAndConsole(
                    "Marker Ammo: invalid HighlightColorName in settings.xml; using Red.");
                s.HighlightColorName = "Red";
            }

            return s;
        }

        public static Color ParseColor(string name)
        {
            Color color;
            return TryParseColor(name, out color) ? color : Color.Red;
        }

        private static bool TryParseColor(string name, out Color color)
        {
            color = Color.Red;
            if (string.IsNullOrWhiteSpace(name))
                return false;

            System.Drawing.Color namedColor = System.Drawing.Color.FromName(name.Trim());
            if (!namedColor.IsKnownColor)
                return false;

            color = new Color(namedColor.R, namedColor.G, namedColor.B, namedColor.A);
            return true;
        }

        public static void Save(MarkerAmmoSettings settings)
        {
            if (MyAPIGateway.Session == null || !MyAPIGateway.Session.IsServer) return;
            if (settings == null) return;

            Utilities.SerializeToWorldStorage("settings.xml", typeof(MarkerAmmoSettings), settings);
        }
    }

    class Utilities
    {
        public static void SerializeToWorldStorage<T>(string filename, Type type, T data)
        {
            try
            {
                if (MyAPIGateway.Utilities.FileExistsInWorldStorage(filename, type))
                    MyAPIGateway.Utilities.DeleteFileInWorldStorage(filename, type);

                using (var writer = MyAPIGateway.Utilities.WriteFileInWorldStorage(filename, type))
                    writer.Write(MyAPIGateway.Utilities.SerializeToXML(data));

            }
            catch (Exception)
            {
                return;
            }
        }

        public static T DeserializeFromWorldStorage<T>(string filename, Type type)
        {
            try
            {
                if (!MyAPIGateway.Utilities.FileExistsInWorldStorage(filename, type)) return default(T);
                
                else
                    using (var reader = MyAPIGateway.Utilities.ReadFileInWorldStorage(filename, type))
                    {
                        var file = reader.ReadToEnd();
                        if (string.IsNullOrWhiteSpace(file)) return default(T);

                        return MyAPIGateway.Utilities.SerializeFromXML<T>(file);
                    }

            }
            catch (Exception)
            {
                return default(T);
            }
        }
    }
}