using System;
using System.IO;
using System.Reflection;
using Mono.Cecil;
using StardewModdingAPI.Framework.ModLoading.Rewriters;

namespace StardewModdingAPI.Framework
{
    internal static class MapFiles
    {
        private static Type tmxFormat;

        internal static object Load(string path)
        {
            Log.Write("Reading map " + Path.GetFileName(path));
            var manager = Reach.Path(Reach.Find("xTile.Format.FormatManager"), "Instance");
            if (path.EndsWith(".tmx", StringComparison.OrdinalIgnoreCase) && Reach.Call<object>(manager, "GetMapFormatByExtension", "tmx") == null)
            {
                Log.Write("Setting up TMX support");
                var type = TmxFormat();
                Reach.Call(manager, "RegisterMapFormat", Activator.CreateInstance(type, 16, 16, 4, 4));
            }
            var map = Reach.Call<object>(manager, "LoadMap", path);
            Log.Write("Read map " + Path.GetFileName(path));
            return map;
        }

        private static Type TmxFormat()
        {
            if (tmxFormat != null) return tmxFormat;
            var folder = Path.Combine(Path.GetDirectoryName(typeof(MapFiles).Assembly.Location), "extra");
            var version = Reach.Find("xTile.Format.FormatManager").Assembly.GetName().Version;
            var resolver = new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(folder);
            using var output = new MemoryStream();
            using (var module = ModuleDefinition.ReadModule(Path.Combine(folder, "TMXTile.dll"), new ReaderParameters { AssemblyResolver = resolver, InMemory = true }))
            {
                foreach (var reference in module.AssemblyReferences)
                {
                    if (reference.Name == "xTile") reference.Version = version;
                }
                module.Write(output);
            }
            var assembly = Assembly.Load(output.ToArray());
            try
            {
                assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                foreach (var error in e.LoaderExceptions) Log.Once("TMX support could not load: " + error);
            }
            return tmxFormat = assembly.GetType("TMXTile.TMXFormat", true);
        }

        private static string FindSheet(string root, string path)
        {
            if (!path.StartsWith(root, StringComparison.Ordinal)) return null;
            foreach (var extension in new[] { "", ".png", ".xnb" })
            {
                var file = JsonFiles.Resolve(root, path.Substring(root.Length) + extension);
                if (File.Exists(file)) return file;
            }
            return null;
        }

        internal static void FixTileSheets(object map, string modFolder, string mapPath, Func<string, string> internalName)
        {
            var mapFolder = Path.GetDirectoryName(mapPath);
            var root = Path.GetFullPath(modFolder) + Path.DirectorySeparatorChar;
            foreach (dynamic sheet in ((dynamic)map).TileSheets)
            {
                string source = ((string)sheet.ImageSource).Replace('\\', '/');
                if (source.StartsWith("SMAPI/", StringComparison.OrdinalIgnoreCase)) continue;
                var file = FindSheet(root, Path.GetFullPath(Path.Combine(mapFolder, source)));
                if (file != null)
                {
                    sheet.ImageSource = internalName(file.Substring(root.Length).Replace('\\', '/'));
                    continue;
                }
                if (source.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) source = source.Substring(0, source.Length - 4);
                if (Path.IsPathRooted(source) || source.Contains("..")) source = Path.GetFileName(source);
                sheet.ImageSource = source.StartsWith("Maps/", StringComparison.OrdinalIgnoreCase) ? source : "Maps/" + source;
            }
        }
    }
}
