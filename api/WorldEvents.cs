using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI.Enums;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;

namespace StardewModdingAPI.Enums
{
    public enum SkillType { Farming, Fishing, Foraging, Mining, Combat, Luck }
}

namespace StardewModdingAPI.Events
{
    public class WarpedEventArgs : EventArgs
    {
        public Farmer Player { get; internal set; }
        public GameLocation OldLocation { get; internal set; }
        public GameLocation NewLocation { get; internal set; }
        public bool IsLocalPlayer => true;
    }

    public class ItemStackSizeChange
    {
        public Item Item { get; }
        public int OldSize { get; }
        public int NewSize { get; }

        public ItemStackSizeChange(Item item, int oldSize, int newSize)
        {
            Item = item;
            OldSize = oldSize;
            NewSize = newSize;
        }
    }

    public class InventoryChangedEventArgs : EventArgs
    {
        public Farmer Player { get; internal set; }
        public IEnumerable<Item> Added { get; internal set; }
        public IEnumerable<Item> Removed { get; internal set; }
        public IEnumerable<ItemStackSizeChange> QuantityChanged { get; internal set; }
        public bool IsLocalPlayer => true;
    }

    public class LevelChangedEventArgs : EventArgs
    {
        public Farmer Player { get; internal set; }
        public SkillType Skill { get; internal set; }
        public int OldLevel { get; internal set; }
        public int NewLevel { get; internal set; }
        public bool IsLocalPlayer => true;
    }

    public class LocationListChangedEventArgs : EventArgs
    {
        public IEnumerable<GameLocation> Added { get; internal set; }
        public IEnumerable<GameLocation> Removed { get; internal set; }
    }

    public class ChestInventoryChangedEventArgs : EventArgs
    {
        public Chest Chest { get; internal set; }
        public GameLocation Location { get; internal set; }
        public IEnumerable<Item> Added { get; internal set; }
        public IEnumerable<Item> Removed { get; internal set; }
        public IEnumerable<ItemStackSizeChange> QuantityChanged { get; internal set; }
    }

    public class BuildingListChangedEventArgs : EventArgs
    {
        public GameLocation Location { get; internal set; }
        public IEnumerable<Building> Added { get; internal set; }
        public IEnumerable<Building> Removed { get; internal set; }
        public bool IsCurrentLocation { get; internal set; }
    }

    public class DebrisListChangedEventArgs : EventArgs
    {
        public GameLocation Location { get; internal set; }
        public IEnumerable<Debris> Added { get; internal set; }
        public IEnumerable<Debris> Removed { get; internal set; }
        public bool IsCurrentLocation { get; internal set; }
    }

    public class FurnitureListChangedEventArgs : EventArgs
    {
        public GameLocation Location { get; internal set; }
        public IEnumerable<Furniture> Added { get; internal set; }
        public IEnumerable<Furniture> Removed { get; internal set; }
        public bool IsCurrentLocation { get; internal set; }
    }

    public class LargeTerrainFeatureListChangedEventArgs : EventArgs
    {
        public GameLocation Location { get; internal set; }
        public IEnumerable<LargeTerrainFeature> Added { get; internal set; }
        public IEnumerable<LargeTerrainFeature> Removed { get; internal set; }
        public bool IsCurrentLocation { get; internal set; }
    }

    public class NpcListChangedEventArgs : EventArgs
    {
        public GameLocation Location { get; internal set; }
        public IEnumerable<NPC> Added { get; internal set; }
        public IEnumerable<NPC> Removed { get; internal set; }
        public bool IsCurrentLocation { get; internal set; }
    }

    public class ObjectListChangedEventArgs : EventArgs
    {
        public GameLocation Location { get; internal set; }
        public IEnumerable<KeyValuePair<Vector2, SObject>> Added { get; internal set; }
        public IEnumerable<KeyValuePair<Vector2, SObject>> Removed { get; internal set; }
        public bool IsCurrentLocation { get; internal set; }
    }

    public class TerrainFeatureListChangedEventArgs : EventArgs
    {
        public GameLocation Location { get; internal set; }
        public IEnumerable<KeyValuePair<Vector2, TerrainFeature>> Added { get; internal set; }
        public IEnumerable<KeyValuePair<Vector2, TerrainFeature>> Removed { get; internal set; }
        public bool IsCurrentLocation { get; internal set; }
    }

    public interface IPlayerEvents
    {
        event EventHandler<InventoryChangedEventArgs> InventoryChanged;
        event EventHandler<LevelChangedEventArgs> LevelChanged;
        event EventHandler<WarpedEventArgs> Warped;
    }

    public interface IWorldEvents
    {
        event EventHandler<LocationListChangedEventArgs> LocationListChanged;
        event EventHandler<BuildingListChangedEventArgs> BuildingListChanged;
        event EventHandler<ChestInventoryChangedEventArgs> ChestInventoryChanged;
        event EventHandler<DebrisListChangedEventArgs> DebrisListChanged;
        event EventHandler<FurnitureListChangedEventArgs> FurnitureListChanged;
        event EventHandler<LargeTerrainFeatureListChangedEventArgs> LargeTerrainFeatureListChanged;
        event EventHandler<NpcListChangedEventArgs> NpcListChanged;
        event EventHandler<ObjectListChangedEventArgs> ObjectListChanged;
        event EventHandler<TerrainFeatureListChangedEventArgs> TerrainFeatureListChanged;
    }

    internal partial class ModEvents : IPlayerEvents, IWorldEvents
    {
        public IPlayerEvents Player => this;
        public IWorldEvents World => this;

        public event EventHandler<InventoryChangedEventArgs> InventoryChanged;
        public event EventHandler<LevelChangedEventArgs> LevelChanged;
        public event EventHandler<WarpedEventArgs> Warped;
        public event EventHandler<LocationListChangedEventArgs> LocationListChanged;
        public event EventHandler<BuildingListChangedEventArgs> BuildingListChanged;
        public event EventHandler<ChestInventoryChangedEventArgs> ChestInventoryChanged;
        public event EventHandler<DebrisListChangedEventArgs> DebrisListChanged;
        public event EventHandler<FurnitureListChangedEventArgs> FurnitureListChanged;
        public event EventHandler<LargeTerrainFeatureListChangedEventArgs> LargeTerrainFeatureListChanged;
        public event EventHandler<NpcListChangedEventArgs> NpcListChanged;
        public event EventHandler<ObjectListChangedEventArgs> ObjectListChanged;
        public event EventHandler<TerrainFeatureListChangedEventArgs> TerrainFeatureListChanged;

        internal bool WantsInventory => InventoryChanged != null;
        internal bool WantsLevels => LevelChanged != null;
        internal bool WantsBuildings => BuildingListChanged != null;
        internal bool WantsChests => ChestInventoryChanged != null;
        internal bool WantsDebris => DebrisListChanged != null;
        internal bool WantsFurniture => FurnitureListChanged != null;
        internal bool WantsLargeFeatures => LargeTerrainFeatureListChanged != null;
        internal bool WantsNpcs => NpcListChanged != null;
        internal bool WantsObjects => ObjectListChanged != null;
        internal bool WantsFeatures => TerrainFeatureListChanged != null;

        internal bool WantsWorld => LocationListChanged != null || WantsBuildings || WantsChests || WantsDebris
            || WantsFurniture || WantsLargeFeatures || WantsNpcs || WantsObjects || WantsFeatures;

        internal void OnInventoryChanged(InventoryChangedEventArgs args) => Raise(InventoryChanged, args);
        internal void OnLevelChanged(LevelChangedEventArgs args) => Raise(LevelChanged, args);
        internal void OnWarped(WarpedEventArgs args) => Raise(Warped, args);
        internal void OnLocationListChanged(LocationListChangedEventArgs args) => Raise(LocationListChanged, args);
        internal void OnBuildingListChanged(BuildingListChangedEventArgs args) => Raise(BuildingListChanged, args);
        internal void OnChestInventoryChanged(ChestInventoryChangedEventArgs args) => Raise(ChestInventoryChanged, args);
        internal void OnDebrisListChanged(DebrisListChangedEventArgs args) => Raise(DebrisListChanged, args);
        internal void OnFurnitureListChanged(FurnitureListChangedEventArgs args) => Raise(FurnitureListChanged, args);
        internal void OnLargeTerrainFeatureListChanged(LargeTerrainFeatureListChangedEventArgs args) => Raise(LargeTerrainFeatureListChanged, args);
        internal void OnNpcListChanged(NpcListChangedEventArgs args) => Raise(NpcListChanged, args);
        internal void OnObjectListChanged(ObjectListChangedEventArgs args) => Raise(ObjectListChanged, args);
        internal void OnTerrainFeatureListChanged(TerrainFeatureListChangedEventArgs args) => Raise(TerrainFeatureListChanged, args);
    }
}
