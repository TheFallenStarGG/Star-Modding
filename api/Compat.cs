using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StardewModdingAPI
{
    internal static class Compat
    {
        private const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Instance
            | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        internal static void Apply(Type[] types)
        {
            var harmony = new Harmony("StarModding.Compat");
            var transpiler = new HarmonyMethod(AccessTools.Method(typeof(Compat), nameof(Redirect)));
            foreach (var type in types.Where(type => !type.ContainsGenericParameters))
            {
                var methods = type.GetMethods(Declared).Cast<MethodBase>().Concat(type.GetConstructors(Declared));
                foreach (var method in methods)
                {
                    if (method.ContainsGenericParameters || method.GetMethodBody() == null) continue;
                    try
                    {
                        if (PatchProcessor.ReadMethodBody(method).Any(pair => IsTextureRead(pair.Value)))
                        {
                            harmony.Patch(method, transpiler: transpiler);
                        }
                    }
                    catch (Exception e)
                    {
                        Log.Write("Could not adapt " + type.Name + "." + method.Name + " for Android: " + e.Message);
                    }
                }
            }
        }

        private static bool IsTextureRead(object operand)
        {
            return operand is MethodInfo method && method.DeclaringType == typeof(Texture2D)
                && method.Name == "GetData" && method.IsGenericMethod && method.GetParameters().Length == 1;
        }

        private static IEnumerable<CodeInstruction> Redirect(IEnumerable<CodeInstruction> instructions)
        {
            var replacement = AccessTools.Method(typeof(Compat), nameof(GetData));
            foreach (var instruction in instructions)
            {
                if (IsTextureRead(instruction.operand))
                {
                    var types = ((MethodInfo)instruction.operand).GetGenericArguments();
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement.MakeGenericMethod(types);
                }
                yield return instruction;
            }
        }

        private static void GetData<T>(Texture2D texture, T[] data) where T : struct
        {
            try
            {
                texture.GetData(data);
            }
            catch (ArgumentException)
            {
                texture.GetData(0, new Rectangle(0, 0, texture.Width, texture.Height), data, 0, data.Length);
            }
        }
    }
}
