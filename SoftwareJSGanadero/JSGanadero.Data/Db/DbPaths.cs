using System;
using System.IO;

namespace JSGanadero.Data.Db
{
    public static class DbPaths
    {
        public static string GetAppDataFolder()
        {
            var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var folder = Path.Combine(root, "JSGanadero");
            Directory.CreateDirectory(folder);
            return folder;
        }

        public static string GetDbFilePath()
        {
            return Path.Combine(GetAppDataFolder(), "jsganadero.db");
        }
    }
}