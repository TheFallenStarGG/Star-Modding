using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using HarmonyLib;
using StardewValley;

namespace StardewModdingAPI
{
    public interface ITranslationHelper : IModLinked
    {
        string Locale { get; }
        LocalizedContentManager.LanguageCode LocaleEnum { get; }
        IEnumerable<Translation> GetTranslations();
        Translation Get(string key);
        Translation Get(string key, object tokens);
        IDictionary<string, Translation> GetInAllLocales(string key, bool withFallback = false);
        IEnumerable<string> GetKeys();
        bool ContainsKey(string key);
    }

    public class Translation
    {
        private readonly string text;
        private readonly bool placeholder;

        public string Key { get; }

        internal Translation(string key, string text, bool placeholder = true)
        {
            Key = key;
            this.text = text;
            this.placeholder = placeholder;
        }

        public bool HasValue() => !string.IsNullOrEmpty(text);

        public Translation UsePlaceholder(bool use) => new Translation(Key, text, use);

        public Translation Default(string fallback) => HasValue() ? this : new Translation(Key, fallback, placeholder);

        public Translation Tokens(object tokens)
        {
            if (tokens == null || !HasValue()) return this;
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (tokens is IDictionary dictionary)
            {
                foreach (DictionaryEntry pair in dictionary) values[pair.Key.ToString().Trim()] = pair.Value?.ToString();
            }
            else
            {
                var type = tokens.GetType();
                foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
                {
                    values[property.Name] = property.GetValue(tokens)?.ToString();
                }
                foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public))
                {
                    values[field.Name] = field.GetValue(tokens)?.ToString();
                }
            }
            var replaced = Regex.Replace(text, @"{{\s*([^}]+?)\s*}}",
                match => values.TryGetValue(match.Groups[1].Value, out var value) ? value ?? "" : match.Value);
            return new Translation(Key, replaced, placeholder);
        }

        public Translation ApplyGenderSwitchBlocks(bool apply)
        {
            if (!apply || !HasValue() || !text.Contains("${")) return this;
            var player = Game.Read("player");
            if (player == null) return this;
            var male = (bool)Game.Member(player, "IsMale");
            var replaced = Regex.Replace(text, @"\$\{(.*?)\}\$", match =>
            {
                var parts = match.Groups[1].Value.Split(match.Groups[1].Value.Contains('¦') ? '¦' : '^');
                return male || parts.Length < 2 ? parts[0] : parts[1];
            });
            return new Translation(Key, replaced, placeholder);
        }

        public override string ToString()
        {
            if (HasValue()) return text;
            return placeholder ? "(no translation:" + Key + ")" : "";
        }

        public static implicit operator string(Translation translation)
        {
            return translation?.ToString();
        }
    }

    internal class TranslationHelper : ITranslationHelper
    {
        private readonly string folder;
        private Dictionary<string, Dictionary<string, string>> files;

        internal TranslationHelper(string id, string modFolder)
        {
            ModID = id;
            folder = Path.Combine(modFolder, "i18n");
        }

        public string ModID { get; }

        public string Locale => GameLocale;
        public LocalizedContentManager.LanguageCode LocaleEnum => LocalizedContentManager.CurrentLanguageCode;

        internal static string GameLocale
        {
            get
            {
                var type = Game.Assembly.GetType("StardewValley.LocalizedContentManager");
                if (type == null) return "en";
                var code = AccessTools.Property(type, "CurrentLanguageCode")?.GetValue(null);
                if (code == null) return "en";
                var method = AccessTools.Method(type, "LanguageCodeString");
                var name = method == null
                    ? code.ToString()
                    : (string)method.Invoke(method.IsStatic ? null : Game.Read("content"), new[] { code });
                return string.IsNullOrEmpty(name) ? "en" : name;
            }
        }

        private Dictionary<string, Dictionary<string, string>> Files
        {
            get
            {
                if (files != null) return files;
                files = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
                if (!Directory.Exists(folder)) return files;
                foreach (var path in Directory.GetFiles(folder, "*.json"))
                {
                    try
                    {
                        var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        var found = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path), Json.Options);
                        foreach (var pair in found ?? new Dictionary<string, string>()) words[pair.Key] = pair.Value;
                        files[Path.GetFileNameWithoutExtension(path)] = words;
                    }
                    catch (JsonException e)
                    {
                        Log.Write("Bad translation file " + path + ": " + e.Message);
                    }
                }
                return files;
            }
        }

        private IEnumerable<string> Chain(string locale)
        {
            yield return locale;
            var dash = locale.IndexOf('-');
            if (dash > 0) yield return locale.Substring(0, dash);
            yield return "default";
        }

        private string Find(string locale, string key)
        {
            foreach (var name in Chain(locale))
            {
                if (Files.TryGetValue(name, out var words) && words.TryGetValue(key, out var text)) return text;
            }
            return null;
        }

        public Translation Get(string key) => new Translation(key, Find(Locale, key)).ApplyGenderSwitchBlocks(true);

        public Translation Get(string key, object tokens) => Get(key).Tokens(tokens);

        public bool ContainsKey(string key) => Find(Locale, key) != null;

        public IEnumerable<string> GetKeys()
        {
            return Chain(Locale).Where(Files.ContainsKey).SelectMany(name => Files[name].Keys)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        public IEnumerable<Translation> GetTranslations() => GetKeys().Select(key => Get(key)).ToArray();

        public IDictionary<string, Translation> GetInAllLocales(string key, bool withFallback = false)
        {
            var result = new Dictionary<string, Translation>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in Files)
            {
                string text;
                if (withFallback) text = Find(pair.Key, key);
                else pair.Value.TryGetValue(key, out text);
                if (text != null) result[pair.Key] = new Translation(key, text);
            }
            return result;
        }
    }
}
