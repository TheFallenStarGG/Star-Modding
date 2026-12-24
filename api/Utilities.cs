using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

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

        public T GetValueForScreen(int screenId)
        {
            return values.TryGetValue(screenId, out var value) ? value : values[screenId] = create();
        }

        public bool IsActiveForScreen()
        {
            return values.ContainsKey(Context.ScreenId);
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
        public bool IsBound => Buttons.Length > 0;

        public Keybind(params SButton[] buttons)
        {
            Buttons = buttons.Where(button => button != SButton.None).ToArray();
        }

        public static bool TryParse(string input, out Keybind parsed, out string[] errors)
        {
            var buttons = new List<SButton>();
            var found = new List<string>();
            if (!string.IsNullOrWhiteSpace(input))
            {
                foreach (var name in input.Split('+').Select(part => part.Trim()))
                {
                    if (Enum.TryParse(name, true, out SButton button) && Enum.IsDefined(typeof(SButton), button)) buttons.Add(button);
                    else found.Add("Invalid button value '" + name + "'");
                }
            }
            errors = found.ToArray();
            parsed = found.Count == 0 ? new Keybind(buttons.ToArray()) : null;
            return found.Count == 0;
        }

        public SButtonState GetState()
        {
            var states = Buttons.Select(InputState.State).ToArray();
            if (states.Length == 0 || states.Contains(SButtonState.None)) return SButtonState.None;
            if (states.All(state => state == SButtonState.Held)) return SButtonState.Held;
            return states.Contains(SButtonState.Released) ? SButtonState.Released : SButtonState.Pressed;
        }

        public override string ToString()
        {
            return Buttons.Length == 0 ? "None" : string.Join(" + ", Buttons);
        }
    }

    public class KeybindList
    {
        public Keybind[] Keybinds { get; }
        public bool IsBound => Keybinds.Length > 0;

        public KeybindList(params Keybind[] keybinds)
        {
            Keybinds = keybinds.Where(keybind => keybind.IsBound).ToArray();
        }

        public KeybindList(SButton singleKey) : this(new Keybind(singleKey))
        {
        }

        public static KeybindList ForSingle(params SButton[] buttons)
        {
            return new KeybindList(buttons.Select(button => new Keybind(button)).ToArray());
        }

        public static KeybindList Parse(string input)
        {
            if (TryParse(input, out var parsed, out var errors)) return parsed;
            throw new FormatException("Can't parse '" + input + "' as a keybind list. " + string.Join(" ", errors));
        }

        public static bool TryParse(string input, out KeybindList parsed, out string[] errors)
        {
            var keybinds = new List<Keybind>();
            var found = new List<string>();
            foreach (var part in (input ?? "").Split(','))
            {
                if (Keybind.TryParse(part, out var keybind, out var problems)) keybinds.Add(keybind);
                else found.AddRange(problems);
            }
            errors = found.ToArray();
            parsed = found.Count == 0 ? new KeybindList(keybinds.ToArray()) : null;
            return found.Count == 0;
        }

        public SButtonState GetState()
        {
            var states = Keybinds.Select(keybind => keybind.GetState()).ToArray();
            if (states.Contains(SButtonState.Held)) return SButtonState.Held;
            if (states.Contains(SButtonState.Pressed)) return SButtonState.Pressed;
            return states.Contains(SButtonState.Released) ? SButtonState.Released : SButtonState.None;
        }

        public bool IsDown()
        {
            var state = GetState();
            return state == SButtonState.Pressed || state == SButtonState.Held;
        }

        public bool JustPressed() => GetState() == SButtonState.Pressed;

        public Keybind GetKeybindCurrentlyDown()
        {
            return Keybinds.FirstOrDefault(keybind =>
            {
                var state = keybind.GetState();
                return state == SButtonState.Pressed || state == SButtonState.Held;
            });
        }

        public override string ToString()
        {
            return Keybinds.Length == 0 ? "None" : string.Join(", ", Keybinds.Select(keybind => keybind.ToString()));
        }
    }

    public static class PathUtilities
    {
        private static readonly char[] Separators = { '/', '\\' };

        public static char PreferredAssetSeparator => '/';

        public static string[] GetSegments(string path, int? limit = null)
        {
            if (path == null) return Array.Empty<string>();
            return path.Split(Separators, limit ?? int.MaxValue, StringSplitOptions.RemoveEmptyEntries);
        }

        public static string NormalizeAssetName(string assetName)
        {
            return string.Join(PreferredAssetSeparator.ToString(), GetSegments(assetName?.Trim()));
        }

        public static string NormalizePath(string path)
        {
            path = path?.Trim();
            if (string.IsNullOrEmpty(path)) return path;
            var separator = Path.DirectorySeparatorChar.ToString();
            var result = string.Join(separator, GetSegments(path));
            if (Separators.Contains(path[0])) result = separator + result;
            if (path.Length > 1 && Separators.Contains(path[path.Length - 1])) result += separator;
            return result;
        }

        public static bool IsSafeRelativePath(string path)
        {
            return string.IsNullOrWhiteSpace(path) || (!Path.IsPathRooted(path) && !GetSegments(path).Contains(".."));
        }

        public static bool IsSlug(string str)
        {
            return string.IsNullOrEmpty(str) || Regex.IsMatch(str, @"^[a-zA-Z0-9_.\-]+$");
        }

        public static string CreateSlug(string input)
        {
            return string.IsNullOrEmpty(input) ? "" : Regex.Replace(input, @"[^a-zA-Z0-9_.\-]+", "-");
        }

        public static string AnonymizePathForDisplay(string path)
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(home) || home == "/") return path;
            return path.Replace(home, "~");
        }
    }
}
