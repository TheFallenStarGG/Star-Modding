using System;
using System.IO;
using StardewModdingAPI.Framework.ModLoading.Rewriters;

namespace StardewModdingAPI.Framework
{
    /// <summary>Loads map files from a mod folder through the game's own xTile.</summary>
    internal static class MapFiles
    {
        internal static object Load(string path)
        {
            var manager = Reach.Path(Reach.Find("xTile.Format.FormatManager"), "Instance");
            try
            {
                return Reach.Call<object>(manager, "LoadMap", path);
            }
            catch (Exception) when (path.EndsWith(".tmx", StringComparison.OrdinalIgnoreCase))
            {
                // the TMX format may not be registered yet
                var type = Type.GetType("TMXTile.TMXFormat, TMXTile", true);
                Reach.Call(manager, "RegisterMapFormat", Activator.CreateInstance(type, 16, 16, 4, 4));
                return Reach.Call<object>(manager, "LoadMap", path);
            }
        }

        /// <summary>Point each tilesheet at the mod's own image if it ships one, else at the game's content.</summary>
        internal static void FixTileSheets(object map, string modFolder, string mapPath, Func<string, string> internalName)
        {
            var mapFolder = Path.GetDirectoryName(mapPath);
            var root = Path.GetFullPath(modFolder) + Path.DirectorySeparatorChar;
            foreach (dynamic sheet in ((dynamic)map).TileSheets)
            {
                string source = ((string)sheet.ImageSource).Replace('\\', '/');
                if (source.StartsWith("SMAPI/", StringComparison.OrdinalIgnoreCase)) continue;
                var file = Path.GetFullPath(Path.Combine(mapFolder, source));
                if (!File.Exists(file))
                {
                    if (File.Exists(file + ".png")) file += ".png";
                    else if (File.Exists(file + ".xnb")) file += ".xnb";
                }
                if (File.Exists(file) && file.StartsWith(root, StringComparison.Ordinal))
                {
                    sheet.ImageSource = internalName(file.Substring(root.Length).Replace('\\', '/'));
                    continue;
                }
                if (source.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) source = source.Substring(0, source.Length - 4);
                sheet.ImageSource = source.StartsWith("Maps/", StringComparison.OrdinalIgnoreCase) ? source : "Maps/" + Path.GetFileName(source);
            }
        }
    }
}
