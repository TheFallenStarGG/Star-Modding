using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework.Content;

namespace StardewModdingAPI
{
    internal static class Probe
    {
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
            | BindingFlags.Static | BindingFlags.DeclaredOnly;

        internal static void Run()
        {
            try
            {
                Log.Write("=== CONTENT REPORT START ===");
                var manager = Game.Assembly.GetType("StardewValley.LocalizedContentManager", true);
                var main = Game.Assembly.GetType("StardewValley.Game1", true);
                Log.Write("class " + manager.FullName + " : " + manager.BaseType.FullName + (manager.IsSealed ? " sealed" : ""));
                foreach (var constructor in manager.GetConstructors(All))
                {
                    Log.Write(Access(constructor) + " ctor(" + Parameters(constructor) + ")");
                }
                foreach (var method in manager.GetMethods(All))
                {
                    Log.Write(Describe(method));
                }
                foreach (var field in main.GetFields(All).Where(field => typeof(ContentManager).IsAssignableFrom(field.FieldType)))
                {
                    Log.Write("Game1 field " + (field.IsStatic ? "static " : "") + field.FieldType.Name + " " + field.Name);
                }
                foreach (var method in main.GetMethods(All).Where(method => typeof(ContentManager).IsAssignableFrom(method.ReturnType)
                    || method.Name.Contains("Content")))
                {
                    Log.Write("Game1 " + Describe(method));
                }
                foreach (var type in AccessTools.GetTypesFromAssembly(Game.Assembly).Where(type => type != manager && manager.IsAssignableFrom(type)))
                {
                    Log.Write("subclass " + type.FullName);
                }
                Log.Write("=== CONTENT REPORT END ===");
            }
            catch (Exception e)
            {
                Log.Write("Content report failed: " + e.Message);
            }
        }

        private static string Access(MethodBase method)
        {
            return method.IsPublic ? "public" : method.IsFamily ? "protected" : method.IsAssembly ? "internal" : "private";
        }

        private static string Parameters(MethodBase method)
        {
            return string.Join(", ", method.GetParameters().Select(parameter => Name(parameter.ParameterType) + " " + parameter.Name));
        }

        private static string Describe(MethodInfo method)
        {
            var kind = method.IsStatic ? " static" : method.IsVirtual && !method.IsFinal ? " virtual" : "";
            var generic = method.IsGenericMethod ? "<" + string.Join(",", method.GetGenericArguments().Select(Name)) + ">" : "";
            return Access(method) + kind + " " + Name(method.ReturnType) + " " + method.Name + generic + "(" + Parameters(method) + ")";
        }

        private static string Name(Type type)
        {
            if (type.IsGenericType) return type.Name + "[" + string.Join(",", type.GetGenericArguments().Select(Name)) + "]";
            return type.Name;
        }
    }
}
