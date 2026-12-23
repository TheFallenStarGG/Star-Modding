using System;
using System.Collections.Generic;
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
    public class MenuChangedEventArgs : EventArgs { }
    public class GameLaunchedEventArgs : EventArgs { }
    public class UpdateTickedEventArgs : EventArgs { }
    public class SaveLoadedEventArgs : EventArgs { }
    public class DayStartedEventArgs : EventArgs { }
    public class ReturnedToTitleEventArgs : EventArgs { }
    public class ButtonsChangedEventArgs : EventArgs { }

    public class ButtonPressedEventArgs : EventArgs
    {
        public SButton Button { get; internal set; }
    }

    public class AssetsInvalidatedEventArgs : EventArgs
    {
        public IReadOnlySet<IAssetName> NamesWithoutLocale { get; internal set; }
    }

    public interface IModEvents
    {
        IDisplayEvents Display { get; }
        IGameLoopEvents GameLoop { get; }
        IInputEvents Input { get; }
        IContentEvents Content { get; }
    }

    public interface IDisplayEvents
    {
        event EventHandler<MenuChangedEventArgs> MenuChanged;
        event EventHandler<RenderingEventArgs> Rendering;
        event EventHandler<RenderingHudEventArgs> RenderingHud;
        event EventHandler<RenderedHudEventArgs> RenderedHud;
        event EventHandler<RenderingActiveMenuEventArgs> RenderingActiveMenu;
        event EventHandler<RenderedActiveMenuEventArgs> RenderedActiveMenu;
    }

    public interface IGameLoopEvents
    {
        event EventHandler<GameLaunchedEventArgs> GameLaunched;
        event EventHandler<UpdateTickedEventArgs> UpdateTicked;
        event EventHandler<SaveLoadedEventArgs> SaveLoaded;
        event EventHandler<DayStartedEventArgs> DayStarted;
        event EventHandler<ReturnedToTitleEventArgs> ReturnedToTitle;
    }

    public interface IInputEvents
    {
        event EventHandler<ButtonPressedEventArgs> ButtonPressed;
        event EventHandler<ButtonsChangedEventArgs> ButtonsChanged;
    }

    public interface IContentEvents
    {
        event EventHandler<AssetsInvalidatedEventArgs> AssetsInvalidated;
    }

    internal class ModEvents : IModEvents, IDisplayEvents, IGameLoopEvents, IInputEvents, IContentEvents
    {
        internal static readonly ModEvents Shared = new ModEvents();

        public IDisplayEvents Display => this;
        public IGameLoopEvents GameLoop => this;
        public IInputEvents Input => this;
        public IContentEvents Content => this;

        public event EventHandler<MenuChangedEventArgs> MenuChanged;
        public event EventHandler<RenderingEventArgs> Rendering;
        public event EventHandler<RenderingHudEventArgs> RenderingHud;
        public event EventHandler<RenderedHudEventArgs> RenderedHud;
        public event EventHandler<RenderingActiveMenuEventArgs> RenderingActiveMenu;
        public event EventHandler<RenderedActiveMenuEventArgs> RenderedActiveMenu;
        public event EventHandler<GameLaunchedEventArgs> GameLaunched;
        public event EventHandler<UpdateTickedEventArgs> UpdateTicked;
        public event EventHandler<SaveLoadedEventArgs> SaveLoaded;
        public event EventHandler<DayStartedEventArgs> DayStarted;
        public event EventHandler<ReturnedToTitleEventArgs> ReturnedToTitle;
        public event EventHandler<ButtonPressedEventArgs> ButtonPressed;
        public event EventHandler<ButtonsChangedEventArgs> ButtonsChanged;
        public event EventHandler<AssetsInvalidatedEventArgs> AssetsInvalidated
        {
            add { }
            remove { }
        }

        private static void Raise<T>(EventHandler<T> handlers, T args)
        {
            if (handlers == null) return;
            foreach (EventHandler<T> handler in handlers.GetInvocationList())
            {
                try
                {
                    handler(null, args);
                }
                catch (Exception e)
                {
                    Log.Once(typeof(T).Name + " failed: " + e);
                }
            }
        }

        internal void OnMenuChanged() => Raise(MenuChanged, new MenuChangedEventArgs());
        internal void OnRendering() => Raise(Rendering, new RenderingEventArgs());
        internal void OnRenderingHud() => Raise(RenderingHud, new RenderingHudEventArgs());
        internal void OnRenderedHud() => Raise(RenderedHud, new RenderedHudEventArgs());
        internal void OnRenderingActiveMenu() => Raise(RenderingActiveMenu, new RenderingActiveMenuEventArgs());
        internal void OnRenderedActiveMenu() => Raise(RenderedActiveMenu, new RenderedActiveMenuEventArgs());
        internal void OnGameLaunched() => Raise(GameLaunched, new GameLaunchedEventArgs());
        internal void OnUpdateTicked() => Raise(UpdateTicked, new UpdateTickedEventArgs());
        internal void OnSaveLoaded() => Raise(SaveLoaded, new SaveLoadedEventArgs());
        internal void OnDayStarted() => Raise(DayStarted, new DayStartedEventArgs());
        internal void OnReturnedToTitle() => Raise(ReturnedToTitle, new ReturnedToTitleEventArgs());
        internal void OnButtonPressed(SButton button) => Raise(ButtonPressed, new ButtonPressedEventArgs { Button = button });
        internal void OnButtonsChanged() => Raise(ButtonsChanged, new ButtonsChangedEventArgs());
    }
}
