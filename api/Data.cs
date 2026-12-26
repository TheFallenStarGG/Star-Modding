using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using StardewModdingAPI.Utilities;

namespace StardewModdingAPI
{
    public interface IDataHelper
    {
        TModel ReadJsonFile<TModel>(string path) where TModel : class;
        void WriteJsonFile<TModel>(string path, TModel data) where TModel : class;
        TModel ReadSaveData<TModel>(string key) where TModel : class;
        void WriteSaveData<TModel>(string key, TModel data) where TModel : class;
        TModel ReadGlobalData<TModel>(string key) where TModel : class;
        void WriteGlobalData<TModel>(string key, TModel data) where TModel : class;
    }

    internal static class JsonFiles
    {
        internal static string Resolve(string folder, string relative)
        {
            if (string.IsNullOrWhiteSpace(relative) || !PathUtilities.IsSafeRelativePath(relative))
            {
                throw new InvalidOperationException("'" + relative + "' is not a safe relative path");
            }
            var current = folder;
            foreach (var part in PathUtilities.GetSegments(relative))
            {
                var exact = Path.Combine(current, part);
                if (!File.Exists(exact) && !Directory.Exists(exact) && Directory.Exists(current))
                {
                    foreach (var entry in Directory.GetFileSystemEntries(current))
                    {
                        if (Path.GetFileName(entry).Equals(part, StringComparison.OrdinalIgnoreCase)) exact = entry;
                    }
                }
                current = exact;
            }
            return current;
        }

        internal static T Read<T>(string path) where T : class
        {
            return File.Exists(path) ? ModJson.Read<T>(File.ReadAllText(path)) : null;
        }

        internal static void Write<T>(string path, T data) where T : class
        {
            if (data == null)
            {
                File.Delete(path);
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, ModJson.Write(data));
        }
    }

    namespace Framework.ModHelpers
    {
        internal class DataHelper : IDataHelper
        {
            private readonly string id;
            private readonly string folder;
            private readonly string global;
            private readonly object JsonHelper = CreateJsonHelper();

            private static object CreateJsonHelper()
            {
                var type = Type.GetType("StardewModdingAPI.Toolkit.Serialization.JsonHelper, SMAPI.Toolkit");
                if (type == null) return null;
                var helper = Activator.CreateInstance(type);
                var settings = (Newtonsoft.Json.JsonSerializerSettings)type.GetProperty("JsonSettings").GetValue(helper);
                foreach (var converter in ModJson.Settings.Converters.Reverse())
                    settings.Converters.Insert(0, converter);
                return helper;
            }

            internal DataHelper(string id, string folder, string global)
            {
                this.id = id;
                this.folder = folder;
                this.global = global;
            }

            public TModel ReadJsonFile<TModel>(string path) where TModel : class
            {
                return JsonFiles.Read<TModel>(JsonFiles.Resolve(folder, path));
            }

            public void WriteJsonFile<TModel>(string path, TModel data) where TModel : class
            {
                JsonFiles.Write(JsonFiles.Resolve(folder, path), data);
            }

            public TModel ReadGlobalData<TModel>(string key) where TModel : class
            {
                return JsonFiles.Read<TModel>(JsonFiles.Resolve(global, key + ".json"));
            }

            public void WriteGlobalData<TModel>(string key, TModel data) where TModel : class
            {
                JsonFiles.Write(JsonFiles.Resolve(global, key + ".json"), data);
            }

            private IDictionary<string, string> SaveData()
            {
                if (!Context.IsWorldReady) throw new InvalidOperationException("Save data is only available while a save is loaded");
                if (!Context.IsMainPlayer) throw new InvalidOperationException("Save data is only available to the main player");
                return (IDictionary<string, string>)Game.Read("CustomData");
            }

            private string SaveKey(string key) => ("smapi/mod-data/" + id + "/" + key).ToLowerInvariant();

            public TModel ReadSaveData<TModel>(string key) where TModel : class
            {
                return SaveData().TryGetValue(SaveKey(key), out var text)
                    ? ModJson.Read<TModel>(text)
                    : null;
            }

            public void WriteSaveData<TModel>(string key, TModel data) where TModel : class
            {
                var all = SaveData();
                if (data == null) all.Remove(SaveKey(key));
                else all[SaveKey(key)] = ModJson.Write(data);
            }
        }
    }
}
