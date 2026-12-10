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
                s.HighlightColorName = "255,0,0";
            }

            return s;
        }

        public static Color ParseColor(string name)
        {
            Color color;
            return TryParseColor(name, out color) ? color : Color.Red;
        }

        public static bool TryParseColor(string text, out Color color) //Digi's fix
        {
            MyLog.Default.WriteLineAndConsole("Marker Ammo: Color from file:" + text);//log before spilt
            color = default(Color);
            string[] split = text.Split(',');
            if(split.Length != 3 && split.Length != 4)
                return false;

            byte r, g, b, a = 255;
            if(byte.TryParse(split[0], out r)
            && byte.TryParse(split[1], out g)
            && byte.TryParse(split[2], out b)
            && (split.Length == 3 || byte.TryParse(split[3], out a)))
            {
                color = new Color(r, g, b, a);
                MyLog.Default.WriteLineAndConsole(text);//log after spilt?
                return true;
            }
            return false;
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