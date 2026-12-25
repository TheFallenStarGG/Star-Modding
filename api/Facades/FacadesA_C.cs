using System.Linq;

namespace StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6
{
    public abstract class AbigailGameFacade : global::StardewValley.Minigames.AbigailGame, IRewriteFacade
    {
        private AbigailGameFacade() { }

        public static global::StardewValley.Minigames.AbigailGame Constructor(bool a0)
        {
            return Reach.New<global::StardewValley.Minigames.AbigailGame>(a0);
        }
    }

    public abstract class AnimalHouseFacade : global::StardewValley.AnimalHouse, IRewriteFacade
    {
        private AnimalHouseFacade() { }

        public global::StardewValley.Buildings.Building getBuilding()
        {
            return Reach.Call<global::StardewValley.Buildings.Building>(this, "GetContainingBuilding");
        }
    }

    public class ArgUtilityFacade : IRewriteFacade
    {
        private ArgUtilityFacade() { }

        public static bool TryGet(string[] a0, int a1, ref string a2, ref string a3, bool a4)
        {
            object[] args = { a0, a1, null, null, a4 }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGet", args); a2 = Reach.To<string>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetBool(string[] a0, int a1, ref bool a2, ref string a3)
        {
            object[] args = { a0, a1, null, null }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetBool", args); a2 = Reach.To<bool>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetDirection(string[] a0, int a1, ref int a2, ref string a3)
        {
            object[] args = { a0, a1, null, null }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetDirection", args); a2 = Reach.To<int>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetEnum<T0>(string[] a0, int a1, ref T0 a2, ref string a3)
        {
            object[] args = { a0, a1, null, null }; var found = Reach.Generic<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetEnum", new[] { typeof(T0) }, args); a2 = Reach.To<T0>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetFloat(string[] a0, int a1, ref float a2, ref string a3)
        {
            object[] args = { a0, a1, null, null }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetFloat", args); a2 = Reach.To<float>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetInt(string[] a0, int a1, ref int a2, ref string a3)
        {
            object[] args = { a0, a1, null, null }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetInt", args); a2 = Reach.To<int>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetOptional(string[] a0, int a1, ref string a2, ref string a3, string a4, bool a5)
        {
            object[] args = { a0, a1, null, null, a4, a5 }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetOptional", args); a2 = Reach.To<string>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetOptionalBool(string[] a0, int a1, ref bool a2, ref string a3, bool a4)
        {
            object[] args = { a0, a1, null, null, a4 }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetOptionalBool", args); a2 = Reach.To<bool>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetOptionalDirection(string[] a0, int a1, ref int a2, ref string a3, int a4)
        {
            object[] args = { a0, a1, null, null, a4 }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetOptionalDirection", args); a2 = Reach.To<int>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetOptionalEnum<T0>(string[] a0, int a1, ref T0 a2, ref string a3, T0 a4)
        {
            object[] args = { a0, a1, null, null, a4 }; var found = Reach.Generic<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetOptionalEnum", new[] { typeof(T0) }, args); a2 = Reach.To<T0>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetOptionalFloat(string[] a0, int a1, ref float a2, ref string a3, float a4)
        {
            object[] args = { a0, a1, null, null, a4 }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetOptionalFloat", args); a2 = Reach.To<float>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetOptionalInt(string[] a0, int a1, ref int a2, ref string a3, int a4)
        {
            object[] args = { a0, a1, null, null, a4 }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetOptionalInt", args); a2 = Reach.To<int>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetPoint(string[] a0, int a1, ref global::Microsoft.Xna.Framework.Point a2, ref string a3)
        {
            object[] args = { a0, a1, null, null }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetPoint", args); a2 = Reach.To<global::Microsoft.Xna.Framework.Point>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetRectangle(string[] a0, int a1, ref global::Microsoft.Xna.Framework.Rectangle a2, ref string a3)
        {
            object[] args = { a0, a1, null, null }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetRectangle", args); a2 = Reach.To<global::Microsoft.Xna.Framework.Rectangle>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetRemainder(string[] a0, int a1, ref string a2, ref string a3, char a4)
        {
            object[] args = { a0, a1, null, null, a4 }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetRemainder", args); a2 = Reach.To<string>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }

        public static bool TryGetVector2(string[] a0, int a1, ref global::Microsoft.Xna.Framework.Vector2 a2, ref string a3, bool a4)
        {
            object[] args = { a0, a1, null, null, a4 }; var found = Reach.Call<bool>(Reach.Find("StardewValley.ArgUtility"), "TryGetVector2", args); a2 = Reach.To<global::Microsoft.Xna.Framework.Vector2>(args[2]); a3 = Reach.To<string>(args[3]); return found;
        }
    }

    public abstract class BasicProjectileFacade : global::StardewValley.Projectiles.BasicProjectile, IRewriteFacade
    {
        private BasicProjectileFacade() { }

        public static global::StardewValley.Projectiles.BasicProjectile Constructor(int a0, int a1, int a2, int a3, float a4, float a5, float a6, global::Microsoft.Xna.Framework.Vector2 a7)
        {
            return Reach.New<global::StardewValley.Projectiles.BasicProjectile>(a0, a1, a2, a3, a4, a5, a6, a7);
        }

        public static global::StardewValley.Projectiles.BasicProjectile Constructor(int a0, int a1, int a2, int a3, float a4, float a5, float a6, global::Microsoft.Xna.Framework.Vector2 a7, string a8, string a9, bool a10, bool a11, global::StardewValley.GameLocation a12, global::StardewValley.Character a13, bool a14, global::StardewValley.Projectiles.BasicProjectile.onCollisionBehavior a15)
        {
            return Reach.New<global::StardewValley.Projectiles.BasicProjectile>(a0, a1, a2, a3, a4, a5, a6, a7, a8, null, a9, a10, a11, a12, a13, a15, null);
        }
    }

    public abstract class BedFurnitureFacade : global::StardewValley.Objects.BedFurniture, IRewriteFacade
    {
        private BedFurnitureFacade() { }

        public bool CanModifyBed(global::StardewValley.GameLocation a0, global::StardewValley.Farmer a1)
        {
            return Reach.Call<bool>(this, "CanModifyBed", a0, a1);
        }

        public bool IsBeingSleptIn(global::StardewValley.GameLocation a0)
        {
            return Reach.Call<bool>(this, "IsBeingSleptIn", a0);
        }

        public static global::StardewValley.Objects.BedFurniture Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            return Reach.New<global::StardewValley.Objects.BedFurniture>(a0, a1);
        }

        public static global::StardewValley.Objects.BedFurniture Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1, int a2)
        {
            return Reach.New<global::StardewValley.Objects.BedFurniture>(a0, a1, a2);
        }
    }

    public abstract class BoatTunnelFacade : global::StardewValley.Locations.BoatTunnel, IRewriteFacade
    {
        private BoatTunnelFacade() { }

        public int GetTicketPrice()
        {
            return Reach.Call<int>(this, "GetTicketPrice");
        }
    }

    public abstract class BootsFacade : global::StardewValley.Objects.Boots, IRewriteFacade
    {
        private BootsFacade() { }

        public static global::StardewValley.Objects.Boots Constructor(int a0)
        {
            return Reach.New<global::StardewValley.Objects.Boots>(a0);
        }

        public virtual void onEquip()
        {
            Reach.Call(this, "onEquip", Reach.Path(Reach.Find("StardewValley.Game1"), "player"));
        }

        public virtual void onUnequip()
        {
            Reach.Call(this, "onUnequip", Reach.Path(Reach.Find("StardewValley.Game1"), "player"));
        }
    }

    public abstract class BreakableContainerFacade : global::StardewValley.Objects.BreakableContainer, IRewriteFacade
    {
        private BreakableContainerFacade() { }

        public void releaseContents(global::StardewValley.GameLocation a0, global::StardewValley.Farmer a1)
        {
            Reach.Call(this, "releaseContents", a0, a1);
        }

        public static global::StardewValley.Objects.BreakableContainer Constructor(global::Microsoft.Xna.Framework.Vector2 a0, bool a1)
        {
            return Reach.New<global::StardewValley.Objects.BreakableContainer>(a0, a1);
        }

        public static global::StardewValley.Objects.BreakableContainer Constructor(global::Microsoft.Xna.Framework.Vector2 a0, int a1, global::StardewValley.Locations.MineShaft a2)
        {
            return Reach.New<global::StardewValley.Objects.BreakableContainer>(a0, a1, a2);
        }
    }

    public abstract class BuffFacade : global::StardewValley.Buff, IRewriteFacade
    {
        private BuffFacade() { }

        public void addBuff()
        {
            Reach.Call(Reach.Path(Reach.Find("StardewValley.Game1"), "player"), "applyBuff", this);
        }

        public void removeBuff()
        {
            Reach.Call(Reach.Path(Reach.Find("StardewValley.Game1"), "player.buffs"), "Remove", Reach.Path(this, "id"));
        }

        public static global::StardewValley.Buff Constructor(int a0)
        {
            return Reach.New<global::StardewValley.Buff>(a0.ToString());
        }

        public static global::StardewValley.Buff Constructor(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, int a8, int a9, int a10, int a11, int a12, string a13, string a14)
        {
            var effects = Reach.Make("StardewValley.Buffs.BuffEffects"); var names = new[] { "FarmingLevel", "FishingLevel", "MiningLevel", null, "LuckLevel", "ForagingLevel", null, "MaxStamina", "MagneticRadius", "Speed", "Defense", "Attack" }; var values = new[] { a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11 }; for (var i = 0; i < names.Length; i++) if (names[i] != null) Reach.Set(effects, names[i] + ".Value", (float)values[i]); return Reach.New<global::StardewValley.Buff>(a13, a13, a14, a12 / 10 * 7000, null, -1, effects, null, null, null);
        }

        public static global::StardewValley.Buff Constructor(string a0, int a1, string a2, int a3)
        {
            return Reach.New<global::StardewValley.Buff>(a3.ToString(), a2, a2, a1, null, -1, null, null, null, a0);
        }
    }

    public abstract class BuffsDisplayFacade : global::StardewValley.Menus.BuffsDisplay, IRewriteFacade
    {
        private BuffsDisplayFacade() { }

        public bool hasBuff(int a0)
        {
            return Reach.Call<bool>(Reach.Path(Reach.Find("StardewValley.Game1"), "player"), "hasBuff", a0.ToString());
        }
    }

    public abstract class BuildableGameLocationFacade : global::StardewValley.GameLocation, IRewriteFacade
    {
        private BuildableGameLocationFacade() { }

        public global::StardewValley.Buildings.Building getBuildingAt(global::Microsoft.Xna.Framework.Vector2 a0)
        {
            return Reach.Call<global::StardewValley.Buildings.Building>(this, "getBuildingAt", a0);
        }

        public global::StardewValley.Buildings.Building getBuildingByName(string a0)
        {
            return Reach.Get<global::System.Collections.IEnumerable>(this, "buildings").Cast<global::StardewValley.Buildings.Building>().FirstOrDefault(b => Reach.Get<string>(b, "indoors.Value.NameOrUniqueName") == a0);
        }

        public global::StardewValley.Buildings.Building getBuildingUnderConstruction()
        {
            return Reach.Get<global::System.Collections.IEnumerable>(this, "buildings").Cast<global::StardewValley.Buildings.Building>().FirstOrDefault(b => Reach.Get<int>(b, "daysOfConstructionLeft.Value") > 0 || Reach.Get<int>(b, "daysUntilUpgrade.Value") > 0);
        }

        public bool buildStructure(global::StardewValley.Buildings.Building a0, global::Microsoft.Xna.Framework.Vector2 a1, global::StardewValley.Farmer a2, bool a3)
        {
            return Reach.Call<bool>(this, "buildStructure", a0, a1, a2, a3);
        }

        public bool destroyStructure(global::Microsoft.Xna.Framework.Vector2 a0)
        {
            var building = Reach.Call<global::StardewValley.Buildings.Building>(this, "getBuildingAt", a0); return building != null && Reach.Call<bool>(this, "destroyStructure", building);
        }

        public bool destroyStructure(global::StardewValley.Buildings.Building a0)
        {
            return Reach.Call<bool>(this, "destroyStructure", a0);
        }

        public bool isBuildable(global::Microsoft.Xna.Framework.Vector2 a0)
        {
            return Reach.Call<bool>(this, "isBuildable", a0);
        }

        public bool isBuildingConstructed(string a0)
        {
            return getNumberBuildingsConstructed(a0) > 0;
        }

        public bool isPath(global::Microsoft.Xna.Framework.Vector2 a0)
        {
            return Reach.Call<bool>(this, "isPath", a0);
        }

        public bool isThereABuildingUnderConstruction()
        {
            return getBuildingUnderConstruction() != null;
        }

        public int getNumberBuildingsConstructed(string a0)
        {
            return Reach.Call<int>(this, "getNumberBuildingsConstructed", a0, false);
        }
    }

    public abstract class BuildingFacade : global::StardewValley.Buildings.Building, IRewriteFacade
    {
        private BuildingFacade() { }

        public string getNameOfNextUpgrade()
        {
            var type = Reach.Get<string>(this, "buildingType.Value"); var data = Reach.Get<global::System.Collections.IDictionary>(Reach.Find("StardewValley.Game1"), "buildingData"); foreach (global::System.Collections.DictionaryEntry entry in data) if (Reach.Get<string>(entry.Value, "BuildingToUpgrade") == type) return (string)entry.Key; return "well";
        }

        public global::Netcode.NetRef<global::StardewValley.Objects.Chest> input
        {
            get { return new global::Netcode.NetRef<global::StardewValley.Objects.Chest>(Reach.Call<global::StardewValley.Objects.Chest>(this, "GetBuildingChest", "Input")); }
        }

        public global::Netcode.NetRef<global::StardewValley.Objects.Chest> output
        {
            get { return new global::Netcode.NetRef<global::StardewValley.Objects.Chest>(Reach.Call<global::StardewValley.Objects.Chest>(this, "GetBuildingChest", "Output")); }
        }

        public string nameOfIndoors
        {
            get { return Reach.Get<string>(this, "indoors.Value.NameOrUniqueName"); }
        }

        public string nameOfIndoorsWithoutUnique
        {
            get { return Reach.Get<string>(this, "indoors.Value.Name"); }
        }
    }

    public abstract class BushFacade : global::StardewValley.TerrainFeatures.Bush, IRewriteFacade
    {
        private BushFacade() { }

        public bool inBloom(string a0, int a1)
        {
            return Reach.Call<bool>(this, "inBloom");
        }

        public bool isDestroyable(global::StardewValley.GameLocation a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            return Reach.Call<bool>(this, "isDestroyable", a0, a1);
        }

        public void draw(global::Microsoft.Xna.Framework.Graphics.SpriteBatch a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            Reach.Call(this, "draw", a0, a1);
        }

        public void draw(global::Microsoft.Xna.Framework.Graphics.SpriteBatch a0, global::Microsoft.Xna.Framework.Vector2 a1, float a2)
        {
            Reach.Call(this, "draw", a0, a1, a2);
        }
    }

    public abstract class ButterflyFacade : global::StardewValley.BellsAndWhistles.Butterfly, IRewriteFacade
    {
        private ButterflyFacade() { }

        public static global::StardewValley.BellsAndWhistles.Butterfly Constructor(global::Microsoft.Xna.Framework.Vector2 a0, bool a1)
        {
            return Reach.New<global::StardewValley.BellsAndWhistles.Butterfly>(a0, a1);
        }
    }

    public abstract class CarpenterMenuFacade : global::StardewValley.Menus.CarpenterMenu, IRewriteFacade
    {
        private CarpenterMenuFacade() { }

        public void setNewActiveBlueprint()
        {
            Reach.Call(this, "SetNewActiveBlueprint", 0);
        }

        public static global::StardewValley.Menus.CarpenterMenu Constructor(bool a0)
        {
            return Reach.New<global::StardewValley.Menus.CarpenterMenu>(a0 ? "Wizard" : "Robin", null);
        }
    }

    public abstract class CaskFacade : global::StardewValley.Objects.Cask, IRewriteFacade
    {
        private CaskFacade() { }

        public bool IsValidCaskLocation(global::StardewValley.GameLocation a0)
        {
            return Reach.Call<bool>(this, "IsValidCaskLocation", a0);
        }
    }

    public abstract class CharacterFacade : global::StardewValley.Character, IRewriteFacade
    {
        private CharacterFacade() { }

        public global::Microsoft.Xna.Framework.Point getStandingXY()
        {
            return Reach.Get<global::Microsoft.Xna.Framework.Point>(this, "StandingPixel");
        }

        public global::Microsoft.Xna.Framework.Point getTileLocationPoint()
        {
            return Reach.Get<global::Microsoft.Xna.Framework.Point>(this, "TilePoint");
        }

        public global::Microsoft.Xna.Framework.Vector2 getTileLocation()
        {
            return Reach.Get<global::Microsoft.Xna.Framework.Vector2>(this, "Tile");
        }

        public int getStandingX()
        {
            return getStandingXY().X;
        }

        public int getStandingY()
        {
            return getStandingXY().Y;
        }

        public int getTileX()
        {
            return getTileLocationPoint().X;
        }

        public int getTileY()
        {
            return getTileLocationPoint().Y;
        }

        public int addedSpeed
        {
            get { return Reach.Get<int>(this, "addedSpeed"); }
            set { Reach.Set(this, "addedSpeed", value); }
        }
    }

    public abstract class ChestFacade : global::StardewValley.Objects.Chest, IRewriteFacade
    {
        private ChestFacade() { }

        public void destroyAndDropContents(global::Microsoft.Xna.Framework.Vector2 a0, global::StardewValley.GameLocation a1)
        {
            Reach.Call(this, "destroyAndDropContents", a0, a1);
        }

        public void dumpContents(global::StardewValley.GameLocation a0)
        {
            Reach.Call(this, "dumpContents", a0);
        }

        public void updateWhenCurrentLocation(global::Microsoft.Xna.Framework.GameTime a0, global::StardewValley.GameLocation a1)
        {
            Reach.Call(this, "updateWhenCurrentLocation", a0, a1);
        }

        public static global::StardewValley.Objects.Chest Constructor(global::Microsoft.Xna.Framework.Vector2 a0)
        {
            return Reach.New<global::StardewValley.Objects.Chest>(false, a0, "130");
        }

        public static global::StardewValley.Objects.Chest Constructor(bool a0, global::Microsoft.Xna.Framework.Vector2 a1, int a2)
        {
            return Reach.New<global::StardewValley.Objects.Chest>(a0, a1, a2);
        }

        public static global::StardewValley.Objects.Chest Constructor(bool a0, int a1)
        {
            return Reach.New<global::StardewValley.Objects.Chest>(a0, a1);
        }

        public static global::StardewValley.Objects.Chest Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1, int a2, int a3)
        {
            return Reach.New<global::StardewValley.Objects.Chest>(a0.ToString(), a1, a2, a3);
        }

        public static global::StardewValley.Objects.Chest Constructor(int a0, global::System.Collections.Generic.List<global::StardewValley.Item> a1, global::Microsoft.Xna.Framework.Vector2 a2, bool a3, int a4)
        {
            var chest = Reach.New<global::StardewValley.Objects.Chest>(true, a2, "130"); foreach (var item in a1) Reach.Call<object>(Reach.Path(chest, "Items"), "Add", item); Reach.Set(chest, "giftbox.Value", a3); Reach.Set(chest, "giftboxIndex.Value", a4); Reach.Set(chest, "bigCraftable.Value", false); return chest;
        }

        public global::Netcode.NetObjectList<global::StardewValley.Item> items
        {
            get { return Copy(Reach.Path(this, "Items")); }
        }

        private static global::Netcode.NetObjectList<global::StardewValley.Item> Copy(object source)
        {
            var list = new global::Netcode.NetObjectList<global::StardewValley.Item>();
            foreach (var item in (global::System.Collections.IEnumerable)source) Reach.Call(list, "Add", item);
            return list;
        }
    }

    public abstract class ClothingFacade : global::StardewValley.Objects.Clothing, IRewriteFacade
    {
        private ClothingFacade() { }

        public static global::StardewValley.Objects.Clothing Constructor(int a0)
        {
            return Reach.New<global::StardewValley.Objects.Clothing>(a0);
        }
    }

    public abstract class ColoredObjectFacade : global::StardewValley.Objects.ColoredObject, IRewriteFacade
    {
        private ColoredObjectFacade() { }

        public static global::StardewValley.Objects.ColoredObject Constructor(int a0, int a1, global::Microsoft.Xna.Framework.Color a2)
        {
            return Reach.New<global::StardewValley.Objects.ColoredObject>(a0, a1, a2);
        }
    }

    public abstract class CrabPotFacade : global::StardewValley.Objects.CrabPot, IRewriteFacade
    {
        private CrabPotFacade() { }

        public static global::StardewValley.Objects.CrabPot Constructor(global::Microsoft.Xna.Framework.Vector2 a0, int a1)
        {
            return Reach.New<global::StardewValley.Objects.CrabPot>(a0, a1);
        }
    }

    public abstract class CraftingRecipeFacade : global::StardewValley.CraftingRecipe, IRewriteFacade
    {
        private CraftingRecipeFacade() { }

        public int getSpriteIndexFromRawIndex(int a0)
        {
            return a0;
        }

        public string getNameFromIndex(int a0)
        {
            var data = Reach.Call<object>(Reach.Find("StardewValley.ItemRegistry"), "GetData", a0.ToString()); return data == null ? "Error Item" : Reach.Get<string>(data, "InternalName");
        }

        public static bool isThereSpecialIngredientRule(global::StardewValley.Object a0, int a1)
        {
            return false;
        }
    }

    public abstract class CropFacade : global::StardewValley.Crop, IRewriteFacade
    {
        private CropFacade() { }

        public void newDay(int a0, int a1, int a2, int a3, global::StardewValley.GameLocation a4)
        {
            Reach.Call(this, "newDay", a0);
        }

        public static global::StardewValley.Crop Constructor(bool a0, int a1, int a2, int a3)
        {
            return Reach.New<global::StardewValley.Crop>(a0, a1.ToString(), a2, a3, Reach.Path(Reach.Find("StardewValley.Game1"), "currentLocation"));
        }

        public static global::StardewValley.Crop Constructor(int a0, int a1, int a2)
        {
            return Reach.New<global::StardewValley.Crop>(a0.ToString(), a1, a2, Reach.Path(Reach.Find("StardewValley.Game1"), "currentLocation"));
        }
    }
}
