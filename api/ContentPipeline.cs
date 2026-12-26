using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI.Events;
using StardewValley;

using StardewModdingAPI.Framework.Content;

namespace StardewModdingAPI
{
    public enum ContentSource { GameContent, ModFolder }

    internal static class Languages
    {
        internal static string Locale(LocalizedContentManager.LanguageCode code)
        {
            var text = LocalizedContentManager.LanguageCodeString(code) ?? "";
            return text == "en" ? "" : text;
        }

        internal static LocalizedContentManager.LanguageCode? Code(string locale)
        {
            if (locale == null) return null;
            foreach (LocalizedContentManager.LanguageCode code in Enum.GetValues(typeof(LocalizedContentManager.LanguageCode)))
            {
                try
                {
                    if (string.Equals(Locale(code), locale, StringComparison.OrdinalIgnoreCase)) return code;
                }
                catch (Exception)
                {
                }
            }
            return null;
        }
    }

    internal class AssetInfo : IAssetInfo
    {
        internal AssetInfo(IAssetName name, Type dataType)
        {
            Name = name;
            DataType = dataType;
        }

        public IAssetName Name { get; }
        public IAssetName NameWithoutLocale => Name.LocaleCode == null ? Name : new AssetName(Name.BaseName);
        public string Locale => Name.LocaleCode ?? "";
        public Type DataType { get; }
    }

    internal class StarContentManager : LocalizedContentManager
    {
        internal readonly ConcurrentDictionary<(string, int), CachedAsset> Cache = new ConcurrentDictionary<(string, int), CachedAsset>();

        internal StarContentManager(IServiceProvider serviceProvider, string rootDirectory)
            : base(serviceProvider, rootDirectory)
        {
            ContentPipeline.Track(this);
        }

        public override T Load<T>(string assetName)
        {
            return ContentPipeline.Load<T>(this, assetName, CurrentLanguageCode, () => base.Load<T>(assetName));
        }

        public override T Load<T>(string assetName, LanguageCode language)
        {
            return ContentPipeline.Load<T>(this, assetName, language, () => base.Load<T>(assetName, language));
        }

        public override bool DoesAssetExist<T>(string assetName)
        {
            return ContentPipeline.HasLoader(assetName, typeof(T)) || base.DoesAssetExist<T>(assetName);
        }

        public override LocalizedContentManager CreateTemporary()
        {
            return new StarContentManager(ServiceProvider, RootDirectory);
        }

        public override void Unload()
        {
            Cache.Clear();
            base.Unload();
        }
    }

    internal class CachedAsset
    {
        internal string Name;
        internal Type Type;
        internal LocalizedContentManager.LanguageCode Language;
        internal object Value;
    }

    internal static class ContentPipeline
    {
        private static readonly List<WeakReference<StarContentManager>> managers = new List<WeakReference<StarContentManager>>();
        private static LocalizedContentManager.LanguageCode? language;

        [ThreadStatic]
        private static HashSet<string> loading;

        internal static bool Active;

        internal static void Track(StarContentManager manager)
        {
            lock (managers)
            {
                managers.RemoveAll(reference => !reference.TryGetTarget(out _));
                managers.Add(new WeakReference<StarContentManager>(manager));
            }
        }

        private static List<StarContentManager> Managers()
        {
            lock (managers)
            {
                return managers.Select(reference => reference.TryGetTarget(out var manager) ? manager : null)
                    .Where(manager => manager != null).ToList();
            }
        }

        internal static void Install(Harmony harmony)
        {
            var main = Game.Assembly.GetType("StardewValley.Game1", true);
            var create = AccessTools.DeclaredMethod(main, "CreateContentManager")
                ?? throw new MissingMethodException("StardewValley.Game1", "CreateContentManager");
            harmony.Patch(create, postfix: new HarmonyMethod(AccessTools.Method(typeof(ContentPipeline), nameof(AfterCreate))));
            PatchTreeData(harmony);
        }

        private static void PatchTreeData(Harmony harmony)
        {
            var tree = Game.Assembly.GetType("StardewValley.TerrainFeatures.Tree", true);
            var load = AccessTools.DeclaredMethod(tree, "_LoadWildTreeData");
            if (load == null)
            {
                Log.Once("Could not find the tree data loader, so it was not protected");
                return;
            }
            harmony.Patch(load,
                prefix: new HarmonyMethod(AccessTools.Method(typeof(ContentPipeline), nameof(BeforeTreeData))),
                finalizer: new HarmonyMethod(AccessTools.Method(typeof(ContentPipeline), nameof(AfterTreeData))));
        }

        private static void BeforeTreeData()
        {
            Log.Write("Reading tree data");
            Refresh("the item list", () => AccessTools.Method(Game.Assembly.GetType("StardewValley.ItemRegistry", true), "ResetCache").Invoke(null, null));
        }

        private static Exception AfterTreeData(Exception __exception)
        {
            Log.Write("Read tree data");
            if (__exception != null) Log.Once("The tree seed list is incomplete: " + __exception);
            return null;
        }

        private static void AfterCreate(IServiceProvider __0, string __1, ref LocalizedContentManager __result)
        {
            if (__result != null && __result.GetType() == typeof(LocalizedContentManager))
            {
                __result = new StarContentManager(__0, __1);
            }
        }

        internal static void Adopt()
        {
            var main = Game.Assembly.GetType("StardewValley.Game1", true);
            var replaced = new Dictionary<object, StarContentManager>(ReferenceEqualityComparer.Instance);
            var instance = AccessTools.Field(main, "game1")?.GetValue(null);
            foreach (var name in new[] { "content", "xTileContent", "_temporaryContent" })
            {
                var field = AccessTools.Field(main, name);
                if (field == null || (!field.IsStatic && instance == null)) continue;
                var target = field.IsStatic ? null : instance;
                var old = field.GetValue(target) as LocalizedContentManager;
                if (old == null || old.GetType() != typeof(LocalizedContentManager)) continue;
                if (!replaced.TryGetValue(old, out var manager))
                {
                    replaced[old] = manager = new StarContentManager(old.ServiceProvider, old.RootDirectory);
                    var from = Loaded(old);
                    var to = Loaded(manager);
                    foreach (var pair in from.ToArray())
                    {
                        to[pair.Key] = pair.Value;
                        var code = LocalizedContentManager.CurrentLanguageCode;
                        manager.Cache[Key(new AssetName(pair.Key), code)] = new CachedAsset
                        {
                            Name = new AssetName(pair.Key).Name,
                            Type = pair.Value.GetType(),
                            Language = code,
                            Value = pair.Value
                        };
                    }
                }
                field.SetValue(target, manager);
                Log.Write("Replaced the existing content manager Game1." + name);
            }
        }

        private static Dictionary<string, object> Loaded(ContentManager manager)
        {
            return (Dictionary<string, object>)AccessTools.Field(typeof(ContentManager), "loadedAssets").GetValue(manager);
        }

        private static (string, int) Key(IAssetName name, LocalizedContentManager.LanguageCode code)
        {
            return (name.Name.ToLowerInvariant(), (int)code);
        }

        private static bool Usable(object value) => !(value is Texture2D texture && texture.IsDisposed);

        internal static T Load<T>(StarContentManager manager, string assetName, LocalizedContentManager.LanguageCode code, Func<T> raw)
        {
            if (string.IsNullOrWhiteSpace(assetName)) return raw();
            var name = new AssetName(assetName);
            loading ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!loading.Add(name.BaseName)) return raw();
            try
            {
                var key = Key(name, code);
                if (manager.Cache.TryGetValue(key, out var found) && found.Value is T cached && Usable(found.Value)) return cached;

                var trail = Active ? name.Name + " [thread " + Environment.CurrentManagedThreadId + "]" : null;
                if (trail != null) Log.Write("> " + trail);
                var value = Active ? Build(name, typeof(T), () => raw()) : raw();
                if (trail != null) Log.Write("< " + trail);
                var result = (T)value;
                manager.Cache[key] = new CachedAsset { Name = name.Name, Type = typeof(T), Language = code, Value = value };
                if (Active) ModEvents.Shared.OnAssetReady(name);
                return result;
            }
            finally
            {
                loading.Remove(name.BaseName);
            }
        }

        private static object Build(IAssetName name, Type type, Func<object> raw)
        {
            var request = ModEvents.Shared.OnAssetRequested(name, type);

            var exclusive = request.Loaders.Where(loader => loader.Priority == (int)AssetLoadPriority.Exclusive).ToList();
            if (exclusive.Count > 1)
            {
                Log.Once("Several mods want to exclusively load " + name + " (" + string.Join(", ", exclusive.Select(loader => loader.Mod)) + "), so none of them were used");
            }
            var chosen = exclusive.Count > 1
                ? null
                : request.Loaders.OrderByDescending(loader => loader.Priority).FirstOrDefault();

            object value = null;
            if (chosen != null)
            {
                try
                {
                    value = chosen.Load();
                    if (value != null && !type.IsInstanceOfType(value))
                    {
                        Log.Once(chosen.Mod + " provided the wrong data type for " + name);
                        value = null;
                    }
                }
                catch (Exception e)
                {
                    Log.Once(chosen.Mod + " failed to load " + name + ": " + e);
                }
            }
            value ??= Internal(name, type) ?? raw();

            var box = new AssetBox { Value = value };
            foreach (var edit in request.Edits.OrderBy(edit => edit.Priority))
            {
                var before = box.Value;
                try
                {
                    edit.Apply(new AssetData(box, name, type));
                    if (!type.IsInstanceOfType(box.Value))
                    {
                        Log.Once(edit.Mod + " replaced " + name + " with the wrong data type");
                        box.Value = before;
                    }
                }
                catch (Exception e)
                {
                    Log.Once(edit.Mod + " failed to edit " + name + ": " + e);
                    box.Value = before;
                }
            }
            return box.Value;
        }

        private static object Internal(IAssetName name, Type type)
        {
            var parts = name.Name.Split('/', 3);
            if (parts.Length < 3 || !parts[0].Equals("SMAPI", StringComparison.OrdinalIgnoreCase)) return null;
            var info = Loader.Find(parts[1]);
            var helper = (info?.Pack?.ModContent ?? info?.Mod?.Helper.ModContent) as ModContentHelper;
            if (helper == null) return null;
            var method = AccessTools.Method(typeof(ModContentHelper), nameof(ModContentHelper.LoadFresh)).MakeGenericMethod(type);
            return method.Invoke(helper, new object[] { parts[2] });
        }

        internal static bool HasLoader(string assetName, Type type)
        {
            if (!Active || string.IsNullOrWhiteSpace(assetName)) return false;
            return ModEvents.Shared.OnAssetRequested(new AssetName(assetName), type).Loaders.Count > 0;
        }

        internal static void ApplyToLoaded()
        {
            Invalidate(info =>
            {
                var request = ModEvents.Shared.OnAssetRequested(info.Name, info.DataType);
                return request.Loaders.Count > 0 || request.Edits.Count > 0;
            });
        }

        internal static bool Invalidate(Func<IAssetInfo, bool> predicate)
        {
            var names = new HashSet<IAssetName>();
            foreach (var manager in Managers())
            {
                foreach (var pair in manager.Cache.ToArray())
                {
                    var asset = pair.Value;
                    var name = new AssetName(asset.Name);
                    if (!predicate(new AssetInfo(name, asset.Type))) continue;
                    Reload(manager, pair.Key, asset);
                    names.Add(new AssetName(name.BaseName));
                }
            }
            if (names.Count == 0) return false;
            Propagate(names);
            ModEvents.Shared.OnAssetsInvalidated(names);
            return true;
        }

        private static readonly string[] ItemData =
        {
            "Data/AdditionalWallpaperFlooring", "Data/BigCraftables", "Data/Boots", "Data/Furniture", "Data/hats", "Data/Mannequins",
            "Data/Objects", "Data/Pants", "Data/Shirts", "Data/Tools", "Data/Trinkets", "Data/Weapons"
        };

        private static void Propagate(HashSet<IAssetName> names)
        {
            bool Changed(string asset) => names.Any(name => name.IsEquivalentTo(asset));

            var items = ItemData.Any(Changed);
            if (items) Refresh("the item list", () => AccessTools.Method(Game.Assembly.GetType("StardewValley.ItemRegistry", true), "ResetCache").Invoke(null, null));

            if (items || Changed("Data/WildTrees"))
            {
                Refresh("tree data", () =>
                {
                    var tree = Game.Assembly.GetType("StardewValley.TerrainFeatures.Tree", true);
                    AccessTools.Field(tree, "_WildTreeData").SetValue(null, null);
                    AccessTools.Field(tree, "_WildTreeSeedLookup").SetValue(null, null);
                });
            }

            if (Changed("TileSheets/tools"))
            {
                Refresh("the tool sprites", () => AccessTools.Method(Game.Assembly.GetType("StardewValley.Game1", true), "ResetToolSpriteSheet").Invoke(null, null));
            }
        }

        private static void Refresh(string what, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Log.Once("Could not refresh " + what + ": " + e);
            }
        }

        private static void Reload(StarContentManager manager, (string, int) key, CachedAsset asset)
        {
            var loaded = Loaded(manager);
            var baseName = new AssetName(asset.Name).BaseName;
            var removed = loaded.Keys
                .Where(other => new AssetName(other).BaseName.Equals(baseName, StringComparison.OrdinalIgnoreCase))
                .ToDictionary(other => other, other => loaded[other]);
            foreach (var other in removed.Keys) loaded.Remove(other);
            manager.Cache.TryRemove(key, out _);

            var old = asset.Value;
            var inPlace = (old is Texture2D || old is IDictionary || old is IList) && Usable(old);
            if (!inPlace) return;

            try
            {
                var method = typeof(StarContentManager).GetMethods()
                    .First(candidate => candidate.Name == "Load" && candidate.DeclaringType == typeof(StarContentManager) && candidate.GetParameters().Length == 2)
                    .MakeGenericMethod(asset.Type);
                var fresh = method.Invoke(manager, new object[] { asset.Name, asset.Language });
                if (ReferenceEquals(fresh, old) || !CopyInto(fresh, old)) return;

                if (manager.Cache.TryGetValue(key, out var entry)) entry.Value = old;
                foreach (var other in loaded.Keys.Where(other => ReferenceEquals(loaded[other], fresh)).ToArray())
                {
                    loaded[other] = old;
                }
            }
            catch (Exception e)
            {
                Log.Once("Could not reload " + asset.Name + ": " + e);
                foreach (var pair in removed) loaded[pair.Key] = pair.Value;
                manager.Cache[key] = asset;
            }
        }

        private static bool CopyInto(object from, object to)
        {
            if (from == null || from.GetType() != to.GetType()) return false;
            if (from is Texture2D source && to is Texture2D target)
            {
                if (source.Width != target.Width || source.Height != target.Height) return false;
                Textures.Copy(source, target);
                return true;
            }
            if (from is IDictionary entries && to is IDictionary dictionary && !dictionary.IsReadOnly)
            {
                dictionary.Clear();
                foreach (DictionaryEntry pair in entries) dictionary[pair.Key] = pair.Value;
                return true;
            }
            if (from is IList items && to is IList list && !list.IsFixedSize && !list.IsReadOnly)
            {
                list.Clear();
                foreach (var item in items) list.Add(item);
                return true;
            }
            return false;
        }

        internal static void CheckLocale()
        {
            var current = LocalizedContentManager.CurrentLanguageCode;
            if (language.HasValue && language.Value != current)
            {
                ModEvents.Shared.OnLocaleChanged(language.Value, current);
            }
            language = current;
        }
    }
}

namespace StardewModdingAPI.Events
{
    public enum AssetLoadPriority { Low = -1000, Medium = 0, High = 1000, Exclusive = int.MaxValue }

    public enum AssetEditPriority { Early = -1000, Default = 0, Late = 1000 }

    internal class AssetLoader
    {
        internal string Mod;
        internal int Priority;
        internal Func<object> Load;
    }

    internal class AssetEdit
    {
        internal string Mod;
        internal int Priority;
        internal Action<IAssetData> Apply;
    }

    public class AssetRequestedEventArgs : EventArgs
    {
        internal readonly List<AssetLoader> Loaders = new List<AssetLoader>();
        internal readonly List<AssetEdit> Edits = new List<AssetEdit>();
        internal Mod Mod;

        internal AssetRequestedEventArgs(IAssetName name, Type dataType)
        {
            Name = name;
            DataType = dataType;
        }

        public IAssetName Name { get; }
        public IAssetName NameWithoutLocale => Name.LocaleCode == null ? Name : new AssetName(Name.BaseName);
        public Type DataType { get; }

        private string Owner(string onBehalfOf) => onBehalfOf ?? Mod?.ModManifest.UniqueID ?? "an unknown mod";

        public void LoadFrom(Func<object> load, AssetLoadPriority priority, string onBehalfOf = null)
        {
            if (load == null) throw new ArgumentNullException(nameof(load));
            Loaders.Add(new AssetLoader { Mod = Owner(onBehalfOf), Priority = (int)priority, Load = load });
        }

        public void LoadFromModFile<TAsset>(string relativePath, AssetLoadPriority priority)
        {
            var content = Mod?.Helper.ModContent as ModContentHelper
                ?? throw new InvalidOperationException("Could not tell which mod is loading " + relativePath);
            Loaders.Add(new AssetLoader { Mod = Owner(null), Priority = (int)priority, Load = () => content.LoadFresh<TAsset>(relativePath) });
        }

        public void Edit(Action<IAssetData> apply, AssetEditPriority priority = AssetEditPriority.Default, string onBehalfOf = null)
        {
            if (apply == null) throw new ArgumentNullException(nameof(apply));
            Edits.Add(new AssetEdit { Mod = Owner(onBehalfOf), Priority = (int)priority, Apply = apply });
        }
    }

    public class AssetReadyEventArgs : EventArgs
    {
        public IAssetName Name { get; internal set; }
        public IAssetName NameWithoutLocale => Name.LocaleCode == null ? Name : new AssetName(Name.BaseName);
    }

    public class LocaleChangedEventArgs : EventArgs
    {
        public LocalizedContentManager.LanguageCode OldLanguage { get; internal set; }
        public LocalizedContentManager.LanguageCode NewLanguage { get; internal set; }
        public string OldLocale { get; internal set; }
        public string NewLocale { get; internal set; }
    }

    internal partial class ModEvents
    {
        public event EventHandler<AssetRequestedEventArgs> AssetRequested;
        public event EventHandler<AssetReadyEventArgs> AssetReady;
        public event EventHandler<AssetsInvalidatedEventArgs> AssetsInvalidated;
        public event EventHandler<LocaleChangedEventArgs> LocaleChanged;

        internal AssetRequestedEventArgs OnAssetRequested(IAssetName name, Type type)
        {
            var args = new AssetRequestedEventArgs(name, type);
            if (AssetRequested == null) return args;
            foreach (EventHandler<AssetRequestedEventArgs> handler in AssetRequested.GetInvocationList())
            {
                args.Mod = Loader.OwnerOf(handler.Method.Module.Assembly);
                try
                {
                    handler(null, args);
                }
                catch (Exception e)
                {
                    Log.Once("AssetRequested failed: " + e);
                }
            }
            args.Mod = null;
            return args;
        }

        internal void OnAssetReady(IAssetName name) => Raise(AssetReady, new AssetReadyEventArgs { Name = name });

        internal void OnAssetsInvalidated(IReadOnlySet<IAssetName> names) => Raise(AssetsInvalidated, new AssetsInvalidatedEventArgs { NamesWithoutLocale = names, Names = names });

        internal void OnLocaleChanged(LocalizedContentManager.LanguageCode before, LocalizedContentManager.LanguageCode after) => Raise(LocaleChanged, new LocaleChangedEventArgs
        {
            OldLanguage = before,
            NewLanguage = after,
            OldLocale = Languages.Locale(before),
            NewLocale = Languages.Locale(after)
        });
    }
}
