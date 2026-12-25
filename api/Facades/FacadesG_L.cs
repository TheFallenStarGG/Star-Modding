using System.Linq;

namespace StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6
{
    public abstract class Game1Facade : global::StardewValley.Game1, IRewriteFacade
    {
        private Game1Facade() { }

        public static T0 GetCharacterOfType<T0>()
        {
            return Characters().OfType<T0>().FirstOrDefault();
        }

        public static T0 GetCharacterWhere<T0>(global::System.Func<T0, bool> a0)
        {
            return Characters().OfType<T0>().FirstOrDefault(a0);
        }

        public static T0 getCharacterFromName<T0>(string a0, bool a1)
        {
            return Reach.Generic<T0>(Reach.Find("StardewValley.Game1"), "getCharacterFromName", new[] { typeof(T0) }, a0, a1);
        }

        public static global::StardewValley.NPC getCharacterFromName(string a0, bool a1)
        {
            return Reach.Call<global::StardewValley.NPC>(Reach.Find("StardewValley.Game1"), "getCharacterFromName", a0, a1);
        }

        public static bool canHaveWeddingOnDay(int a0, string a1)
        {
            return Reach.Call<bool>(Reach.Find("StardewValley.Game1"), "canHaveWeddingOnDay", a0, a1);
        }

        public static bool isDarkOut()
        {
            return Reach.Call<bool>(Reach.Find("StardewValley.Game1"), "isDarkOut", Reach.Path(Reach.Find("StardewValley.Game1"), "currentLocation"));
        }

        public static bool isStartingToGetDarkOut()
        {
            return Reach.Call<bool>(Reach.Find("StardewValley.Game1"), "isStartingToGetDarkOut", Reach.Path(Reach.Find("StardewValley.Game1"), "currentLocation"));
        }

        public static int getModeratelyDarkTime()
        {
            return Reach.Call<int>(Reach.Find("StardewValley.Game1"), "getModeratelyDarkTime", Reach.Path(Reach.Find("StardewValley.Game1"), "currentLocation"));
        }

        public static int getStartingToGetDarkTime()
        {
            return Reach.Call<int>(Reach.Find("StardewValley.Game1"), "getStartingToGetDarkTime", Reach.Path(Reach.Find("StardewValley.Game1"), "currentLocation"));
        }

        public static int getTrulyDarkTime()
        {
            return Reach.Call<int>(Reach.Find("StardewValley.Game1"), "getTrulyDarkTime", Reach.Path(Reach.Find("StardewValley.Game1"), "currentLocation"));
        }

        public static string GetSeasonForLocation(global::StardewValley.GameLocation a0)
        {
            return Reach.Call<object>(a0 ?? Reach.Path(Reach.Find("StardewValley.Game1"), "currentLocation"), "GetSeason").ToString().ToLowerInvariant();
        }

        public static void createMultipleObjectDebris(int a0, int a1, int a2, int a3)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "createMultipleObjectDebris", a0, a1, a2, a3);
        }

        public static void createMultipleObjectDebris(int a0, int a1, int a2, int a3, global::StardewValley.GameLocation a4)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "createMultipleObjectDebris", a0, a1, a2, a3, a4);
        }

        public static void createMultipleObjectDebris(int a0, int a1, int a2, int a3, long a4)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "createMultipleObjectDebris", a0, a1, a2, a3, a4);
        }

        public static void createMultipleObjectDebris(int a0, int a1, int a2, int a3, long a4, global::StardewValley.GameLocation a5)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "createMultipleObjectDebris", a0, a1, a2, a3, a4, a5);
        }

        public static void createMultipleObjectDebris(int a0, int a1, int a2, int a3, float a4)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "createMultipleObjectDebris", a0, a1, a2, a3, a4);
        }

        public static void createObjectDebris(int a0, int a1, int a2, global::StardewValley.GameLocation a3)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "createObjectDebris", a0.ToString(), a1, a2, -1, 0, 1f, a3);
        }

        public static void createObjectDebris(int a0, int a1, int a2, int a3, int a4, float a5, global::StardewValley.GameLocation a6)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "createObjectDebris", a0, a1, a2, a3, a4, a5, a6);
        }

        public static void createObjectDebris(int a0, int a1, int a2, long a3)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "createObjectDebris", a0, a1, a2, a3);
        }

        public static void createObjectDebris(int a0, int a1, int a2, long a3, global::StardewValley.GameLocation a4)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "createObjectDebris", a0, a1, a2, a3, a4);
        }

        public static void createRadialDebris(global::StardewValley.GameLocation a0, int a1, int a2, int a3, int a4, bool a5, int a6, bool a7, int a8)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "createRadialDebris", a0, a1, a2, a3, a4, a5, a6, a7);
        }

        public static void drawDialogue(global::StardewValley.NPC a0, string a1)
        {
            var dialogue = Reach.Make("StardewValley.Dialogue", a0, null, a1); Reach.Call(Reach.Path(a0, "CurrentDialogue"), "Push", dialogue); Reach.Call(Reach.Find("StardewValley.Game1"), "drawDialogue", a0);
        }

        public static void drawDialogue(global::StardewValley.NPC a0, string a1, global::Microsoft.Xna.Framework.Graphics.Texture2D a2)
        {
            var dialogue = Reach.Make("StardewValley.Dialogue", a0, null, a1); Reach.Set(dialogue, "overridePortrait", a2); Reach.Call(Reach.Path(a0, "CurrentDialogue"), "Push", dialogue); Reach.Call(Reach.Find("StardewValley.Game1"), "drawDialogue", a0);
        }

        public static void drawObjectQuestionDialogue(string a0, global::System.Collections.Generic.List<global::StardewValley.Response> a1)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "drawObjectQuestionDialogue", a0, a1);
        }

        public static void drawObjectQuestionDialogue(string a0, global::System.Collections.Generic.List<global::StardewValley.Response> a1, int a2)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "drawObjectQuestionDialogue", a0, a1, a2);
        }

        public static void playMorningSong()
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "playMorningSong");
        }

        public static void playSound(string a0)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "playSound", a0);
        }

        public static void playSoundPitched(string a0, int a1)
        {
            Reach.Call(Reach.Find("StardewValley.Game1"), "playSound", a0, a1);
        }

        public bool gamePadControlsImplemented
        {
            get { return false; }
            set {  }
        }

        public static global::Microsoft.Xna.Framework.Color morningColor
        {
            get { return morning; }
            set { morning = value; }
        }

        public static bool menuUp
        {
            get { return Reach.Path(Reach.Find("StardewValley.Game1"), "activeClickableMenu") != null; }
            set { if (!value) Reach.Call(Reach.Find("StardewValley.Game1"), "exitActiveMenu"); }
        }

        private static global::Microsoft.Xna.Framework.Color morning = global::Microsoft.Xna.Framework.Color.SkyBlue;

        internal static global::System.Collections.Generic.List<global::StardewValley.NPC> Characters()
        {
            var found = new global::System.Collections.Generic.List<global::StardewValley.NPC>();
            Reach.Call(Reach.Find("StardewValley.Utility"), "ForEachLocation", new global::System.Func<object, bool>(location =>
            {
                found.AddRange(Reach.Get<global::System.Collections.IEnumerable>(location, "characters").Cast<global::StardewValley.NPC>());
                return true;
            }), true, false);
            return found;
        }
    }

    public abstract class GameLocationFacade : global::StardewValley.GameLocation, IRewriteFacade
    {
        private GameLocationFacade() { }

        public global::Microsoft.Xna.Framework.Point GetMapPropertyPosition(string a0, int a1, int a2)
        {
            return Reach.Call<global::Microsoft.Xna.Framework.Point>(this, "GetMapPropertyPosition", a0, a1, a2);
        }

        public global::Netcode.NetCollection<global::StardewValley.NPC> getCharacters()
        {
            return Reach.Get<global::Netcode.NetCollection<global::StardewValley.NPC>>(this, "characters");
        }

        public global::StardewValley.Buildings.Building GetContainingBuilding()
        {
            return Reach.Call<global::StardewValley.Buildings.Building>(this, "GetContainingBuilding");
        }

        public global::StardewValley.LightSource getLightSource(int a0)
        {
            return Reach.Call<global::StardewValley.LightSource>(this, "getLightSource", a0.ToString());
        }

        public global::StardewValley.Object getFish(float a0, int a1, int a2, global::StardewValley.Farmer a3, double a4, global::Microsoft.Xna.Framework.Vector2 a5, string a6)
        {
            return Reach.Call<global::StardewValley.Object>(this, "getFish", a0, a1, a2, a3, a4, a5, a6);
        }

        public global::StardewValley.Object getObjectAtTile(int a0, int a1)
        {
            return Reach.Call<global::StardewValley.Object>(this, "getObjectAtTile", a0, a1);
        }

        public bool hasLightSource(int a0)
        {
            return Reach.Call<bool>(this, "hasLightSource", a0.ToString());
        }

        public bool isTileLocationOpenIgnoreFrontLayers(global::xTile.Dimensions.Location a0)
        {
            return Reach.Call<bool>(this, "isTileLocationOpen", a0);
        }

        public bool isTileLocationTotallyClearAndPlaceable(global::Microsoft.Xna.Framework.Vector2 a0)
        {
            return Reach.Call<bool>(this, "CanItemBePlacedHere", a0);
        }

        public bool isTileLocationTotallyClearAndPlaceable(int a0, int a1)
        {
            return Reach.Call<bool>(this, "CanItemBePlacedHere", new global::Microsoft.Xna.Framework.Vector2(a0, a1));
        }

        public bool isTileLocationTotallyClearAndPlaceableIgnoreFloors(global::Microsoft.Xna.Framework.Vector2 a0)
        {
            return Reach.Call<bool>(this, "CanItemBePlacedHere", a0);
        }

        public bool isTileOccupied(global::Microsoft.Xna.Framework.Vector2 a0, string a1, bool a2)
        {
            return Reach.Call<bool>(this, "IsTileOccupiedBy", a0);
        }

        public bool isTileOccupiedForPlacement(global::Microsoft.Xna.Framework.Vector2 a0, global::StardewValley.Object a1)
        {
            return Reach.Call<bool>(this, "IsTileOccupiedBy", a0);
        }

        public bool isTileOccupiedIgnoreFloors(global::Microsoft.Xna.Framework.Vector2 a0, string a1)
        {
            return Reach.Call<bool>(this, "IsTileOccupiedBy", a0);
        }

        public bool moveObject(int a0, int a1, int a2, int a3, string a4)
        {
            return Reach.Call<bool>(this, "moveObject", a0, a1, a2, a3, a4);
        }

        public global::System.Collections.Generic.Dictionary<string, string> GetLocationEvents()
        {
            object[] args = { null, null }; return Reach.Call<bool>(this, "TryGetLocationEvents", args) ? Reach.To<global::System.Collections.Generic.Dictionary<string, string>>(args[1]) : new global::System.Collections.Generic.Dictionary<string, string>();
        }

        public int getNumberBuildingsConstructed(string a0)
        {
            return Reach.Call<int>(this, "getNumberBuildingsConstructed", a0);
        }

        public int getTileIndexAt(global::Microsoft.Xna.Framework.Point a0, string a1)
        {
            return Reach.Call<int>(this, "getTileIndexAt", a0, a1);
        }

        public int getTileIndexAt(int a0, int a1, string a2)
        {
            return Reach.Call<int>(this, "getTileIndexAt", a0, a1, a2);
        }

        public int getTileIndexAt(global::xTile.Dimensions.Location a0, string a1)
        {
            return Reach.Call<int>(this, "getTileIndexAt", Reach.Get<int>(a0, "X"), Reach.Get<int>(a0, "Y"), a1);
        }

        public string GetSeasonForLocation()
        {
            return Reach.Call<object>(this, "GetSeason").ToString().ToLowerInvariant();
        }

        public void OnStoneDestroyed(int a0, int a1, int a2, global::StardewValley.Farmer a3)
        {
            Reach.Call(this, "OnStoneDestroyed", a0, a1, a2, a3);
        }

        public void localSound(string a0)
        {
            Reach.Call(this, "localSound", a0);
        }

        public void localSoundAt(string a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            Reach.Call(this, "localSound", a0, a1);
        }

        public void makeHoeDirt(global::Microsoft.Xna.Framework.Vector2 a0, bool a1)
        {
            Reach.Call(this, "makeHoeDirt", a0, a1);
        }

        public void playSound(string a0, global::StardewValley.Audio.SoundContext a1)
        {
            Reach.Call(this, "playSound", a0, null, null, a1);
        }

        public void playSoundAt(string a0, global::Microsoft.Xna.Framework.Vector2 a1, global::StardewValley.Audio.SoundContext a2)
        {
            Reach.Call(this, "playSound", a0, a1, null, a2);
        }

        public void playSoundPitched(string a0, int a1, global::StardewValley.Audio.SoundContext a2)
        {
            Reach.Call(this, "playSound", a0, null, a1, a2);
        }

        public void removeLightSource(int a0)
        {
            Reach.Call(this, "removeLightSource", a0.ToString());
        }

        public void repositionLightSource(int a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            Reach.Call(this, "repositionLightSource", a0.ToString(), a1);
        }

        public void setAnimatedMapTile(int a0, int a1, int[] a2, long a3, string a4, string a5, int a6)
        {
            Reach.Call(this, "setAnimatedMapTile", a0, a1, a2, a3, a4, a5, a6);
        }

        public void setMapTile(int a0, int a1, int a2, string a3, string a4, int a5)
        {
            var sheets = Reach.Get<global::System.Collections.IList>(this, "map.TileSheets"); Reach.Call(this, "setMapTile", a0, a1, a2, a3, Reach.Get<string>(sheets[a5], "Id"), a4, true);
        }

        public void setMapTileIndex(int a0, int a1, int a2, string a3, int a4)
        {
            Reach.Call(this, "setMapTileIndex", a0, a1, a2, a3, a4);
        }

        public virtual int getExtraMillisecondsPerInGameMinuteForThisLocation()
        {
            return Reach.Get<int>(this, "ExtraMillisecondsPerInGameMinute");
        }

        public static int CAROLINES_NECKLACE_ITEM
        {
            get { return 191; }
        }
    }

    public abstract class GiantCropFacade : global::StardewValley.TerrainFeatures.GiantCrop, IRewriteFacade
    {
        private GiantCropFacade() { }

        public static global::StardewValley.TerrainFeatures.GiantCrop Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            return Reach.New<global::StardewValley.TerrainFeatures.GiantCrop>(a0, a1);
        }
    }

    public abstract class HatFacade : global::StardewValley.Objects.Hat, IRewriteFacade
    {
        private HatFacade() { }

        public static global::StardewValley.Objects.Hat Constructor(int a0)
        {
            return Reach.New<global::StardewValley.Objects.Hat>(a0);
        }
    }

    public abstract class HoeDirtFacade : global::StardewValley.TerrainFeatures.HoeDirt, IRewriteFacade
    {
        private HoeDirtFacade() { }

        public global::Microsoft.Xna.Framework.Rectangle GetFertilizerSourceRect(int a0)
        {
            return Reach.Call<global::Microsoft.Xna.Framework.Rectangle>(this, "GetFertilizerSourceRect", a0);
        }

        public bool canPlantThisSeedHere(int a0, int a1, int a2, bool a3)
        {
            return Reach.Call<bool>(this, "canPlantThisSeedHere", a0.ToString(), a3);
        }

        public bool paddyWaterCheck(global::StardewValley.GameLocation a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            return Reach.Call<bool>(this, "paddyWaterCheck", false);
        }

        public bool plant(int a0, int a1, int a2, global::StardewValley.Farmer a3, bool a4, global::StardewValley.GameLocation a5)
        {
            return Reach.Call<bool>(this, "plant", a0.ToString(), a3, a4);
        }

        public void destroyCrop(global::Microsoft.Xna.Framework.Vector2 a0, bool a1, global::StardewValley.GameLocation a2)
        {
            Reach.Call(this, "destroyCrop", a1);
        }

        public void updateNeighbors(global::StardewValley.GameLocation a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            Reach.Call(this, "updateNeighbors", a0, a1);
        }
    }

    public abstract class HudMessageFacade : global::StardewValley.HUDMessage, IRewriteFacade
    {
        private HudMessageFacade() { }

        public static global::StardewValley.HUDMessage Constructor(string a0, global::Microsoft.Xna.Framework.Color a1, float a2)
        {
            var message = Reach.New<global::StardewValley.HUDMessage>(a0, a2); return message;
        }

        public static global::StardewValley.HUDMessage Constructor(string a0, global::Microsoft.Xna.Framework.Color a1, float a2, bool a3)
        {
            var message = Reach.New<global::StardewValley.HUDMessage>(a0, a2); return message;
        }

        public static global::StardewValley.HUDMessage Constructor(string a0, bool a1)
        {
            var message = Reach.New<global::StardewValley.HUDMessage>(a0); if (a1) Reach.Set(message, "achievement", true); return message;
        }

        public static global::StardewValley.HUDMessage Constructor(string a0, int a1, bool a2, global::Microsoft.Xna.Framework.Color a3, global::StardewValley.Item a4)
        {
            var message = Reach.New<global::StardewValley.HUDMessage>(a0); Reach.Set(message, "number", a1); Reach.Set(message, "messageSubject", a4); return message;
        }

        public static global::StardewValley.HUDMessage Constructor(string a0, string a1)
        {
            var message = Reach.New<global::StardewValley.HUDMessage>(a0); Reach.Set(message, "type", a1); return message;
        }

        public string Message
        {
            get { return Reach.Get<string>(this, "message"); }
            set { Reach.Set(this, "message", value); }
        }
    }

    public abstract class IClickableMenuFacade : global::StardewValley.Menus.IClickableMenu, IRewriteFacade
    {
        private IClickableMenuFacade() { }

        public static void drawHoverText(global::Microsoft.Xna.Framework.Graphics.SpriteBatch a0, string a1, global::Microsoft.Xna.Framework.Graphics.SpriteFont a2, int a3, int a4, int a5, string a6, int a7, string[] a8, global::StardewValley.Item a9, int a10, int a11, int a12, int a13, int a14, float a15, global::StardewValley.CraftingRecipe a16, global::System.Collections.Generic.IList<global::StardewValley.Item> a17)
        {
            Reach.Call(Reach.Find("StardewValley.Menus.IClickableMenu"), "drawHoverText", a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11 < 0 ? null : a11.ToString(), a12, a13, a14, a15, a16, a17);
        }

        public static void drawHoverText(global::Microsoft.Xna.Framework.Graphics.SpriteBatch a0, global::System.Text.StringBuilder a1, global::Microsoft.Xna.Framework.Graphics.SpriteFont a2, int a3, int a4, int a5, string a6, int a7, string[] a8, global::StardewValley.Item a9, int a10, int a11, int a12, int a13, int a14, float a15, global::StardewValley.CraftingRecipe a16, global::System.Collections.Generic.IList<global::StardewValley.Item> a17)
        {
            Reach.Call(Reach.Find("StardewValley.Menus.IClickableMenu"), "drawHoverText", a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11 < 0 ? null : a11.ToString(), a12, a13, a14, a15, a16, a17);
        }

        public static void drawToolTip(global::Microsoft.Xna.Framework.Graphics.SpriteBatch a0, string a1, string a2, global::StardewValley.Item a3, bool a4, int a5, int a6, int a7, int a8, global::StardewValley.CraftingRecipe a9, int a10)
        {
            Reach.Call(Reach.Find("StardewValley.Menus.IClickableMenu"), "drawToolTip", a0, a1, a2, a3, a4, a5, a6, a7 < 0 ? null : a7.ToString(), a8, a9, a10);
        }
    }

    public class ImplicitConversionOperatorsFacade : IRewriteFacade
    {
        private ImplicitConversionOperatorsFacade() { }

        public static bool NetBool_ToBool(global::Netcode.NetBool a0)
        {
            return Reach.Get<bool>(a0, "Value");
        }

        public static int NetDirection_ToInt(global::StardewValley.Network.NetDirection a0)
        {
            return Reach.Get<int>(a0, "Value");
        }

        public static int NetInt_ToInt(global::Netcode.NetInt a0)
        {
            return Reach.Get<int>(a0, "Value");
        }

        public static string NetString_ToString(global::Netcode.NetString a0)
        {
            return Reach.Get<string>(a0, "Value");
        }
    }

    public abstract class IslandWestFacade : global::StardewValley.Locations.IslandWest, IRewriteFacade
    {
        private IslandWestFacade() { }

        public void showShipment(global::StardewValley.Object a0, bool a1)
        {
            Reach.Call(this, "showShipment", a0, a1);
        }
    }

    public abstract class ItemFacade : global::StardewValley.Item, IRewriteFacade
    {
        private ItemFacade() { }

        public virtual bool canBePlacedHere(global::StardewValley.GameLocation a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            return Reach.Call<bool>(this, "canBePlacedHere", a0, a1);
        }
    }

    public abstract class ItemQueryContextFacade : global::StardewValley.Internal.ItemQueryContext, IRewriteFacade
    {
        private ItemQueryContextFacade() { }

        public static global::StardewValley.Internal.ItemQueryContext Constructor(global::StardewValley.GameLocation a0, global::StardewValley.Farmer a1, global::System.Random a2)
        {
            return Reach.New<global::StardewValley.Internal.ItemQueryContext>(a0, a1, a2);
        }

        public static global::StardewValley.Internal.ItemQueryContext Constructor(global::StardewValley.Internal.ItemQueryContext a0)
        {
            return Reach.New<global::StardewValley.Internal.ItemQueryContext>(a0);
        }
    }

    public abstract class JunimoHutFacade : global::StardewValley.Buildings.JunimoHut, IRewriteFacade
    {
        private JunimoHutFacade() { }

        public global::Netcode.NetRef<global::StardewValley.Objects.Chest> output
        {
            get { return new global::Netcode.NetRef<global::StardewValley.Objects.Chest>(Reach.Call<global::StardewValley.Objects.Chest>(this, "GetOutputChest")); }
        }
    }

    public abstract class LargeTerrainFeatureFacade : global::StardewValley.TerrainFeatures.LargeTerrainFeature, IRewriteFacade
    {
        private LargeTerrainFeatureFacade() { }

        public global::Netcode.NetVector2 tilePosition
        {
            get { return Reach.Get<global::Netcode.NetVector2>(this, "netTilePosition"); }
        }
    }

    public abstract class LayerFacade : global::xTile.Layers.Layer, IRewriteFacade
    {
        private LayerFacade() { }

        public void Draw(global::xTile.Display.IDisplayDevice a0, global::xTile.Dimensions.Rectangle a1, global::xTile.Dimensions.Location a2, bool a3, int a4)
        {
            Reach.Call(this, "Draw", a0, a1, a2, a3, a4);
        }
    }

    public abstract class LibraryMuseumFacade : global::StardewValley.Locations.LibraryMuseum, IRewriteFacade
    {
        private LibraryMuseumFacade() { }

        public bool museumAlreadyHasArtifact(int a0)
        {
            return Reach.Call<bool>(Reach.Find("StardewValley.Locations.LibraryMuseum"), "HasDonatedArtifact", a0.ToString());
        }
    }

    public abstract class LightSourceFacade : global::StardewValley.LightSource, IRewriteFacade
    {
        private LightSourceFacade() { }

        public static global::StardewValley.LightSource Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1, float a2, global::Microsoft.Xna.Framework.Color a3, global::StardewValley.LightSource.LightContext a4, long a5)
        {
            return Reach.New<global::StardewValley.LightSource>(System.Guid.NewGuid().ToString(), a0, a1, a2, a3, a4, a5);
        }

        public static global::StardewValley.LightSource Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1, float a2, global::Microsoft.Xna.Framework.Color a3, int a4, global::StardewValley.LightSource.LightContext a5, long a6)
        {
            var light = Reach.New<global::StardewValley.LightSource>(a4.ToString(), a0, a1, a2, a3, a5, a6); return light;
        }

        public static global::StardewValley.LightSource Constructor(int a0, global::Microsoft.Xna.Framework.Vector2 a1, float a2, global::StardewValley.LightSource.LightContext a3, long a4)
        {
            return Reach.New<global::StardewValley.LightSource>(System.Guid.NewGuid().ToString(), a0, a1, a2, global::Microsoft.Xna.Framework.Color.Black, a3, a4);
        }
    }

    public abstract class LocalizedContentManagerFacade : global::StardewValley.LocalizedContentManager, IRewriteFacade
    {
        private LocalizedContentManagerFacade() { }

        public string LanguageCodeString(global::StardewValley.LocalizedContentManager.LanguageCode a0)
        {
            return Reach.Call<string>(this, "LanguageCodeString", a0);
        }
    }
}
