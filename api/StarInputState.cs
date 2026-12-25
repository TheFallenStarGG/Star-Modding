using System;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework.Input;

namespace StardewModdingAPI
{
    internal class StarInputState : StardewValley.InputState
    {
        public override KeyboardState GetKeyboardState() => InputState.Apply(base.GetKeyboardState());

        public void OverrideButton(SButton button, bool setDown)
        {
            if (setDown) InputState.Press(button);
            else InputState.Suppress(button);
        }

        internal static void Install()
        {
            var main = Game.Assembly.GetType("StardewValley.Game1", true);
            var field = AccessTools.Field(main, "input") ?? throw new MissingFieldException("StardewValley.Game1", "input");
            var old = field.GetValue(null);
            if (old == null || old.GetType() != typeof(StardewValley.InputState))
            {
                throw new InvalidOperationException("Unexpected input type: " + old?.GetType().FullName);
            }
            var replacement = new StarInputState();
            foreach (var member in typeof(StardewValley.InputState).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                member.SetValue(replacement, member.GetValue(old));
            }
            field.SetValue(null, replacement);
        }
    }
}
