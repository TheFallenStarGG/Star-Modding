using System;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace StarModding
{
    public static class Host
    {
        private static string log;
        private static int logged;

        [ThreadStatic]
        private static bool busy;

        private static string platform = "platform unknown";

        private static void SelectPlatform()
        {
            var detection = typeof(Harmony).Assembly.GetType("MonoMod.Utils.PlatformDetection", true);
            var os = detection.GetProperty("OS").GetValue(null);
            var architecture = detection.GetProperty("Architecture").GetValue(null);
            platform = "detected " + os + ", " + architecture;
            if (os.ToString() == "Linux")
            {
                return;
            }
            foreach (var field in detection.GetFields(BindingFlags.Static | BindingFlags.NonPublic))
            {
                if (field.FieldType == os.GetType())
                {
                    field.SetValue(null, Enum.Parse(os.GetType(), "Linux"));
                    platform += ", using Linux";
                }
            }
        }

        private static void Record(object sender, FirstChanceExceptionEventArgs args)
        {
            if (busy || logged >= 20)
            {
                return;
            }
            busy = true;
            try
            {
                logged++;
                var text = args.Exception.ToString();
                File.AppendAllText(log, text.Substring(0, Math.Min(text.Length, 700)) + "\n\n");
            }
            catch (Exception)
            {
            }
            finally
            {
                busy = false;
            }
        }

        public static string Start()
        {
            log = Path.Combine(Path.GetDirectoryName(typeof(Host).Assembly.Location), "exceptions.txt");
            AppDomain.CurrentDomain.FirstChanceException += Record;
            try
            {
                AppContext.SetSwitch("System.Runtime.Serialization.EnableUnsafeBinaryFormatterSerialization", false);
                SelectPlatform();
                var result = Test() + " (" + platform + ")";
                LoadMods();
                return result;
            }
            catch (Exception e)
            {
                return "Mod host failed (" + platform + "): " + e;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void LoadMods()
        {
            StardewModdingAPI.Loader.Start(Path.GetDirectoryName(typeof(Host).Assembly.Location));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string Test()
        {
            var harmony = new Harmony("StarModding.Test");
            harmony.Patch(AccessTools.Method(typeof(Host), nameof(Target)),
                postfix: new HarmonyMethod(AccessTools.Method(typeof(Host), nameof(Postfix))));
            return Target();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string Target()
        {
            return "Harmony ran but the patch did not apply";
        }

        private static void Postfix(ref string __result)
        {
            __result = "Harmony patching works";
        }
    }
}
