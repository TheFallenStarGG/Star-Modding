using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input.Touch;
using StardewModdingAPI.Events;

namespace StardewModdingAPI
{
    internal static class Game
    {
        internal static Assembly Assembly;
        private static Type main;
        private static readonly Dictionary<string, Func<object>> readers = new Dictionary<string, Func<object>>();

        internal static object Read(string name)
        {
            if (!readers.TryGetValue(name, out var reader))
            {
                main ??= Assembly.GetType("StardewValley.Game1", true);
                var field = AccessTools.Field(main, name);
                if (field != null)
                {
                    reader = () => field.GetValue(null);
                }
                else
                {
                    var property = AccessTools.Property(main, name)
                        ?? throw new MissingMemberException("StardewValley.Game1", name);
                    reader = () => property.GetValue(null);
                }
                readers[name] = reader;
            }
            return reader();
        }

        private static readonly Dictionary<(Type, string), Func<object, object>> members = new Dictionary<(Type, string), Func<object, object>>();

        internal static object Member(object target, string name)
        {
            var key = (target.GetType(), name);
            if (!members.TryGetValue(key, out var reader))
            {
                var property = AccessTools.Property(key.Item1, name);
                if (property != null)
                {
                    reader = property.GetValue;
                }
                else
                {
                    var field = AccessTools.Field(key.Item1, name) ?? throw new MissingMemberException(key.Item1.FullName, name);
                    reader = field.GetValue;
                }
                members[key] = reader;
            }
            return reader(target);
        }

        internal static T Get<T>(string name) => (T)Read(name);
        internal static object Menu => Read("activeClickableMenu");
        internal static SpriteBatch SpriteBatch => Get<SpriteBatch>("spriteBatch");
    }

    internal static class Hooks
    {
        internal static bool Launched { get; private set; }
        internal static bool Drawing { get; private set; }
        private static object menu;
        private static IEnumerator<object> loading;
        private static bool world;
        private static int day;
        private static int depth;
        private static int time;
        private static Point size;

        internal static void Install(Harmony harmony)
        {
            var main = Game.Assembly.GetType("StardewValley.Game1", true);
            harmony.Patch(AccessTools.DeclaredMethod(main, "Update", new[] { typeof(GameTime) }),
                prefix: Hook(nameof(BeforeUpdate)), postfix: Hook(nameof(AfterUpdate)));
            Try(() => ContentPipeline.Install(harmony), "content loading");
            Try(() => LoadStages.Install(harmony), "load stages");
            Try(() => Network.Install(harmony), "multiplayer messages");
        }

        private static HarmonyMethod Hook(string name) => new HarmonyMethod(AccessTools.Method(typeof(Hooks), name));

        private static void InstallDrawing(Harmony harmony)
        {
            var main = Game.Assembly.GetType("StardewValley.Game1", true);
            Try(() => harmony.Patch(AccessTools.DeclaredMethod(main, "Draw", new[] { typeof(GameTime) }),
                prefix: Hook(nameof(BeforeDraw)), finalizer: Hook(nameof(AfterDraw))), "Game1.Draw");
            foreach (var method in AccessTools.GetDeclaredMethods(main).Where(method => method.Name == "drawHUD"))
            {
                Try(() => harmony.Patch(method, prefix: Hook(nameof(BeforeHud)), postfix: Hook(nameof(AfterHud))), "Game1.drawHUD");
            }
            var menus = Game.Assembly.GetType("StardewValley.Menus.IClickableMenu", true);
            foreach (var type in AccessTools.GetTypesFromAssembly(Game.Assembly))
            {
                if (!menus.IsAssignableFrom(type) || type.ContainsGenericParameters) continue;
                var draw = AccessTools.DeclaredMethod(type, "draw", new[] { typeof(SpriteBatch) });
                if (draw == null || draw.IsAbstract) continue;
                Try(() => harmony.Patch(draw, prefix: Hook(nameof(BeforeMenu)), finalizer: Hook(nameof(AfterMenu))), type.Name + ".draw");
            }
        }

        private static void InstallSaving(Harmony harmony)
        {
            var save = Game.Assembly.GetType("StardewValley.SaveGame");
            var methods = save == null ? new List<MethodInfo>() : AccessTools.GetDeclaredMethods(save)
                .Where(method => method.Name == "Save" && method.ReturnType == typeof(IEnumerator<int>)).ToList();
            if (methods.Count == 0) Log.Write("Could not hook saving: SaveGame.Save not found");
            foreach (var method in methods)
            {
                Try(() => harmony.Patch(method, postfix: Hook(nameof(AfterSave))), "SaveGame.Save");
            }
        }

        private static void AfterTouchRead(object __instance, ref TouchCollection __result)
        {
            InputState.FilterTouches(__instance, ref __result);
        }

        private static void AfterSave(ref IEnumerator<int> __result)
        {
            __result = Saving(__result);
        }

        private static IEnumerator<int> Saving(IEnumerator<int> save)
        {
            var creating = LoadStages.Creating;
            if (creating) ModEvents.Shared.OnSaveCreating();
            else
            {
                if (Context.IsWorldReady && !Night.DayEnded) ModEvents.Shared.OnDayEnding();
                ModEvents.Shared.OnSaving();
            }
            while (save.MoveNext()) yield return save.Current;
            Night.Reset();
            if (creating)
            {
                LoadStages.SaveFileCreated();
                ModEvents.Shared.OnSaveCreated();
            }
            else ModEvents.Shared.OnSaved();
        }

        private static void Track(bool ready)
        {
            try
            {
                if (ready) Tracker.Update();
                else Tracker.Reset();
            }
            catch (Exception e)
            {
                Log.Once("Change tracking failed: " + e);
            }
        }

        private static IEnumerable<object> Startup()
        {
            // nothing slow may run until the loading screen has taken over input
            var waiting = Environment.TickCount64;
            while (!Loader.ScreenReady && Environment.TickCount64 - waiting < 3000) yield return null;
            var started = Environment.TickCount64;
            foreach (var step in Loader.LoadMods()) yield return step;
            Log.Write("Loading mods took " + (Environment.TickCount64 - started) + " ms");
            ContentPipeline.Active = true;
            Loader.Status("Starting mods");
            yield return null;
            Timed("Starting mods", ModEvents.Shared.OnGameLaunched);
            Loader.Status("Applying mod content");
            yield return null;
            Timed("Applying mod content", () => Try(ContentPipeline.ApplyToLoaded, "already loaded assets"));
        }

        private static void LoadNext()
        {
            try
            {
                if (loading.MoveNext()) return;
            }
            catch (Exception e)
            {
                Log.Write("Loading mods failed: " + e);
            }
            loading = null;
            Loader.Finished();
        }

        // returning false holds the game still until the mods are ready
        private static bool BeforeUpdate()
        {
            if (loading != null) return false;
            if (!Launched) return true;
            try
            {
                InputState.Update();
                ModEvents.Shared.OnUnvalidatedUpdateTicking();
                ModEvents.Shared.OnUpdateTicking();
                if (Clock.Ticks % 60 == 0) ModEvents.Shared.OnOneSecondUpdateTicking();
            }
            catch (Exception e)
            {
                Log.Once("Update prefix failed: " + e);
            }
            return true;
        }

        private static void CheckLocale()
        {
            try
            {
                ContentPipeline.CheckLocale();
            }
            catch (Exception e)
            {
                Log.Once("Language check failed: " + e);
            }
        }

        private static void UpdatePeers(bool ready)
        {
            try
            {
                Network.Update(ready);
            }
            catch (Exception e)
            {
                Log.Once("Multiplayer tracking failed: " + e);
            }
        }

        private static void CheckSize()
        {
            var viewport = Game.Read("viewport");
            var type = viewport.GetType();
            int Side(string name) => (int)(AccessTools.Property(type, name)?.GetValue(viewport)
                ?? AccessTools.Field(type, name).GetValue(viewport));
            var current = new Point(Side("Width"), Side("Height"));
            if (current == size) return;
            var old = size;
            size = current;
            if (old != Point.Zero) ModEvents.Shared.OnWindowResized(old, current);
        }

        private static void Try(Action action, string what)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Log.Write("Could not hook " + what + ": " + e.Message);
            }
        }

        private static void GuardEarlyRandom()
        {
            var main = Game.Assembly.GetType("StardewValley.Game1", true);
            var getter = AccessTools.PropertyGetter(main, "UseLegacyRandom")
                ?? throw new MissingMethodException("StardewValley.Game1", "UseLegacyRandom");
            new Harmony("StarModding.Random").Patch(getter, finalizer: new HarmonyMethod(AccessTools.Method(typeof(Hooks), nameof(AfterLegacyRandom))));
        }

        private static Exception AfterLegacyRandom(Exception __exception, ref bool __result)
        {
            if (!(__exception is NullReferenceException)) return __exception;
            __result = false;
            return null;
        }

        private static int settling;

        private static bool Settled()
        {
            settling++;
            if (settling > 600) return true;
            if (settling <= 5 || Game.Read("currentLocation") == null) return false;
            var master = Game.Read("MasterPlayer");
            return master != null && Game.Member(master, "currentLocation") != null;
        }

        private static void Timed(string what, Action action)
        {
            var started = Environment.TickCount64;
            action();
            Log.Write(what + " took " + (Environment.TickCount64 - started) + " ms");
        }

        private static void AfterUpdate()
        {
            try
            {
                if (loading != null)
                {
                    LoadNext();
                    return;
                }
                if (!Launched)
                {
                    if (Game.Read("player") == null) return;
                    Launched = true;
                    InstallDrawing(new Harmony("StarModding.Drawing"));
                    InstallSaving(new Harmony("StarModding.Saving"));
                    Try(() => InputState.InstallTouch(new Harmony("StarModding.Touch"), Hook(nameof(AfterTouchRead))), "touch input");
                    Try(ContentPipeline.Adopt, "existing content managers");
                    Try(StarModHooks.Install, "game hooks");
                    Try(StarInputState.Install, "key presses from mods");
                    Try(GuardEarlyRandom, "early random seeds");
                    Try(PcCodeView.Install, "PC code view");
                    loading = Startup().GetEnumerator();
                    return;
                }
                CheckLocale();
                var current = Game.Menu;
                if (!ReferenceEquals(current, menu))
                {
                    var previous = menu;
                    menu = current;
                    ModEvents.Shared.OnMenuChanged(previous, current);
                }
                var ready = Context.IsWorldReady;
                if (!ready) settling = 0;
                else if (!world && !Settled()) ready = false;
                if (ready != world)
                {
                    world = ready;
                    day = 0;
                    time = 0;
                    if (ready)
                    {
                        LoadStages.Set(Enums.LoadStage.Loaded);
                        Timed("Mods reacting to the loaded farm", ModEvents.Shared.OnSaveLoaded);
                    }
                    else
                    {
                        Night.Reset();
                        LoadStages.WorldClosed();
                        ModEvents.Shared.OnReturnedToTitle();
                    }
                }
                if (ready)
                {
                    var today = Game.Get<int>("dayOfMonth");
                    if (today != day && !(Night.Saving && Context.IsMainPlayer))
                    {
                        day = today;
                        ModEvents.Shared.OnDayStarted();
                        LoadStages.Set(Enums.LoadStage.Ready);
                    }
                    var now = Game.Get<int>("timeOfDay");
                    if (now != time)
                    {
                        var old = time;
                        time = now;
                        if (old != 0) ModEvents.Shared.OnTimeChanged(old, now);
                    }
                }
                Stutter.Frame(ready);
                Track(ready);
                UpdatePeers(ready);
                ModEvents.Shared.OnUnvalidatedUpdateTicked();
                ModEvents.Shared.OnUpdateTicked();
                if (Clock.Ticks % 60 == 0) ModEvents.Shared.OnOneSecondUpdateTicked();
                Clock.Ticks++;
                if (Clock.Ticks % 30 == 0) CheckSize();
            }
            catch (Exception e)
            {
                Log.Once("Update hook failed: " + e);
            }
        }

        private static void BeforeDraw()
        {
            Drawing = true;
            if (loading == null) ModEvents.Shared.OnRendering();
        }

        private static void AfterDraw() => Drawing = false;
        private static void BeforeHud()
        {
            if (loading == null) ModEvents.Shared.OnRenderingHud();
        }

        private static void AfterHud()
        {
            if (loading == null) ModEvents.Shared.OnRenderedHud();
        }

        private static void BeforeMenu(object __instance, out bool __state)
        {
            __state = loading == null && ReferenceEquals(__instance, Game.Menu);
            if (__state && depth++ == 0) ModEvents.Shared.OnRenderingActiveMenu();
        }

        private static void AfterMenu(bool __state)
        {
            if (__state && --depth == 0) ModEvents.Shared.OnRenderedActiveMenu();
        }
    }
}
