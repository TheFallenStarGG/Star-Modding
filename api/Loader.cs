using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using HarmonyLib;
using StardewModdingAPI.Events;
using StardewModdingAPI.Framework;
using StardewModdingAPI.Framework.Logging;
using StardewModdingAPI.Framework.ModLoading;
using StardewModdingAPI.Utilities;

namespace StardewModdingAPI
{
    internal static class Log
    {
        internal static string Path;
        private static readonly HashSet<string> seen = new HashSet<string>();
        private static int lines;
        private static readonly object gate = new object();
        internal static bool Verbose;

        internal static void Write(string text)
        {
            if (lines++ >= 5000) return;
            lock (gate) File.AppendAllText(Path, text.Substring(0, Math.Min(text.Length, 900)) + "\n");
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
            Log.Verbose = File.Exists(Path.Combine(folder, "verbose.txt"));
            mods = File.ReadAllText(Path.Combine(folder, "mods-path.txt"));
            AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
            {
                var wanted = new AssemblyName(args.Name).Name;
                // PC mods name the game assembly with a space, including inside attributes
                if (wanted == "Stardew Valley") wanted = "StardewValley";
                return AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => assembly.GetName().Name == wanted)
                    ?? LoadBundled(wanted);
            };
            Game.Assembly = Assembly.Load("StardewValley");
            Rewriter.Start(folder);
            Hooks.Install(new Harmony("StarModding.Loader"));
            CommandQueue.Watch(folder);
        }

        private static Assembly LoadBundled(string name)
        {
            if (mods == null || !Directory.Exists(mods)) return null;
            var file = Directory.EnumerateFiles(mods, "*.dll", SearchOption.AllDirectories)
                .FirstOrDefault(path => Path.GetFileNameWithoutExtension(path).Equals(name, StringComparison.OrdinalIgnoreCase));
            return file == null ? null : LoadAssembly(file);
        }

        private static Assembly LoadAssembly(string file)
        {
            var name = AssemblyName.GetAssemblyName(file).Name;
            var loaded = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => assembly.GetName().Name == name);
            if (loaded != null) return loaded;
            var bytes = File.ReadAllBytes(file);
            return Assembly.Load(Rewriter.Rewrite(bytes, Path.GetDirectoryName(file), Path.GetFileName(file)));
        }

        internal static readonly List<ModInfo> Registry = new List<ModInfo>();
        private static readonly Dictionary<Assembly, Mod> owners = new Dictionary<Assembly, Mod>();

        internal static Mod OwnerOf(Assembly assembly) => owners.TryGetValue(assembly, out var mod) ? mod : null;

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

            foreach (var entry in found.Where(entry => entry.Manifest.ContentPackFor != null))
            {
                Registry.Add(new ModInfo(entry.Manifest, null, new ContentPack(entry.Folder, entry.Manifest)));
            }

            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Visit((string Folder, Manifest Manifest) entry)
            {
                if (!visited.Add(entry.Manifest.UniqueID ?? entry.Folder)) return;
                foreach (var dependency in entry.Manifest.Dependencies)
                {
                    foreach (var other in found.Where(other => other.Manifest.ContentPackFor == null && string.Equals(other.Manifest.UniqueID, dependency.UniqueID, StringComparison.OrdinalIgnoreCase)))
                    {
                        Visit(other);
                    }
                }
                TryLoad(entry.Folder, entry.Manifest);
            }

            foreach (var entry in found.Where(entry => entry.Manifest.ContentPackFor == null)) Visit(entry);

            foreach (var pack in Registry.Where(info => info.Pack != null))
            {
                var owner = Find(pack.Manifest.ContentPackFor.UniqueID);
                Log.Write(pack.Manifest.Name + (owner == null
                    ? " will do nothing: it needs " + pack.Manifest.ContentPackFor.UniqueID
                    : " is available to " + owner.Manifest.Name));
            }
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
                Log.Write(manifest.Name + " skipped: its manifest has no EntryDll or ContentPackFor");
                return;
            }
            foreach (var dependency in manifest.Dependencies.Where(dependency => dependency.IsRequired && Find(dependency.UniqueID) == null))
            {
                Log.Write(manifest.Name + " warning: required mod " + dependency.UniqueID + " is not loaded");
            }
            var assembly = LoadAssembly(Path.Combine(folder, manifest.EntryDll));
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                // one feature the game can't support shouldn't stop the rest of the mod
                Log.Write(manifest.Name + " has parts that can't load: " + e.LoaderExceptions.FirstOrDefault()?.Message);
                types = e.Types.Where(found => found != null).ToArray();
            }
            var type = types.First(candidate => !candidate.IsAbstract && typeof(Mod).IsAssignableFrom(candidate));
            var mod = (Mod)Activator.CreateInstance(type);
            mod.ModManifest = manifest;
            mod.Monitor = new Monitor(manifest.Name);
            mod.Helper = new Helper(folder, manifest.UniqueID, Path.Combine(mods, "..", "Data"));
            owners[type.Assembly] = mod;
            mod.Entry(mod.Helper);
            Registry.Add(new ModInfo(manifest, mod, null));
            Log.Write(manifest.Name + " loaded");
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
        internal IContentPack Pack { get; }
        public IManifest Manifest { get; }
        public bool IsContentPack => Pack != null;

        internal ModInfo(IManifest manifest, Mod mod, IContentPack pack)
        {
            Manifest = manifest;
            Mod = mod;
            Pack = pack;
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

        public bool IsVerbose => StardewModdingAPI.Log.Verbose;

        public void Log(string message, LogLevel level = LogLevel.Trace)
        {
            if (level >= LogLevel.Info || IsVerbose) StardewModdingAPI.Log.Write("[" + name + "] " + message);
        }

        public void LogOnce(string message, LogLevel level = LogLevel.Trace)
        {
            if (level >= LogLevel.Info || IsVerbose) StardewModdingAPI.Log.Once("[" + name + "] " + message);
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

    internal class Helper : IModHelper, IInputHelper, IModRegistry
    {
        internal Helper(string folder, string id, string dataRoot)
        {
            ModID = id;
            DirectoryPath = folder;
            Translation = new TranslationHelper(id, folder);
            Data = new DataHelper(id, folder, Path.Combine(dataRoot, id));
            Reflection = new ReflectionHelper(id);
            ConsoleCommands = new CommandHelper(id);
            ContentPacks = new ContentPackHelper(id);
            GameContent = new GameContentHelper(id);
            ModContent = new ModContentHelper(id, folder);
            Multiplayer = new MultiplayerHelper(id);
        }

        public string ModID { get; }
        public string DirectoryPath { get; }
        public IModEvents Events => ModEvents.Shared;
        public IInputHelper Input => this;
        public ITranslationHelper Translation { get; }
        public IDataHelper Data { get; }
        public IModRegistry ModRegistry => this;
        public IReflectionHelper Reflection { get; }
        public ICommandHelper ConsoleCommands { get; }
        public IContentPackHelper ContentPacks { get; }
        public IGameContentHelper GameContent { get; }
        public IModContentHelper ModContent { get; }
        public IMultiplayerHelper Multiplayer { get; }

        public TConfig ReadConfig<TConfig>() where TConfig : class, new()
        {
            var config = Data.ReadJsonFile<TConfig>("config.json");
            if (config == null) WriteConfig(config = new TConfig());
            return config;
        }

        public void WriteConfig<TConfig>(TConfig config) where TConfig : class, new()
        {
            Data.WriteJsonFile("config.json", config);
        }

        public IEnumerable<IModInfo> GetAll() => Loader.Registry.ToArray();
        public IModInfo Get(string uniqueID) => Loader.Find(uniqueID);
        public bool IsLoaded(string uniqueID) => Loader.Find(uniqueID) != null;

        public object GetApi(string uniqueID)
        {
            var target = Loader.Find(uniqueID)?.Mod;
            if (target == null) return null;
            return target.GetApi(Loader.Find(ModID)) ?? target.GetApi();
        }

        public TInterface GetApi<TInterface>(string uniqueID) where TInterface : class
        {
            var api = GetApi(uniqueID);
            if (api == null || api is TInterface) return (TInterface)api;
            if (!typeof(TInterface).IsInterface) return null;
            var proxy = DispatchProxy.Create<TInterface, ApiProxy>();
            ((ApiProxy)(object)proxy).Target = api;
            return proxy;
        }

        public bool IsDown(SButton button) => InputState.IsDown(button);
        public SButtonState GetState(SButton button) => InputState.State(button);

        public void Suppress(SButton button) => InputState.Suppress(button);

        public void SuppressActiveKeybinds(KeybindList keybindList)
        {
            foreach (var keybind in keybindList.Keybinds)
            {
                var state = keybind.GetState();
                if (state != SButtonState.Pressed && state != SButtonState.Held) continue;
                foreach (var button in keybind.Buttons) InputState.Suppress(button);
            }
        }

        public bool IsSuppressed(SButton button) => InputState.IsSuppressed(button);
        public void Press(SButton button) => InputState.Press(button);
        public void SuppressScrollWheel() => InputState.SuppressScrollWheel();
        public ICursorPosition GetCursorPosition() => InputState.Cursor;

        public IModInfo GetFromNamespacedId(string id, bool allowSubkey = false)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            var exact = Loader.Find(id);
            if (exact != null || !allowSubkey) return exact;
            return Loader.Registry
                .Where(info => id.StartsWith(info.Manifest.UniqueID + "/", StringComparison.OrdinalIgnoreCase)
                    || id.StartsWith(info.Manifest.UniqueID + "_", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(info => info.Manifest.UniqueID.Length)
                .FirstOrDefault();
        }
    }
}
