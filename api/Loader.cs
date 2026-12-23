using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using HarmonyLib;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;

namespace StardewModdingAPI
{
    internal static class Log
    {
        internal static string Path;
        private static readonly HashSet<string> seen = new HashSet<string>();
        private static int lines;

        internal static void Write(string text)
        {
            if (lines++ >= 100) return;
            File.AppendAllText(Path, text.Substring(0, Math.Min(text.Length, 900)) + "\n");
        }

        internal static void Once(string text)
        {
            if (seen.Add(text)) Write(text);
        }
    }

    public static class Loader
    {
        private static string mods;

        public static void Start(string folder)
        {
            Log.Path = Path.Combine(folder, "mods.txt");
            File.WriteAllText(Log.Path, "Waiting for the game to load mods\n");
            mods = File.ReadAllText(Path.Combine(folder, "mods-path.txt"));
            AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
            {
                var wanted = new AssemblyName(args.Name).Name;
                return AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => assembly.GetName().Name == wanted);
            };
            Game.Assembly = Assembly.Load("StardewValley");
            Hooks.Install(new Harmony("StarModding.Loader"));
        }

        internal static void LoadMods()
        {
            Log.Write("Loading mods");
            if (!Directory.Exists(mods)) return;
            foreach (var folder in Directory.GetDirectories(mods).OrderBy(path => path))
            {
                var name = Path.GetFileName(folder);
                try
                {
                    Load(folder);
                }
                catch (ReflectionTypeLoadException e)
                {
                    Log.Write(name + " failed: " + e.LoaderExceptions.FirstOrDefault());
                }
                catch (Exception e)
                {
                    Log.Write(name + " failed: " + e);
                }
            }
        }

        private static void Load(string folder)
        {
            var file = Directory.GetFiles(folder)
                .First(path => Path.GetFileName(path).Equals("manifest.json", StringComparison.OrdinalIgnoreCase));
            var manifest = JsonSerializer.Deserialize<Manifest>(File.ReadAllText(file), Json.Options);
            if (manifest.EntryDll == null)
            {
                Log.Write(manifest.Name + " skipped: content packs are not supported yet");
                return;
            }
            var bytes = File.ReadAllBytes(Path.Combine(folder, manifest.EntryDll));
            Rename(bytes, "Stardew Valley", "StardewValley");
            var types = Assembly.Load(bytes).GetTypes();
            Compat.Apply(types);
            var type = types.First(candidate => !candidate.IsAbstract && typeof(Mod).IsAssignableFrom(candidate));
            var mod = (Mod)Activator.CreateInstance(type);
            mod.ModManifest = manifest;
            mod.Monitor = new Monitor(manifest.Name);
            mod.Helper = new Helper(folder, manifest.UniqueID, Path.Combine(mods, "..", "Data"));
            mod.Entry(mod.Helper);
            Log.Write(manifest.Name + " loaded");
        }

        private static void Rename(byte[] data, string from, string to)
        {
            var old = Encoding.UTF8.GetBytes(from + "\0");
            var replacement = new byte[old.Length];
            Encoding.UTF8.GetBytes(to).CopyTo(replacement, 0);
            for (var i = 0; i <= data.Length - old.Length; i++)
            {
                if (data.AsSpan(i, old.Length).SequenceEqual(old)) replacement.CopyTo(data, i);
            }
        }
    }

    internal class Manifest : IManifest
    {
        public string Name { get; set; }
        public string UniqueID { get; set; }
        public string EntryDll { get; set; }
    }

    internal static class Json
    {
        internal static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            WriteIndented = true,
            IncludeFields = true,
            Converters = { new JsonStringEnumConverter(), new KeybindConverter() }
        };
    }

    internal class KeybindConverter : JsonConverter<KeybindList>
    {
        public override KeybindList Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            return KeybindList.Parse(reader.GetString());
        }

        public override void Write(Utf8JsonWriter writer, KeybindList value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString());
        }
    }

    internal class Monitor : IMonitor
    {
        private readonly string name;

        internal Monitor(string name)
        {
            this.name = name;
        }

        public void Log(string message, LogLevel level = LogLevel.Trace)
        {
            if (level >= LogLevel.Info) StardewModdingAPI.Log.Once("[" + name + "] " + message);
        }
    }

    internal class Helper : IModHelper, IInputHelper, ITranslationHelper, IDataHelper, IModRegistry
    {
        private readonly string data;
        private readonly Dictionary<string, Dictionary<string, string>> translations = new Dictionary<string, Dictionary<string, string>>();

        internal Helper(string folder, string id, string dataRoot)
        {
            DirectoryPath = folder;
            data = Path.Combine(dataRoot, id);
        }

        public string DirectoryPath { get; }
        public IModEvents Events => ModEvents.Shared;
        public IInputHelper Input => this;
        public ITranslationHelper Translation => this;
        public IDataHelper Data => this;
        public IModRegistry ModRegistry => this;

        private static T ReadFile<T>(string path) where T : class
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json.Options) : null;
        }

        public TConfig ReadConfig<TConfig>() where TConfig : class, new()
        {
            var path = Path.Combine(DirectoryPath, "config.json");
            var config = ReadFile<TConfig>(path);
            if (config == null) WriteConfig(config = new TConfig());
            return config;
        }

        public void WriteConfig<TConfig>(TConfig config) where TConfig : class, new()
        {
            File.WriteAllText(Path.Combine(DirectoryPath, "config.json"), JsonSerializer.Serialize(config, Json.Options));
        }

        public TModel ReadGlobalData<TModel>(string key) where TModel : class
        {
            return ReadFile<TModel>(Path.Combine(data, key + ".json"));
        }

        public void WriteGlobalData<TModel>(string key, TModel model) where TModel : class
        {
            Directory.CreateDirectory(data);
            File.WriteAllText(Path.Combine(data, key + ".json"), JsonSerializer.Serialize(model, Json.Options));
        }

        public TInterface GetApi<TInterface>(string uniqueID) where TInterface : class
        {
            return null;
        }

        public bool IsDown(SButton button) => InputState.IsDown(button);
        public SButtonState GetState(SButton button) => InputState.State(button);

        public void Suppress(SButton button)
        {
        }

        public void SuppressActiveKeybinds(KeybindList keybindList)
        {
        }

        public Translation Get(string key)
        {
            var type = Game.Assembly.GetType("StardewValley.LocalizedContentManager");
            var property = type == null ? null : AccessTools.Property(type, "CurrentLanguageCode");
            var language = property?.GetValue(null)?.ToString() ?? "en";
            if (Words(language).TryGetValue(key, out var text) || Words("default").TryGetValue(key, out text))
            {
                return new Translation(text);
            }
            return new Translation("(no translation:" + key + ")");
        }

        private Dictionary<string, string> Words(string language)
        {
            if (!translations.TryGetValue(language, out var words))
            {
                var found = ReadFile<Dictionary<string, string>>(Path.Combine(DirectoryPath, "i18n", language + ".json"));
                words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var pair in found ?? new Dictionary<string, string>()) words[pair.Key] = pair.Value;
                translations[language] = words;
            }
            return words;
        }
    }
}
