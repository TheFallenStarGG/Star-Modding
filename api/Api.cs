using System;
using System.Collections.Generic;
using System.Linq;

namespace StardewModdingAPI
{
    public enum LogLevel { Trace, Debug, Info, Warn, Error, Alert }

    public enum SButton
    {
        None = 0, Tab = 9, Enter = 13, Escape = 27, Space = 32,
        D0 = 48, D1, D2, D3, D4, D5, D6, D7, D8, D9,
        A = 65, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        F1 = 112, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
        MouseLeft = 1000, MouseRight = 1001, MouseMiddle = 1002
    }

    public enum SButtonState { None, Pressed, Held, Released }

    public abstract class Mod : IDisposable
    {
        public IModHelper Helper { get; internal set; }
        public IMonitor Monitor { get; internal set; }
        public IManifest ModManifest { get; internal set; }

        public abstract void Entry(IModHelper helper);

        public virtual object GetApi()
        {
            return null;
        }

        public void Dispose()
        {
            Dispose(true);
        }

        protected virtual void Dispose(bool disposing)
        {
        }
    }

    public interface IMonitor
    {
        void Log(string message, LogLevel level = LogLevel.Trace);
    }

    public interface IModHelper
    {
        string DirectoryPath { get; }
        Events.IModEvents Events { get; }
        IInputHelper Input { get; }
        ITranslationHelper Translation { get; }
        IDataHelper Data { get; }
        IModRegistry ModRegistry { get; }
        TConfig ReadConfig<TConfig>() where TConfig : class, new();
        void WriteConfig<TConfig>(TConfig config) where TConfig : class, new();
    }

    public interface IInputHelper
    {
        bool IsDown(SButton button);
        SButtonState GetState(SButton button);
        void Suppress(SButton button);
        void SuppressActiveKeybinds(Utilities.KeybindList keybindList);
    }

    public interface ITranslationHelper
    {
        Translation Get(string key);
    }

    public class Translation
    {
        private readonly string text;

        internal Translation(string text)
        {
            this.text = text;
        }

        public override string ToString()
        {
            return text;
        }

        public static implicit operator string(Translation translation)
        {
            return translation?.ToString();
        }
    }

    public interface IDataHelper
    {
        TModel ReadGlobalData<TModel>(string key) where TModel : class;
        void WriteGlobalData<TModel>(string key, TModel data) where TModel : class;
    }

    public interface IModRegistry
    {
        TInterface GetApi<TInterface>(string uniqueID) where TInterface : class;
    }

    public interface IAssetName
    {
        string Name { get; }
        bool IsEquivalentTo(string assetName, bool useBaseName = false);
    }

    public static class Context
    {
        public static bool IsWorldReady => Game.Get<bool>("hasLoadedGame");

        public static bool IsPlayerFree => IsWorldReady && Game.Menu == null
            && !Game.Get<bool>("dialogueUp") && !Game.Get<bool>("eventUp");

        public static int ScreenId => 0;

        public static bool HasScreenId(int id)
        {
            return id == 0;
        }
    }
}

namespace StardewModdingAPI.Utilities
{
    public class PerScreen<T>
    {
        private readonly Func<T> create;
        private readonly Dictionary<int, T> values = new Dictionary<int, T>();

        public PerScreen() : this(null)
        {
        }

        public PerScreen(Func<T> createNewState)
        {
            create = createNewState ?? (() => default(T));
        }

        public T Value
        {
            get
            {
                if (!values.TryGetValue(Context.ScreenId, out var value))
                {
                    values[Context.ScreenId] = value = create();
                }
                return value;
            }
            set => values[Context.ScreenId] = value;
        }

        public IEnumerable<KeyValuePair<int, T>> GetActiveValues()
        {
            return values.ToArray();
        }

        public void SetValueForScreen(int screenId, T value)
        {
            values[screenId] = value;
        }

        public void ResetAllScreens()
        {
            values.Clear();
        }
    }

    public class Keybind
    {
        public SButton[] Buttons { get; }

        public Keybind(params SButton[] buttons)
        {
            Buttons = buttons.Where(button => button != SButton.None).ToArray();
        }

        public override string ToString()
        {
            return Buttons.Length == 0 ? "None" : string.Join(" + ", Buttons);
        }
    }

    public class KeybindList
    {
        public Keybind[] Keybinds { get; }

        public KeybindList(params Keybind[] keybinds)
        {
            Keybinds = keybinds.Where(keybind => keybind.Buttons.Length > 0).ToArray();
        }

        public bool JustPressed()
        {
            return Keybinds.Any(keybind => keybind.Buttons.All(InputState.IsDown)
                && keybind.Buttons.Any(button => InputState.State(button) == SButtonState.Pressed));
        }

        public override string ToString()
        {
            return Keybinds.Length == 0 ? "None" : string.Join(", ", Keybinds.Select(keybind => keybind.ToString()));
        }

        internal static KeybindList Parse(string text)
        {
            return new KeybindList((text ?? "").Split(',').Select(part => new Keybind(part.Split('+')
                .Select(name => Enum.TryParse(name.Trim(), true, out SButton button) ? button : SButton.None)
                .ToArray())).ToArray());
        }
    }
}
