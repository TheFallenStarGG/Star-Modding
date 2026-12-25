using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using StardewModdingAPI.Toolkit.Serialization.Converters;
using StardewModdingAPI.Toolkit.Serialization.Models;

namespace StardewModdingAPI.Toolkit.Serialization
{
    public class JsonHelper
    {
        public JsonSerializerSettings JsonSettings { get; } = CreateDefaultSettings();

        public static JsonSerializerSettings CreateDefaultSettings()
        {
            return new JsonSerializerSettings
            {
                Formatting = Formatting.Indented,
                ObjectCreationHandling = ObjectCreationHandling.Replace,
                Converters = new List<JsonConverter>
                {
                    new SemanticVersionConverter(),
                    new ManifestContentPackForConverter(),
                    new ManifestDependencyConverter(),
                    new StringEnumConverter()
                }
            };
        }

        public JsonSerializer GetSerializer() => JsonSerializer.CreateDefault(JsonSettings);

        public bool ReadJsonFileIfExists<TModel>(string fullPath, out TModel result)
        {
            if (string.IsNullOrWhiteSpace(fullPath)) throw new ArgumentException("The file path is empty", nameof(fullPath));
            result = default;
            if (!File.Exists(fullPath)) return false;
            var json = File.ReadAllText(fullPath);
            try
            {
                result = Deserialize<TModel>(json);
                return result != null;
            }
            catch (Exception e)
            {
                throw new JsonReaderException("Can't parse JSON file at " + fullPath + ". " + e.Message, e);
            }
        }

        public void WriteJsonFile<TModel>(string fullPath, TModel model)
        {
            if (string.IsNullOrWhiteSpace(fullPath)) throw new ArgumentException("The file path is empty", nameof(fullPath));
            var folder = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            File.WriteAllText(fullPath, Serialize(model));
        }

        public TModel Deserialize<TModel>(string json)
        {
            try
            {
                return JsonConvert.DeserializeObject<TModel>(json, JsonSettings);
            }
            catch (JsonReaderException) when (json.Contains('\u201c') || json.Contains('\u201d'))
            {
                return JsonConvert.DeserializeObject<TModel>(json.Replace('\u201c', '"').Replace('\u201d', '"'), JsonSettings);
            }
        }

        public string Serialize<TModel>(TModel model, Formatting formatting = Formatting.Indented)
        {
            return JsonConvert.SerializeObject(model, formatting, JsonSettings);
        }
    }

    public static class JsonExtensions
    {
        public static T ValueIgnoreCase<T>(this JObject obj, string fieldName)
        {
            var token = obj.GetValue(fieldName, StringComparison.OrdinalIgnoreCase);
            return token == null || token.Type == JTokenType.Null ? default : token.ToObject<T>();
        }
    }
}

namespace StardewModdingAPI.Toolkit.Serialization.Converters
{
    public class ManifestContentPackForConverter : JsonConverter
    {
        public override bool CanWrite => false;

        public override bool CanConvert(Type objectType) => objectType == typeof(IManifestContentPackFor);

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            return serializer.Deserialize<ManifestContentPackFor>(reader);
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            throw new InvalidOperationException("This converter does not write JSON");
        }
    }

    internal class ManifestDependencyConverter : JsonConverter
    {
        public override bool CanWrite => false;

        public override bool CanConvert(Type objectType) => objectType == typeof(IManifestDependency[]);

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return Array.Empty<IManifestDependency>();
            return JArray.Load(reader).OfType<JObject>().Select(item => (IManifestDependency)new ManifestDependency(
                item.ValueIgnoreCase<string>("UniqueID"),
                item.ValueIgnoreCase<string>("MinimumVersion"),
                item.ValueIgnoreCase<bool?>("IsRequired") ?? true)).ToArray();
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            throw new InvalidOperationException("This converter does not write JSON");
        }
    }

    internal class SemanticVersionConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType) => typeof(ISemanticVersion).IsAssignableFrom(objectType);

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;
            if (reader.TokenType == JsonToken.StartObject)
            {
                var parts = JObject.Load(reader);
                return new SemanticVersion(
                    parts.ValueIgnoreCase<int>("MajorVersion"),
                    parts.ValueIgnoreCase<int>("MinorVersion"),
                    parts.ValueIgnoreCase<int>("PatchVersion"),
                    parts.ValueIgnoreCase<int>("PlatformRelease"),
                    parts.ValueIgnoreCase<string>("PrereleaseTag"),
                    parts.ValueIgnoreCase<string>("Build") ?? parts.ValueIgnoreCase<string>("BuildMetadata"));
            }
            var text = reader.Value?.ToString();
            return string.IsNullOrWhiteSpace(text) ? null : new SemanticVersion(text, true);
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            writer.WriteValue(value?.ToString());
        }
    }
}

namespace StardewModdingAPI.Toolkit.Serialization.Models
{
    public class Manifest : IManifest
    {
        public string Name { get; }
        public string Description { get; }
        public string Author { get; }
        public ISemanticVersion Version { get; }
        public ISemanticVersion MinimumApiVersion { get; }
        public ISemanticVersion MinimumGameVersion { get; }
        public string UniqueID { get; }
        public string EntryDll { get; }
        public IManifestContentPackFor ContentPackFor { get; }
        public IManifestDependency[] Dependencies { get; }
        public string[] UpdateKeys { get; }

        [JsonExtensionData]
        public IDictionary<string, object> ExtraFields { get; } = new Dictionary<string, object>();

        public Manifest(string uniqueID, string name, string author, string description, ISemanticVersion version, string contentPackFor = null)
            : this(uniqueID, name, author, description, version, null, null, null,
                contentPackFor == null ? null : new ManifestContentPackFor(contentPackFor, null), null, null)
        {
        }

        [JsonConstructor]
        public Manifest(string uniqueID, string name, string author, string description, ISemanticVersion version,
            ISemanticVersion minimumApiVersion, ISemanticVersion minimumGameVersion, string entryDll,
            IManifestContentPackFor contentPackFor, IManifestDependency[] dependencies, string[] updateKeys)
        {
            UniqueID = uniqueID?.Trim();
            Name = name?.Trim();
            Author = author?.Trim();
            Description = description?.Trim();
            Version = version;
            MinimumApiVersion = minimumApiVersion;
            MinimumGameVersion = minimumGameVersion;
            EntryDll = entryDll?.Trim();
            ContentPackFor = contentPackFor;
            Dependencies = dependencies ?? Array.Empty<IManifestDependency>();
            UpdateKeys = updateKeys ?? Array.Empty<string>();
        }
    }

    public class ManifestContentPackFor : IManifestContentPackFor
    {
        public string UniqueID { get; }
        public ISemanticVersion MinimumVersion { get; }

        public ManifestContentPackFor(string uniqueId, ISemanticVersion minimumVersion)
        {
            UniqueID = uniqueId?.Trim();
            MinimumVersion = minimumVersion;
        }
    }

    public class ManifestDependency : IManifestDependency
    {
        public string UniqueID { get; }
        public ISemanticVersion MinimumVersion { get; }
        public bool IsRequired { get; }

        public ManifestDependency(string uniqueID, ISemanticVersion minimumVersion, bool required = true)
        {
            UniqueID = uniqueID?.Trim();
            MinimumVersion = minimumVersion;
            IsRequired = required;
        }

        public ManifestDependency(string uniqueID, string minimumVersion, bool required = true)
            : this(uniqueID, string.IsNullOrWhiteSpace(minimumVersion) ? null : new SemanticVersion(minimumVersion, true), required)
        {
        }
    }
}
