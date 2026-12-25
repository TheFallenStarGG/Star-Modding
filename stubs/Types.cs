using System;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace StardewValley
{
    public struct InputButton
    {
        public InputButton(Keys key) { }
        public InputButton(bool mouseLeft) { }
    }

    public class InputState
    {
        public virtual KeyboardState GetKeyboardState() => default;
    }

    public class WorldDate
    {
        protected WorldDate() { }
        public WorldDate(int year, Season season, int dayOfMonth) { }
    }

    public class LocalizedContentManager : ContentManager
    {
        public enum LanguageCode { en }

        public LocalizedContentManager(IServiceProvider serviceProvider, string rootDirectory) : base(serviceProvider, rootDirectory) { }

        protected LocalizedContentManager() : base(null, null) { }

        public static LanguageCode CurrentLanguageCode => throw null;
        public static string LanguageCodeString(LanguageCode code) => throw null;
        public override T Load<T>(string assetName) => throw null;
        public virtual T Load<T>(string assetName, LanguageCode language) => throw null;
        public virtual bool DoesAssetExist<T>(string assetName) => throw null;
        public virtual LocalizedContentManager CreateTemporary() => throw null;
    }

    public class Farmer { }
    public class GameLocation { }
    public class Item { }
    public class NPC { }
    public class Object { }
    public class Debris { }
}

namespace StardewValley.Buildings
{
    public class Building { }
    public class JunimoHut { }
    public class ShippingBin { }
}

namespace StardewValley.Menus
{
    public class IClickableMenu { }
    public class MenuWithInventory : IClickableMenu { }
    public class BuffsDisplay { }
    public class CarpenterMenu { }
    public class DialogueBox { }
    public class DiscreteColorPicker { }
    public class ProfileMenu { }
    public class ShopMenu { }
}

namespace StardewValley.Objects
{
    public class Chest { }
    public class Furniture { }
    public class BedFurniture { }
    public class Boots { }
    public class BreakableContainer { }
    public class Cask { }
    public class Clothing { }
    public class ColoredObject { }
    public class CrabPot { }
    public class FishTankFurniture { }
    public class Hat { }
    public class Ring { }
    public class Sign { }
    public class StorageFurniture { }
    public class TV { }
    public class Wallpaper { }
}

namespace StardewValley.TerrainFeatures
{
    public class TerrainFeature { }
    public class Bush { }
    public class FruitTree { }
    public class GiantCrop { }
    public class HoeDirt { }
    public class ResourceClump { }
    public class Tree { }
    public class LargeTerrainFeature { }
}

namespace StardewValley.Events
{
    public interface FarmEvent { }
}

namespace StardewValley.Mods
{
    using StardewValley.Events;
    using StardewValley.Menus;

    public enum RenderSteps { FullScene }

    public class ModHooks
    {
        public virtual void OnGame1_PerformTenMinuteClockUpdate(Action action) { }
        public virtual void OnGame1_NewDayAfterFade(Action action) { }
        public virtual void OnGame1_ShowEndOfNightStuff(Action action) { }
        public virtual void OnGame1_UpdateControlInput(ref KeyboardState keyboardState, ref MouseState mouseState, ref GamePadState gamePadState, Action action) { }
        public virtual void OnGameLocation_ResetForPlayerEntry(GameLocation location, Action action) { }
        public virtual bool OnGameLocation_CheckAction(GameLocation location, xTile.Dimensions.Location tileLocation, xTile.Dimensions.Rectangle viewport, Farmer who, Func<bool> action) => false;
        public virtual FarmEvent OnUtility_PickFarmEvent(Func<FarmEvent> action) => null;
        public virtual void AfterNewDayBarrier(string barrierId) { }
        public virtual void CreatedInitialLocations() { }
        public virtual void SaveAddedLocations() { }
        public virtual bool OnRendering(RenderSteps step, SpriteBatch sb, GameTime time, RenderTarget2D targetScreen) => true;
        public virtual void OnRendered(RenderSteps step, SpriteBatch sb, GameTime time, RenderTarget2D targetScreen) { }
        public virtual bool TryDrawMenu(IClickableMenu menu, Action drawMenuAction) => true;
        public virtual Task StartTask(Task task, string id) => null;
        public virtual Task<T> StartTask<T>(Task<T> task, string id) => null;
    }
}

namespace StardewValley
{
    public class AnimalHouse { }
    public class AnimatedSprite { }
    public class Buff { }
    public class Character { }
    public class CraftingRecipe { }
    public class Crop { }
    public class DelayedAction { }
    public class Dialogue { }
    public class Event { }
    public class Farm { }
    public class FarmAnimal { }
    public class FarmerRenderer { }
    public class FarmerTeam { }
    public class Fence { }
    public class Game1 { }
    public class HUDMessage { }
    public class ItemStockInformation { }
    public class LightSource { public enum LightContext { None } }
    public class Multiplayer { }
    public class Response { }
    public class Stats { }
    public class TemporaryAnimatedSprite { }
    public class Tool { }
    public class Utility { }
    public interface ISalable { }
    public class DisposableList<T> { }
    public class SerializableDictionary<TKey, TValue> { }
    public class SerializableDictionaryWithCaseInsensitiveKeys<T> { }
}

namespace StardewValley.Audio
{
    public enum SoundContext { Default }
}

namespace StardewValley.BellsAndWhistles
{
    public class Butterfly { }
    public class SpriteText { public enum ScrollTextAlignment { Left } }
}

namespace StardewValley.Internal
{
    public class ItemQueryContext { }
}

namespace StardewValley.Locations
{
    public class BoatTunnel { }
    public class Forest { }
    public class IslandWest { }
    public class LibraryMuseum { }
    public class MineShaft { }
}

namespace StardewValley.Minigames
{
    public class AbigailGame { }
}

namespace StardewValley.Network
{
    public class NetDirection { }
    public class NetWorldState { }
    public class OverlaidDictionary { }
    public class NetPausableField<TValue, TField, TBaseField>
        where TField : global::Netcode.NetFieldBase<TValue, TField>, new()
        where TBaseField : global::Netcode.NetFieldBase<TValue, TBaseField>, new()
    { }
}

namespace StardewValley.Pathfinding
{
    public class PathFindController
    {
        public delegate void endBehavior();
        public delegate bool isAtEnd();
    }
}

namespace StardewValley.Projectiles
{
    public class DebuffingProjectile { }
    public class Projectile { }
    public class BasicProjectile
    {
        public delegate void onCollisionBehavior();
    }
}

namespace StardewValley.Quests
{
    public class Quest { }
}

namespace StardewValley.Tools
{
    public class FishingRod { }
    public class MeleeWeapon { }
    public class Slingshot { }
    public class WateringCan { }
}

namespace StardewValley.WorldMaps
{
    public class MapAreaPosition { }
}

namespace Netcode
{
    public interface INetSerializable { }
    public class NetFieldBase<T, TSelf> where TSelf : NetFieldBase<T, TSelf> { }
    public class NetBool : NetFieldBase<bool, NetBool> { public NetBool() { } public NetBool(bool value) { } }
    public class NetInt : NetFieldBase<int, NetInt> { }
    public class NetIntDelta : NetFieldBase<int, NetIntDelta> { public NetIntDelta() { } public NetIntDelta(int value) { } }
    public class NetLong : NetFieldBase<long, NetLong> { }
    public class NetString : NetFieldBase<string, NetString> { public NetString() { } public NetString(string value) { } }
    public class NetVector2 { }
    public class NetFields { }
    public class NetRef<T> { public NetRef() { } public NetRef(T value) { } }
    public class NetCollection<T> { }
    public class NetObjectList<T> { }
}
