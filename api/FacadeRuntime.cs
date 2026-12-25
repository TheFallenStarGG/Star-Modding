using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace StardewModdingAPI.Framework.ModLoading.Rewriters
{
    internal interface IRewriteFacade { }

    internal static class Reach
    {
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        private static readonly Dictionary<string, Type> types = new Dictionary<string, Type>();

        internal static Type Find(string name)
        {
            lock (types)
            {
                if (types.TryGetValue(name, out var found)) return found;
                found = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.GetType(name)).FirstOrDefault(type => type != null)
                    ?? throw new TypeLoadException("Game type not found: " + name);
                types[name] = found;
                return found;
            }
        }

        private static (object, Type) Split(object target) =>
            target is Type type ? (null, type) : (target ?? throw new NullReferenceException(), target.GetType());

        private static IEnumerable<Type> Chain(Type type)
        {
            for (; type != null; type = type.BaseType) yield return type;
        }

        private static MemberInfo Member(Type type, string name) =>
            Chain(type).SelectMany(t => t.GetMember(name, All)).FirstOrDefault(m => m is FieldInfo || m is PropertyInfo p && p.GetIndexParameters().Length == 0)
                ?? throw new MissingMemberException(type.FullName, name);

        private static object Read(object target, string name)
        {
            var (instance, type) = Split(target);
            var member = Member(type, name);
            return member is FieldInfo field ? field.GetValue(instance) : ((PropertyInfo)member).GetValue(instance);
        }

        internal static object Path(object target, string path) => path.Split('.').Aggregate(target, Read);

        internal static T Get<T>(object target, string path) => To<T>(Path(target, path));

        internal static void Set(object target, string path, object value)
        {
            var cut = path.LastIndexOf('.');
            if (cut >= 0)
            {
                target = Path(target, path.Substring(0, cut));
                path = path.Substring(cut + 1);
            }
            var (instance, type) = Split(target);
            var member = Member(type, path);
            if (member is FieldInfo field && !field.IsInitOnly)
            {
                field.SetValue(instance, Force(value, field.FieldType));
                return;
            }
            if (member is PropertyInfo property && property.GetSetMethod(true) != null)
            {
                property.SetValue(instance, Force(value, property.PropertyType));
                return;
            }
            var holder = member is FieldInfo fixedField ? fixedField.GetValue(instance) : ((PropertyInfo)member).GetValue(instance);
            Set(holder, "Value", value);
        }

        internal static T To<T>(object value) => (T)Force(value, typeof(T));

        private static object Force(object value, Type type) =>
            Convert(value, type, out var result) >= 0 ? result : throw new InvalidCastException($"Can't convert {value?.GetType().FullName ?? "null"} to {type.FullName}");

        private static int Convert(object value, Type type, out object result)
        {
            result = value;
            if (type.IsByRef) type = type.GetElementType();
            if (value == null)
            {
                if (type.IsValueType && Nullable.GetUnderlyingType(type) == null) result = Activator.CreateInstance(type);
                return 1;
            }
            if (type.IsInstanceOfType(value)) return value.GetType() == type ? 0 : 1;
            var inner = Nullable.GetUnderlyingType(type) ?? type;
            if (inner.IsInstanceOfType(value)) return 1;
            if (inner == typeof(string) && (value is int || value is float || value is Enum))
            {
                result = value is Enum ? value.ToString().ToLowerInvariant() : value.ToString();
                return 5;
            }
            if (inner.IsEnum && value is string text && Enum.TryParse(inner, text, true, out var parsed))
            {
                result = parsed;
                return 5;
            }
            if (inner.IsEnum && value is int number)
            {
                result = Enum.ToObject(inner, number);
                return 5;
            }
            if (inner.IsPrimitive && value is IConvertible)
            {
                try
                {
                    var source = value is string id && id.StartsWith("(") ? id.Substring(id.IndexOf(')') + 1) : value;
                    result = System.Convert.ChangeType(source, inner);
                    return value is string ? 8 : 4;
                }
                catch (Exception error) when (error is FormatException || error is OverflowException || error is InvalidCastException)
                {
                    result = value;
                    return -1;
                }
            }
            if (value is Delegate callback && typeof(Delegate).IsAssignableFrom(inner))
            {
                var made = Delegate.CreateDelegate(inner, callback.Target, callback.Method, false);
                result = made ?? Adapt(inner, callback);
                if (result == null) return -1;
                return 3;
            }
            if (inner.IsArray && value is IEnumerable items)
            {
                var list = items.Cast<object>().ToList();
                var array = Array.CreateInstance(inner.GetElementType(), list.Count);
                for (var i = 0; i < list.Count; i++) array.SetValue(list[i], i);
                result = array;
                return 3;
            }
            var wrapped = value.GetType().GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
            if (wrapped != null && wrapped.GetIndexParameters().Length == 0 && Convert(wrapped.GetValue(value), type, out result) >= 0) return 6;
            var constructor = inner.GetConstructor(new[] { value.GetType() });
            if (constructor != null)
            {
                result = constructor.Invoke(new[] { value });
                return 7;
            }
            result = value;
            return -1;
        }

        private static Delegate Adapt(Type type, Delegate callback)
        {
            var wanted = type.GetMethod("Invoke");
            var given = callback.GetType().GetMethod("Invoke");
            var inputs = wanted.GetParameters().Select(p => Expression.Parameter(p.ParameterType)).ToArray();
            var needed = given.GetParameters();
            if (needed.Length > inputs.Length || wanted.ReturnType != given.ReturnType) return null;
            if (needed.Where((p, i) => !p.ParameterType.IsAssignableFrom(inputs[i].Type)).Any()) return null;
            var call = Expression.Invoke(Expression.Constant(callback), inputs.Take(needed.Length));
            return Expression.Lambda(type, call, inputs).Compile();
        }

        private static object Invoke(IEnumerable<MethodBase> candidates, object instance, Type[] generics, object[] args, string label)
        {
            MethodBase best = null;
            object[] bound = null;
            var score = int.MaxValue;
            foreach (var candidate in candidates)
            {
                var method = candidate;
                if (method.IsGenericMethodDefinition)
                {
                    if (generics == null || method.GetGenericArguments().Length != generics.Length) continue;
                    method = ((MethodInfo)method).MakeGenericMethod(generics);
                }
                else if (generics != null) continue;
                var parameters = method.GetParameters();
                if (args.Length > parameters.Length || parameters.Skip(args.Length).Any(p => !p.IsOptional)) continue;
                var values = new object[parameters.Length];
                var total = (parameters.Length - args.Length) * 2;
                var fits = true;
                for (var i = 0; i < parameters.Length && fits; i++)
                {
                    if (i >= args.Length)
                    {
                        values[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;
                        if (values[i] == null && parameters[i].ParameterType.IsValueType) values[i] = Activator.CreateInstance(parameters[i].ParameterType);
                        continue;
                    }
                    var cost = Convert(args[i], parameters[i].ParameterType, out values[i]);
                    fits = cost >= 0;
                    total += cost;
                }
                if (!fits || total >= score) continue;
                best = method;
                bound = values;
                score = total;
            }
            if (best == null) throw new MissingMethodException($"No game method matches {label}({args.Length} arguments)");
            object result;
            try
            {
                result = best is ConstructorInfo constructor ? constructor.Invoke(bound) : best.Invoke(instance, bound);
            }
            catch (TargetInvocationException error) when (error.InnerException != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw();
                throw;
            }
            Array.Copy(bound, args, args.Length);
            return result;
        }

        private static object Run(object target, string name, Type[] generics, object[] args)
        {
            var (instance, type) = Split(target);
            var methods = Chain(type).SelectMany(t => t.GetMethods(All)).Where(m => m.Name == name).ToList<MethodBase>();
            var label = type.FullName + "." + name;
            try
            {
                return Invoke(methods, instance, generics, args, label);
            }
            catch (MissingMethodException)
            {
                foreach (var removed in new[] { new[] { "StardewValley.GameLocation" }, new[] { "StardewValley.GameLocation", "Microsoft.Xna.Framework.Vector2" } })
                {
                    var trimmed = args.Where(arg => arg == null || !Chain(arg.GetType()).Any(t => removed.Contains(t.FullName))).ToArray();
                    if (trimmed.Length == args.Length) continue;
                    try
                    {
                        return Invoke(methods, instance, generics, trimmed, label);
                    }
                    catch (MissingMethodException) { }
                }
                throw;
            }
        }

        internal static void Call(object target, string name, params object[] args) => Run(target, name, null, args);

        internal static T Call<T>(object target, string name, params object[] args) => To<T>(Run(target, name, null, args));

        internal static T Generic<T>(object target, string name, Type[] generics, params object[] args) => To<T>(Run(target, name, generics, args));

        internal static T New<T>(params object[] args) =>
            (T)Invoke(typeof(T).GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance), null, null, args, typeof(T).FullName);

        internal static object Make(string type, params object[] args) =>
            Invoke(Find(type).GetConstructors(), null, null, args, type);
    }
}
