using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using StardewValley;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using StardewModdingAPI.Events;

namespace StardewModdingAPI
{
    public enum SButton
    {
        None = 0,
        Back = 8,
        Tab = 9,
        Enter = 13,
        Pause = 19,
        CapsLock = 20,
        Kana = 21,
        Kanji = 25,
        Escape = 27,
        ImeConvert = 28,
        ImeNoConvert = 29,
        Space = 32,
        PageUp = 33,
        PageDown = 34,
        End = 35,
        Home = 36,
        Left = 37,
        Up = 38,
        Right = 39,
        Down = 40,
        Select = 41,
        Print = 42,
        Execute = 43,
        PrintScreen = 44,
        Insert = 45,
        Delete = 46,
        Help = 47,
        D0 = 48,
        D1 = 49,
        D2 = 50,
        D3 = 51,
        D4 = 52,
        D5 = 53,
        D6 = 54,
        D7 = 55,
        D8 = 56,
        D9 = 57,
        A = 65,
        B = 66,
        C = 67,
        D = 68,
        E = 69,
        F = 70,
        G = 71,
        H = 72,
        I = 73,
        J = 74,
        K = 75,
        L = 76,
        M = 77,
        N = 78,
        O = 79,
        P = 80,
        Q = 81,
        R = 82,
        S = 83,
        T = 84,
        U = 85,
        V = 86,
        W = 87,
        X = 88,
        Y = 89,
        Z = 90,
        LeftWindows = 91,
        RightWindows = 92,
        Apps = 93,
        Sleep = 95,
        NumPad0 = 96,
        NumPad1 = 97,
        NumPad2 = 98,
        NumPad3 = 99,
        NumPad4 = 100,
        NumPad5 = 101,
        NumPad6 = 102,
        NumPad7 = 103,
        NumPad8 = 104,
        NumPad9 = 105,
        Multiply = 106,
        Add = 107,
        Separator = 108,
        Subtract = 109,
        Decimal = 110,
        Divide = 111,
        F1 = 112,
        F2 = 113,
        F3 = 114,
        F4 = 115,
        F5 = 116,
        F6 = 117,
        F7 = 118,
        F8 = 119,
        F9 = 120,
        F10 = 121,
        F11 = 122,
        F12 = 123,
        F13 = 124,
        F14 = 125,
        F15 = 126,
        F16 = 127,
        F17 = 128,
        F18 = 129,
        F19 = 130,
        F20 = 131,
        F21 = 132,
        F22 = 133,
        F23 = 134,
        F24 = 135,
        NumLock = 144,
        Scroll = 145,
        LeftShift = 160,
        RightShift = 161,
        LeftControl = 162,
        RightControl = 163,
        LeftAlt = 164,
        RightAlt = 165,
        BrowserBack = 166,
        BrowserForward = 167,
        BrowserRefresh = 168,
        BrowserStop = 169,
        BrowserSearch = 170,
        BrowserFavorites = 171,
        BrowserHome = 172,
        VolumeMute = 173,
        VolumeDown = 174,
        VolumeUp = 175,
        MediaNextTrack = 176,
        MediaPreviousTrack = 177,
        MediaStop = 178,
        MediaPlayPause = 179,
        LaunchMail = 180,
        SelectMedia = 181,
        LaunchApplication1 = 182,
        LaunchApplication2 = 183,
        OemSemicolon = 186,
        OemPlus = 187,
        OemComma = 188,
        OemMinus = 189,
        OemPeriod = 190,
        OemQuestion = 191,
        OemTilde = 192,
        ChatPadGreen = 202,
        ChatPadOrange = 203,
        OemOpenBrackets = 219,
        OemPipe = 220,
        OemCloseBrackets = 221,
        OemQuotes = 222,
        Oem8 = 223,
        OemBackslash = 226,
        ProcessKey = 229,
        OemCopy = 242,
        OemAuto = 243,
        OemEnlW = 244,
        Attn = 246,
        Crsel = 247,
        Exsel = 248,
        EraseEof = 249,
        Play = 250,
        Zoom = 251,
        Pa1 = 253,
        OemClear = 254,
        MouseLeft = 1000,
        MouseRight = 1001,
        MouseMiddle = 1002,
        MouseX1 = 1003,
        MouseX2 = 1004,
        DPadUp = 2001,
        DPadDown = 2002,
        DPadLeft = 2004,
        DPadRight = 2008,
        ControllerStart = 2016,
        ControllerBack = 2032,
        LeftStick = 2064,
        RightStick = 2128,
        LeftShoulder = 2256,
        RightShoulder = 2512,
        BigButton = 4048,
        ControllerA = 6096,
        ControllerB = 10192,
        ControllerX = 18384,
        ControllerY = 34768,
        LeftThumbstickLeft = 2099152,
        RightTrigger = 4196304,
        LeftTrigger = 8390608,
        RightThumbstickUp = 16779216,
        RightThumbstickDown = 33556432,
        RightThumbstickRight = 67110864,
        RightThumbstickLeft = 134219728,
        LeftThumbstickUp = 268437456,
        LeftThumbstickDown = 536872912,
        LeftThumbstickRight = 1073743824
    }

    public enum SButtonState { None, Pressed, Held, Released }

    public static class InputStatusExtensions
    {
        public static bool IsDown(this SButtonState state) => state == SButtonState.Pressed || state == SButtonState.Held;
    }

    public static class SButtonExtensions
    {
        private const int ControllerOffset = 2000;

        public static SButton ToSButton(this Keys key) => (SButton)(int)key;
        public static SButton ToSButton(this Buttons button) => (SButton)(ControllerOffset + (int)button);

        public static SButton ToSButton(this InputButton input)
        {
            if ((bool)Game.Member(input, "mouseLeft")) return SButton.MouseLeft;
            if ((bool)Game.Member(input, "mouseRight")) return SButton.MouseRight;
            return ((Keys)Game.Member(input, "key")).ToSButton();
        }

        public static bool TryGetStardewInput(this SButton input, out InputButton button)
        {
            if (input.TryGetKeyboard(out var key))
            {
                button = new InputButton(key);
                return true;
            }
            if (input == SButton.MouseLeft || input == SButton.MouseRight)
            {
                button = new InputButton(input == SButton.MouseLeft);
                return true;
            }
            button = default;
            return false;
        }

        private static bool IsBound(SButton input, string option)
        {
            var bound = (InputButton[])Game.Member(Game.Read("options"), option);
            return bound.Any(button => button.ToSButton() == input);
        }

        public static bool IsActionButton(this SButton input) => IsBound(input, "actionButton");
        public static bool IsUseToolButton(this SButton input) => IsBound(input, "useToolButton");

        public static bool TryGetKeyboard(this SButton input, out Keys key)
        {
            key = (Keys)(int)input;
            if (Enum.IsDefined(typeof(Keys), key)) return true;
            key = Keys.None;
            return false;
        }

        public static bool TryGetController(this SButton input, out Buttons button)
        {
            button = (Buttons)((int)input - ControllerOffset);
            if (Enum.IsDefined(typeof(Buttons), button)) return true;
            button = default;
            return false;
        }
    }

    internal static class InputState
    {
        private static Func<IEnumerable<TouchLocation>> touches;
        private static Vector2? touched;
        private static object touchPanel;
        private static HashSet<SButton> down = new HashSet<SButton>();
        private static HashSet<SButton> before = new HashSet<SButton>();
        private static int? wheel;
        private static int previousWheel;
        private static bool freezeWheel;
        private static HashSet<SButton> pressing = new HashSet<SButton>();
        private static HashSet<SButton> forced = new HashSet<SButton>();
        private static readonly HashSet<SButton> suppressed = new HashSet<SButton>();

        internal static CursorPosition Cursor { get; private set; }

        internal static bool IsSuppressed(SButton button) => suppressed.Contains(button);
        internal static void Suppress(SButton button) => suppressed.Add(button);
        internal static void Press(SButton button) => pressing.Add(button);
        internal static void SuppressScrollWheel() => freezeWheel = true;

        internal static KeyboardState Apply(KeyboardState keyboard)
        {
            if (suppressed.Count == 0 && forced.Count == 0) return keyboard;
            var keys = new HashSet<Keys>(keyboard.GetPressedKeys());
            foreach (var button in forced)
            {
                if (button.TryGetKeyboard(out var key)) keys.Add(key);
            }
            keys.RemoveWhere(key => suppressed.Contains(key.ToSButton()));
            return new KeyboardState(keys.ToArray());
        }

        /// <summary>Change the input which the game is about to read.</summary>
        internal static void Override(ref KeyboardState keyboard, ref MouseState mouse, ref GamePadState pad)
        {
            if (suppressed.Count == 0 && forced.Count == 0 && !freezeWheel) return;

            keyboard = Apply(keyboard);

            ButtonState Held(SButton button, ButtonState real)
            {
                if (suppressed.Contains(button)) return ButtonState.Released;
                return forced.Contains(button) ? ButtonState.Pressed : real;
            }
            mouse = new MouseState(mouse.X, mouse.Y, freezeWheel ? previousWheel : mouse.ScrollWheelValue,
                Held(SButton.MouseLeft, mouse.LeftButton), Held(SButton.MouseMiddle, mouse.MiddleButton),
                Held(SButton.MouseRight, mouse.RightButton), Held(SButton.MouseX1, mouse.XButton1),
                Held(SButton.MouseX2, mouse.XButton2));

            var flags = default(Buttons);
            foreach (Buttons button in Enum.GetValues(typeof(Buttons)))
            {
                var mapped = button.ToSButton();
                if (!suppressed.Contains(mapped) && (pad.IsButtonDown(button) || forced.Contains(mapped))) flags |= button;
            }
            ButtonState Arrow(Buttons button) => (flags & button) != 0 ? ButtonState.Pressed : ButtonState.Released;
            var triggers = new GamePadTriggers(
                suppressed.Contains(SButton.LeftTrigger) ? 0 : pad.Triggers.Left,
                suppressed.Contains(SButton.RightTrigger) ? 0 : pad.Triggers.Right);
            pad = new GamePadState(pad.ThumbSticks, triggers, new GamePadButtons(flags),
                new GamePadDPad(Arrow(Buttons.DPadUp), Arrow(Buttons.DPadDown), Arrow(Buttons.DPadLeft), Arrow(Buttons.DPadRight)));
        }

        internal static void InstallTouch(Harmony harmony, HarmonyMethod postfix)
        {
            var type = typeof(TouchPanel).Assembly.GetType("Microsoft.Xna.Framework.Input.Touch.TouchPanelState", true);
            var list = AccessTools.Field(type, "_touchState") ?? throw new MissingFieldException(type.FullName, "_touchState");
            var read = AccessTools.Method(type, "GetState", Type.EmptyTypes) ?? throw new MissingMethodException(type.FullName, "GetState");
            harmony.Patch(read, postfix: postfix);
            touches = () => touchPanel == null ? Enumerable.Empty<TouchLocation>() : ((List<TouchLocation>)list.GetValue(touchPanel)).ToArray();
        }

        internal static void FilterTouches(object panel, ref TouchCollection result)
        {
            touchPanel = panel;
            if (suppressed.Contains(SButton.MouseLeft)) result = new TouchCollection(Array.Empty<TouchLocation>());
        }

        private static MouseState ApplyTouch(MouseState mouse)
        {
            if (touches == null) return mouse;
            var held = false;
            try
            {
                foreach (var touch in touches())
                {
                    if (touch.State != TouchLocationState.Pressed && touch.State != TouchLocationState.Moved) continue;
                    touched = touch.Position;
                    held = true;
                    break;
                }
            }
            catch (Exception e)
            {
                Log.Once("Could not read touch input: " + e);
            }
            if (!touched.HasValue) return mouse;
            return new MouseState((int)touched.Value.X, (int)touched.Value.Y, mouse.ScrollWheelValue,
                held ? ButtonState.Pressed : mouse.LeftButton, mouse.MiddleButton,
                mouse.RightButton, mouse.XButton1, mouse.XButton2);
        }

        internal static bool IsDown(SButton button) => down.Contains(button);

        internal static SButtonState State(SButton button)
        {
            if (down.Contains(button)) return before.Contains(button) ? SButtonState.Held : SButtonState.Pressed;
            return before.Contains(button) ? SButtonState.Released : SButtonState.None;
        }

        private static readonly Buttons[] padButtons = (Buttons[])Enum.GetValues(typeof(Buttons));

        internal static void Update()
        {
            before = down;
            down = new HashSet<SButton>();
            foreach (var key in Keyboard.GetState().GetPressedKeys()) down.Add(key.ToSButton());
            var mouse = ApplyTouch(Mouse.GetState());
            if (mouse.LeftButton == ButtonState.Pressed) down.Add(SButton.MouseLeft);
            if (mouse.RightButton == ButtonState.Pressed) down.Add(SButton.MouseRight);
            if (mouse.MiddleButton == ButtonState.Pressed) down.Add(SButton.MouseMiddle);
            if (mouse.XButton1 == ButtonState.Pressed) down.Add(SButton.MouseX1);
            if (mouse.XButton2 == ButtonState.Pressed) down.Add(SButton.MouseX2);
            var pad = GamePad.GetState(PlayerIndex.One);
            foreach (Buttons button in padButtons)
            {
                if (pad.IsButtonDown(button)) down.Add(button.ToSButton());
            }

            forced = pressing;
            pressing = new HashSet<SButton>();
            down.UnionWith(forced);
            suppressed.RemoveWhere(button => !down.Contains(button) && !before.Contains(button));
            freezeWheel = false;

            var oldCursor = Cursor;
            try
            {
                Cursor = CursorPosition.Read(mouse);
                if (oldCursor != null && oldCursor.ScreenPixels != Cursor.ScreenPixels) ModEvents.Shared.OnCursorMoved(oldCursor, Cursor);
            }
            catch (Exception e)
            {
                Log.Once("Could not read the cursor position: " + e);
            }

            var pressed = down.Where(button => !before.Contains(button)).ToArray();
            var released = before.Where(button => !down.Contains(button)).ToArray();
            foreach (var button in pressed) ModEvents.Shared.OnButtonPressed(button);
            foreach (var button in released) ModEvents.Shared.OnButtonReleased(button);
            if (pressed.Length > 0 || released.Length > 0)
            {
                ModEvents.Shared.OnButtonsChanged(pressed, down.Where(before.Contains).ToArray(), released);
            }

            var value = mouse.ScrollWheelValue;
            previousWheel = wheel ?? value;
            if (wheel.HasValue && wheel.Value != value) ModEvents.Shared.OnMouseWheelScrolled(wheel.Value, value);
            wheel = value;
        }
    }
}
