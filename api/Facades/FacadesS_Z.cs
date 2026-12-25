using System.Linq;

namespace StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6
{
    public abstract class ShippingBinFacade : global::StardewValley.Buildings.ShippingBin, IRewriteFacade
    {
        private ShippingBinFacade() { }

        public void showShipment(global::StardewValley.Object a0, bool a1)
        {
            Reach.Call(this, "showShipment", a0, a1);
        }
    }

    public abstract class ShopMenuFacade : global::StardewValley.Menus.ShopMenu, IRewriteFacade
    {
        private ShopMenuFacade() { }

        public static global::StardewValley.Menus.ShopMenu Constructor(global::System.Collections.Generic.Dictionary<global::StardewValley.ISalable, int[]> a0, int a1, string a2, global::System.Func<global::StardewValley.ISalable, global::StardewValley.Farmer, int, bool> a3, global::System.Func<global::StardewValley.ISalable, bool> a4, string a5)
        {
            var type = typeof(global::System.Collections.Generic.Dictionary<,>).MakeGenericType(Reach.Find("StardewValley.ISalable"), Reach.Find("StardewValley.ItemStockInformation")); var stock = (global::System.Collections.IDictionary)global::System.Activator.CreateInstance(type); foreach (global::System.Collections.DictionaryEntry entry in (global::System.Collections.IDictionary)a0) { var values = (int[])entry.Value; stock.Add(entry.Key, Reach.Make("StardewValley.ItemStockInformation", values[0], values[1])); } return Reach.New<global::StardewValley.Menus.ShopMenu>(a5 ?? "", stock, a1, a2, a3, a4, true);
        }

        public static global::StardewValley.Menus.ShopMenu Constructor(global::System.Collections.Generic.List<global::StardewValley.ISalable> a0, int a1, string a2, global::System.Func<global::StardewValley.ISalable, global::StardewValley.Farmer, int, bool> a3, global::System.Func<global::StardewValley.ISalable, bool> a4, string a5)
        {
            return Reach.New<global::StardewValley.Menus.ShopMenu>(a5 ?? "", a0, a1, a2, a3, a4, true);
        }

        public static global::StardewValley.Menus.ShopMenu Constructor(string a0, global::StardewValley.GameData.Shops.ShopData a1, global::StardewValley.GameData.Shops.ShopOwnerData a2, global::StardewValley.NPC a3, global::System.Func<global::StardewValley.ISalable, global::StardewValley.Farmer, int, bool> a4, global::System.Func<global::StardewValley.ISalable, bool> a5, bool a6)
        {
            return Reach.New<global::StardewValley.Menus.ShopMenu>(a0, a1, a2, a3, a4, a5, a6);
        }

        public static global::StardewValley.Menus.ShopMenu Constructor(string a0, global::System.Collections.Generic.Dictionary<global::StardewValley.ISalable, global::StardewValley.ItemStockInformation> a1, int a2, string a3, global::System.Func<global::StardewValley.ISalable, global::StardewValley.Farmer, int, bool> a4, global::System.Func<global::StardewValley.ISalable, bool> a5, bool a6)
        {
            return Reach.New<global::StardewValley.Menus.ShopMenu>(a0, a1, a2, a3, a4, a5, a6);
        }

        public static global::StardewValley.Menus.ShopMenu Constructor(string a0, global::System.Collections.Generic.List<global::StardewValley.ISalable> a1, int a2, string a3, global::System.Func<global::StardewValley.ISalable, global::StardewValley.Farmer, int, bool> a4, global::System.Func<global::StardewValley.ISalable, bool> a5, bool a6)
        {
            return Reach.New<global::StardewValley.Menus.ShopMenu>(a0, a1, a2, a3, a4, a5, a6);
        }

        public string storeContext
        {
            get { return Reach.Get<string>(this, "ShopId"); }
            set { Reach.Set(this, "ShopId", value); }
        }
    }

    public abstract class SignFacade : global::StardewValley.Objects.Sign, IRewriteFacade
    {
        private SignFacade() { }

        public static global::StardewValley.Objects.Sign Constructor(global::Microsoft.Xna.Framework.Vector2 a0, int a1)
        {
            return Reach.New<global::StardewValley.Objects.Sign>(a0, a1);
        }
    }

    public abstract class SlingshotFacade : global::StardewValley.Tools.Slingshot, IRewriteFacade
    {
        private SlingshotFacade() { }

        public static global::StardewValley.Tools.Slingshot Constructor(int a0)
        {
            return Reach.New<global::StardewValley.Tools.Slingshot>(a0);
        }
    }

    public class SoundEffectFacade : IRewriteFacade
    {
        private SoundEffectFacade() { }

        public static global::Microsoft.Xna.Framework.Audio.SoundEffect FromStream(global::System.IO.Stream a0)
        {
            return global::Microsoft.Xna.Framework.Audio.SoundEffect.FromStream(a0);
        }
    }

    public abstract class SpriteTextFacade : global::StardewValley.BellsAndWhistles.SpriteText, IRewriteFacade
    {
        private SpriteTextFacade() { }

        public static void drawString(global::Microsoft.Xna.Framework.Graphics.SpriteBatch a0, string a1, int a2, int a3, int a4, int a5, int a6, float a7, float a8, bool a9, int a10, string a11, int a12, global::StardewValley.BellsAndWhistles.SpriteText.ScrollTextAlignment a13)
        {
            Reach.Call(Reach.Find("StardewValley.BellsAndWhistles.SpriteText"), "drawString", a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12 < 0 ? null : (object)Tint(a12), a13);
        }

        public static void drawStringHorizontallyCenteredAt(global::Microsoft.Xna.Framework.Graphics.SpriteBatch a0, string a1, int a2, int a3, int a4, int a5, int a6, float a7, float a8, bool a9, int a10, int a11)
        {
            Reach.Call(Reach.Find("StardewValley.BellsAndWhistles.SpriteText"), "drawStringHorizontallyCenteredAt", a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10 < 0 ? null : (object)Tint(a10), a11);
        }

        public static void drawStringWithScrollBackground(global::Microsoft.Xna.Framework.Graphics.SpriteBatch a0, string a1, int a2, int a3, string a4, float a5, int a6, global::StardewValley.BellsAndWhistles.SpriteText.ScrollTextAlignment a7)
        {
            Reach.Call(Reach.Find("StardewValley.BellsAndWhistles.SpriteText"), "drawStringWithScrollBackground", a0, a1, a2, a3, a4, a5, a6 < 0 ? null : (object)Tint(a6), a7);
        }

        public static void drawStringWithScrollCenteredAt(global::Microsoft.Xna.Framework.Graphics.SpriteBatch a0, string a1, int a2, int a3, int a4, float a5, int a6, int a7, float a8, bool a9)
        {
            Reach.Call(Reach.Find("StardewValley.BellsAndWhistles.SpriteText"), "drawStringWithScrollCenteredAt", a0, a1, a2, a3, a4, a5, a6 < 0 ? null : (object)Tint(a6), a7, a8, a9);
        }

        public static void drawStringWithScrollCenteredAt(global::Microsoft.Xna.Framework.Graphics.SpriteBatch a0, string a1, int a2, int a3, string a4, float a5, int a6, int a7, float a8, bool a9)
        {
            Reach.Call(Reach.Find("StardewValley.BellsAndWhistles.SpriteText"), "drawStringWithScrollCenteredAt", a0, a1, a2, a3, a4, a5, a6 < 0 ? null : (object)Tint(a6), a7, a8, a9);
        }

        private static object Tint(int color) => Reach.Call<object>(Reach.Find("StardewValley.BellsAndWhistles.SpriteText"), "getColorFromIndex", color);
    }

    public abstract class Stats_160_Facade : global::StardewValley.Stats, IRewriteFacade
    {
        private Stats_160_Facade() { }

        public uint getStat(string a0)
        {
            return Reach.Call<uint>(this, "Get", a0);
        }

        public void incrementStat(string a0, int a1)
        {
            Reach.Call<object>(this, "Increment", a0, a1);
        }

        public global::StardewValley.SerializableDictionary<string, int> specificMonstersKilled
        {
            get { var copy = Reach.New<global::StardewValley.SerializableDictionary<string, int>>(); foreach (global::System.Collections.DictionaryEntry entry in Reach.Get<global::System.Collections.IDictionary>(this, "specificMonstersKilled")) Reach.Call(copy, "Add", entry.Key, entry.Value); return copy; }
        }

        public global::StardewValley.SerializableDictionary<string, uint> stat_dictionary
        {
            get { var copy = Reach.New<global::StardewValley.SerializableDictionary<string, uint>>(); foreach (global::System.Collections.DictionaryEntry entry in Reach.Get<global::System.Collections.IDictionary>(this, "Values")) Reach.Call(copy, "Add", entry.Key, entry.Value); return copy; }
        }

        public uint averageBedtime
        {
            get { return Reach.Call<uint>(this, "Get", "averageBedtime"); }
            set { Reach.Call(this, "Set", "averageBedtime", value); }
        }

        public uint beveragesMade
        {
            get { return Reach.Call<uint>(this, "Get", "beveragesMade"); }
            set { Reach.Call(this, "Set", "beveragesMade", value); }
        }

        public uint caveCarrotsFound
        {
            get { return Reach.Call<uint>(this, "Get", "caveCarrotsFound"); }
            set { Reach.Call(this, "Set", "caveCarrotsFound", value); }
        }

        public uint cheeseMade
        {
            get { return Reach.Call<uint>(this, "Get", "cheeseMade"); }
            set { Reach.Call(this, "Set", "cheeseMade", value); }
        }

        public uint chickenEggsLayed
        {
            get { return Reach.Call<uint>(this, "Get", "chickenEggsLayed"); }
            set { Reach.Call(this, "Set", "chickenEggsLayed", value); }
        }

        public uint copperFound
        {
            get { return Reach.Call<uint>(this, "Get", "copperFound"); }
            set { Reach.Call(this, "Set", "copperFound", value); }
        }

        public uint cowMilkProduced
        {
            get { return Reach.Call<uint>(this, "Get", "cowMilkProduced"); }
            set { Reach.Call(this, "Set", "cowMilkProduced", value); }
        }

        public uint cropsShipped
        {
            get { return Reach.Call<uint>(this, "Get", "cropsShipped"); }
            set { Reach.Call(this, "Set", "cropsShipped", value); }
        }

        public uint daysPlayed
        {
            get { return Reach.Call<uint>(this, "Get", "daysPlayed"); }
            set { Reach.Call(this, "Set", "daysPlayed", value); }
        }

        public uint diamondsFound
        {
            get { return Reach.Call<uint>(this, "Get", "diamondsFound"); }
            set { Reach.Call(this, "Set", "diamondsFound", value); }
        }

        public uint dirtHoed
        {
            get { return Reach.Call<uint>(this, "Get", "dirtHoed"); }
            set { Reach.Call(this, "Set", "dirtHoed", value); }
        }

        public uint duckEggsLayed
        {
            get { return Reach.Call<uint>(this, "Get", "duckEggsLayed"); }
            set { Reach.Call(this, "Set", "duckEggsLayed", value); }
        }

        public uint fishCaught
        {
            get { return Reach.Call<uint>(this, "Get", "fishCaught"); }
            set { Reach.Call(this, "Set", "fishCaught", value); }
        }

        public uint geodesCracked
        {
            get { return Reach.Call<uint>(this, "Get", "geodesCracked"); }
            set { Reach.Call(this, "Set", "geodesCracked", value); }
        }

        public uint giftsGiven
        {
            get { return Reach.Call<uint>(this, "Get", "giftsGiven"); }
            set { Reach.Call(this, "Set", "giftsGiven", value); }
        }

        public uint goatCheeseMade
        {
            get { return Reach.Call<uint>(this, "Get", "goatCheeseMade"); }
            set { Reach.Call(this, "Set", "goatCheeseMade", value); }
        }

        public uint goatMilkProduced
        {
            get { return Reach.Call<uint>(this, "Get", "goatMilkProduced"); }
            set { Reach.Call(this, "Set", "goatMilkProduced", value); }
        }

        public uint goldFound
        {
            get { return Reach.Call<uint>(this, "Get", "goldFound"); }
            set { Reach.Call(this, "Set", "goldFound", value); }
        }

        public uint goodFriends
        {
            get { return Reach.Call<uint>(this, "Get", "goodFriends"); }
            set { Reach.Call(this, "Set", "goodFriends", value); }
        }

        public uint individualMoneyEarned
        {
            get { return Reach.Call<uint>(this, "Get", "individualMoneyEarned"); }
            set { Reach.Call(this, "Set", "individualMoneyEarned", value); }
        }

        public uint iridiumFound
        {
            get { return Reach.Call<uint>(this, "Get", "iridiumFound"); }
            set { Reach.Call(this, "Set", "iridiumFound", value); }
        }

        public uint ironFound
        {
            get { return Reach.Call<uint>(this, "Get", "ironFound"); }
            set { Reach.Call(this, "Set", "ironFound", value); }
        }

        public uint itemsCooked
        {
            get { return Reach.Call<uint>(this, "Get", "itemsCooked"); }
            set { Reach.Call(this, "Set", "itemsCooked", value); }
        }

        public uint itemsCrafted
        {
            get { return Reach.Call<uint>(this, "Get", "itemsCrafted"); }
            set { Reach.Call(this, "Set", "itemsCrafted", value); }
        }

        public uint itemsForaged
        {
            get { return Reach.Call<uint>(this, "Get", "itemsForaged"); }
            set { Reach.Call(this, "Set", "itemsForaged", value); }
        }

        public uint itemsShipped
        {
            get { return Reach.Call<uint>(this, "Get", "itemsShipped"); }
            set { Reach.Call(this, "Set", "itemsShipped", value); }
        }

        public uint monstersKilled
        {
            get { return Reach.Call<uint>(this, "Get", "monstersKilled"); }
            set { Reach.Call(this, "Set", "monstersKilled", value); }
        }

        public uint mysticStonesCrushed
        {
            get { return Reach.Call<uint>(this, "Get", "mysticStonesCrushed"); }
            set { Reach.Call(this, "Set", "mysticStonesCrushed", value); }
        }

        public uint notesFound
        {
            get { return Reach.Call<uint>(this, "Get", "notesFound"); }
            set { Reach.Call(this, "Set", "notesFound", value); }
        }

        public uint otherPreciousGemsFound
        {
            get { return Reach.Call<uint>(this, "Get", "otherPreciousGemsFound"); }
            set { Reach.Call(this, "Set", "otherPreciousGemsFound", value); }
        }

        public uint piecesOfTrashRecycled
        {
            get { return Reach.Call<uint>(this, "Get", "piecesOfTrashRecycled"); }
            set { Reach.Call(this, "Set", "piecesOfTrashRecycled", value); }
        }

        public uint preservesMade
        {
            get { return Reach.Call<uint>(this, "Get", "preservesMade"); }
            set { Reach.Call(this, "Set", "preservesMade", value); }
        }

        public uint prismaticShardsFound
        {
            get { return Reach.Call<uint>(this, "Get", "prismaticShardsFound"); }
            set { Reach.Call(this, "Set", "prismaticShardsFound", value); }
        }

        public uint questsCompleted
        {
            get { return Reach.Call<uint>(this, "Get", "questsCompleted"); }
            set { Reach.Call(this, "Set", "questsCompleted", value); }
        }

        public uint rabbitWoolProduced
        {
            get { return Reach.Call<uint>(this, "Get", "rabbitWoolProduced"); }
            set { Reach.Call(this, "Set", "rabbitWoolProduced", value); }
        }

        public uint rocksCrushed
        {
            get { return Reach.Call<uint>(this, "Get", "rocksCrushed"); }
            set { Reach.Call(this, "Set", "rocksCrushed", value); }
        }

        public uint seedsSown
        {
            get { return Reach.Call<uint>(this, "Get", "seedsSown"); }
            set { Reach.Call(this, "Set", "seedsSown", value); }
        }

        public uint sheepWoolProduced
        {
            get { return Reach.Call<uint>(this, "Get", "sheepWoolProduced"); }
            set { Reach.Call(this, "Set", "sheepWoolProduced", value); }
        }

        public uint slimesKilled
        {
            get { return Reach.Call<uint>(this, "Get", "slimesKilled"); }
            set { Reach.Call(this, "Set", "slimesKilled", value); }
        }

        public uint stepsTaken
        {
            get { return Reach.Call<uint>(this, "Get", "stepsTaken"); }
            set { Reach.Call(this, "Set", "stepsTaken", value); }
        }

        public uint stoneGathered
        {
            get { return Reach.Call<uint>(this, "Get", "stoneGathered"); }
            set { Reach.Call(this, "Set", "stoneGathered", value); }
        }

        public uint stumpsChopped
        {
            get { return Reach.Call<uint>(this, "Get", "stumpsChopped"); }
            set { Reach.Call(this, "Set", "stumpsChopped", value); }
        }

        public uint timesFished
        {
            get { return Reach.Call<uint>(this, "Get", "timesFished"); }
            set { Reach.Call(this, "Set", "timesFished", value); }
        }

        public uint timesUnconscious
        {
            get { return Reach.Call<uint>(this, "Get", "timesUnconscious"); }
            set { Reach.Call(this, "Set", "timesUnconscious", value); }
        }

        public uint totalMoneyGifted
        {
            get { return Reach.Call<uint>(this, "Get", "totalMoneyGifted"); }
            set { Reach.Call(this, "Set", "totalMoneyGifted", value); }
        }

        public uint trufflesFound
        {
            get { return Reach.Call<uint>(this, "Get", "trufflesFound"); }
            set { Reach.Call(this, "Set", "trufflesFound", value); }
        }

        public uint weedsEliminated
        {
            get { return Reach.Call<uint>(this, "Get", "weedsEliminated"); }
            set { Reach.Call(this, "Set", "weedsEliminated", value); }
        }
    }

    public abstract class Stats_1615_Facade : global::StardewValley.Stats, IRewriteFacade
    {
        private Stats_1615_Facade() { }

        public global::StardewValley.SerializableDictionaryWithCaseInsensitiveKeys<int> specificMonstersKilled
        {
            get { return Reach.Get<global::StardewValley.SerializableDictionaryWithCaseInsensitiveKeys<int>>(this, "specificMonstersKilled"); }
        }

        public global::StardewValley.SerializableDictionaryWithCaseInsensitiveKeys<uint> Values
        {
            get { return Reach.Get<global::StardewValley.SerializableDictionaryWithCaseInsensitiveKeys<uint>>(this, "Values"); }
        }
    }

    public abstract class StorageFurnitureFacade : global::StardewValley.Objects.StorageFurniture, IRewriteFacade
    {
        private StorageFurnitureFacade() { }

        public static global::StardewValley.Objects.StorageFurniture Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            return Reach.New<global::StardewValley.Objects.StorageFurniture>(a0, a1);
        }

        public static global::StardewValley.Objects.StorageFurniture Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1, int a2)
        {
            return Reach.New<global::StardewValley.Objects.StorageFurniture>(a0, a1, a2);
        }
    }

    public abstract class TemporaryAnimatedSpriteFacade : global::StardewValley.TemporaryAnimatedSprite, IRewriteFacade
    {
        private TemporaryAnimatedSpriteFacade() { }

        public float id
        {
            get { return Reach.Get<float>(this, "id"); }
            set { Reach.Set(this, "id", value); }
        }
    }

    public abstract class TerrainFeatureFacade : global::StardewValley.TerrainFeatures.TerrainFeature, IRewriteFacade
    {
        private TerrainFeatureFacade() { }

        public global::Microsoft.Xna.Framework.Rectangle getBoundingBox(global::Microsoft.Xna.Framework.Vector2 a0)
        {
            return Reach.Call<global::Microsoft.Xna.Framework.Rectangle>(this, "getBoundingBox", a0);
        }

        public virtual bool performToolAction(global::StardewValley.Tool a0, int a1, global::Microsoft.Xna.Framework.Vector2 a2, global::StardewValley.GameLocation a3)
        {
            return Reach.Call<bool>(this, "performToolAction", a0, a1, a2);
        }

        public virtual bool performUseAction(global::Microsoft.Xna.Framework.Vector2 a0, global::StardewValley.GameLocation a1)
        {
            return Reach.Call<bool>(this, "performUseAction", a0);
        }

        public virtual void dayUpdate(global::StardewValley.GameLocation a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            Reach.Call(this, "dayUpdate");
        }

        public global::Microsoft.Xna.Framework.Vector2 currentTileLocation
        {
            get { return Reach.Get<global::Microsoft.Xna.Framework.Vector2>(this, "Tile"); }
            set { Reach.Set(this, "Tile", value); }
        }

        public global::StardewValley.GameLocation currentLocation
        {
            get { return Reach.Get<global::StardewValley.GameLocation>(this, "Location"); }
            set { Reach.Set(this, "Location", value); }
        }
    }

    public class ToolFactoryFacade : IRewriteFacade
    {
        private ToolFactoryFacade() { }

        public const byte axe = 0;

        public const byte hoe = 1;

        public const byte fishingRod = 2;

        public const byte pickAxe = 3;

        public const byte wateringCan = 4;

        public const byte meleeWeapon = 5;

        public const byte slingshot = 6;

        public static global::StardewValley.Tool getToolFromDescription(byte a0, int a1)
        {
            var id = a0 switch { 0 => "(T)Axe", 1 => "(T)Hoe", 2 => "(T)BambooPole", 3 => "(T)Pickaxe", 4 => "(T)WateringCan", 5 => "(W)0", 6 => "(W)32", _ => null }; if (id == null) return null; var tool = Reach.Call<global::StardewValley.Tool>(Reach.Find("StardewValley.ItemRegistry"), "Create", id, 1, 0, false); Reach.Set(tool, "UpgradeLevel", a1); return tool;
        }
    }

    public abstract class TreeFacade : global::StardewValley.TerrainFeatures.Tree, IRewriteFacade
    {
        private TreeFacade() { }

        public bool fertilize(global::StardewValley.GameLocation a0)
        {
            return Reach.Call<bool>(this, "fertilize", a0);
        }

        public bool instantDestroy(global::Microsoft.Xna.Framework.Vector2 a0, global::StardewValley.GameLocation a1)
        {
            return Reach.Call<bool>(this, "instantDestroy", a0, a1);
        }

        public static global::StardewValley.TerrainFeatures.Tree Constructor(int a0)
        {
            return Reach.New<global::StardewValley.TerrainFeatures.Tree>(a0);
        }

        public static global::StardewValley.TerrainFeatures.Tree Constructor(int a0, int a1)
        {
            return Reach.New<global::StardewValley.TerrainFeatures.Tree>(a0, a1);
        }
    }

    public abstract class TvFacade : global::StardewValley.Objects.TV, IRewriteFacade
    {
        private TvFacade() { }

        public static global::StardewValley.Objects.TV Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            return Reach.New<global::StardewValley.Objects.TV>(a0, a1);
        }
    }

    public abstract class UtilityFacade : global::StardewValley.Utility, IRewriteFacade
    {
        private UtilityFacade() { }

        public static T0 GetRandom<T0>(global::System.Collections.Generic.List<T0> a0, global::System.Random a1)
        {
            if (a0.Count == 0) return default; return a0[(a1 ?? global::System.Random.Shared).Next(a0.Count)];
        }

        public static global::StardewValley.DisposableList<global::StardewValley.NPC> getAllCharacters()
        {
            var list = Game1Facade.Characters().ToList(); var result = Reach.New<global::StardewValley.DisposableList<global::StardewValley.NPC>>(list, new global::System.Action<global::System.Collections.Generic.List<global::StardewValley.NPC>>(_ => { })); return result;
        }

        public static global::StardewValley.NPC getTodaysBirthdayNPC(string a0, int a1)
        {
            return Reach.Call<global::StardewValley.NPC>(Reach.Find("StardewValley.Utility"), "getTodaysBirthdayNPC");
        }

        public static bool HasAnyPlayerSeenEvent(int a0)
        {
            return Reach.Call<bool>(Reach.Find("StardewValley.Utility"), "HasAnyPlayerSeenEvent", a0.ToString());
        }

        public static bool HaveAllPlayersSeenEvent(int a0)
        {
            return Reach.Call<bool>(Reach.Find("StardewValley.Utility"), "HaveAllPlayersSeenEvent", a0.ToString());
        }

        public static bool IsNormalObjectAtParentSheetIndex(global::StardewValley.Item a0, int a1)
        {
            return a0 != null && Reach.Get<string>(a0, "QualifiedItemId") == "(O)" + a1;
        }

        public static bool doesItemWithThisIndexExistAnywhere(int a0, bool a1)
        {
            return Reach.Call<bool>(Reach.Find("StardewValley.Utility"), "doesItemExistAnywhere", (a1 ? "(BC)" : "(O)") + a0);
        }

        public static bool isFestivalDay(int a0, string a1)
        {
            return Reach.Call<bool>(Reach.Find("StardewValley.Utility"), "isFestivalDay", a0, a1);
        }

        public static global::System.Collections.Generic.IEnumerable<int> GetHorseWarpRestrictionsForFarmer(global::StardewValley.Farmer a0)
        {
            var flags = Reach.Call<int>(Reach.Find("StardewValley.Utility"), "GetHorseWarpRestrictionsForFarmer", a0); return Enumerable.Range(0, 4).Where(bit => (flags & (1 << bit)) != 0).Select(bit => bit + 1).ToList();
        }

        public static global::System.Collections.Generic.List<global::StardewValley.NPC> getAllCharacters(global::System.Collections.Generic.List<global::StardewValley.NPC> a0)
        {
            a0.AddRange(Game1Facade.Characters()); return a0;
        }

        public static global::System.Collections.Generic.List<global::StardewValley.TemporaryAnimatedSprite> sparkleWithinArea(global::Microsoft.Xna.Framework.Rectangle a0, int a1, global::Microsoft.Xna.Framework.Color a2, int a3, int a4, string a5)
        {
            return Reach.Call<global::System.Collections.Generic.List<global::StardewValley.TemporaryAnimatedSprite>>(Reach.Find("StardewValley.Utility"), "sparkleWithinArea", a0, a1, a2, a3, a4, a5);
        }

        public static int numObelisksOnFarm()
        {
            return new[] { "Earth Obelisk", "Water Obelisk", "Desert Obelisk", "Island Obelisk" }.Sum(name => Reach.Call<int>(Reach.Find("StardewValley.Game1"), "GetNumberBuildingsConstructed", name, false));
        }

        public static int numSilos()
        {
            return Reach.Call<int>(Reach.Find("StardewValley.Game1"), "GetNumberBuildingsConstructed", "Silo", false);
        }

        public static void ForAllLocations(global::System.Action<global::StardewValley.GameLocation> a0)
        {
            Reach.Call(Reach.Find("StardewValley.Utility"), "ForEachLocation", new global::System.Func<object, bool>(location => { a0((global::StardewValley.GameLocation)location); return true; }), true, false);
        }

        public static void checkForBooksReadAchievement()
        {
            Reach.Call(Reach.Path(Reach.Find("StardewValley.Game1"), "stats"), "checkForBooksReadAchievement");
        }

        public static void spreadAnimalsAround(global::StardewValley.Buildings.Building a0, global::StardewValley.Farm a1)
        {
            Reach.Call(Reach.Find("StardewValley.Utility"), "spreadAnimalsAround", a0, a1);
        }
    }

    public class ViewportExtensionsFacade : IRewriteFacade
    {
        private ViewportExtensionsFacade() { }

        public static global::Microsoft.Xna.Framework.Rectangle GetTitleSafeArea(global::Microsoft.Xna.Framework.Graphics.Viewport a0)
        {
            return a0.TitleSafeArea;
        }

        public static global::Microsoft.Xna.Framework.Rectangle ToXna(global::xTile.Dimensions.Rectangle a0)
        {
            return new global::Microsoft.Xna.Framework.Rectangle(Reach.Get<int>(a0, "X"), Reach.Get<int>(a0, "Y"), Reach.Get<int>(a0, "Width"), Reach.Get<int>(a0, "Height"));
        }

        public static global::Microsoft.Xna.Framework.Vector2 Size(global::Microsoft.Xna.Framework.Graphics.Viewport a0)
        {
            return new global::Microsoft.Xna.Framework.Vector2(a0.Width, a0.Height);
        }
    }

    public abstract class WallpaperFacade : global::StardewValley.Objects.Wallpaper, IRewriteFacade
    {
        private WallpaperFacade() { }

        public virtual global::StardewValley.GameData.ModWallpaperOrFlooring GetModData()
        {
            return Reach.Call<global::StardewValley.GameData.ModWallpaperOrFlooring>(this, "GetModData");
        }

        public global::Netcode.NetString modDataID
        {
            get { return new global::Netcode.NetString(Reach.Get<string>(this, "setId.Value")); }
        }
    }

    public abstract class WateringCanFacade : global::StardewValley.Tools.WateringCan, IRewriteFacade
    {
        private WateringCanFacade() { }

        public int waterLeft
        {
            get { return Reach.Get<int>(this, "WaterLeft"); }
            set { Reach.Set(this, "WaterLeft", value); }
        }
    }

    public abstract class WorldDateFacade : global::StardewValley.WorldDate, IRewriteFacade
    {
        private WorldDateFacade() { }

        public string Season
        {
            get { return Reach.Get<string>(this, "SeasonKey"); }
            set { Reach.Set(this, "Season", value); }
        }
    }

    public class WorldMapManagerFacade : IRewriteFacade
    {
        private WorldMapManagerFacade() { }

        public static global::StardewValley.WorldMaps.MapAreaPosition GetPositionData(global::StardewValley.GameLocation a0, global::Microsoft.Xna.Framework.Point a1)
        {
            return Reach.Call<global::StardewValley.WorldMaps.MapAreaPosition>(Reach.Find("StardewValley.WorldMaps.WorldMapManager"), "GetPositionDataWithoutFallback", a0, a1);
        }
    }
}
