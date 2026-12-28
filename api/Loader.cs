using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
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

        private static StreamWriter session;

        internal static void Open(string folder)
        {
            var stream = new FileStream(System.IO.Path.Combine(folder, "session-mods.txt"), FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            session = new StreamWriter(stream) { AutoFlush = true };
        }

        internal static void Full(string text)
        {
            lock (gate) session?.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " " + text);
        }

        internal static void FullOnce(string text)
        {
            if (seen.Add(text)) Full(text);
        }

        internal static void Write(string text)
        {
            Capture?.Add(text);
            Full(text);
            if (lines++ >= 5000) return;
            lock (gate) File.AppendAllText(Path, text.Substring(0, Math.Min(text.Length, 900)) + "\n");
        }

        [ThreadStatic] internal static List<string> Capture;

        internal static void Once(string text)
        {
            if (seen.Add(text)) Write(text);
        }
    }

    public static class Loader
    {
        private static string mods;
        private static string natives;
        private static readonly HashSet<AssemblyLoadContext> contexts = new HashSet<AssemblyLoadContext>();

        private static string status;

        internal static void Status(string text, int done = 0, int total = 0)
        {
            Save(done + "|" + total + "|" + text);
        }

        internal static void Finished() => Save("done");

        internal static bool ScreenReady => File.Exists(Path.Combine(Path.GetDirectoryName(status), "screen-ready.txt"));

        private static void Save(string text)
        {
            try
            {
                File.WriteAllText(status, text);
            }
            catch (Exception e)
            {
                Log.Once("Loading screen update failed: " + e.Message);
            }
        }

        private static IntPtr LoadNative(Assembly assembly, string name)
        {
            var file = Path.Combine(natives, "lib" + name + ".so");
            return File.Exists(file) && NativeLibrary.TryLoad(file, out var handle) ? handle : IntPtr.Zero;
        }

        public static void Start(string folder)
        {
            Log.Path = Path.Combine(folder, "mods.txt");
            Log.Open(folder);
            File.WriteAllText(Log.Path, "Waiting for the game to load mods\n");
            Log.Verbose = File.Exists(Path.Combine(folder, "verbose.txt"));
            mods = File.ReadAllText(Path.Combine(folder, "mods-path.txt"));
            AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
            {
                var wanted = new AssemblyName(args.Name).Name;
                if (wanted == "Stardew Valley") wanted = "StardewValley";
                if (wanted.StartsWith("Microsoft.Xna.Framework")) wanted = "MonoGame.Framework";
                return AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => assembly.GetName().Name == wanted)
                    ?? LoadBundled(wanted);
            };
            natives = File.ReadAllText(Path.Combine(folder, "native-path.txt"));
            Game.Assembly = Assembly.Load("StardewValley");
            Rewriter.Start(folder);
            Hooks.Install(new Harmony("StarModding.Loader"));
            status = Path.Combine(folder, "loading.txt");
            Status("Starting the game");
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
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var rewritten = Rewritten(bytes, name, file);
            rewriteMs += clock.ElapsedMilliseconds;
            var assembly = Assembly.Load(rewritten);
            var context = AssemblyLoadContext.GetLoadContext(assembly);
            if (context != null && contexts.Add(context)) context.ResolvingUnmanagedDll += LoadNative;
            return assembly;
        }

        [ThreadStatic] private static long rewriteMs;

        private static byte[] Rewritten(byte[] bytes, string name, string file)
        {
            string dll = null, notes = null;
            try
            {
                var cache = Path.Combine(Path.GetDirectoryName(Log.Path), "rewritten");
                Directory.CreateDirectory(cache);
                var key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))
                    + "-" + typeof(Loader).Module.ModuleVersionId.ToString("N")
                    + "-" + Game.Assembly.ManifestModule.ModuleVersionId.ToString("N");
                dll = Path.Combine(cache, key + ".dll");
                notes = Path.Combine(cache, key + ".txt");
                if (File.Exists(dll) && File.Exists(notes))
                {
                    var saved = File.ReadAllLines(notes);
                    var stored = File.ReadAllBytes(dll);
                    if (saved[0] == "android") PcCodeView.AndroidBuilt.Add(name);
                    foreach (var line in saved.Skip(1)) Log.Write(line);
                    return stored;
                }
            }
            catch (Exception e)
            {
                Log.Once("Reading the rewrite cache failed: " + e.Message);
            }

            var outer = Log.Capture;
            var lines = new List<string>();
            byte[] result;
            Log.Capture = lines;
            try
            {
                result = Rewriter.Rewrite(bytes, Path.GetDirectoryName(file), Path.GetFileName(file));
            }
            finally
            {
                Log.Capture = outer;
                outer?.AddRange(lines);
            }

            try
            {
                if (dll == null) return result;
                lines.Insert(0, PcCodeView.AndroidBuilt.Contains(name) ? "android" : "pc");
                File.WriteAllLines(notes, lines);
                File.WriteAllBytes(dll + ".tmp", result);
                File.Move(dll + ".tmp", dll, true);
            }
            catch (Exception e)
            {
                Log.Once("Saving the rewrite cache failed: " + e.Message);
            }
            return result;
        }

        private static string Results => Path.Combine(Path.GetDirectoryName(Log.Path), "results.txt");

        private static void Record(string state, long total, long rewrite, string name, IEnumerable<string> notes)
        {
            try
            {
                var detail = string.Join("\u001f", notes).Replace('\t', ' ').Replace('\r', ' ').Replace('\n', '\u001f');
                if (detail.Length > 1500) detail = detail.Substring(0, 1500);
                File.AppendAllText(Results, state + "\t" + total + "\t" + rewrite + "\t" + name + "\t" + detail + "\n");
            }
            catch (Exception e)
            {
                Log.Once("Saving load results failed: " + e.Message);
            }
        }

        internal static readonly List<ModInfo> Registry = new List<ModInfo>();
        private static readonly Dictionary<Assembly, Mod> owners = new Dictionary<Assembly, Mod>();

        internal static Mod OwnerOf(Assembly assembly) => owners.TryGetValue(assembly, out var mod) ? mod : null;

        internal static ModInfo Find(string id)
        {
            return Registry.FirstOrDefault(info => string.Equals(info.Manifest.UniqueID, id, StringComparison.OrdinalIgnoreCase));
        }

        internal static IEnumerable<object> LoadMods()
        {
            Log.Write("Loading mods");
            File.Delete(Results);
            if (!Directory.Exists(mods)) yield break;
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

            var order = new List<(string Folder, Manifest Manifest)>();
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
                order.Add(entry);
            }

            foreach (var entry in found.Where(entry => entry.Manifest.ContentPackFor == null)) Visit(entry);

            var done = 0;
            foreach (var entry in order)
            {
                Status("Loading " + entry.Manifest.Name + " (" + (done + 1) + " of " + order.Count + ")", done++, order.Count);
                yield return null;
                var started = Environment.TickCount64;
                var notes = new List<string>();
                var loaded = false;
                long rewriting = 0;
                var worker = new System.Threading.Thread(() =>
                {
                    Log.Capture = notes;
                    rewriteMs = 0;
                    loaded = TryLoad(entry.Folder, entry.Manifest);
                    rewriting = rewriteMs;
                    Log.Capture = null;
                }, 8 * 1024 * 1024)
                {
                    IsBackground = true,
                    Name = "mod-loading",
                };
                worker.Start();
                while (!worker.Join(0)) yield return null;
                var taken = Environment.TickCount64 - started;
                if (taken >= 1000) Log.Write("Slow mod " + entry.Manifest.Name + ": " + taken + " ms");
                var troubled = notes.Any(line => line.Contains("failed") || line.Contains("switched off")
                    || line.Contains("can't load") || line.Contains("warning:"));
                Record(!loaded ? "failed" : troubled ? "partial" : "ok", taken, rewriting, entry.Manifest.Name, notes);
            }

            foreach (var pack in Registry.Where(info => info.Pack != null))
            {
                var owner = Find(pack.Manifest.ContentPackFor.UniqueID);
                Log.Write(pack.Manifest.Name + (owner == null
                    ? " will do nothing: it needs " + pack.Manifest.ContentPackFor.UniqueID
                    : " is available to " + owner.Manifest.Name));
                Record(owner == null ? "failed" : "pack", -1, 0, pack.Manifest.Name, new[]
                {
                    owner == null ? "Needs " + pack.Manifest.ContentPackFor.UniqueID : "Content pack for " + owner.Manifest.Name
                });
            }
        }

        private static Manifest ReadManifest(string folder)
        {
            var file = Directory.GetFiles(folder)
                .First(path => Path.GetFileName(path).Equals("manifest.json", StringComparison.OrdinalIgnoreCase));
            return JsonSerializer.Deserialize<ManifestData>(File.ReadAllText(file), Json.Options).ToManifest();
        }

        private static bool TryLoad(string folder, Manifest manifest)
        {
            try
            {
                return Load(folder, manifest);
            }
            catch (ReflectionTypeLoadException e)
            {
                Log.Write(manifest.Name + " failed: " + e.LoaderExceptions.FirstOrDefault());
            }
            catch (Exception e)
            {
                Log.Write(manifest.Name + " failed: " + e);
            }
            return false;
        }

        private static bool Load(string folder, Manifest manifest)
        {
            if (manifest.EntryDll == null)
            {
                Log.Write(manifest.Name + " skipped: its manifest has no EntryDll or ContentPackFor");
                return false;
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
                Log.Write(manifest.Name + " has parts that can't load: " + e.LoaderExceptions.FirstOrDefault()?.Message);
                types = e.Types.Where(found => found != null).ToArray();
            }
            var type = types.First(candidate => !candidate.IsAbstract && typeof(Mod).IsAssignableFrom(candidate));
            var mod = (Mod)Activator.CreateInstance(type);
            mod.ModManifest = manifest;
            mod.Monitor = new Monitor(manifest.Name);
            mod.Helper = new Helper(folder, manifest.UniqueID, Path.Combine(mods, "..", "Data"));
            owners[type.Assembly] = mod;
            Registry.Add(new ModInfo(manifest, mod, null));
            mod.Entry(mod.Helper);
            Log.Write(manifest.Name + " loaded");
            return true;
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
        public Mod Mod { get; }
        public IContentPack ContentPack => Pack;
        internal IContentPack Pack { get; }
        public IManifest Manifest { get; }
        public bool IsContentPack => Pack != null;
        public string DisplayName => Manifest.Name;
        public string DirectoryPath => Pack?.DirectoryPath ?? Mod?.Helper.DirectoryPath;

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
            else StardewModdingAPI.Log.Full("[" + name + "] " + level + ": " + message);
        }

        public void LogOnce(string message, LogLevel level = LogLevel.Trace)
        {
            if (level >= LogLevel.Info || IsVerbose) StardewModdingAPI.Log.Once("[" + name + "] " + message);
            else StardewModdingAPI.Log.FullOnce("[" + name + "] " + level + ": " + message);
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
            keybinds = Path.GetFullPath(Path.Combine(dataRoot, "..", "Keybinds"));
            Translation = new TranslationHelper(id, folder);
            Data = new Framework.ModHelpers.DataHelper(id, folder, Path.Combine(dataRoot, id));
            Reflection = new ReflectionHelper(id);
            ConsoleCommands = new CommandHelper(id);
            ContentPacks = new ContentPackHelper(id);
            GameContent = new GameContentHelper(id);
            ModContent = new ModContentHelper(id, folder);
            Multiplayer = new MultiplayerHelper(id);
        }

        private readonly string keybinds;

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
            else RecordKeybinds(config);
            return config;
        }

        public void WriteConfig<TConfig>(TConfig config) where TConfig : class, new()
        {
            Data.WriteJsonFile("config.json", config);
            RecordKeybinds(config);
        }

        private void RecordKeybinds(object config)
        {
            KeybindReport.Record(keybinds, ModID, Loader.Find(ModID)?.Manifest.Name ?? ModID, config);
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
