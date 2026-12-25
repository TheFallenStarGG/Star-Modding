using System.Reflection;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewModdingAPI.Utilities;

namespace StardewModdingAPI
{
    public enum PatchMode { Replace, Overlay, Mask }

    public interface IAssetName : IEquatable<IAssetName>
    {
        string Name { get; }
        string BaseName { get; }
        string LocaleCode { get; }
        LocalizedContentManager.LanguageCode? LanguageCode { get; }
        bool IsEquivalentTo(string assetName, bool useBaseName = false);
        bool IsEquivalentTo(IAssetName assetName, bool useBaseName = false);
        bool StartsWith(string prefix, bool allowPartialWord = true, bool allowSubfolder = true);
        bool IsDirectlyUnderPath(string assetFolder);
    }

    public interface IAssetInfo
    {
        IAssetName Name { get; }
        IAssetName NameWithoutLocale { get; }
        string Locale { get; }
        Type DataType { get; }
    }

    public interface IAssetData<TValue> : IAssetInfo
    {
        TValue Data { get; }
        void ReplaceWith(TValue value);
    }

    public interface IAssetData : IAssetData<object>
    {
        TData GetData<TData>();
        IAssetDataForDictionary<TKey, TValue> AsDictionary<TKey, TValue>();
        IAssetDataForImage AsImage();
        IAssetDataForMap AsMap();
    }

    public interface IAssetDataForDictionary<TKey, TValue> : IAssetData<IDictionary<TKey, TValue>>
    {
    }

    public interface IAssetDataForImage : IAssetData<Texture2D>
    {
        bool ExtendImage(int minWidth, int minHeight);
        void PatchImage(IRawTextureData source, Rectangle? sourceArea = null, Rectangle? targetArea = null, PatchMode patchMode = PatchMode.Replace);
        void PatchImage(Texture2D source, Rectangle? sourceArea = null, Rectangle? targetArea = null, PatchMode patchMode = PatchMode.Replace);
    }

    public interface IRawTextureData
    {
        Color[] Data { get; }
        int Width { get; }
        int Height { get; }
    }

    public interface IGameContentHelper : IModLinked
    {
        string CurrentLocale { get; }
        LocalizedContentManager.LanguageCode CurrentLocaleConstant { get; }
        bool InvalidateCache(string key);
        bool InvalidateCache(IAssetName assetName);
        bool InvalidateCache<TData>();
        bool InvalidateCache(Func<IAssetInfo, bool> predicate);
        IAssetName ParseAssetName(string rawName);
        TData Load<TData>(string key);
        TData Load<TData>(IAssetName assetName);
        bool DoesAssetExist<TData>(IAssetName assetName);
        IAssetData GetPatchHelper<TData>(TData data, string assetName = null);
    }

    public interface IModContentHelper : IModLinked
    {
        TData Load<TData>(string relativePath);
        bool DoesAssetExist<TData>(string relativePath);
        IAssetName GetInternalAssetName(string relativePath);
        IAssetData GetPatchHelper<TData>(TData data, string relativePath = null);
    }

    internal class AssetName : IAssetName
    {
        private static readonly HashSet<string> Locales = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "de-DE", "es-ES", "fr-FR", "hu-HU", "it-IT", "ja-JP", "ko-KR", "pt-BR", "ru-RU", "tr-TR", "zh-CN"
        };

        internal AssetName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName)) throw new ArgumentException("The asset name can't be empty");
            Name = PathUtilities.NormalizeAssetName(rawName);
            var dot = Name.LastIndexOf('.');
            var locale = dot > 0 ? Name.Substring(dot + 1) : null;
            if (locale != null && Locales.Contains(locale))
            {
                BaseName = Name.Substring(0, dot);
                LocaleCode = locale;
            }
            else BaseName = Name;
        }

        public string Name { get; }
        public string BaseName { get; }
        public string LocaleCode { get; }
        public LocalizedContentManager.LanguageCode? LanguageCode => Languages.Code(LocaleCode);

        private static bool Same(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

        public bool IsEquivalentTo(string assetName, bool useBaseName = false)
        {
            return assetName != null && Same(useBaseName ? BaseName : Name, PathUtilities.NormalizeAssetName(assetName));
        }

        public bool IsEquivalentTo(IAssetName assetName, bool useBaseName = false)
        {
            if (assetName == null) return false;
            return useBaseName ? Same(BaseName, assetName.BaseName) : Same(Name, assetName.Name);
        }

        public bool StartsWith(string prefix, bool allowPartialWord = true, bool allowSubfolder = true)
        {
            if (prefix == null) return false;
            var wanted = PathUtilities.NormalizeAssetName(prefix);
            if (prefix.EndsWith("/") || prefix.EndsWith("\\")) wanted += "/";
            if (!Name.StartsWith(wanted, StringComparison.OrdinalIgnoreCase)) return false;
            var rest = Name.Substring(wanted.Length);
            if (!allowPartialWord && rest.Length > 0 && wanted.Length > 0
                && char.IsLetterOrDigit(wanted[wanted.Length - 1]) && char.IsLetterOrDigit(rest[0])) return false;
            return allowSubfolder || !rest.TrimStart('/').Contains('/');
        }

        public bool IsDirectlyUnderPath(string assetFolder)
        {
            var folder = PathUtilities.NormalizeAssetName(assetFolder ?? "");
            if (folder.Length == 0) return !Name.Contains('/');
            return Name.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase) && !Name.Substring(folder.Length + 1).Contains('/');
        }

        public bool Equals(IAssetName other) => IsEquivalentTo(other);
        public override bool Equals(object other) => other is IAssetName name && Equals(name);
        public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Name);
        public override string ToString() => Name;
    }

    internal class RawTextureData : IRawTextureData
    {
        internal RawTextureData(Color[] data, int width, int height)
        {
            Data = data;
            Width = width;
            Height = height;
        }

        public Color[] Data { get; }
        public int Width { get; }
        public int Height { get; }
    }

    internal static class Textures
    {
        private const string Sample = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4z8DQAAAEgQGALFXOsAAAAABJRU5ErkJggg==";
        private static bool? premultiplies;

        private static GraphicsDevice Device => Game.SpriteBatch.GraphicsDevice;

        private static bool AlreadyPremultiplied()
        {
            if (premultiplies == null)
            {
                using var stream = new MemoryStream(Convert.FromBase64String(Sample));
                using var texture = Texture2D.FromStream(Device, stream);
                var pixel = new Color[1];
                texture.GetData(pixel);
                premultiplies = pixel[0].R < 200;
            }
            return premultiplies.Value;
        }

        internal static Texture2D Load(string path)
        {
            var premultiplied = AlreadyPremultiplied();
            using var stream = File.OpenRead(path);
            var texture = Texture2D.FromStream(Device, stream);
            if (premultiplied) return texture;
            var pixels = Pixels(texture);
            for (var i = 0; i < pixels.Length; i++)
            {
                var pixel = pixels[i];
                pixels[i] = new Color((byte)(pixel.R * pixel.A / 255), (byte)(pixel.G * pixel.A / 255), (byte)(pixel.B * pixel.A / 255), pixel.A);
            }
            texture.SetData(pixels);
            return texture;
        }

        internal static Color[] Pixels(Texture2D texture)
        {
            var pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);
            return pixels;
        }

        private static int Side(Texture2D texture, string name, int fallback)
        {
            var type = typeof(Texture2D);
            var value = type.GetProperty(name, Members)?.GetValue(texture) ?? type.GetField(name, Members)?.GetValue(texture);
            return value is int side && side > 0 ? side : fallback;
        }

        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        internal static Point StoredSize(Texture2D texture) => new Point(Side(texture, "ActualWidth", texture.Width), Side(texture, "ActualHeight", texture.Height));

        internal static string Describe(Texture2D texture)
        {
            var values = new List<string> { "Width=" + texture.Width, "Height=" + texture.Height, "Format=" + texture.Format };
            for (var type = texture.GetType(); type != null && type != typeof(object); type = type.BaseType)
            {
                foreach (var field in type.GetFields(Members | BindingFlags.DeclaredOnly))
                {
                    if (field.FieldType == typeof(int) || field.FieldType == typeof(Point) || field.FieldType == typeof(Rectangle))
                    {
                        values.Add(field.Name + "=" + field.GetValue(texture));
                    }
                }
            }
            return string.Join(", ", values);
        }

        internal static void CopyStored(Texture2D source, Texture2D target)
        {
            var size = StoredSize(source);
            var pixels = new Color[size.X * size.Y];
            source.GetData(pixels);
            target.SetData(pixels);
        }

        internal static Texture2D Create(int width, int height) => new Texture2D(Device, width, height);
    }

    internal class AssetBox
    {
        internal object Value;
    }

    internal class AssetData<TValue> : IAssetData<TValue>
    {
        protected readonly AssetBox Box;

        internal AssetData(AssetBox box, IAssetName name, Type dataType)
        {
            Box = box;
            Name = name;
            DataType = dataType;
        }

        public IAssetName Name { get; }
        public IAssetName NameWithoutLocale => Name.LocaleCode == null ? Name : new AssetName(Name.BaseName);
        public string Locale => Name.LocaleCode ?? "";
        public Type DataType { get; }
        public TValue Data => (TValue)Box.Value;

        public void ReplaceWith(TValue value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            Box.Value = value;
        }
    }

    internal class AssetData : AssetData<object>, IAssetData
    {
        internal AssetData(AssetBox box, IAssetName name, Type dataType) : base(box, name, dataType)
        {
        }

        public TData GetData<TData>() => (TData)Box.Value;

        public IAssetDataForDictionary<TKey, TValue> AsDictionary<TKey, TValue>()
        {
            return new DictionaryData<TKey, TValue>(Box, Name, DataType);
        }

        public IAssetDataForImage AsImage() => new ImageData(Box, Name, DataType);
        public IAssetDataForMap AsMap() => new MapData(Box, Name, DataType);
    }

    internal class DictionaryData<TKey, TValue> : AssetData<IDictionary<TKey, TValue>>, IAssetDataForDictionary<TKey, TValue>
    {
        internal DictionaryData(AssetBox box, IAssetName name, Type dataType) : base(box, name, dataType)
        {
        }
    }

    internal class ImageData : AssetData<Texture2D>, IAssetDataForImage
    {
        private const int MinOpacity = 5;

        internal ImageData(AssetBox box, IAssetName name, Type dataType) : base(box, name, dataType)
        {
        }

        public bool ExtendImage(int minWidth, int minHeight)
        {
            var old = Data;
            if (old.Width >= minWidth && old.Height >= minHeight) return false;
            var width = Math.Max(old.Width, minWidth);
            var height = Math.Max(old.Height, minHeight);
            var source = Textures.Pixels(old);
            var pixels = new Color[width * height];
            for (var y = 0; y < old.Height; y++) Array.Copy(source, y * old.Width, pixels, y * width, old.Width);
            var texture = Textures.Create(width, height);
            texture.SetData(pixels);
            Box.Value = texture;
            return true;
        }

        public void PatchImage(Texture2D source, Rectangle? sourceArea = null, Rectangle? targetArea = null, PatchMode patchMode = PatchMode.Replace)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var area = sourceArea ?? new Rectangle(0, 0, source.Width, source.Height);
            Check(area, source.Width, source.Height, "source");
            var pixels = new Color[area.Width * area.Height];
            source.GetData(0, area, pixels, 0, pixels.Length);
            Apply(pixels, targetArea ?? new Rectangle(0, 0, area.Width, area.Height), area, patchMode);
        }

        public void PatchImage(IRawTextureData source, Rectangle? sourceArea = null, Rectangle? targetArea = null, PatchMode patchMode = PatchMode.Replace)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var area = sourceArea ?? new Rectangle(0, 0, source.Width, source.Height);
            Check(area, source.Width, source.Height, "source");
            var pixels = new Color[area.Width * area.Height];
            for (var y = 0; y < area.Height; y++)
            {
                Array.Copy(source.Data, (area.Y + y) * source.Width + area.X, pixels, y * area.Width, area.Width);
            }
            Apply(pixels, targetArea ?? new Rectangle(0, 0, area.Width, area.Height), area, patchMode);
        }

        private static void Check(Rectangle area, int width, int height, string what)
        {
            if (area.X < 0 || area.Y < 0 || area.Width <= 0 || area.Height <= 0 || area.Right > width || area.Bottom > height)
            {
                throw new ArgumentOutOfRangeException(what, "The " + what + " area is outside the image");
            }
        }

        private void Apply(Color[] above, Rectangle target, Rectangle area, PatchMode mode)
        {
            var texture = Data;
            Check(target, texture.Width, texture.Height, "target");
            if (target.Width != area.Width || target.Height != area.Height)
            {
                throw new InvalidOperationException("The source and target areas must be the same size");
            }
            if (mode != PatchMode.Replace)
            {
                var below = new Color[above.Length];
                texture.GetData(0, target, below, 0, below.Length);
                for (var i = 0; i < above.Length; i++) above[i] = Merge(above[i], below[i], mode);
            }
            texture.SetData(0, target, above, 0, above.Length);
        }

        private static Color Merge(Color above, Color below, PatchMode mode)
        {
            if (above.A < MinOpacity) return below;
            if (mode == PatchMode.Mask)
            {
                var alpha = below.A - above.A;
                if (alpha <= 0) return new Color((byte)0, (byte)0, (byte)0, (byte)0);
                var scale = (float)alpha / below.A;
                return new Color((byte)(below.R * scale), (byte)(below.G * scale), (byte)(below.B * scale), (byte)alpha);
            }
            if (below.A < MinOpacity || above.A == byte.MaxValue) return above;
            var rest = 1 - above.A / 255f;
            return new Color(
                (byte)Math.Min(255, (int)(above.R + below.R * rest)),
                (byte)Math.Min(255, (int)(above.G + below.G * rest)),
                (byte)Math.Min(255, (int)(above.B + below.B * rest)),
                Math.Max(above.A, below.A));
        }
    }

    internal class GameContentHelper : IGameContentHelper
    {
        internal GameContentHelper(string id)
        {
            ModID = id;
        }

        public string ModID { get; }

        private static ContentManager Content => (ContentManager)Game.Read("content");

        public string CurrentLocale
        {
            get
            {
                var locale = TranslationHelper.GameLocale;
                return locale == "en" ? "" : locale;
            }
        }

        public LocalizedContentManager.LanguageCode CurrentLocaleConstant => LocalizedContentManager.CurrentLanguageCode;

        public bool InvalidateCache(string key)
        {
            var name = new AssetName(key);
            return ContentPipeline.Invalidate(info => info.Name.IsEquivalentTo(name) || info.NameWithoutLocale.IsEquivalentTo(name));
        }

        public bool InvalidateCache(IAssetName assetName)
        {
            if (assetName == null) throw new ArgumentNullException(nameof(assetName));
            return InvalidateCache(assetName.Name);
        }

        public bool InvalidateCache<TData>() => ContentPipeline.Invalidate(info => typeof(TData).IsAssignableFrom(info.DataType));

        public bool InvalidateCache(Func<IAssetInfo, bool> predicate)
        {
            if (predicate == null) throw new ArgumentNullException(nameof(predicate));
            return ContentPipeline.Invalidate(predicate);
        }

        public IAssetName ParseAssetName(string rawName) => new AssetName(rawName);
        public TData Load<TData>(string key) => Content.Load<TData>(new AssetName(key).Name);
        public TData Load<TData>(IAssetName assetName) => Content.Load<TData>(assetName.Name);

        public bool DoesAssetExist<TData>(IAssetName assetName)
        {
            try
            {
                return Load<TData>(assetName) != null;
            }
            catch (Exception e) when (e is ContentLoadException || e is IOException || e is InvalidCastException)
            {
                return false;
            }
        }

        public IAssetData GetPatchHelper<TData>(TData data, string assetName = null)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            return new AssetData(new AssetBox { Value = data }, new AssetName(assetName ?? "temp/" + Guid.NewGuid().ToString("N")), data.GetType());
        }
    }

    internal class ModContentHelper : IModContentHelper
    {
        private readonly string folder;
        private readonly Dictionary<(string, Type), object> cache = new Dictionary<(string, Type), object>();
        private ContentManager xnb;

        internal ModContentHelper(string id, string folder)
        {
            ModID = id;
            this.folder = folder;
        }

        public string ModID { get; }

        public TData Load<TData>(string relativePath) => Read<TData>(relativePath, true);

        internal TData LoadFresh<TData>(string relativePath) => Read<TData>(relativePath, false);

        private TData Read<TData>(string relativePath, bool shared)
        {
            var path = JsonFiles.Resolve(folder, relativePath);
            if (!File.Exists(path)) throw new ContentLoadException("The mod file '" + relativePath + "' doesn't exist");
            var extension = Path.GetExtension(path).ToLowerInvariant();
            if (extension == ".json")
            {
                return ModJson.Read<TData>(File.ReadAllText(path));
            }
            if ((shared || extension == ".xnb") && cache.TryGetValue((path, typeof(TData)), out var found) && !(found is Texture2D old && old.IsDisposed))
            {
                return (TData)found;
            }
            object loaded;
            if (extension == ".png")
            {
                if (typeof(TData) == typeof(IRawTextureData))
                {
                    using var texture = Textures.Load(path);
                    return (TData)(object)new RawTextureData(Textures.Pixels(texture), texture.Width, texture.Height);
                }
                loaded = Textures.Load(path);
            }
            else if (extension == ".xnb")
            {
                xnb ??= new ContentManager(((ContentManager)Game.Read("content")).ServiceProvider, folder);
                loaded = xnb.Load<TData>(Path.ChangeExtension(Path.GetRelativePath(folder, path), null));
            }
            else if (extension == ".tmx" || extension == ".tbin")
            {
                loaded = Framework.MapFiles.Load(path);
            }
            else throw new NotSupportedException("Star Modding can't load " + extension + " files yet");
            if (loaded?.GetType().FullName == "xTile.Map")
            {
                Framework.MapFiles.FixTileSheets(loaded, folder, path, name => GetInternalAssetName(name).Name);
            }
            if (shared || extension == ".xnb") cache[(path, typeof(TData))] = loaded;
            return (TData)loaded;
        }

        public bool DoesAssetExist<TData>(string relativePath) => File.Exists(JsonFiles.Resolve(folder, relativePath));

        public IAssetName GetInternalAssetName(string relativePath)
        {
            return new AssetName("SMAPI/" + ModID.ToLowerInvariant() + "/" + relativePath);
        }

        public IAssetData GetPatchHelper<TData>(TData data, string relativePath = null)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            var name = GetInternalAssetName(relativePath ?? "temp/" + Guid.NewGuid().ToString("N"));
            return new AssetData(new AssetBox { Value = data }, name, data.GetType());
        }
    }
}
