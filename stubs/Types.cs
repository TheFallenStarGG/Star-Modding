using System;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace StardewValley
{
    public enum Season { Spring, Summer, Fall, Winter }

    public struct InputButton
    {
        public InputButton(Keys key) { }
        public InputButton(bool mouseLeft) { }
    }

    public class WorldDate
    {
        public WorldDate(int year, Season season, int dayOfMonth) { }
    }

    public class LocalizedContentManager : ContentManager
    {
        public enum LanguageCode { en }

        public LocalizedContentManager(IServiceProvider serviceProvider, string rootDirectory) : base(serviceProvider, rootDirectory) { }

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
}

namespace StardewValley.Menus
{
    public class IClickableMenu { }
}

namespace StardewValley.Objects
{
    public class Chest { }
    public class Furniture { }
}

namespace StardewValley.TerrainFeatures
{
    public class TerrainFeature { }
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
