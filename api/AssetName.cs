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

namespace StardewModdingAPI.Framework.Content
{
    public class AssetName : IAssetName
    {
        private static readonly HashSet<string> Locales = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "de-DE", "es-ES", "fr-FR", "hu-HU", "it-IT", "ja-JP", "ko-KR", "pt-BR", "ru-RU", "tr-TR", "zh-CN"
        };

        public AssetName(string baseName, string localeCode, LocalizedContentManager.LanguageCode? languageCode)
            : this(string.IsNullOrWhiteSpace(localeCode) ? baseName : baseName + "." + localeCode)
        {
        }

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
}
