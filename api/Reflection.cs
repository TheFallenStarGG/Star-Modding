using System;
using System.Linq;
using System.Reflection;

namespace StardewModdingAPI
{
    public interface IReflectedField<TValue>
    {
        FieldInfo FieldInfo { get; }
        TValue GetValue();
        void SetValue(TValue value);
    }

    public interface IReflectedProperty<TValue>
    {
        PropertyInfo PropertyInfo { get; }
        TValue GetValue();
        void SetValue(TValue value);
    }

    public interface IReflectedMethod
    {
        MethodInfo MethodInfo { get; }
        TValue Invoke<TValue>(params object[] arguments);
        void Invoke(params object[] arguments);
    }

    public interface IReflectionHelper : IModLinked
    {
        IReflectedField<TValue> GetField<TValue>(object obj, string name, bool required = true);
        IReflectedField<TValue> GetField<TValue>(Type type, string name, bool required = true);
        IReflectedProperty<TValue> GetProperty<TValue>(object obj, string name, bool required = true);
        IReflectedProperty<TValue> GetProperty<TValue>(Type type, string name, bool required = true);
        IReflectedMethod GetMethod(object obj, string name, bool required = true);
        IReflectedMethod GetMethod(Type type, string name, bool required = true);
    }

    internal class ReflectedField<TValue> : IReflectedField<TValue>
    {
        private readonly object target;

        internal ReflectedField(object target, FieldInfo field)
        {
            this.target = target;
            FieldInfo = field;
        }

        public FieldInfo FieldInfo { get; }
        public TValue GetValue() => (TValue)FieldInfo.GetValue(target);
        public void SetValue(TValue value) => FieldInfo.SetValue(target, value);
    }

    internal class ReflectedProperty<TValue> : IReflectedProperty<TValue>
    {
        private readonly object target;

        internal ReflectedProperty(object target, PropertyInfo property)
        {
            this.target = target;
            PropertyInfo = property;
        }

        public PropertyInfo PropertyInfo { get; }
        public TValue GetValue() => (TValue)PropertyInfo.GetValue(target);
        public void SetValue(TValue value) => PropertyInfo.SetValue(target, value);
    }

    internal class ReflectedMethod : IReflectedMethod
    {
        private readonly object target;
        private readonly MethodInfo[] methods;

        internal ReflectedMethod(object target, MethodInfo[] methods)
        {
            this.target = target;
            this.methods = methods;
        }

        public MethodInfo MethodInfo => methods[0];
        public TValue Invoke<TValue>(params object[] arguments) => (TValue)Call(arguments);
        public void Invoke(params object[] arguments) => Call(arguments);

        private object Call(object[] arguments)
        {
            arguments ??= new object[] { null };
            var method = methods.FirstOrDefault(candidate => Fits(candidate, arguments)) ?? methods[0];
            return method.Invoke(target, arguments);
        }

        internal static bool Fits(MethodInfo method, object[] arguments)
        {
            var parameters = method.GetParameters();
            if (parameters.Length != arguments.Length) return false;
            return parameters.Select((parameter, i) =>
            {
                var type = parameter.ParameterType.IsByRef ? parameter.ParameterType.GetElementType() : parameter.ParameterType;
                return arguments[i] == null || type.IsInstanceOfType(arguments[i]) || type.ContainsGenericParameters
                    || (type.IsPrimitive && arguments[i].GetType().IsPrimitive);
            }).All(fits => fits);
        }
    }

    internal class ReflectionHelper : IReflectionHelper
    {
        private const BindingFlags Visibility = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        internal ReflectionHelper(string id)
        {
            ModID = id;
        }

        public string ModID { get; }

        public IReflectedField<TValue> GetField<TValue>(object obj, string name, bool required = true)
        {
            if (obj == null) throw new ArgumentNullException(nameof(obj));
            return Field<TValue>(obj.GetType(), obj, name, required, BindingFlags.Instance);
        }

        public IReflectedField<TValue> GetField<TValue>(Type type, string name, bool required = true)
        {
            return Field<TValue>(type, null, name, required, BindingFlags.Static);
        }

        public IReflectedProperty<TValue> GetProperty<TValue>(object obj, string name, bool required = true)
        {
            if (obj == null) throw new ArgumentNullException(nameof(obj));
            return Property<TValue>(obj.GetType(), obj, name, required, BindingFlags.Instance);
        }

        public IReflectedProperty<TValue> GetProperty<TValue>(Type type, string name, bool required = true)
        {
            return Property<TValue>(type, null, name, required, BindingFlags.Static);
        }

        public IReflectedMethod GetMethod(object obj, string name, bool required = true)
        {
            if (obj == null) throw new ArgumentNullException(nameof(obj));
            return Method(obj.GetType(), obj, name, required, BindingFlags.Instance);
        }

        public IReflectedMethod GetMethod(Type type, string name, bool required = true)
        {
            return Method(type, null, name, required, BindingFlags.Static);
        }

        private static IReflectedField<TValue> Field<TValue>(Type type, object target, string name, bool required, BindingFlags kind)
        {
            for (var current = type; current != null; current = current.BaseType)
            {
                var field = current.GetField(name, Visibility | kind);
                if (field != null) return new ReflectedField<TValue>(target, field);
            }
            return Missing<IReflectedField<TValue>>(type, name, "field", required);
        }

        private static IReflectedProperty<TValue> Property<TValue>(Type type, object target, string name, bool required, BindingFlags kind)
        {
            for (var current = type; current != null; current = current.BaseType)
            {
                var property = current.GetProperties(Visibility | kind).FirstOrDefault(candidate => candidate.Name == name);
                if (property != null) return new ReflectedProperty<TValue>(target, property);
            }
            return Missing<IReflectedProperty<TValue>>(type, name, "property", required);
        }

        private static IReflectedMethod Method(Type type, object target, string name, bool required, BindingFlags kind)
        {
            var found = new System.Collections.Generic.List<MethodInfo>();
            for (var current = type; current != null; current = current.BaseType)
            {
                found.AddRange(current.GetMethods(Visibility | kind).Where(candidate => candidate.Name == name));
            }
            return found.Count > 0 ? new ReflectedMethod(target, found.ToArray()) : Missing<IReflectedMethod>(type, name, "method", required);
        }

        private static TResult Missing<TResult>(Type type, string name, string kind, bool required) where TResult : class
        {
            if (required) throw new InvalidOperationException("The " + type?.FullName + " type has no " + kind + " named '" + name + "'");
            return null;
        }
    }
}

namespace StardewModdingAPI.Framework
{
    public class ApiProxy : DispatchProxy
    {
        internal object Target;

        protected override object Invoke(MethodInfo targetMethod, object[] args)
        {
            args ??= Array.Empty<object>();
            var method = Target.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(candidate => candidate.Name == targetMethod.Name && ReflectedMethod.Fits(candidate, args))
                ?? throw new MissingMethodException(Target.GetType().FullName, targetMethod.Name);
            if (method.IsGenericMethodDefinition) method = method.MakeGenericMethod(targetMethod.GetGenericArguments());
            return method.Invoke(Target, args);
        }
    }
}
