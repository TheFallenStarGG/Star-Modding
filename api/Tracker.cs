using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI.Enums;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;

namespace StardewModdingAPI
{
    internal static class Tracker
    {
        private class State
        {
            internal readonly Dictionary<string, object> Lists = new Dictionary<string, object>();
            internal readonly Dictionary<object, Dictionary<object, int>> Chests =
                new Dictionary<object, Dictionary<object, int>>(ReferenceEqualityComparer.Instance);
        }

        private static readonly string[] Skills = { "farmingLevel", "fishingLevel", "foragingLevel", "miningLevel", "combatLevel", "luckLevel" };

        private static readonly Dictionary<object, State> states = new Dictionary<object, State>(ReferenceEqualityComparer.Instance);
        private static List<object> locations;
        private static object player;
        private static object location;
        private static Dictionary<object, int> inventory;
        private static int[] levels;
        private static int next;
        private static int age;
        private static Func<Item, int> stack;

        private static ModEvents Events => ModEvents.Shared;

        internal static void Reset()
        {
            states.Clear();
            locations = null;
            player = null;
            location = null;
            inventory = null;
            levels = null;
        }

        internal static void Update()
        {
            var current = Game.Read("player");
            if (current == null) return;
            var here = Game.Member(current, "currentLocation");
            UpdatePlayer(current, here);
            UpdateWorld(here);
        }

        private static void UpdatePlayer(object current, object here)
        {
            if (!ReferenceEquals(current, player))
            {
                player = current;
                location = here;
                inventory = null;
                levels = null;
            }

            if (here != null && !ReferenceEquals(here, location))
            {
                var old = location;
                location = here;
                if (old != null)
                {
                    Events.OnWarped(new WarpedEventArgs
                    {
                        Player = (Farmer)current,
                        OldLocation = (GameLocation)old,
                        NewLocation = (GameLocation)here
                    });
                }
            }

            if (Events.WantsInventory)
            {
                if (inventory == null || !Same(inventory, Game.Member(current, "Items")))
                {
                    var now = Stacks(Game.Member(current, "Items"));
                    if (inventory != null && Compare(inventory, now, out var added, out var removed, out var changed))
                    {
                        Events.OnInventoryChanged(new InventoryChangedEventArgs
                        {
                            Player = (Farmer)current,
                            Added = added,
                            Removed = removed,
                            QuantityChanged = changed
                        });
                    }
                    inventory = now;
                }
            }
            else inventory = null;

            if (Events.WantsLevels)
            {
                var now = Skills.Select(name => (int)Game.Member(Game.Member(current, name), "Value")).ToArray();
                for (var i = 0; levels != null && i < now.Length; i++)
                {
                    if (now[i] == levels[i]) continue;
                    Events.OnLevelChanged(new LevelChangedEventArgs
                    {
                        Player = (Farmer)current,
                        Skill = (SkillType)i,
                        OldLevel = levels[i],
                        NewLevel = now[i]
                    });
                }
                levels = now;
            }
            else levels = null;
        }

        private static int StackOf(Item item)
        {
            stack ??= (Func<Item, int>)Delegate.CreateDelegate(typeof(Func<Item, int>),
                AccessTools.Property(Game.Assembly.GetType("StardewValley.Item", true), "Stack").GetGetMethod());
            return stack(item);
        }

        // most frames nothing changed, so find that out without building anything
        private static bool Same(Dictionary<object, int> before, object items)
        {
            var count = 0;
            foreach (var item in ((IEnumerable)items).Cast<Item>())
            {
                if (item == null) continue;
                if (!before.TryGetValue(item, out var size) || size != StackOf(item)) return false;
                count++;
            }
            return count == before.Count;
        }

        private static Dictionary<object, int> Stacks(object items)
        {
            var result = new Dictionary<object, int>(ReferenceEqualityComparer.Instance);
            foreach (object item in (IEnumerable)items)
            {
                if (item != null) result[item] = StackOf((Item)item);
            }
            return result;
        }

        private static bool Compare(Dictionary<object, int> before, Dictionary<object, int> now,
            out Item[] added, out Item[] removed, out ItemStackSizeChange[] changed)
        {
            added = now.Keys.Where(item => !before.ContainsKey(item)).Cast<Item>().ToArray();
            removed = before.Keys.Where(item => !now.ContainsKey(item)).Cast<Item>().ToArray();
            changed = now.Where(pair => before.TryGetValue(pair.Key, out var size) && size != pair.Value)
                .Select(pair => new ItemStackSizeChange((Item)pair.Key, before[pair.Key], pair.Value))
                .ToArray();
            return added.Length > 0 || removed.Length > 0 || changed.Length > 0;
        }

        private static List<object> FindLocations()
        {
            var found = new List<object>();
            var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);

            void Add(object place)
            {
                if (place == null || !seen.Add(place)) return;
                found.Add(place);
                foreach (object building in (IEnumerable)Game.Member(place, "buildings"))
                {
                    Add(AccessTools.Method(building.GetType(), "GetIndoors", Type.EmptyTypes)?.Invoke(building, null));
                }
            }

            foreach (object place in (IEnumerable)Game.Read("locations")) Add(place);
            AddStatic("StardewValley.Locations.MineShaft", "activeMines", Add);
            AddStatic("StardewValley.Locations.VolcanoDungeon", "activeLevels", Add);
            return found;
        }

        private static void AddStatic(string typeName, string member, Action<object> add)
        {
            var type = Game.Assembly.GetType(typeName);
            if (type == null) return;
            var value = AccessTools.Field(type, member)?.GetValue(null) ?? AccessTools.Property(type, member)?.GetValue(null);
            if (value is IEnumerable places)
            {
                foreach (var place in places) add(place);
            }
        }

        private static void UpdateWorld(object here)
        {
            if (!Events.WantsWorld)
            {
                states.Clear();
                locations = null;
                return;
            }

            if (locations == null)
            {
                locations = FindLocations();
                foreach (var place in locations) Scan(place, here);
                age = 0;
                return;
            }

            if (++age >= 15)
            {
                age = 0;
                var now = FindLocations();
                var old = new HashSet<object>(locations, ReferenceEqualityComparer.Instance);
                var current = new HashSet<object>(now, ReferenceEqualityComparer.Instance);
                var added = now.Where(place => !old.Contains(place)).ToArray();
                var removed = locations.Where(place => !current.Contains(place)).ToArray();
                locations = now;
                foreach (var place in removed) states.Remove(place);
                foreach (var place in added) Scan(place, here);
                if (added.Length > 0 || removed.Length > 0)
                {
                    Events.OnLocationListChanged(new LocationListChangedEventArgs
                    {
                        Added = added.Cast<GameLocation>().ToArray(),
                        Removed = removed.Cast<GameLocation>().ToArray()
                    });
                }
            }

            if (here != null) Scan(here, here);
            var share = locations.Count / 30 + 1;
            for (var i = 0; i < share && locations.Count > 0; i++)
            {
                next = (next + 1) % locations.Count;
                if (!ReferenceEquals(locations[next], here)) Scan(locations[next], here);
            }
        }

        private static IEnumerable Entries(object place, string name)
        {
            return (IEnumerable)Game.Member(place, name);
        }

        private static IEnumerable Pairs(object place, string name)
        {
            return (IEnumerable)Game.Member(Game.Member(place, name), "Pairs");
        }

        private static void Watch<T>(State state, string name, bool wanted, Func<IEnumerable> read, Func<T, object> key, Action<T[], T[]> raise)
        {
            if (!wanted)
            {
                state.Lists.Remove(name);
                return;
            }
            var entries = read().Cast<T>();
            var known = state.Lists.TryGetValue(name, out var stored);
            if (known && Unchanged((Dictionary<object, T>)stored, entries, key)) return;
            var now = new Dictionary<object, T>(ReferenceEqualityComparer.Instance);
            foreach (var entry in entries) now[key(entry)] = entry;
            if (known)
            {
                var before = (Dictionary<object, T>)stored;
                var added = now.Where(pair => !before.ContainsKey(pair.Key)).Select(pair => pair.Value).ToArray();
                var removed = before.Where(pair => !now.ContainsKey(pair.Key)).Select(pair => pair.Value).ToArray();
                if (added.Length > 0 || removed.Length > 0) raise(added, removed);
            }
            state.Lists[name] = now;
        }

        private static bool Unchanged<T>(Dictionary<object, T> before, IEnumerable<T> entries, Func<T, object> key)
        {
            var count = 0;
            foreach (var entry in entries)
            {
                if (!before.ContainsKey(key(entry))) return false;
                count++;
            }
            return count == before.Count;
        }

        private static void Scan(object place, object here)
        {
            if (!states.TryGetValue(place, out var state)) states[place] = state = new State();
            var spot = (GameLocation)place;
            var isHere = ReferenceEquals(place, here);

            Watch<Building>(state, "buildings", Events.WantsBuildings, () => Entries(place, "buildings"), item => item,
                (added, removed) => Events.OnBuildingListChanged(new BuildingListChangedEventArgs
                { Location = spot, IsCurrentLocation = isHere, Added = added, Removed = removed }));

            Watch<Debris>(state, "debris", Events.WantsDebris, () => Entries(place, "debris"), item => item,
                (added, removed) => Events.OnDebrisListChanged(new DebrisListChangedEventArgs
                { Location = spot, IsCurrentLocation = isHere, Added = added, Removed = removed }));

            Watch<Furniture>(state, "furniture", Events.WantsFurniture, () => Entries(place, "furniture"), item => item,
                (added, removed) => Events.OnFurnitureListChanged(new FurnitureListChangedEventArgs
                { Location = spot, IsCurrentLocation = isHere, Added = added, Removed = removed }));

            Watch<LargeTerrainFeature>(state, "largeTerrainFeatures", Events.WantsLargeFeatures, () => Entries(place, "largeTerrainFeatures"), item => item,
                (added, removed) => Events.OnLargeTerrainFeatureListChanged(new LargeTerrainFeatureListChangedEventArgs
                { Location = spot, IsCurrentLocation = isHere, Added = added, Removed = removed }));

            Watch<NPC>(state, "characters", Events.WantsNpcs, () => Entries(place, "characters"), item => item,
                (added, removed) => Events.OnNpcListChanged(new NpcListChangedEventArgs
                { Location = spot, IsCurrentLocation = isHere, Added = added, Removed = removed }));

            Watch<KeyValuePair<Vector2, SObject>>(state, "objects", Events.WantsObjects, () => Pairs(place, "objects"), pair => pair.Value,
                (added, removed) => Events.OnObjectListChanged(new ObjectListChangedEventArgs
                { Location = spot, IsCurrentLocation = isHere, Added = added, Removed = removed }));

            Watch<KeyValuePair<Vector2, TerrainFeature>>(state, "terrainFeatures", Events.WantsFeatures, () => Pairs(place, "terrainFeatures"), pair => pair.Value,
                (added, removed) => Events.OnTerrainFeatureListChanged(new TerrainFeatureListChangedEventArgs
                { Location = spot, IsCurrentLocation = isHere, Added = added, Removed = removed }));

            if (Events.WantsChests) ScanChests(state, place, spot);
            else state.Chests.Clear();
        }

        private static void ScanChests(State state, object place, GameLocation spot)
        {
            var type = Game.Assembly.GetType("StardewValley.Objects.Chest", true);
            foreach (var pair in Pairs(place, "objects").Cast<KeyValuePair<Vector2, SObject>>())
            {
                object chest = pair.Value;
                if (!type.IsInstanceOfType(chest)) continue;
                var items = Game.Member(chest, "Items");
                if (state.Chests.TryGetValue(chest, out var last) && Same(last, items)) continue;
                var now = Stacks(items);
                if (state.Chests.TryGetValue(chest, out var before) && Compare(before, now, out var added, out var removed, out var changed))
                {
                    Events.OnChestInventoryChanged(new ChestInventoryChangedEventArgs
                    {
                        Chest = (Chest)chest,
                        Location = spot,
                        Added = added,
                        Removed = removed,
                        QuantityChanged = changed
                    });
                }
                state.Chests[chest] = now;
            }
        }
    }
}
