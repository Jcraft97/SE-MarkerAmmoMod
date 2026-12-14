using System;
using Sandbox.ModAPI;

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
                s.HighlightDurationSeconds = 60;
            if (s.HighlightPulseTimeInFrames < 0)
                s.HighlightPulseTimeInFrames = 120;
            if (s.HighlightThickness <= 0)
                s.HighlightThickness = 10;
            if (float.IsNaN(s.TracerDurationSeconds) || float.IsInfinity(s.TracerDurationSeconds) ||
                s.TracerDurationSeconds <= 0f || s.TracerDurationSeconds > 60f)
                s.TracerDurationSeconds = 2.0f;
            if (float.IsNaN(s.TracerThickness) || float.IsInfinity(s.TracerThickness) ||
                s.TracerThickness <= 0f || s.TracerThickness > 1f)
                s.TracerThickness = 0.025f;

            return s;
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
