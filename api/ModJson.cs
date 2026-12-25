using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using StardewModdingAPI.Utilities;

namespace StardewModdingAPI
{
    // PC mods annotate their models for Newtonsoft.Json, so mod files must be read with it
    internal static class ModJson
    {
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            Converters = { new StringEnumConverter(), new Keybinds(), new Versions(), new Shapes() }
        };

        internal static T Read<T>(string json) => JsonConvert.DeserializeObject<T>(json, Settings);

        internal static string Write<T>(T data) => JsonConvert.SerializeObject(data, Settings);

        // mod files write these as "x, y" text or as objects
        private class Shapes : JsonConverter
        {
            public override bool CanWrite => false;

            public override bool CanConvert(Type type)
            {
                type = Nullable.GetUnderlyingType(type) ?? type;
                return type == typeof(Vector2) || type == typeof(Point) || type == typeof(Rectangle) || type == typeof(Color);
            }

            public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
            {
                if (reader.TokenType == JsonToken.Null) return null;
                type = Nullable.GetUnderlyingType(type) ?? type;
                var names = type == typeof(Rectangle) ? new[] { "X", "Y", "Width", "Height" }
                    : type == typeof(Color) ? new[] { "R", "G", "B", "A" }
                    : new[] { "X", "Y" };
                string[] text = null;
                JObject parts = null;
                if (reader.TokenType == JsonToken.StartObject) parts = JObject.Load(reader);
                else text = ((string)reader.Value).Split(',');
                float Number(int i)
                {
                    if (parts != null) return (float?)parts.GetValue(names[i], StringComparison.OrdinalIgnoreCase) ?? (names[i] == "A" ? 255 : 0);
                    if (i >= text.Length && names[i] == "A") return 255;
                    return float.Parse(text[i], CultureInfo.InvariantCulture);
                }
                if (type == typeof(Vector2)) return new Vector2(Number(0), Number(1));
                if (type == typeof(Point)) return new Point((int)Number(0), (int)Number(1));
                if (type == typeof(Rectangle)) return new Rectangle((int)Number(0), (int)Number(1), (int)Number(2), (int)Number(3));
                return new Color((int)Number(0), (int)Number(1), (int)Number(2), (int)Number(3));
            }

            public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
            {
                throw new NotSupportedException();
            }
        }

        private class Keybinds : JsonConverter
        {
            public override bool CanConvert(Type type) => type == typeof(KeybindList);

            public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
            {
                return reader.TokenType == JsonToken.Null ? null : KeybindList.Parse((string)reader.Value);
            }

            public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
            {
                writer.WriteValue(value?.ToString());
            }
        }

        private class Versions : JsonConverter
        {
            public override bool CanConvert(Type type) => typeof(ISemanticVersion).IsAssignableFrom(type);

            public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
            {
                if (reader.TokenType == JsonToken.Null) return null;
                if (reader.TokenType != JsonToken.StartObject) return new SemanticVersion(reader.Value.ToString());
                var parts = JObject.Load(reader);
                JToken Part(string name) => parts.GetValue(name, StringComparison.OrdinalIgnoreCase);
                return new SemanticVersion((int?)Part("MajorVersion") ?? 0, (int?)Part("MinorVersion") ?? 0,
                    (int?)Part("PatchVersion") ?? 0, (string)Part("PrereleaseTag"));
            }

            public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
            {
                writer.WriteValue(value?.ToString());
            }
        }
    }
}
