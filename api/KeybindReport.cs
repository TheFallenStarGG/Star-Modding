using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using StardewModdingAPI.Utilities;

namespace StardewModdingAPI
{
    internal static class KeybindReport
    {
        internal static void Record(string folder, string id, string name, object config)
        {
            try
            {
                var found = new List<Dictionary<string, string>>();
                Collect(config, "", found, 0);
                Directory.CreateDirectory(folder);
                var report = new Dictionary<string, object> { ["name"] = name, ["binds"] = found };
                File.WriteAllText(Path.Combine(folder, id + ".json"), JsonSerializer.Serialize(report));
            }
            catch (Exception e)
            {
                Log.Once("Could not list the keybinds of " + name + ": " + e.Message);
            }
        }

        private static bool IsKey(object value)
        {
            if (value is KeybindList || value is Keybind || value is SButton) return true;
            var type = value?.GetType().FullName;
            return type == "Microsoft.Xna.Framework.Input.Keys" || type == "Microsoft.Xna.Framework.Input.Buttons";
        }

        private static void Add(List<Dictionary<string, string>> found, string setting, string keys)
        {
            found.Add(new Dictionary<string, string> { ["setting"] = setting, ["keys"] = keys });
        }

        private static string Join(string parent, object child) => parent.Length == 0 ? child.ToString() : parent + "." + child;

        private static void Collect(object value, string setting, List<Dictionary<string, string>> found, int depth)
        {
            if (value == null || value is string || depth > 5) return;
            if (IsKey(value))
            {
                Add(found, setting, value.ToString());
                return;
            }
            if (value is IDictionary dictionary)
            {
                foreach (DictionaryEntry entry in dictionary)
                {
                    if (IsKey(entry.Key)) Add(found, Join(setting, entry.Value), entry.Key.ToString());
                    else Collect(entry.Value, Join(setting, entry.Key), found, depth + 1);
                }
                return;
            }
            if (value is IEnumerable list)
            {
                var items = list.Cast<object>().ToList();
                if (items.Count > 0 && items.All(IsKey)) Add(found, setting, string.Join(", ", items));
                else
                {
                    for (var i = 0; i < items.Count; i++) Collect(items[i], Join(setting, i + 1), found, depth + 1);
                }
                return;
            }
            var type = value.GetType();
            var space = type.Namespace ?? "";
            if (type.IsPrimitive || type.IsEnum || space.StartsWith("System") || space.StartsWith("Microsoft")) return;
            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                if (!property.CanRead || property.GetIndexParameters().Length > 0) continue;
                Collect(property.GetValue(value), Join(setting, property.Name), found, depth + 1);
            }
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                Collect(field.GetValue(value), Join(setting, field.Name), found, depth + 1);
            }
        }
    }
}
