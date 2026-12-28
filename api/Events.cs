using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StardewModdingAPI.Events
{
    public enum EventPriority { Low = -1000, Normal = 0, High = 1000 }

    [AttributeUsage(AttributeTargets.Method)]
    public class EventPriorityAttribute : Attribute
    {
        public EventPriority Priority { get; }

        public EventPriorityAttribute(EventPriority priority)
        {
            Priority = priority;
        }
    }

    public class RenderingEventArgs : EventArgs { public SpriteBatch SpriteBatch => Game.SpriteBatch; }
    public class RenderingHudEventArgs : EventArgs { public SpriteBatch SpriteBatch => Game.SpriteBatch; }
    public class RenderedHudEventArgs : EventArgs { public SpriteBatch SpriteBatch => Game.SpriteBatch; }
    public class RenderingActiveMenuEventArgs : EventArgs { public SpriteBatch SpriteBatch => Game.SpriteBatch; }
    public class RenderedActiveMenuEventArgs : EventArgs { public SpriteBatch SpriteBatch => Game.SpriteBatch; }
    public class MenuChangedEventArgs : EventArgs
    {
        public StardewValley.Menus.IClickableMenu OldMenu { get; internal set; }
        public StardewValley.Menus.IClickableMenu NewMenu { get; internal set; }
    }

    public class GameLaunchedEventArgs : EventArgs { }
    public class SaveLoadedEventArgs : EventArgs { }
    public class DayStartedEventArgs : EventArgs { }
    public class DayEndingEventArgs : EventArgs { }
    public class SavingEventArgs : EventArgs { }
    public class SavedEventArgs : EventArgs { }
    public class ReturnedToTitleEventArgs : EventArgs { }

    public class UpdateTickingEventArgs : EventArgs
    {
        public uint Ticks => Clock.Ticks;
        public bool IsOneSecond => IsMultipleOf(60);
        public bool IsMultipleOf(uint number) => Ticks % number == 0;
    }

    public class UpdateTickedEventArgs : EventArgs
    {
        public uint Ticks => Clock.Ticks;
        public bool IsOneSecond => IsMultipleOf(60);
        public bool IsMultipleOf(uint number) => Ticks % number == 0;
    }

    public class UnvalidatedUpdateTickingEventArgs : EventArgs
    {
        public uint Ticks => Clock.Ticks;
        public bool IsOneSecond => IsMultipleOf(60);
        public bool IsMultipleOf(uint number) => Ticks % number == 0;
    }

    public class UnvalidatedUpdateTickedEventArgs : EventArgs
    {
        public uint Ticks => Clock.Ticks;
        public bool IsOneSecond => IsMultipleOf(60);
        public bool IsMultipleOf(uint number) => Ticks % number == 0;
    }

    public class OneSecondUpdateTickingEventArgs : EventArgs
    {
        public uint Ticks => Clock.Ticks;
        public bool IsMultipleOf(uint number) => Ticks % number == 0;
    }

    public class OneSecondUpdateTickedEventArgs : EventArgs
    {
        public uint Ticks => Clock.Ticks;
        public bool IsMultipleOf(uint number) => Ticks % number == 0;
    }

    // notes what was going on whenever a frame takes far too long
    internal static class Stutter
    {
        private static long last, mods, worst;
        private static System.Reflection.MethodInfo slowest;
        private static int young, old, lines;

        internal static void Add(System.Reflection.MethodInfo handler, long ticks)
        {
            mods += ticks;
            if (ticks <= worst) return;
            worst = ticks;
            slowest = handler;
        }

        internal static void Frame(bool playing)
        {
            var now = System.Diagnostics.Stopwatch.GetTimestamp();
            var scale = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            var taken = (now - last) * scale;
            var minor = GC.CollectionCount(0);
            var major = GC.CollectionCount(1);
            // over two seconds means the game was paused or loading, not stuttering
            if (playing && last != 0 && taken > 50 && taken < 2000 && lines < 80)
            {
                lines++;
                var owner = slowest == null ? null : Loader.OwnerOf(slowest.DeclaringType.Assembly);
                Log.Write("Stutter " + (int)taken + " ms: memory cleanups " + (minor - young) + " small, " + (major - old)
                    + " large; mod events " + (int)(mods * scale) + " ms"
                    + (owner == null ? "" : ", slowest " + owner.ModManifest.Name + " " + (int)(worst * scale) + " ms"));
            }
            last = now;
            young = minor;
            old = major;
            mods = 0;
            worst = 0;
            slowest = null;
        }
    }

    internal static class Clock
    {
        internal static uint Ticks;
    }

    public class TimeChangedEventArgs : EventArgs
    {
        public int OldTime { get; internal set; }
        public int NewTime { get; internal set; }
    }

    public class ButtonPressedEventArgs : EventArgs
    {
        public SButton Button { get; internal set; }
        public ICursorPosition Cursor { get; internal set; }
        public bool IsSuppressed() => InputState.IsSuppressed(Button);
        public bool IsSuppressed(SButton button) => InputState.IsSuppressed(button);
        public bool IsDown(SButton button) => InputState.IsDown(button);
    }

    public class ButtonReleasedEventArgs : EventArgs
    {
        public SButton Button { get; internal set; }
        public ICursorPosition Cursor { get; internal set; }
        public bool IsSuppressed() => InputState.IsSuppressed(Button);
        public bool IsSuppressed(SButton button) => InputState.IsSuppressed(button);
        public bool IsDown(SButton button) => InputState.IsDown(button);
    }

    public class ButtonsChangedEventArgs : EventArgs
    {
        public IEnumerable<SButton> Pressed { get; internal set; }
        public IEnumerable<SButton> Held { get; internal set; }
        public IEnumerable<SButton> Released { get; internal set; }
        public ICursorPosition Cursor { get; internal set; }
    }

    public class MouseWheelScrolledEventArgs : EventArgs
    {
        public int OldValue { get; internal set; }
        public int NewValue { get; internal set; }
        public int Delta => NewValue - OldValue;
        public ICursorPosition Position { get; internal set; }
    }

    public class WindowResizedEventArgs : EventArgs
    {
        public Point OldSize { get; internal set; }
        public Point NewSize { get; internal set; }
    }

    public class AssetsInvalidatedEventArgs : EventArgs
    {
        public IReadOnlySet<IAssetName> Names { get; internal set; }
        public IReadOnlySet<IAssetName> NamesWithoutLocale { get; internal set; }
    }

    public interface IModEvents
    {
        IDisplayEvents Display { get; }
        IGameLoopEvents GameLoop { get; }
        IInputEvents Input { get; }
        IContentEvents Content { get; }
        IMultiplayerEvents Multiplayer { get; }
        IPlayerEvents Player { get; }
        IWorldEvents World { get; }
        ISpecializedEvents Specialized { get; }
    }

    public interface IDisplayEvents
    {
        event EventHandler<MenuChangedEventArgs> MenuChanged;
        event EventHandler<RenderingEventArgs> Rendering;
        event EventHandler<RenderingHudEventArgs> RenderingHud;
        event EventHandler<RenderedHudEventArgs> RenderedHud;
        event EventHandler<RenderingActiveMenuEventArgs> RenderingActiveMenu;
        event EventHandler<RenderedActiveMenuEventArgs> RenderedActiveMenu;
        event EventHandler<WindowResizedEventArgs> WindowResized;
        event EventHandler<RenderingWorldEventArgs> RenderingWorld;
        event EventHandler<RenderedWorldEventArgs> RenderedWorld;
        event EventHandler<RenderedEventArgs> Rendered;
        event EventHandler<RenderingStepEventArgs> RenderingStep;
        event EventHandler<RenderedStepEventArgs> RenderedStep;
    }

    public interface IGameLoopEvents
    {
        event EventHandler<GameLaunchedEventArgs> GameLaunched;
        event EventHandler<UpdateTickingEventArgs> UpdateTicking;
        event EventHandler<UpdateTickedEventArgs> UpdateTicked;
        event EventHandler<OneSecondUpdateTickingEventArgs> OneSecondUpdateTicking;
        event EventHandler<OneSecondUpdateTickedEventArgs> OneSecondUpdateTicked;
        event EventHandler<SavingEventArgs> Saving;
        event EventHandler<SavedEventArgs> Saved;
        event EventHandler<SaveLoadedEventArgs> SaveLoaded;
        event EventHandler<DayStartedEventArgs> DayStarted;
        event EventHandler<DayEndingEventArgs> DayEnding;
        event EventHandler<TimeChangedEventArgs> TimeChanged;
        event EventHandler<ReturnedToTitleEventArgs> ReturnedToTitle;
        event EventHandler<SaveCreatingEventArgs> SaveCreating;
        event EventHandler<SaveCreatedEventArgs> SaveCreated;
    }

    public interface IInputEvents
    {
        event EventHandler<ButtonPressedEventArgs> ButtonPressed;
        event EventHandler<ButtonReleasedEventArgs> ButtonReleased;
        event EventHandler<ButtonsChangedEventArgs> ButtonsChanged;
        event EventHandler<MouseWheelScrolledEventArgs> MouseWheelScrolled;
        event EventHandler<CursorMovedEventArgs> CursorMoved;
    }

    public interface IContentEvents
    {
        event EventHandler<AssetRequestedEventArgs> AssetRequested;
        event EventHandler<AssetReadyEventArgs> AssetReady;
        event EventHandler<AssetsInvalidatedEventArgs> AssetsInvalidated;
        event EventHandler<LocaleChangedEventArgs> LocaleChanged;
    }

    public interface ISpecializedEvents
    {
        event EventHandler<UnvalidatedUpdateTickingEventArgs> UnvalidatedUpdateTicking;
        event EventHandler<UnvalidatedUpdateTickedEventArgs> UnvalidatedUpdateTicked;
        event EventHandler<LoadStageChangedEventArgs> LoadStageChanged;
    }

    internal partial class ModEvents : IModEvents, IDisplayEvents, IGameLoopEvents, IInputEvents, IContentEvents, ISpecializedEvents
    {
        internal static readonly ModEvents Shared = new ModEvents();

        public IDisplayEvents Display => this;
        public IGameLoopEvents GameLoop => this;
        public IInputEvents Input => this;
        public IContentEvents Content => this;
        public ISpecializedEvents Specialized => this;

        public event EventHandler<MenuChangedEventArgs> MenuChanged;
        public event EventHandler<RenderingEventArgs> Rendering;
        public event EventHandler<RenderingHudEventArgs> RenderingHud;
        public event EventHandler<RenderedHudEventArgs> RenderedHud;
        public event EventHandler<RenderingActiveMenuEventArgs> RenderingActiveMenu;
        public event EventHandler<RenderedActiveMenuEventArgs> RenderedActiveMenu;
        public event EventHandler<WindowResizedEventArgs> WindowResized;
        public event EventHandler<GameLaunchedEventArgs> GameLaunched;
        public event EventHandler<UpdateTickingEventArgs> UpdateTicking;
        public event EventHandler<UpdateTickedEventArgs> UpdateTicked;
        public event EventHandler<OneSecondUpdateTickingEventArgs> OneSecondUpdateTicking;
        public event EventHandler<OneSecondUpdateTickedEventArgs> OneSecondUpdateTicked;
        public event EventHandler<SavingEventArgs> Saving;
        public event EventHandler<SavedEventArgs> Saved;
        public event EventHandler<SaveLoadedEventArgs> SaveLoaded;
        public event EventHandler<DayStartedEventArgs> DayStarted;
        public event EventHandler<DayEndingEventArgs> DayEnding;
        public event EventHandler<TimeChangedEventArgs> TimeChanged;
        public event EventHandler<ReturnedToTitleEventArgs> ReturnedToTitle;
        public event EventHandler<ButtonPressedEventArgs> ButtonPressed;
        public event EventHandler<ButtonReleasedEventArgs> ButtonReleased;
        public event EventHandler<ButtonsChangedEventArgs> ButtonsChanged;
        public event EventHandler<MouseWheelScrolledEventArgs> MouseWheelScrolled;
        public event EventHandler<UnvalidatedUpdateTickingEventArgs> UnvalidatedUpdateTicking;
        public event EventHandler<UnvalidatedUpdateTickedEventArgs> UnvalidatedUpdateTicked;
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Delegate, Delegate[]> lists =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Delegate, Delegate[]>();
        private static readonly System.Collections.Generic.HashSet<(System.Reflection.MethodInfo, Type)> failures =
            new System.Collections.Generic.HashSet<(System.Reflection.MethodInfo, Type)>();

        private static void Raise<T>(EventHandler<T> handlers, T args)
        {
            if (handlers == null) return;
            // the list is only rebuilt when a mod adds or removes a handler
            var list = lists.GetValue(handlers, key => key.GetInvocationList());
            foreach (EventHandler<T> handler in list)
            {
                var started = System.Diagnostics.Stopwatch.GetTimestamp();
                try
                {
                    handler(null, args);
                }
                catch (Exception e)
                {
                    // describing an exception is slow, so only do it the first time
                    if (failures.Add((handler.Method, e.GetType()))) Log.Write(typeof(T).Name + " failed: " + e);
                }
                Stutter.Add(handler.Method, System.Diagnostics.Stopwatch.GetTimestamp() - started);
            }
        }

        internal void OnMenuChanged(object before, object after) => Raise(MenuChanged, new MenuChangedEventArgs
        {
            OldMenu = (StardewValley.Menus.IClickableMenu)before,
            NewMenu = (StardewValley.Menus.IClickableMenu)after
        });
        internal void OnRendering() => Raise(Rendering, new RenderingEventArgs());
        internal void OnRenderingHud() => Raise(RenderingHud, new RenderingHudEventArgs());
        internal void OnRenderedHud() => Raise(RenderedHud, new RenderedHudEventArgs());
        internal void OnRenderingActiveMenu() => Raise(RenderingActiveMenu, new RenderingActiveMenuEventArgs());
        internal void OnRenderedActiveMenu() => Raise(RenderedActiveMenu, new RenderedActiveMenuEventArgs());
        internal void OnGameLaunched() => Raise(GameLaunched, new GameLaunchedEventArgs());
        internal void OnUpdateTicking() => Raise(UpdateTicking, new UpdateTickingEventArgs());
        internal void OnUpdateTicked() => Raise(UpdateTicked, new UpdateTickedEventArgs());
        internal void OnOneSecondUpdateTicking() => Raise(OneSecondUpdateTicking, new OneSecondUpdateTickingEventArgs());
        internal void OnOneSecondUpdateTicked() => Raise(OneSecondUpdateTicked, new OneSecondUpdateTickedEventArgs());
        internal void OnSaving() => Raise(Saving, new SavingEventArgs());
        internal void OnSaved() => Raise(Saved, new SavedEventArgs());
        internal void OnSaveLoaded() => Raise(SaveLoaded, new SaveLoadedEventArgs());
        internal void OnDayStarted() => Raise(DayStarted, new DayStartedEventArgs());
        internal void OnDayEnding() => Raise(DayEnding, new DayEndingEventArgs());
        internal void OnReturnedToTitle() => Raise(ReturnedToTitle, new ReturnedToTitleEventArgs());
        internal void OnUnvalidatedUpdateTicking() => Raise(UnvalidatedUpdateTicking, new UnvalidatedUpdateTickingEventArgs());
        internal void OnUnvalidatedUpdateTicked() => Raise(UnvalidatedUpdateTicked, new UnvalidatedUpdateTickedEventArgs());
        internal void OnTimeChanged(int before, int after) => Raise(TimeChanged, new TimeChangedEventArgs { OldTime = before, NewTime = after });
        internal void OnButtonPressed(SButton button) => Raise(ButtonPressed, new ButtonPressedEventArgs { Button = button, Cursor = InputState.Cursor });
        internal void OnButtonReleased(SButton button) => Raise(ButtonReleased, new ButtonReleasedEventArgs { Button = button, Cursor = InputState.Cursor });
        internal void OnButtonsChanged(SButton[] pressed, SButton[] held, SButton[] released) => Raise(ButtonsChanged, new ButtonsChangedEventArgs { Pressed = pressed, Held = held, Released = released, Cursor = InputState.Cursor });
        internal void OnMouseWheelScrolled(int before, int after) => Raise(MouseWheelScrolled, new MouseWheelScrolledEventArgs { OldValue = before, NewValue = after, Position = InputState.Cursor });
        internal void OnWindowResized(Point before, Point after) => Raise(WindowResized, new WindowResizedEventArgs { OldSize = before, NewSize = after });
    }
}
