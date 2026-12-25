using System.Linq;

namespace StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6
{
    public abstract class DebuffingProjectileFacade : global::StardewValley.Projectiles.DebuffingProjectile, IRewriteFacade
    {
        private DebuffingProjectileFacade() { }

        public static global::StardewValley.Projectiles.DebuffingProjectile Constructor(int a0, int a1, int a2, int a3, float a4, float a5, float a6, global::Microsoft.Xna.Framework.Vector2 a7, global::StardewValley.GameLocation a8, global::StardewValley.Character a9)
        {
            return Reach.New<global::StardewValley.Projectiles.DebuffingProjectile>(a0, a1, a2, a3, a4, a5, a6, a7, a8, a9);
        }
    }

    public abstract class DelayedActionFacade : global::StardewValley.DelayedAction, IRewriteFacade
    {
        private DelayedActionFacade() { }

        public static void functionAfterDelay(global::System.Action a0, int a1)
        {
            Reach.Call(Reach.Find("StardewValley.DelayedAction"), "functionAfterDelay", a0, a1);
        }

        public static void playSoundAfterDelay(string a0, int a1, global::StardewValley.GameLocation a2, int a3)
        {
            Reach.Call(Reach.Find("StardewValley.DelayedAction"), "playSoundAfterDelay", a0, a1, a2, a3);
        }
    }

    public class DialogueBoxFacade : global::StardewValley.Menus.DialogueBox, IRewriteFacade
    {
        public DialogueBoxFacade() { }

        public static global::StardewValley.Menus.DialogueBox Constructor(string a0, global::System.Collections.Generic.List<global::StardewValley.Response> a1, int a2)
        {
            return Reach.New<global::StardewValley.Menus.DialogueBox>(a0, a1, a2);
        }
    }

    public abstract class DialogueFacade : global::StardewValley.Dialogue, IRewriteFacade
    {
        private DialogueFacade() { }

        public static global::StardewValley.Dialogue Constructor(string a0, global::StardewValley.NPC a1)
        {
            return Reach.New<global::StardewValley.Dialogue>(a0, a1);
        }
    }

    public class DiscreteColorPickerFacade : global::StardewValley.Menus.DiscreteColorPicker, IRewriteFacade
    {
        public global::Microsoft.Xna.Framework.Color getColorFromSelection(int a0)
        {
            return Reach.Call<global::Microsoft.Xna.Framework.Color>(this, "getColorFromSelection", a0);
        }

        public int getSelectionFromColor(global::Microsoft.Xna.Framework.Color a0)
        {
            return Reach.Call<int>(this, "getSelectionFromColor", a0);
        }

        public DiscreteColorPickerFacade() { }
    }

    public abstract class EventFacade : global::StardewValley.Event, IRewriteFacade
    {
        private EventFacade() { }

        public static global::StardewValley.Event Constructor(string a0, int a1, global::StardewValley.Farmer a2)
        {
            var made = Reach.New<global::StardewValley.Event>(a0, a2); if (a1 != -1) Reach.Set(made, "id", a1.ToString()); return made;
        }
    }

    public abstract class FarmAnimalFacade : global::StardewValley.FarmAnimal, IRewriteFacade
    {
        private FarmAnimalFacade() { }

        public bool isCoopDweller()
        {
            return Reach.Get<string>(this, "buildingTypeILiveIn.Value")?.Contains("Coop") == true;
        }

        public void warpHome(global::StardewValley.Farm a0, global::StardewValley.FarmAnimal a1)
        {
            Reach.Call(this, "warpHome");
        }
    }

    public abstract class FarmFacade : global::StardewValley.Farm, IRewriteFacade
    {
        private FarmFacade() { }

        public global::System.Drawing.Point GetPetStartLocation()
        {
            var spot = Reach.Call<object>(this, "GetStarterPetBowlLocation"); return new global::System.Drawing.Point(Reach.Get<int>(spot, "X"), Reach.Get<int>(spot, "Y"));
        }

        public void showShipment(global::StardewValley.Object a0, bool a1)
        {
            Reach.Call(this, "showShipment", a0, a1);
        }
    }

    public abstract class FarmerFacade : global::StardewValley.Farmer, IRewriteFacade
    {
        private FarmerFacade() { }

        public global::StardewValley.Item hasItemWithNameThatContains(string a0)
        {
            return (global::StardewValley.Item)((global::System.Collections.IEnumerable)Reach.Path(this, "Items")).Cast<object>().Where(entry => entry != null).FirstOrDefault(item => Reach.Get<string>(item, "Name").Contains(a0));
        }

        public bool areAllItemsNull()
        {
            return !((global::System.Collections.IEnumerable)Reach.Path(this, "Items")).Cast<object>().Where(entry => entry != null).Any();
        }

        public bool caughtFish(int a0, int a1, bool a2, int a3)
        {
            return Reach.Call<bool>(this, "caughtFish", a0, a1, a2, a3);
        }

        public bool couldInventoryAcceptThisObject(int a0, int a1, int a2)
        {
            return Reach.Call<bool>(this, "couldInventoryAcceptThisItem", a0.ToString(), a1, a2);
        }

        public bool hasBuff(int a0)
        {
            return Reach.Call<bool>(this, "hasBuff", a0.ToString());
        }

        public bool hasGiftTasteBeenRevealed(global::StardewValley.NPC a0, int a1)
        {
            return Reach.Call<bool>(this, "hasGiftTasteBeenRevealed", a0, a1);
        }

        public bool hasItemBeenGifted(global::StardewValley.NPC a0, int a1)
        {
            return Reach.Call<bool>(this, "hasItemBeenGifted", a0, a1);
        }

        public bool hasItemInInventory(int a0, int a1, int a2)
        {
            return Reach.Call<int>(Reach.Path(this, "Items"), "CountId", a0.ToString()) >= a1;
        }

        public bool hasItemInInventoryNamed(string a0)
        {
            return ((global::System.Collections.IEnumerable)Reach.Path(this, "Items")).Cast<object>().Where(entry => entry != null).Any(item => Reach.Get<string>(item, "Name") == a0);
        }

        public bool hasQuest(int a0)
        {
            return Reach.Call<bool>(this, "hasQuest", a0.ToString());
        }

        public bool isMarried()
        {
            return Reach.Call<bool>(this, "isMarriedOrRoommates");
        }

        public bool isWearingRing(int a0)
        {
            return Reach.Call<bool>(this, "isWearingRing", a0);
        }

        public bool removeItemsFromInventory(int a0, int a1)
        {
            if (Reach.Call<int>(Reach.Path(this, "Items"), "CountId", a0.ToString()) < a1) return false; Reach.Call<object>(Reach.Path(this, "Items"), "ReduceId", a0.ToString(), a1); return true;
        }

        public int GetEffectsOfRingMultiplier(int a0)
        {
            return Reach.Call<int>(this, "GetEffectsOfRingMultiplier", a0.ToString());
        }

        public int getItemCount(int a0, int a1)
        {
            return Reach.Call<int>(Reach.Path(this, "Items"), "CountId", a0.ToString());
        }

        public void addQuest(int a0)
        {
            Reach.Call(this, "addQuest", a0);
        }

        public void changePantStyle(int a0, bool a1)
        {
            Reach.Call(this, "changePantStyle", a0.ToString());
        }

        public void changePants(global::Microsoft.Xna.Framework.Color a0)
        {
            Reach.Call(this, "changePantsColor", a0);
        }

        public void changeShirt(int a0, bool a1)
        {
            Reach.Call(this, "changeShirt", a0.ToString());
        }

        public void changeShoeColor(int a0)
        {
            Reach.Call(this, "changeShoeColor", a0);
        }

        public void completeQuest(int a0)
        {
            Reach.Call(this, "completeQuest", a0);
        }

        public void cookedRecipe(int a0)
        {
            Reach.Call(this, "cookedRecipe", a0);
        }

        public void foundArtifact(int a0, int a1)
        {
            Reach.Call(this, "foundArtifact", a0, a1);
        }

        public void foundMineral(int a0)
        {
            Reach.Call(this, "foundMineral", a0);
        }

        public void removeFirstOfThisItemFromInventory(int a0)
        {
            Reach.Call<object>(Reach.Path(this, "Items"), "ReduceId", a0.ToString(), 1);
        }

        public void removeQuest(int a0)
        {
            Reach.Call(this, "removeQuest", a0);
        }

        public void revealGiftTaste(global::StardewValley.NPC a0, global::StardewValley.Object a1)
        {
            Reach.Call(this, "revealGiftTaste", Reach.Get<string>(a0, "Name"), Reach.Get<object>(a1, "ItemId"));
        }

        public void revealGiftTaste(global::StardewValley.NPC a0, int a1)
        {
            Reach.Call(this, "revealGiftTaste", Reach.Get<string>(a0, "Name"), a1.ToString());
        }

        public static void showReceiveNewItemMessage(global::StardewValley.Farmer a0, global::StardewValley.Item a1)
        {
            Reach.Call(a0, "showReceiveNewItemMessage", a1, 1);
        }

        public global::Netcode.NetObjectList<global::StardewValley.Item> items
        {
            get { return Copy(Reach.Path(this, "Items")); }
        }

        public global::System.Collections.Generic.IList<global::StardewValley.Item> Items
        {
            get { return Reach.Get<global::System.Collections.Generic.IList<global::StardewValley.Item>>(this, "Items"); }
            set { Reach.Set(this, "Items", value); }
        }

        public int attack
        {
            get { return Reach.Get<int>(this, "buffs.Attack"); }
        }

        public int immunity
        {
            get { return Reach.Get<int>(this, "buffs.Immunity"); }
        }

        public int resilience
        {
            get { return Reach.Get<int>(this, "buffs.Defense"); }
        }

        public int toolHold
        {
            get { return Reach.Get<int>(this, "toolHold.Value"); }
            set { Reach.Set(this, "toolHold.Value", value); }
        }

        public int toolPower
        {
            get { return Reach.Get<int>(this, "toolPower.Value"); }
            set { Reach.Set(this, "toolPower.Value", value); }
        }

        public int visibleQuestCount
        {
            get { return Reach.Get<int>(this, "questLog.Count"); }
        }

        public float attackIncreaseModifier
        {
            get { return Reach.Get<float>(this, "buffs.AttackMultiplier"); }
        }

        public float critChanceModifier
        {
            get { return Reach.Get<float>(this, "buffs.CriticalChanceMultiplier"); }
        }

        public float critPowerModifier
        {
            get { return Reach.Get<float>(this, "buffs.CriticalPowerMultiplier"); }
        }

        public float knockbackModifier
        {
            get { return Reach.Get<float>(this, "buffs.KnockbackMultiplier"); }
        }

        public float weaponPrecisionModifier
        {
            get { return Reach.Get<float>(this, "buffs.WeaponPrecisionMultiplier"); }
        }

        public float weaponSpeedModifier
        {
            get { return Reach.Get<float>(this, "buffs.WeaponSpeedMultiplier"); }
        }

        private static global::Netcode.NetObjectList<global::StardewValley.Item> Copy(object source)
        {
            var list = new global::Netcode.NetObjectList<global::StardewValley.Item>();
            foreach (var item in (global::System.Collections.IEnumerable)source) Reach.Call(list, "Add", item);
            return list;
        }
    }

    public abstract class FarmerRendererFacade : global::StardewValley.FarmerRenderer, IRewriteFacade
    {
        private FarmerRendererFacade() { }

        public void recolorShoes(int a0)
        {
            Reach.Call(this, "recolorShoes", a0);
        }
    }

    public abstract class FarmerTeamFacade : global::StardewValley.FarmerTeam, IRewriteFacade
    {
        private FarmerTeamFacade() { }

        public void SetLocalReady(string a0, bool a1)
        {
            Reach.Call(Reach.Path(Reach.Find("StardewValley.Game1"), "netReady"), "SetLocalReady", a0, a1);
        }

        public global::Netcode.NetObjectList<global::StardewValley.Item> junimoChest
        {
            get { return Copy(Reach.Call<object>(this, "GetOrCreateGlobalInventory", "JunimoChests")); }
        }

        private static global::Netcode.NetObjectList<global::StardewValley.Item> Copy(object source)
        {
            var list = new global::Netcode.NetObjectList<global::StardewValley.Item>();
            foreach (var item in (global::System.Collections.IEnumerable)source) Reach.Call(list, "Add", item);
            return list;
        }
    }

    public abstract class FenceFacade : global::StardewValley.Fence, IRewriteFacade
    {
        private FenceFacade() { }

        public int getDrawSum(global::StardewValley.GameLocation a0)
        {
            return Reach.Call<int>(this, "getDrawSum", a0);
        }

        public void toggleGate(global::StardewValley.GameLocation a0, bool a1, bool a2, global::StardewValley.Farmer a3)
        {
            Reach.Call(this, "toggleGate", a0, a1, a2, a3);
        }

        public static global::StardewValley.Fence Constructor(global::Microsoft.Xna.Framework.Vector2 a0, int a1, bool a2)
        {
            return Reach.New<global::StardewValley.Fence>(a0, a1, a2);
        }
    }

    public abstract class FishPondRewardFacade : global::StardewValley.GameData.FishPonds.FishPondReward, IRewriteFacade
    {
        private FishPondRewardFacade() { }

        public int MaxQuantity
        {
            get { return Reach.Get<int>(this, "MaxQuantity"); }
            set { Reach.Set(this, "MaxQuantity", value); }
        }

        public int MinQuantity
        {
            get { return Reach.Get<int>(this, "MinQuantity"); }
            set { Reach.Set(this, "MinQuantity", value); }
        }

        public string ItemId
        {
            get { return Reach.Get<string>(this, "ItemId"); }
            set { Reach.Set(this, "ItemId", value); }
        }
    }

    public abstract class FishTankFurnitureFacade : global::StardewValley.Objects.FishTankFurniture, IRewriteFacade
    {
        private FishTankFurnitureFacade() { }

        public static global::StardewValley.Objects.FishTankFurniture Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            return Reach.New<global::StardewValley.Objects.FishTankFurniture>(a0, a1);
        }

        public static global::StardewValley.Objects.FishTankFurniture Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1, int a2)
        {
            return Reach.New<global::StardewValley.Objects.FishTankFurniture>(a0, a1, a2);
        }
    }

    public abstract class FishingRodFacade : global::StardewValley.Tools.FishingRod, IRewriteFacade
    {
        private FishingRodFacade() { }

        public int getBaitAttachmentIndex()
        {
            var bait = Reach.Call<object>(this, "GetBait"); return bait == null ? -1 : Reach.Get<int>(bait, "ParentSheetIndex");
        }

        public int getBobberAttachmentIndex()
        {
            var tackle = Reach.Call<global::System.Collections.IEnumerable>(this, "GetTackle").Cast<object>().FirstOrDefault(entry => entry != null); return tackle == null ? -1 : Reach.Get<int>(tackle, "ParentSheetIndex");
        }

        public void pullFishFromWater(int a0, int a1, int a2, int a3, bool a4, bool a5, bool a6, bool a7, string a8)
        {
            Reach.Call(this, "pullFishFromWater", a0, a1, a2, a3, a4, a5, a6, a7, a8);
        }

        public bool caughtDoubleFish
        {
            get { return Reach.Get<int>(this, "numberOfFishCaught") > 1; }
            set { Reach.Set(this, "numberOfFishCaught", value ? 2 : 1); }
        }
    }

    public abstract class ForestFacade : global::StardewValley.Locations.Forest, IRewriteFacade
    {
        private ForestFacade() { }

        public global::StardewValley.TerrainFeatures.ResourceClump log
        {
            get { return Reach.Get<global::System.Collections.IEnumerable>(this, "resourceClumps").Cast<object>().Where(clump => Reach.Get<int>(clump, "parentSheetIndex.Value") == 602).Cast<global::StardewValley.TerrainFeatures.ResourceClump>().FirstOrDefault(); }
            set { var clumps = Reach.Path(this, "resourceClumps"); var old = log; if (old != null) Reach.Call(clumps, "Remove", old); if (value != null) Reach.Call(clumps, "Add", value); }
        }
    }

    public abstract class FruitTreeFacade : global::StardewValley.TerrainFeatures.FruitTree, IRewriteFacade
    {
        private FruitTreeFacade() { }

        public bool IsInSeasonHere(global::StardewValley.GameLocation a0)
        {
            return Reach.Call<bool>(this, "IsInSeasonHere", a0);
        }

        public void shake(global::Microsoft.Xna.Framework.Vector2 a0, bool a1, global::StardewValley.GameLocation a2)
        {
            Reach.Call(this, "shake", a0, a1, a2);
        }

        public static global::StardewValley.TerrainFeatures.FruitTree Constructor(int a0)
        {
            return Reach.New<global::StardewValley.TerrainFeatures.FruitTree>(a0);
        }

        public static global::StardewValley.TerrainFeatures.FruitTree Constructor(int a0, int a1)
        {
            return Reach.New<global::StardewValley.TerrainFeatures.FruitTree>(a0, a1);
        }

        public global::Netcode.NetString fruitSeason
        {
            get { var seasons = Reach.Get<global::System.Collections.IEnumerable>(Reach.Call<object>(this, "GetData"), "Seasons"); return new global::Netcode.NetString(seasons?.Cast<object>().FirstOrDefault()?.ToString().ToLowerInvariant()); }
        }
    }

    public abstract class FurnitureFacade : global::StardewValley.Objects.Furniture, IRewriteFacade
    {
        private FurnitureFacade() { }

        public void AddLightGlow(global::StardewValley.GameLocation a0)
        {
            Reach.Call(this, "AddLightGlow", a0);
        }

        public void RemoveLightGlow(global::StardewValley.GameLocation a0)
        {
            Reach.Call(this, "RemoveLightGlow", a0);
        }

        public void addLights(global::StardewValley.GameLocation a0)
        {
            Reach.Call(this, "addLights", a0);
        }

        public void removeLights(global::StardewValley.GameLocation a0)
        {
            Reach.Call(this, "removeLights", a0);
        }

        public void setFireplace(global::StardewValley.GameLocation a0, bool a1, bool a2)
        {
            Reach.Call(this, "setFireplace", a0, a1, a2);
        }

        public static global::StardewValley.Objects.Furniture Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            return Reach.New<global::StardewValley.Objects.Furniture>(a0, a1);
        }

        public static global::StardewValley.Objects.Furniture Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1, int a2)
        {
            return Reach.New<global::StardewValley.Objects.Furniture>(a0, a1, a2);
        }

        public static global::StardewValley.Objects.Furniture GetFurnitureInstance(int a0, global::System.Nullable<global::Microsoft.Xna.Framework.Vector2> a1)
        {
            return Reach.Call<global::StardewValley.Objects.Furniture>(Reach.Find("StardewValley.Objects.Furniture"), "GetFurnitureInstance", a0.ToString(), a1);
        }
    }
}
