using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI.Enums;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Events;
using StardewValley.Menus;
using StardewValley.Mods;

namespace StardewModdingAPI.Enums
{
    public enum LoadStage
    {
        None = 0,
        CreatedBasicInfo = 1,
        CreatedLocations = 2,
        CreatedSaveFile = 3,
        SaveParsed = 4,
        SaveLoadedBasicInfo = 5,
        SaveLoadedLocations = 6,
        Preloaded = 7,
        Loaded = 8,
        Ready = 9,
        CreatedInitialLocations = 10,
        SaveAddedLocations = 11,
        ReturningToTitle = 12
    }
}

namespace StardewModdingAPI.Utilities
{
    public class DelegatingModHooks : ModHooks
    {
        public ModHooks Parent { get; }

        public DelegatingModHooks(ModHooks modHooks)
        {
            Parent = modHooks;
        }

        public override void OnGame1_PerformTenMinuteClockUpdate(Action action) => Parent.OnGame1_PerformTenMinuteClockUpdate(action);
        public override void OnGame1_NewDayAfterFade(Action action) => Parent.OnGame1_NewDayAfterFade(action);
        public override void OnGame1_ShowEndOfNightStuff(Action action) => Parent.OnGame1_ShowEndOfNightStuff(action);

        public override void OnGame1_UpdateControlInput(ref KeyboardState keyboardState, ref MouseState mouseState, ref GamePadState gamePadState, Action action)
        {
            Parent.OnGame1_UpdateControlInput(ref keyboardState, ref mouseState, ref gamePadState, action);
        }

        public override void OnGameLocation_ResetForPlayerEntry(GameLocation location, Action action) => Parent.OnGameLocation_ResetForPlayerEntry(location, action);

        public override bool OnGameLocation_CheckAction(GameLocation location, xTile.Dimensions.Location tileLocation, xTile.Dimensions.Rectangle viewport, Farmer who, Func<bool> action)
        {
            return Parent.OnGameLocation_CheckAction(location, tileLocation, viewport, who, action);
        }

        public override FarmEvent OnUtility_PickFarmEvent(Func<FarmEvent> action) => Parent.OnUtility_PickFarmEvent(action);
        public override void AfterNewDayBarrier(string barrierId) => Parent.AfterNewDayBarrier(barrierId);
        public override void CreatedInitialLocations() => Parent.CreatedInitialLocations();
        public override void SaveAddedLocations() => Parent.SaveAddedLocations();

        public override bool OnRendering(RenderSteps step, SpriteBatch sb, GameTime time, RenderTarget2D targetScreen)
        {
            return Parent.OnRendering(step, sb, time, targetScreen);
        }

        public override void OnRendered(RenderSteps step, SpriteBatch sb, GameTime time, RenderTarget2D targetScreen)
        {
            Parent.OnRendered(step, sb, time, targetScreen);
        }

        public override bool TryDrawMenu(IClickableMenu menu, Action drawMenuAction) => Parent.TryDrawMenu(menu, drawMenuAction);
        public override Task StartTask(Task task, string id) => Parent.StartTask(task, id);
        public override Task<T> StartTask<T>(Task<T> task, string id) => Parent.StartTask<T>(task, id);
    }
}

namespace StardewModdingAPI
{
    internal static class Night
    {
        internal static bool DayEnded { get; private set; }

        internal static bool Saving { get; private set; }

        internal static void Begin()
        {
            if (!Context.IsWorldReady) return;
            DayEnded = true;
            ModEvents.Shared.OnDayEnding();
            Saving = Game.Get<bool>("saveOnNewDay");
        }

        internal static void Reset()
        {
            DayEnded = false;
            Saving = false;
        }
    }

    internal class StarModHooks : Utilities.DelegatingModHooks
    {
        internal StarModHooks(ModHooks parent) : base(parent)
        {
        }

        internal static void Install()
        {
            var main = Game.Assembly.GetType("StardewValley.Game1", true);
            var field = AccessTools.Field(main, "hooks") ?? throw new MissingFieldException("StardewValley.Game1", "hooks");
            field.SetValue(null, new StarModHooks((ModHooks)field.GetValue(null)));
        }

        public override void OnGame1_UpdateControlInput(ref KeyboardState keyboardState, ref MouseState mouseState, ref GamePadState gamePadState, Action action)
        {
            try
            {
                InputState.Override(ref keyboardState, ref mouseState, ref gamePadState);
            }
            catch (Exception e)
            {
                Log.Once("Input override failed: " + e);
            }
            base.OnGame1_UpdateControlInput(ref keyboardState, ref mouseState, ref gamePadState, action);
        }

        public override void OnGame1_NewDayAfterFade(Action action)
        {
            try
            {
                Night.Begin();
            }
            catch (Exception e)
            {
                Log.Once("Ending the day failed: " + e);
            }
            base.OnGame1_NewDayAfterFade(action);
        }

        public override void CreatedInitialLocations()
        {
            base.CreatedInitialLocations();
            LoadStages.Set(LoadStage.CreatedInitialLocations);
        }

        public override void SaveAddedLocations()
        {
            base.SaveAddedLocations();
            LoadStages.Set(LoadStage.SaveAddedLocations);
        }

        public override bool OnRendering(RenderSteps step, SpriteBatch sb, GameTime time, RenderTarget2D targetScreen)
        {
            ModEvents.Shared.OnRenderingStep(step, sb);
            return base.OnRendering(step, sb, time, targetScreen);
        }

        public override void OnRendered(RenderSteps step, SpriteBatch sb, GameTime time, RenderTarget2D targetScreen)
        {
            base.OnRendered(step, sb, time, targetScreen);
            ModEvents.Shared.OnRenderedStep(step, sb);
        }
    }

    internal static class LoadStages
    {
        private static LoadStage current;
        private static bool loading;

        internal static bool Creating { get; private set; }

        internal static void Set(LoadStage stage)
        {
            if (stage == current) return;
            var old = current;
            current = stage;
            ModEvents.Shared.OnLoadStageChanged(old, stage);
        }

        internal static void WorldClosed()
        {
            if (current == LoadStage.Loaded || current == LoadStage.Ready || current == LoadStage.ReturningToTitle) Set(LoadStage.None);
        }

        internal static void SaveFileCreated()
        {
            Creating = false;
            Set(LoadStage.CreatedSaveFile);
        }

        internal static void Install(Harmony harmony)
        {
            var main = Game.Assembly.GetType("StardewValley.Game1", true);
            foreach (var method in AccessTools.GetDeclaredMethods(main).Where(method => method.Name == "loadForNewGame"))
            {
                harmony.Patch(method, prefix: Hook(nameof(BeforeNewGame)), postfix: Hook(nameof(AfterNewGame)));
            }
            foreach (var method in AccessTools.GetDeclaredMethods(main).Where(method => method.Name == "CleanupReturningToTitle"))
            {
                harmony.Patch(method, prefix: Hook(nameof(BeforeTitle)));
            }
            var save = Game.Assembly.GetType("StardewValley.SaveGame", true);
            foreach (var method in AccessTools.GetDeclaredMethods(save).Where(method => method.Name == "getLoadEnumerator" && method.ReturnType == typeof(IEnumerator<int>)))
            {
                harmony.Patch(method, postfix: Hook(nameof(AfterLoad)));
            }
        }

        private static HarmonyMethod Hook(string name) => new HarmonyMethod(AccessTools.Method(typeof(LoadStages), name));

        private static void BeforeNewGame()
        {
            if (!loading) Creating = true;
            Set(loading ? LoadStage.SaveLoadedBasicInfo : LoadStage.CreatedBasicInfo);
        }

        private static void AfterNewGame()
        {
            if (!loading) Set(LoadStage.CreatedLocations);
        }

        private static void BeforeTitle()
        {
            Creating = false;
            loading = false;
            Set(LoadStage.ReturningToTitle);
        }

        private static void AfterLoad(ref IEnumerator<int> __result)
        {
            __result = Loading(__result);
        }

        private static IEnumerator<int> Loading(IEnumerator<int> load)
        {
            var save = Game.Assembly.GetType("StardewValley.SaveGame", true);
            var parsed = false;
            loading = true;
            Creating = false;
            while (load.MoveNext())
            {
                if (!parsed && (AccessTools.Field(save, "loaded")?.GetValue(null) ?? AccessTools.Property(save, "loaded")?.GetValue(null)) != null)
                {
                    parsed = true;
                    Set(LoadStage.SaveParsed);
                }
                yield return load.Current;
            }
            loading = false;
            Set(LoadStage.SaveLoadedLocations);
            Set(LoadStage.Preloaded);
        }
    }
}

namespace StardewModdingAPI.Events
{
    public class RenderingWorldEventArgs : EventArgs
    {
        public SpriteBatch SpriteBatch => Game.SpriteBatch;
    }

    public class RenderedWorldEventArgs : EventArgs
    {
        public SpriteBatch SpriteBatch => Game.SpriteBatch;
    }

    public class RenderedEventArgs : EventArgs
    {
        public SpriteBatch SpriteBatch => Game.SpriteBatch;
    }

    public class RenderingStepEventArgs : EventArgs
    {
        public RenderingStepEventArgs(RenderSteps step)
        {
            Step = step;
        }

        public RenderSteps Step { get; }
        public SpriteBatch SpriteBatch => Game.SpriteBatch;
    }

    public class RenderedStepEventArgs : EventArgs
    {
        public RenderedStepEventArgs(RenderSteps step)
        {
            Step = step;
        }

        public RenderSteps Step { get; }
        public SpriteBatch SpriteBatch => Game.SpriteBatch;
    }

    public class SaveCreatingEventArgs : EventArgs { }
    public class SaveCreatedEventArgs : EventArgs { }

    public class LoadStageChangedEventArgs : EventArgs
    {
        public LoadStageChangedEventArgs(LoadStage old, LoadStage current)
        {
            OldStage = old;
            NewStage = current;
        }

        public LoadStage OldStage { get; }
        public LoadStage NewStage { get; }
    }

    internal partial class ModEvents
    {
        public event EventHandler<RenderingWorldEventArgs> RenderingWorld;
        public event EventHandler<RenderedWorldEventArgs> RenderedWorld;
        public event EventHandler<RenderedEventArgs> Rendered;
        public event EventHandler<RenderingStepEventArgs> RenderingStep;
        public event EventHandler<RenderedStepEventArgs> RenderedStep;
        public event EventHandler<SaveCreatingEventArgs> SaveCreating;
        public event EventHandler<SaveCreatedEventArgs> SaveCreated;
        public event EventHandler<LoadStageChangedEventArgs> LoadStageChanged;

        // the game may or may not have a sprite batch open at a given step, so open one if needed
        private static void Batched(SpriteBatch batch, Action draw)
        {
            var opened = false;
            try
            {
                batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
                opened = true;
            }
            catch (InvalidOperationException)
            {
                // already open
            }
            try
            {
                draw();
            }
            finally
            {
                if (opened) batch.End();
            }
        }

        internal void OnRenderingStep(RenderSteps step, SpriteBatch batch)
        {
            var world = RenderingWorld != null && step.ToString() == "World";
            if (RenderingStep == null && !world) return;
            Batched(batch, () =>
            {
                Raise(RenderingStep, new RenderingStepEventArgs(step));
                if (world) Raise(RenderingWorld, new RenderingWorldEventArgs());
            });
        }

        internal void OnRenderedStep(RenderSteps step, SpriteBatch batch)
        {
            var name = RenderedWorld != null || Rendered != null ? step.ToString() : null;
            var world = RenderedWorld != null && name == "World";
            var scene = Rendered != null && name == "FullScene";
            if (RenderedStep == null && !world && !scene) return;
            Batched(batch, () =>
            {
                Raise(RenderedStep, new RenderedStepEventArgs(step));
                if (world) Raise(RenderedWorld, new RenderedWorldEventArgs());
                if (scene) Raise(Rendered, new RenderedEventArgs());
            });
        }

        internal void OnSaveCreating() => Raise(SaveCreating, new SaveCreatingEventArgs());
        internal void OnSaveCreated() => Raise(SaveCreated, new SaveCreatedEventArgs());
        internal void OnLoadStageChanged(LoadStage before, LoadStage after) => Raise(LoadStageChanged, new LoadStageChangedEventArgs(before, after));
    }
}
