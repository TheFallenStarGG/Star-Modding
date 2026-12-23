using System;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace StarModding
{
    public static class Host
    {
        public static string Start()
        {
            try
            {
                return Test();
            }
            catch (Exception e)
            {
                return "Harmony failed: " + e;
            }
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
