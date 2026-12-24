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
using StardewModdingAPI.Framework.Logging;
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
            if (lines++ >= 500) return;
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

        internal static readonly List<ModInfo> Registry = new List<ModInfo>();

        internal static ModInfo Find(string id)
        {
            return Registry.FirstOrDefault(info => string.Equals(info.Manifest.UniqueID, id, StringComparison.OrdinalIgnoreCase));
        }

        internal static void LoadMods()
        {
            Log.Write("Loading mods");
            if (!Directory.Exists(mods)) return;
            var found = new List<(string Folder, Manifest Manifest)>();
            foreach (var folder in Directory.GetDirectories(mods).OrderBy(path => path))
            {
                try
                {
                    found.Add((folder, ReadManifest(folder)));
                }
                catch (Exception e)
                {
                    Log.Write(Path.GetFileName(folder) + " failed: " + e.Message);
                }
            }

            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Visit((string Folder, Manifest Manifest) entry)
            {
                if (!visited.Add(entry.Manifest.UniqueID ?? entry.Folder)) return;
                foreach (var dependency in entry.Manifest.Dependencies)
                {
                    foreach (var other in found.Where(other => string.Equals(other.Manifest.UniqueID, dependency.UniqueID, StringComparison.OrdinalIgnoreCase)))
                    {
                        Visit(other);
                    }
                }
                TryLoad(entry.Folder, entry.Manifest);
            }

            foreach (var entry in found) Visit(entry);
        }

        private static Manifest ReadManifest(string folder)
        {
            var file = Directory.GetFiles(folder)
                .First(path => Path.GetFileName(path).Equals("manifest.json", StringComparison.OrdinalIgnoreCase));
            return JsonSerializer.Deserialize<ManifestData>(File.ReadAllText(file), Json.Options).ToManifest();
        }

        private static void TryLoad(string folder, Manifest manifest)
        {
            try
            {
                Load(folder, manifest);
            }
            catch (ReflectionTypeLoadException e)
            {
                Log.Write(manifest.Name + " failed: " + e.LoaderExceptions.FirstOrDefault());
            }
            catch (Exception e)
            {
                Log.Write(manifest.Name + " failed: " + e);
            }
        }

        private static void Load(string folder, Manifest manifest)
        {
            if (manifest.EntryDll == null)
            {
                Log.Write(manifest.Name + " skipped: content packs are not supported yet");
                return;
            }
            foreach (var dependency in manifest.Dependencies.Where(dependency => dependency.IsRequired && Find(dependency.UniqueID) == null))
            {
                Log.Write(manifest.Name + " warning: required mod " + dependency.UniqueID + " is not loaded");
            }
            var bytes = File.ReadAllBytes(Path.Combine(folder, manifest.EntryDll));
            Rename(bytes, "Stardew Valley", "StardewValley");
            var types = Assembly.Load(bytes).GetTypes();
            var type = types.First(candidate => !candidate.IsAbstract && typeof(Mod).IsAssignableFrom(candidate));
            var mod = (Mod)Activator.CreateInstance(type);
            mod.ModManifest = manifest;
            mod.Monitor = new Monitor(manifest.Name);
            mod.Helper = new Helper(folder, manifest.UniqueID, Path.Combine(mods, "..", "Data"));
            mod.Entry(mod.Helper);
            Registry.Add(new ModInfo(manifest, mod));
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

    internal class ManifestData
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Author { get; set; }
        public ISemanticVersion Version { get; set; }
        public ISemanticVersion MinimumApiVersion { get; set; }
        public ISemanticVersion MinimumGameVersion { get; set; }
        public string UniqueID { get; set; }
        public string EntryDll { get; set; }
        public ContentPackForData ContentPackFor { get; set; }
        public DependencyData[] Dependencies { get; set; }
        public string[] UpdateKeys { get; set; }

        [JsonExtensionData]
        public Dictionary<string, object> ExtraFields { get; set; }

        internal Manifest ToManifest()
        {
            return new Manifest
            {
                Name = Name,
                Description = Description,
                Author = Author,
                Version = Version,
                MinimumApiVersion = MinimumApiVersion,
                MinimumGameVersion = MinimumGameVersion,
                UniqueID = UniqueID,
                EntryDll = EntryDll,
                ContentPackFor = ContentPackFor,
                Dependencies = Dependencies ?? Array.Empty<DependencyData>(),
                UpdateKeys = UpdateKeys ?? Array.Empty<string>(),
                ExtraFields = ExtraFields ?? new Dictionary<string, object>()
            };
        }
    }

    internal class ContentPackForData : IManifestContentPackFor
    {
        public string UniqueID { get; set; }
        public ISemanticVersion MinimumVersion { get; set; }
    }

    internal class DependencyData : IManifestDependency
    {
        public string UniqueID { get; set; }
        public ISemanticVersion MinimumVersion { get; set; }
        public bool IsRequired { get; set; } = true;
    }

    internal class Manifest : IManifest
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Author { get; set; }
        public ISemanticVersion Version { get; set; }
        public ISemanticVersion MinimumApiVersion { get; set; }
        public ISemanticVersion MinimumGameVersion { get; set; }
        public string UniqueID { get; set; }
        public string EntryDll { get; set; }
        public IManifestContentPackFor ContentPackFor { get; set; }
        public IManifestDependency[] Dependencies { get; set; }
        public string[] UpdateKeys { get; set; }
        public IDictionary<string, object> ExtraFields { get; set; }
    }

    internal class ModInfo : IModInfo
    {
        internal Mod Mod { get; }
        public IManifest Manifest { get; }
        public bool IsContentPack => false;

        internal ModInfo(IManifest manifest, Mod mod)
        {
            Manifest = manifest;
            Mod = mod;
        }
    }

    internal class VersionConverter : JsonConverter<ISemanticVersion>
    {
        public override ISemanticVersion Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String) return new SemanticVersion(reader.GetString());
            using var document = JsonDocument.ParseValue(ref reader);
            var fields = document.RootElement.EnumerateObject()
                .ToDictionary(field => field.Name, field => field.Value, StringComparer.OrdinalIgnoreCase);
            int Number(string name) => fields.TryGetValue(name, out var value) ? value.GetInt32() : 0;
            var tag = fields.TryGetValue("PrereleaseTag", out var found) ? found.GetString() : null;
            return new SemanticVersion(Number("MajorVersion"), Number("MinorVersion"), Number("PatchVersion"), tag);
        }

        public override void Write(Utf8JsonWriter writer, ISemanticVersion value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString());
        }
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
            Converters = { new JsonStringEnumConverter(), new KeybindConverter(), new VersionConverter() }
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

        public bool IsVerbose => false;

        public void Log(string message, LogLevel level = LogLevel.Trace)
        {
            if (level >= LogLevel.Info) StardewModdingAPI.Log.Write("[" + name + "] " + message);
        }

        public void LogOnce(string message, LogLevel level = LogLevel.Trace)
        {
            if (level >= LogLevel.Info) StardewModdingAPI.Log.Once("[" + name + "] " + message);
        }

        public void VerboseLog(string message)
        {
            if (IsVerbose) Log(message);
        }

        public void VerboseLog(ref VerboseLogStringHandler message)
        {
            if (IsVerbose) Log(message.ToString());
        }
    }

    internal class Helper : IModHelper, IInputHelper, ITranslationHelper, IDataHelper, IModRegistry
    {
        private readonly string data;
        private readonly Dictionary<string, Dictionary<string, string>> translations = new Dictionary<string, Dictionary<string, string>>();

        internal Helper(string folder, string id, string dataRoot)
        {
            ModID = id;
            DirectoryPath = folder;
            data = Path.Combine(dataRoot, id);
        }

        public string ModID { get; }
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

        public IEnumerable<IModInfo> GetAll() => Loader.Registry.ToArray();
        IModInfo IModRegistry.Get(string uniqueID) => Loader.Find(uniqueID);
        public bool IsLoaded(string uniqueID) => Loader.Find(uniqueID) != null;

        public object GetApi(string uniqueID)
        {
            var target = Loader.Find(uniqueID);
            if (target == null) return null;
            return target.Mod.GetApi(Loader.Find(ModID)) ?? target.Mod.GetApi();
        }

        public TInterface GetApi<TInterface>(string uniqueID) where TInterface : class
        {
            return GetApi(uniqueID) as TInterface;
        }

        public bool IsDown(SButton button) => InputState.IsDown(button);
        public SButtonState GetState(SButton button) => InputState.State(button);

        public void Suppress(SButton button)
        {
        }

        public void SuppressActiveKeybinds(KeybindList keybindList)
        {
        }

        Translation ITranslationHelper.Get(string key)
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
