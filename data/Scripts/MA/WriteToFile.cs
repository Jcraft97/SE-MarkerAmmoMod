using System;
using Sandbox.ModAPI;
using Sandbox.Game;

namespace Jcraft97.MarkerAmmo
{
    public class Settings
    {
        public static Settings Load()
        {
            Settings s = Utilities.DeserializeFromWorldStorage<Settings>("settings.xml", typeof(Settings));
            if (s == null) return new Settings();

            return s;
        }

        public void Save()
        {
            if (!MyAPIGateway.Session.IsServer) return;

            Utilities.SerializeToWorldStorage("settings.xml", typeof(Settings), this);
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

                else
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