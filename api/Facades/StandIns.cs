using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace StardewModdingAPI.Framework.ModLoading.Rewriters
{
    public static class StandIns
    {
        private static readonly ConditionalWeakTable<object, Dictionary<string, object>> values = new ConditionalWeakTable<object, Dictionary<string, object>>();
        private static readonly object shared = new object();

        private static readonly Dictionary<string, string> aliases = new Dictionary<string, string>
        {
            ["CarpenterMenu.Blueprints"] = "blueprints",
            ["CarpenterMenu.Blueprint"] = "CurrentBlueprint"
        };

        private static StrongBox<T> Box<T>(object owner, string key)
        {
            var own = values.GetValue(owner, _ => new Dictionary<string, object>());
            lock (own)
            {
                if (own.TryGetValue(key, out var found) && found is StrongBox<T> box) return box;
                var made = new StrongBox<T>(Default<T>());
                own[key] = made;
                return made;
            }
        }

        public static T Get<T>(object owner, string key)
        {
            if (owner == null) throw new NullReferenceException();
            try
            {
                if (aliases.TryGetValue(key, out var member) && Reach.Path(owner, member) is T real) return real;
                if (key == "QuestLog._shownQuest" && Shown(owner) is T quest) return quest;
            }
            catch (Exception e)
            {
                Log.Once("Could not read " + key + ": " + e.Message);
            }
            return Box<T>(owner, key).Value;
        }

        public static void Set<T>(object owner, T value, string key)
        {
            if (owner == null) throw new NullReferenceException();
            Box<T>(owner, key).Value = value;
            if (!aliases.TryGetValue(key, out var member)) return;
            try
            {
                Reach.Set(owner, member, value);
            }
            catch (Exception e)
            {
                Log.Once("Could not write " + key + ": " + e.Message);
            }
        }

        public static ref T Address<T>(object owner, string key)
        {
            if (owner == null) throw new NullReferenceException();
            return ref Box<T>(owner, key).Value;
        }

        private static readonly Dictionary<string, string> serializers = new Dictionary<string, string>
        {
            ["SaveGame.serializer"] = "StardewValley.SaveGame",
            ["SaveGame.farmerSerializer"] = "StardewValley.Farmer",
            ["SaveGame.locationSerializer"] = "StardewValley.GameLocation",
            ["SaveGame.descriptionElementSerializer"] = "StardewValley.Quests.DescriptionElement",
            ["SaveGame.legacyDescriptionElementSerializer"] = "StardewValley.SaveMigrations.SaveMigrator_1_6+LegacyDescriptionElement"
        };

        public static T GetStatic<T>(string key)
        {
            try
            {
                if (serializers.TryGetValue(key, out var saved)
                    && Reach.Call<object>(Reach.Find("StardewValley.SaveSerialization.SaveSerializer"), "GetSerializer", Reach.Find(saved)) is T real) return real;
            }
            catch (Exception e)
            {
                Log.Once("Could not read " + key + ": " + e.Message);
            }
            return Box<T>(shared, key).Value;
        }

        public static void SetStatic<T>(T value, string key) => Box<T>(shared, key).Value = value;

        public static ref T AddressStatic<T>(string key) => ref Box<T>(shared, key).Value;

        private static object Shown(object menu)
        {
            var quests = Reach.Path(menu, "quests") as IList;
            var index = Reach.Get<int>(menu, "_currentSelectedQuestIndex");
            return quests != null && index >= 0 && index < quests.Count ? quests[index] : null;
        }

        public static T Default<T>()
        {
            try
            {
                var made = Make(typeof(T));
                return made is T value ? value : default;
            }
            catch (Exception e)
            {
                Log.Once("Could not make a stand-in " + typeof(T).Name + ": " + e.Message);
                return default;
            }
        }

        private static object Make(Type type)
        {
            if (type.IsArray) return Array.CreateInstance(type.GetElementType(), new int[type.GetArrayRank()]);
            if (type.IsGenericType)
            {
                var shape = type.GetGenericTypeDefinition();
                if (shape == typeof(List<>) || shape == typeof(Dictionary<,>)) return Activator.CreateInstance(type);
                if (shape == typeof(IList<>) || shape == typeof(IEnumerable<>) || shape == typeof(ICollection<>)
                    || shape == typeof(IReadOnlyList<>) || shape == typeof(IReadOnlyCollection<>))
                {
                    return Activator.CreateInstance(typeof(List<>).MakeGenericType(type.GetGenericArguments()));
                }
                if (shape == typeof(IDictionary<,>)) return Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(type.GetGenericArguments()));
                return null;
            }
            var hidden = new Rectangle(-10000, -10000, 0, 0);
            object component = null;
            if (type.FullName == "StardewValley.Menus.ClickableTextureComponent")
            {
                component = Activator.CreateInstance(type, hidden, null, Rectangle.Empty, 1f, false);
            }
            else if (type.FullName == "StardewValley.Menus.ClickableComponent")
            {
                component = Activator.CreateInstance(type, hidden, "");
            }
            if (component != null) Reach.Set(component, "visible", false);
            else if (type.FullName == "StardewValley.Menus.ColorPicker")
            {
                return Activator.CreateInstance(type, "", -10000, -10000);
            }
            return component;
        }
    }
}
