using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace StardewModdingAPI.Framework.ModLoading.Rewriters
{
    public static class GameReflection
    {
        private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static readonly HashSet<string> reported = new HashSet<string>();

        private static readonly Dictionary<string, string> standIns = new Dictionary<string, string>
        {
            ["StardewValley.GameLocation.isMonsterDamageApplicable"] = nameof(IsMonsterDamageApplicable)
        };

        public static MethodInfo GetMethod(Type type, string name) =>
            Method(type, name, () => type.GetMethod(name), null);

        public static MethodInfo GetMethod(Type type, string name, BindingFlags flags) =>
            Method(type, name, () => type.GetMethod(name, flags), null);

        public static MethodInfo GetMethod(Type type, string name, Type[] types) =>
            Method(type, name, () => type.GetMethod(name, types), types);

        public static FieldInfo GetField(Type type, string name) =>
            type.GetField(name) ?? Member(type, name, "field", t => t.GetField(name, Declared));

        public static FieldInfo GetField(Type type, string name, BindingFlags flags) =>
            type.GetField(name, flags) ?? Member(type, name, "field", t => t.GetField(name, Declared));

        public static PropertyInfo GetProperty(Type type, string name) =>
            type.GetProperty(name) ?? Member(type, name, "property", t => t.GetProperty(name, Declared));

        public static PropertyInfo GetProperty(Type type, string name, BindingFlags flags) =>
            type.GetProperty(name, flags) ?? Member(type, name, "property", t => t.GetProperty(name, Declared));

        public static object Invoke(MethodBase method, object target, object[] args)
        {
            if (method == null) throw new NullReferenceException();
            if (method.DeclaringType == typeof(GameReflection)) return method.Invoke(null, new[] { target }.Concat(args).ToArray());
            var given = args ?? Array.Empty<object>();
            if (!(method is MethodInfo) || !IsGame(method.DeclaringType) || (!method.IsStatic && target == null) || Fits(method, given))
            {
                return method.Invoke(target, args);
            }
            Report("Adapted a call to " + method.DeclaringType.FullName + "." + method.Name + ", whose parameters differ on Android");
            return Reach.Call<object>(method.IsStatic ? method.DeclaringType : target, method.Name, given);
        }

        private static bool Fits(MethodBase method, object[] args)
        {
            var parameters = method.GetParameters();
            if (parameters.Length != args.Length) return false;
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] == null) continue;
                var type = parameters[i].ParameterType;
                if (type.IsByRef) type = type.GetElementType();
                if (!type.IsInstanceOfType(args[i])) return false;
            }
            return true;
        }

        private static bool IsGame(Type type)
        {
            var assembly = type?.Assembly.GetName().Name;
            return assembly == "StardewValley" || assembly == "StardewValley.GameData" || assembly == "xTile" || assembly == "MonoGame.Framework";
        }

        private static MethodInfo Method(Type type, string name, Func<MethodInfo> original, Type[] types)
        {
            if (!IsGame(type)) return original();
            try
            {
                var found = original();
                if (found != null) return found;
            }
            catch (AmbiguousMatchException)
            {
            }
            for (var current = type; current != null; current = current.BaseType)
            {
                var found = current.GetMethods(Declared).FirstOrDefault(method => method.Name == name
                    && (types == null || method.GetParameters().Select(p => p.ParameterType).SequenceEqual(types)));
                if (found == null) continue;
                Report("Found " + type.FullName + "." + name + " with Android visibility");
                return found;
            }
            if (standIns.TryGetValue(type.FullName + "." + name, out var standIn))
            {
                Report(type.FullName + "." + name + " is not on Android, using a stand-in");
                return typeof(GameReflection).GetMethod(standIn, BindingFlags.NonPublic | BindingFlags.Static);
            }
            Report(type.FullName + "." + name + " is not on Android");
            return null;
        }

        private static T Member<T>(Type type, string name, string kind, Func<Type, T> find) where T : MemberInfo
        {
            if (!IsGame(type)) return null;
            for (var current = type; current != null; current = current.BaseType)
            {
                var found = find(current);
                if (found != null) return found;
            }
            Report("The " + kind + " " + type.FullName + "." + name + " is not on Android");
            return null;
        }

        private static void Report(string text)
        {
            lock (reported)
            {
                if (!reported.Add(text)) return;
            }
            Log.Write(text);
        }

        private static bool IsMonsterDamageApplicable(object location, object who, object monster, bool horizontalBias) => true;
    }
}
