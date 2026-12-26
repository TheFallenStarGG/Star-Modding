using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace StardewModdingAPI.Framework.ModLoading
{
    internal static class Rewriter
    {
        private const string Facades = "StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_";
        private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static readonly string[] GameAssemblies = { "StardewValley", "StardewValley.GameData", "xTile", "MonoGame.Framework" };
        private static readonly Dictionary<string, List<TypeDefinition>> facades = new Dictionary<string, List<TypeDefinition>>();
        private static readonly Dictionary<string, TypeDefinition> nested = new Dictionary<string, TypeDefinition>();
        private static readonly Dictionary<string, Type> types = new Dictionary<string, Type>();
        private static readonly Dictionary<string, List<MethodDefinition>> substitutes = new Dictionary<string, List<MethodDefinition>>();
        private static TypeDefinition standIns;
        private static TypeDefinition reflection;
        private static string host;
        private static string game;

        private static readonly Dictionary<string, string> targets = new Dictionary<string, string>
        {
            ["ArgUtilityFacade"] = "StardewValley.ArgUtility",
            ["ToolFactoryFacade"] = "StardewValley.ToolFactory",
            ["ViewportExtensionsFacade"] = "StardewValley.ViewportExtensions",
            ["WorldMapManagerFacade"] = "StardewValley.WorldMaps.WorldMapManager",
            ["ImplicitConversionOperatorsFacade"] = "*Conversions",
            ["NetLongFacade"] = "Netcode.NetLong",
            ["SoundBankFacade"] = "StardewValley.ISoundBank",
            ["CueFacade"] = "StardewValley.ICue"
        };

        private static readonly Dictionary<string, string> conversions = new Dictionary<string, string>
        {
            ["Netcode.NetBool"] = "NetBool_ToBool",
            ["Netcode.NetInt"] = "NetInt_ToInt",
            ["Netcode.NetString"] = "NetString_ToString",
            ["StardewValley.Network.NetDirection"] = "NetDirection_ToInt"
        };

        private static readonly Dictionary<string, string> renamed = new Dictionary<string, string>
        {
            ["StardewValley.Locations.BuildableGameLocation"] = "StardewValley.GameLocation",
            ["StardewValley.Menus.ShopMenu/ShopTabClickableTextureComponent"] = "StardewValley.Menus.ClickableTextureComponent"
        };

        private static readonly Dictionary<string, int> trimmed = new Dictionary<string, int>
        {
            ["StardewValley.Menus.MenuWithInventory::.ctor/8"] = 3
        };

        private static readonly Dictionary<Code, OpCode> longBranches = new Dictionary<Code, OpCode>
        {
            [Code.Br_S] = OpCodes.Br,
            [Code.Brfalse_S] = OpCodes.Brfalse,
            [Code.Brtrue_S] = OpCodes.Brtrue,
            [Code.Beq_S] = OpCodes.Beq,
            [Code.Bge_S] = OpCodes.Bge,
            [Code.Bgt_S] = OpCodes.Bgt,
            [Code.Ble_S] = OpCodes.Ble,
            [Code.Blt_S] = OpCodes.Blt,
            [Code.Bne_Un_S] = OpCodes.Bne_Un,
            [Code.Bge_Un_S] = OpCodes.Bge_Un,
            [Code.Bgt_Un_S] = OpCodes.Bgt_Un,
            [Code.Ble_Un_S] = OpCodes.Ble_Un,
            [Code.Blt_Un_S] = OpCodes.Blt_Un,
            [Code.Leave_S] = OpCodes.Leave
        };

        internal static void Start(string folder)
        {
            host = folder;
            var gamePath = Path.Combine(folder, "game-path.txt");
            if (File.Exists(gamePath)) game = File.ReadAllText(gamePath);
            var module = ModuleDefinition.ReadModule(Path.Combine(folder, "StardewModdingAPI.dll"), new ReaderParameters { InMemory = true });
            foreach (var type in module.Types.Where(type => type.Namespace.StartsWith(Facades) && type.Interfaces.Any(i => i.InterfaceType.Name == "IRewriteFacade")))
            {
                var baseName = type.BaseType.GetElementType().FullName;
                if (targets.TryGetValue(type.Name, out var target)) baseName = target;
                if (!facades.TryGetValue(baseName, out var list)) facades[baseName] = list = new List<TypeDefinition>();
                list.Add(type);
                Nest(type, baseName);
            }

            const string rewriters = "StardewModdingAPI.Framework.ModLoading.Rewriters.";
            standIns = module.GetType(rewriters + "StandIns");
            reflection = module.GetType(rewriters + "GameReflection");
            foreach (var method in module.GetType(rewriters + "Substitutes").Methods.Where(method => method.IsPublic))
            {
                if (!substitutes.TryGetValue(method.Name, out var list)) substitutes[method.Name] = list = new List<MethodDefinition>();
                list.Add(method);
            }
        }

        private static void Nest(TypeDefinition facade, string original)
        {
            foreach (var child in facade.NestedTypes.Where(child => child.IsNestedPublic))
            {
                var name = original + "/" + child.Name;
                nested[name] = child;
                facades[name] = new List<TypeDefinition> { child };
                Nest(child, name);
            }
        }

        internal static byte[] Rewrite(byte[] data, string folder, string label)
        {
            var resolver = new LoadedResolver();
            var folders = AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                .Select(assembly => Path.GetDirectoryName(assembly.Location))
                .Concat(new[] { folder, host, game })
                .Where(path => !string.IsNullOrEmpty(path))
                .Distinct();
            foreach (var path in folders) resolver.AddSearchDirectory(path);

            using var input = new MemoryStream(data);
            using var module = ModuleDefinition.ReadModule(input, new ReaderParameters { AssemblyResolver = resolver });
            if (module.AssemblyReferences.Any(reference => reference.Name == "StardewValley" || reference.Name == "Mono.Android"))
            {
                PcCodeView.AndroidBuilt.Add(module.Assembly.Name.Name);
            }
            foreach (var reference in module.AssemblyReferences.Where(reference => reference.Name == "Stardew Valley"))
            {
                reference.Name = "StardewValley";
            }
            foreach (var reference in module.AssemblyReferences.Where(reference => reference.Name.StartsWith("Microsoft.Xna.Framework")))
            {
                reference.Name = "MonoGame.Framework";
                reference.Version = new Version(3, 8, 0, 0);
                reference.PublicKeyToken = Array.Empty<byte>();
            }
            MoveTypes(module);

            var changed = 0;
            var unresolved = new SortedSet<string>();
            foreach (var type in module.GetTypes().ToList())
            {
                foreach (var method in type.Methods.Where(method => method.HasBody).ToList())
                {
                    foreach (var instruction in method.Body.Instructions.ToList())
                    {
                        if (instruction.Operand is MethodReference call) changed += RewriteCall(module, method.Body, instruction, call, unresolved);
                        else if (instruction.Operand is FieldReference field)
                        {
                            var missed = new SortedSet<string>();
                            changed += RewriteField(module, method.Body, instruction, field, missed);
                            if (missed.Count == 0) continue;
                            unresolved.UnionWith(missed);
                            Disable(module, method.Body, instruction, field);
                        }
                    }
                }
            }

            AddBridges(module, label);

            if (changed > 0) Log.Write(label + ": rewrote " + changed + " old references");
            if (unresolved.Count > 0)
            {
                Log.Write(label + ": " + unresolved.Count + " references don't exist on Android and were switched off");
                foreach (var name in unresolved.Take(60)) Log.Write("  " + name);
            }

            using var output = new MemoryStream();
            module.Write(output);
            return output.ToArray();
        }

        private sealed class LoadedResolver : DefaultAssemblyResolver
        {
            private readonly Dictionary<string, AssemblyDefinition> stubs = new Dictionary<string, AssemblyDefinition>();

            public override AssemblyDefinition Resolve(AssemblyNameReference name)
            {
                if (stubs.TryGetValue(name.Name, out var stub)) return stub;
                try
                {
                    return base.Resolve(name);
                }
                catch (AssemblyResolutionException)
                {
                    var loaded = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(found => found.GetName().Name == name.Name);
                    if (loaded == null) throw;
                    return stubs[name.Name] = Describe(loaded);
                }
            }

            private static AssemblyDefinition Describe(Assembly loaded)
            {
                var own = loaded.GetName();
                var assembly = AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition(own.Name, own.Version), own.Name, ModuleKind.Dll);
                var module = assembly.MainModule;
                var added = new Dictionary<Type, TypeDefinition>();

                TypeDefinition Add(Type type)
                {
                    if (added.TryGetValue(type, out var known)) return known;
                    var made = new TypeDefinition(type.IsNested ? "" : type.Namespace ?? "", type.Name,
                        type.IsNested ? Mono.Cecil.TypeAttributes.NestedPublic : Mono.Cecil.TypeAttributes.Public);
                    added[type] = made;
                    if (type.IsNested) Add(type.DeclaringType).NestedTypes.Add(made);
                    else module.Types.Add(made);
                    if (type.IsEnum)
                    {
                        made.BaseType = new TypeReference("System", "Enum", module, module.TypeSystem.CoreLibrary);
                        made.Fields.Add(new FieldDefinition("value__",
                            Mono.Cecil.FieldAttributes.Public | Mono.Cecil.FieldAttributes.SpecialName | Mono.Cecil.FieldAttributes.RTSpecialName,
                            Underlying(module, Enum.GetUnderlyingType(type))));
                    }
                    return made;
                }

                Type[] types;
                try
                {
                    types = loaded.GetTypes();
                }
                catch (ReflectionTypeLoadException error)
                {
                    types = error.Types.Where(type => type != null).ToArray();
                }
                foreach (var type in types.Where(type => type.IsValueType))
                {
                    var made = Add(type);
                    if (made.BaseType == null) made.BaseType = new TypeReference("System", "ValueType", module, module.TypeSystem.CoreLibrary);
                }
                return assembly;
            }

            private static TypeReference Underlying(ModuleDefinition module, Type type)
            {
                switch (Type.GetTypeCode(type))
                {
                    case TypeCode.SByte: return module.TypeSystem.SByte;
                    case TypeCode.Byte: return module.TypeSystem.Byte;
                    case TypeCode.Int16: return module.TypeSystem.Int16;
                    case TypeCode.UInt16: return module.TypeSystem.UInt16;
                    case TypeCode.UInt32: return module.TypeSystem.UInt32;
                    case TypeCode.Int64: return module.TypeSystem.Int64;
                    case TypeCode.UInt64: return module.TypeSystem.UInt64;
                    default: return module.TypeSystem.Int32;
                }
            }
        }

        private static void MoveTypes(ModuleDefinition module)
        {
            foreach (var reference in module.GetTypeReferences().ToList().OrderBy(reference => reference.FullName.Count(c => c == '/')))
            {
                if (reference.DeclaringType != null) reference.Name = reference.Name;
                if (!IsGame(reference) || Find(reference.FullName) != null) continue;
                if (nested.TryGetValue(reference.FullName, out var facade))
                {
                    var outer = module.ImportReference(facade.DeclaringType);
                    reference.DeclaringType = outer;
                    reference.Namespace = "";
                    reference.Name = facade.Name;
                    continue;
                }
                if (reference.DeclaringType != null)
                {
                    var outside = reference.DeclaringType;
                    while (outside.DeclaringType != null) outside = outside.DeclaringType;
                    var unnested = renamed.TryGetValue(reference.FullName, out var other)
                        ? Find(other)
                        : Find(outside.Namespace + "." + reference.Name);
                    if (unnested == null) continue;
                    var replacement = module.ImportReference(unnested);
                    reference.DeclaringType = null;
                    reference.Namespace = replacement.Namespace;
                    reference.Name = replacement.Name;
                    reference.Scope = replacement.Scope;
                    continue;
                }
                if (reference.Namespace == "Force.DeepCloner")
                {
                    var cloner = module.AssemblyReferences.FirstOrDefault(found => found.Name == "DeepCloner");
                    if (cloner == null) module.AssemblyReferences.Add(cloner = new AssemblyNameReference("DeepCloner", new Version(0, 10, 0, 0)));
                    reference.Scope = cloner;
                    continue;
                }
                Type moved = null;
                if (renamed.TryGetValue(reference.FullName, out var next))
                {
                    moved = Find(next);
                }
                else
                {
                    var matches = GameTypes().Where(type => !type.IsNested && type.Name == reference.Name).Take(2).ToList();
                    if (matches.Count == 1) moved = matches[0];
                }
                if (moved == null) continue;
                var imported = module.ImportReference(moved);
                reference.Namespace = imported.Namespace;
                reference.Name = imported.Name;
                reference.Scope = imported.Scope;
            }
        }

        private static IEnumerable<Type> GameTypes()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies().Where(assembly => GameAssemblies.Contains(assembly.GetName().Name)))
            {
                Type[] found;
                try
                {
                    found = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException error)
                {
                    found = error.Types.Where(type => type != null).ToArray();
                }
                foreach (var type in found) yield return type;
            }
        }

        private static Type Find(string name)
        {
            if (types.TryGetValue(name, out var cached)) return cached;
            var runtime = name.Replace('/', '+');
            var found = AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => GameAssemblies.Contains(assembly.GetName().Name))
                .Select(assembly => assembly.GetType(runtime))
                .FirstOrDefault(type => type != null);
            types[name] = found;
            return found;
        }

        private static bool IsGame(TypeReference type) => type != null && !(type is ArrayType) && GameAssemblies.Contains(type.GetElementType().Scope?.Name);

        private static string Sig(TypeReference type)
        {
            switch (type)
            {
                case GenericParameter parameter:
                    return (parameter.Type == GenericParameterType.Method ? "!!" : "!") + parameter.Position;
                case GenericInstanceType generic:
                    return Sig(generic.ElementType) + "<" + string.Join(",", generic.GenericArguments.Select(Sig)) + ">";
                case ByReferenceType reference:
                    return Sig(reference.ElementType) + "&";
                case ArrayType array:
                    return Sig(array.ElementType) + "[" + new string(',', array.Rank - 1) + "]";
                case RequiredModifierType required:
                    return Sig(required.ElementType);
                case OptionalModifierType optional:
                    return Sig(optional.ElementType);
                default:
                    return type.FullName;
            }
        }

        private static string Sig(Type type)
        {
            if (type.IsByRef) return Sig(type.GetElementType()) + "&";
            if (type.IsArray) return Sig(type.GetElementType()) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
            if (type.IsGenericParameter) return (type.DeclaringMethod != null ? "!!" : "!") + type.GenericParameterPosition;
            if (type.IsGenericType)
            {
                return type.GetGenericTypeDefinition().FullName.Replace('+', '/') + "<" + string.Join(",", type.GetGenericArguments().Select(Sig)) + ">";
            }
            return (type.FullName ?? type.Name).Replace('+', '/');
        }

        private static IEnumerable<Type> Chain(Type type)
        {
            for (; type != null; type = type.BaseType) yield return type;
        }

        private static IEnumerable<string> Names(TypeReference declaring)
        {
            var name = declaring.GetElementType().FullName;
            var real = Find(name);
            if (real == null) return new[] { name };
            return Chain(real).Concat(real.GetInterfaces())
                .Select(type => (type.IsGenericType ? type.GetGenericTypeDefinition() : type).FullName?.Replace('+', '/'))
                .Where(found => found != null);
        }

        private static bool Matches(IList<ParameterDefinition> own, IList<ParameterDefinition> wanted) =>
            own.Count == wanted.Count && !own.Where((p, i) => Sig(p.ParameterType) != Sig(wanted[i].ParameterType)).Any();

        private static bool Exists(MethodReference call)
        {
            var real = Find(call.DeclaringType.GetElementType().FullName);
            if (real == null) return false;
            var wanted = call.GetElementMethod();
            bool Same(MethodBase method)
            {
                var parameters = method.GetParameters();
                return method.Name == wanted.Name
                    && method.IsStatic != wanted.HasThis
                    && parameters.Length == wanted.Parameters.Count
                    && !parameters.Where((p, i) => Sig(p.ParameterType) != Sig(wanted.Parameters[i].ParameterType)).Any()
                    && (!(method is MethodInfo info) || Sig(info.ReturnType) == Sig(wanted.ReturnType));
            }
            if (wanted.Name == ".ctor") return real.GetConstructors(Declared).Any(Same);
            return Chain(real).Concat(real.GetInterfaces()).Any(type => type.GetMethods(Declared).Any(Same));
        }

        private static MethodDefinition FindFacade(Instruction instruction, MethodReference call)
        {
            var wanted = call.GetElementMethod();
            if (wanted.Name == "op_Implicit" && wanted.Parameters.Count == 1
                && conversions.TryGetValue(wanted.Parameters[0].ParameterType.FullName, out var conversion)
                && facades.TryGetValue("*Conversions", out var converters))
            {
                return converters.SelectMany(type => type.Methods).FirstOrDefault(method => method.Name == conversion);
            }
            var constructor = wanted.Name == ".ctor";
            if (constructor && instruction.OpCode != OpCodes.Newobj) return null;

            foreach (var name in Names(wanted.DeclaringType))
            {
                if (!facades.TryGetValue(name, out var list)) continue;
                foreach (var method in list.SelectMany(type => type.Methods).Where(method => method.IsPublic))
                {
                    if (((call as GenericInstanceMethod)?.GenericArguments.Count ?? 0) != method.GenericParameters.Count) continue;
                    var anyCue = method.Name == "AddCue" && wanted.Name == "AddCue" && method.Parameters.Count == 1 && wanted.Parameters.Count == 1;
                    if (!anyCue && !Matches(method.Parameters, wanted.Parameters)) continue;
                    if (constructor && method.Name == "Constructor" && Sig(method.ReturnType) == Sig(wanted.DeclaringType)) return method;
                    if (method.Name == wanted.Name && method.IsStatic != wanted.HasThis && Sig(method.ReturnType) == Sig(wanted.ReturnType)) return method;
                }
            }
            return null;
        }

        private static MethodReference Import(ModuleDefinition module, MethodDefinition target, MethodReference call)
        {
            MethodReference result = module.ImportReference(target);
            if (target.DeclaringType.HasGenericParameters && call.DeclaringType is GenericInstanceType owner)
            {
                var instance = new GenericInstanceType(result.DeclaringType);
                foreach (var argument in owner.GenericArguments) instance.GenericArguments.Add(argument);
                var copy = new MethodReference(result.Name, result.ReturnType, instance) { HasThis = result.HasThis };
                foreach (var parameter in result.Parameters) copy.Parameters.Add(new ParameterDefinition(parameter.ParameterType));
                result = copy;
            }
            if (call is GenericInstanceMethod generic)
            {
                var instance = new GenericInstanceMethod(result);
                foreach (var argument in generic.GenericArguments) instance.GenericArguments.Add(argument);
                result = instance;
            }
            return result;
        }

        private static bool Reflective(ModuleDefinition module, Instruction instruction, MethodReference call)
        {
            if (instruction.OpCode != OpCodes.Call && instruction.OpCode != OpCodes.Callvirt) return false;
            var owner = call.DeclaringType.FullName;
            if (owner != "System.Type" && owner != "System.Reflection.MethodBase") return false;
            var target = reflection.Methods.Where(method => method.IsPublic && method.Name == call.Name).FirstOrDefault(method =>
            {
                var parameters = method.Parameters;
                return parameters.Count == call.Parameters.Count + 1
                    && parameters[0].ParameterType.FullName == owner
                    && !call.Parameters.Where((p, i) => p.ParameterType.FullName != parameters[i + 1].ParameterType.FullName).Any();
            });
            if (target == null) return false;
            instruction.OpCode = OpCodes.Call;
            instruction.Operand = module.ImportReference(target);
            return true;
        }

        private static int RewriteCall(ModuleDefinition module, Mono.Cecil.Cil.MethodBody body, Instruction instruction, MethodReference call, ISet<string> unresolved)
        {
            if (Reflective(module, instruction, call)) return 1;
            if (!IsGame(call.DeclaringType) || Exists(call)) return 0;

            var target = FindFacade(instruction, call);
            if (target != null)
            {
                var replacement = Import(module, target, call);
                if (instruction.Previous != null && (instruction.Previous.OpCode == OpCodes.Constrained || instruction.Previous.OpCode == OpCodes.Tail))
                {
                    Clear(instruction.Previous);
                }
                if (instruction.OpCode == OpCodes.Ldvirtftn)
                {
                    if (instruction.Previous?.OpCode == OpCodes.Dup) Clear(instruction.Previous);
                    instruction.OpCode = OpCodes.Ldftn;
                }
                else if (instruction.OpCode != OpCodes.Ldftn)
                {
                    instruction.OpCode = OpCodes.Call;
                }
                instruction.Operand = replacement;
                return 1;
            }

            if (Substitute(module, body, instruction, call) || BaseConstructor(module, body, instruction, call)) return 1;
            if (Fill(module, body, instruction, call)) return 1;
            if (UseField(module, instruction, call)) return 1;
            if (Widen(module, instruction, call) || Trim(module, body, instruction, call)) return 1;
            if (StandInProperty(module, body, instruction, call)) return 1;
            unresolved.Add(call.FullName);
            Disable(module, body, instruction, call);
            return 0;
        }

        private static bool Substitute(ModuleDefinition module, Mono.Cecil.Cil.MethodBody body, Instruction instruction, MethodReference call)
        {
            var wanted = call.GetElementMethod();
            if (wanted.DeclaringType is GenericInstanceType) return false;
            var code = instruction.OpCode.Code;
            var constructor = wanted.Name == ".ctor";
            if (constructor ? code != Code.Newobj : code != Code.Call && code != Code.Callvirt && code != Code.Ldftn && code != Code.Ldvirtftn) return false;
            var result = constructor ? wanted.DeclaringType : wanted.ReturnType;
            var names = constructor ? new[] { wanted.DeclaringType.FullName } : Names(wanted.DeclaringType);
            var arity = (call as GenericInstanceMethod)?.GenericArguments.Count ?? 0;

            foreach (var name in names)
            {
                var key = name.Substring(Math.Max(name.LastIndexOf('.'), name.LastIndexOf('/')) + 1) + "_" + (constructor ? "New" : wanted.Name);
                if (!substitutes.TryGetValue(key, out var list)) continue;
                foreach (var method in list)
                {
                    var self = wanted.HasThis && !constructor ? 1 : 0;
                    if (method.GenericParameters.Count != arity || method.Parameters.Count != wanted.Parameters.Count + self) continue;
                    if (self == 1 && wanted.DeclaringType.IsValueType) continue;
                    if (wanted.Parameters.Where((p, i) => !Fits(method.Parameters[i + self].ParameterType, p.ParameterType)).Any()) continue;
                    if (!Fits(method.ReturnType, result)) continue;
                    var cast = Sig(method.ReturnType) != Sig(result);
                    var pointer = code == Code.Ldftn || code == Code.Ldvirtftn;
                    if (pointer && cast) continue;

                    MethodReference replacement = module.ImportReference(method);
                    if (call is GenericInstanceMethod generic)
                    {
                        var instance = new GenericInstanceMethod(replacement);
                        foreach (var argument in generic.GenericArguments) instance.GenericArguments.Add(argument);
                        replacement = instance;
                    }
                    var previous = instruction.Previous?.OpCode.Code;
                    if (previous == Code.Constrained || previous == Code.Tail) Clear(instruction.Previous);
                    if (code == Code.Ldvirtftn && instruction.Previous?.OpCode == OpCodes.Dup) Clear(instruction.Previous);
                    instruction.OpCode = pointer ? OpCodes.Ldftn : OpCodes.Call;
                    instruction.Operand = replacement;
                    if (cast)
                    {
                        Lengthen(body);
                        body.GetILProcessor().InsertAfter(instruction, Instruction.Create(OpCodes.Castclass, result));
                    }
                    return true;
                }
            }
            return false;
        }

        private static bool Fits(TypeReference own, TypeReference wanted)
        {
            if (Sig(own) == Sig(wanted)) return true;
            return own.FullName == "System.Object" && !wanted.IsValueType && !(wanted is GenericParameter)
                && !(wanted is ByReferenceType) && wanted.FullName != "System.Void";
        }

        private static bool BaseConstructor(ModuleDefinition module, Mono.Cecil.Cil.MethodBody body, Instruction instruction, MethodReference call)
        {
            if (call.Name != ".ctor" || instruction.OpCode != OpCodes.Call || call.Parameters.Count != 4) return false;
            var name = call.DeclaringType.FullName;
            var collections = name == "StardewValley.Menus.CollectionsPage";
            if (!collections && name != "StardewValley.Menus.SkillsPage") return false;
            if (call.Parameters.Any(p => p.ParameterType.FullName != "System.Int32")) return false;
            var target = Find(name)?.GetConstructors(Declared).FirstOrDefault(found => found.GetParameters().Length == (collections ? 7 : 6));
            if (target == null) return false;

            var locals = call.Parameters.Select(p => new VariableDefinition(module.TypeSystem.Int32)).ToList();
            foreach (var local in locals) body.Variables.Add(local);
            body.InitLocals = true;
            var added = Enumerable.Reverse(locals).Select(local => Instruction.Create(OpCodes.Stloc, local))
                .Concat(locals.Select(local => Instruction.Create(OpCodes.Ldloc, local)))
                .ToList();
            added.Add(Instruction.Create(OpCodes.Ldc_R4, 1f));
            added.Add(Instruction.Create(OpCodes.Ldc_R4, 1f));
            if (collections) added.Add(Instruction.Create(OpCodes.Ldloc, locals[0]));
            Splice(module, body, instruction, added, target);
            return true;
        }

        private static bool Usable(TypeReference type)
        {
            if (type.ContainsGenericParameter) return false;
            if (type is GenericInstanceType generic) return Usable(generic.ElementType) && generic.GenericArguments.All(Usable);
            if (type is TypeSpecification specification) return Usable(specification.ElementType);
            return !IsGame(type) || Find(type.FullName) != null;
        }

        private static bool Absent(TypeReference declaring, string name)
        {
            if (declaring is GenericInstanceType) return false;
            var real = Find(declaring.FullName);
            return real != null && !real.IsValueType && !Chain(real).Any(type => type.GetMember(name, Declared).Length > 0);
        }

        private static MethodReference StandIn(ModuleDefinition module, string name, TypeReference type)
        {
            var method = new GenericInstanceMethod(module.ImportReference(standIns.Methods.First(found => found.Name == name)));
            method.GenericArguments.Add(type);
            return method;
        }

        private static string Key(TypeReference declaring, string member)
        {
            var name = declaring.FullName;
            return name.Substring(Math.Max(name.LastIndexOf('.'), name.LastIndexOf('/')) + 1) + "." + member;
        }

        private static bool StandInProperty(ModuleDefinition module, Mono.Cecil.Cil.MethodBody body, Instruction instruction, MethodReference call)
        {
            if (instruction.OpCode != OpCodes.Call && instruction.OpCode != OpCodes.Callvirt) return false;
            var prefix = instruction.Previous?.OpCode.Code;
            if (prefix == Code.Constrained || prefix == Code.Tail) return false;
            var get = call.Name.StartsWith("get_") && call.Parameters.Count == 0;
            var set = call.Name.StartsWith("set_") && call.Parameters.Count == 1;
            if (!get && !set) return false;
            var type = get ? call.ReturnType : call.Parameters[0].ParameterType;
            var member = call.Name.Substring(4);
            if (!Usable(type) || !Absent(call.DeclaringType, member)) return false;

            var method = StandIn(module, (get ? "Get" : "Set") + (call.HasThis ? "" : "Static"), type);
            Lengthen(body);
            instruction.OpCode = OpCodes.Ldstr;
            instruction.Operand = Key(call.DeclaringType, member);
            body.GetILProcessor().InsertAfter(instruction, Instruction.Create(OpCodes.Call, method));
            return true;
        }

        private static bool UseStandIn(ModuleDefinition module, Mono.Cecil.Cil.MethodBody body, Instruction instruction, FieldReference field)
        {
            var code = instruction.OpCode.Code;
            string name;
            switch (code)
            {
                case Code.Ldfld: name = "Get"; break;
                case Code.Stfld: name = "Set"; break;
                case Code.Ldflda: name = "Address"; break;
                case Code.Ldsfld: name = "GetStatic"; break;
                case Code.Stsfld: name = "SetStatic"; break;
                case Code.Ldsflda: name = "AddressStatic"; break;
                default: return false;
            }
            if (!Usable(field.FieldType) || !Absent(field.DeclaringType, field.Name)) return false;
            if (instruction.Previous?.OpCode == OpCodes.Volatile) Clear(instruction.Previous);
            var method = StandIn(module, name, field.FieldType);
            Lengthen(body);
            instruction.OpCode = OpCodes.Ldstr;
            instruction.Operand = Key(field.DeclaringType, field.Name);
            body.GetILProcessor().InsertAfter(instruction, Instruction.Create(OpCodes.Call, method));
            return true;
        }

        private static void Lengthen(Mono.Cecil.Cil.MethodBody body)
        {
            foreach (var other in body.Instructions)
            {
                if (longBranches.TryGetValue(other.OpCode.Code, out var longer)) other.OpCode = longer;
            }
        }

        private static bool UseField(ModuleDefinition module, Instruction instruction, MethodReference call)
        {
            if (call is GenericInstanceMethod || call.DeclaringType is GenericInstanceType) return false;
            if (instruction.OpCode != OpCodes.Call && instruction.OpCode != OpCodes.Callvirt) return false;
            var prefix = instruction.Previous?.OpCode.Code;
            if (prefix == Code.Constrained || prefix == Code.Tail) return false;
            var get = call.Name.StartsWith("get_") && call.Parameters.Count == 0;
            var set = call.Name.StartsWith("set_") && call.Parameters.Count == 1;
            if (!get && !set) return false;
            var real = Find(call.DeclaringType.FullName);
            if (real == null || real.IsValueType) return false;
            var field = Chain(real).Select(type => type.GetField(call.Name.Substring(4), Declared)).FirstOrDefault(found => found != null);
            if (field == null || field.IsStatic == call.HasThis) return false;
            if (Sig(field.FieldType) != Sig(get ? call.ReturnType : call.Parameters[0].ParameterType)) return false;
            if (field.IsLiteral) return get && UseConstant(instruction, field);
            instruction.OpCode = get ? (field.IsStatic ? OpCodes.Ldsfld : OpCodes.Ldfld) : (field.IsStatic ? OpCodes.Stsfld : OpCodes.Stfld);
            instruction.Operand = module.ImportReference(field);
            return true;
        }

        private static bool UseConstant(Instruction instruction, FieldInfo field)
        {
            var value = field.GetRawConstantValue();
            var load = value == null ? Instruction.Create(OpCodes.Ldnull) : Constant(field.FieldType, value);
            if (load == null) return false;
            instruction.OpCode = load.OpCode;
            instruction.Operand = load.Operand;
            return true;
        }

        private static void AddBridges(ModuleDefinition module, string label)
        {
            var count = 0;
            foreach (var type in module.GetTypes().Where(type => type.IsClass && !type.HasGenericParameters).ToList())
            {
                var ancestors = new List<TypeDefinition>();
                var parent = type.BaseType;
                while (parent is TypeDefinition own && !own.HasGenericParameters)
                {
                    ancestors.Add(own);
                    parent = own.BaseType;
                }
                if (parent == null || parent is GenericInstanceType || !IsGame(parent)) continue;
                var real = Find(parent.FullName);
                if (real == null) continue;
                var inherited = Chain(real).SelectMany(t => t.GetMethods(Declared)).Where(method => method.IsVirtual && !method.IsGenericMethod).ToList();

                foreach (var method in type.Methods.ToList())
                {
                    if (!method.IsVirtual || method.IsNewSlot || method.IsStatic || method.IsAbstract || method.HasGenericParameters || method.HasOverrides) continue;
                    if (ancestors.Any(a => a.Methods.Any(other => other.Name == method.Name && SameParameters(other, method)))) continue;
                    var named = inherited.Where(other => other.Name == method.Name).ToList();
                    if (named.Any(other => Shared(method, other) == method.Parameters.Count && other.GetParameters().Length == method.Parameters.Count)) continue;

                    var target = named
                        .Where(other => !other.IsFinal && (other.IsPublic || other.IsFamily || other.IsFamilyOrAssembly))
                        .Where(other => Sig(other.ReturnType) == Sig(method.ReturnType))
                        .Where(other => other.GetParameters().Length != method.Parameters.Count
                            && Shared(method, other) == Math.Min(method.Parameters.Count, other.GetParameters().Length))
                        .OrderBy(other => Math.Abs(other.GetParameters().Length - method.Parameters.Count))
                        .FirstOrDefault();
                    if (target == null) continue;
                    var wanted = target.GetParameters();
                    if (type.Methods.Any(other => other.Name == method.Name && other.Parameters.Count == wanted.Length
                        && Shared(other, target) == wanted.Length)) continue;

                    Bridge(module, type, method, target);
                    count++;
                }
            }
            if (count > 0) Log.Write(label + ": connected " + count + " overrides to their Android signatures");
        }

        private static bool SameParameters(MethodDefinition a, MethodDefinition b) =>
            a.Parameters.Count == b.Parameters.Count && !a.Parameters.Where((p, i) => Sig(p.ParameterType) != Sig(b.Parameters[i].ParameterType)).Any();

        private static int Shared(MethodDefinition own, MethodInfo other)
        {
            var parameters = other.GetParameters();
            var length = Math.Min(own.Parameters.Count, parameters.Length);
            var same = 0;
            while (same < length && Sig(own.Parameters[same].ParameterType) == Sig(parameters[same].ParameterType)) same++;
            return same;
        }

        private static void Bridge(ModuleDefinition module, TypeDefinition type, MethodDefinition method, MethodInfo target)
        {
            var access = target.IsPublic ? Mono.Cecil.MethodAttributes.Public : Mono.Cecil.MethodAttributes.Family;
            var bridge = new MethodDefinition(method.Name,
                access | Mono.Cecil.MethodAttributes.Virtual | Mono.Cecil.MethodAttributes.HideBySig,
                module.ImportReference(target.ReturnType));
            foreach (var parameter in target.GetParameters()) bridge.Parameters.Add(new ParameterDefinition(module.ImportReference(parameter.ParameterType)));
            type.Methods.Add(bridge);

            var processor = bridge.Body.GetILProcessor();
            processor.Append(Instruction.Create(OpCodes.Ldarg_0));
            for (var i = 0; i < method.Parameters.Count; i++)
            {
                if (i < bridge.Parameters.Count)
                {
                    processor.Append(Instruction.Create(OpCodes.Ldarg, bridge.Parameters[i]));
                    continue;
                }
                var missing = method.Parameters[i].ParameterType;
                if (!missing.IsValueType)
                {
                    processor.Append(Instruction.Create(OpCodes.Ldnull));
                    continue;
                }
                var local = new VariableDefinition(missing);
                bridge.Body.Variables.Add(local);
                bridge.Body.InitLocals = true;
                processor.Append(Instruction.Create(OpCodes.Ldloc, local));
            }
            processor.Append(Instruction.Create(OpCodes.Callvirt, method));
            processor.Append(Instruction.Create(OpCodes.Ret));
        }

        private static void Clear(Instruction instruction)
        {
            instruction.OpCode = OpCodes.Nop;
            instruction.Operand = null;
        }

        private static bool Fill(ModuleDefinition module, Mono.Cecil.Cil.MethodBody body, Instruction instruction, MethodReference call)
        {
            if (call is GenericInstanceMethod || call.DeclaringType is GenericInstanceType) return false;
            if (instruction.OpCode == OpCodes.Ldftn || instruction.OpCode == OpCodes.Ldvirtftn) return false;
            var prefix = instruction.Previous?.OpCode.Code;
            if (prefix == Code.Constrained || prefix == Code.Tail) return false;
            var real = Find(call.DeclaringType.FullName);
            if (real == null) return false;
            var count = call.Parameters.Count;
            IEnumerable<MethodBase> candidates = call.Name == ".ctor"
                ? real.GetConstructors(Declared).Cast<MethodBase>()
                : Chain(real).SelectMany(type => type.GetMethods(Declared)).Where(method => method.Name == call.Name && Sig(method.ReturnType) == Sig(call.ReturnType));
            var best = candidates
                .Where(method => !method.IsGenericMethod && method.IsStatic != call.HasThis)
                .Where(method =>
                {
                    var parameters = method.GetParameters();
                    return parameters.Length > count
                        && !parameters.Take(count).Where((p, i) => Sig(p.ParameterType) != Sig(call.Parameters[i].ParameterType)).Any()
                        && parameters.Skip(count).All(p => p.IsOptional);
                })
                .OrderBy(method => method.GetParameters().Length)
                .FirstOrDefault();
            if (best == null) return false;

            var added = best.GetParameters().Skip(count).SelectMany(parameter => Default(module, body, parameter)).ToList();
            Splice(module, body, instruction, added, best);
            return true;
        }

        private static void Splice(ModuleDefinition module, Mono.Cecil.Cil.MethodBody body, Instruction instruction, List<Instruction> added, MethodBase best)
        {
            foreach (var other in body.Instructions)
            {
                if (longBranches.TryGetValue(other.OpCode.Code, out var longer)) other.OpCode = longer;
            }
            var final = Instruction.Create(OpCodes.Nop);
            final.OpCode = instruction.OpCode;
            final.Operand = module.ImportReference(best);
            added.Add(final);
            instruction.OpCode = added[0].OpCode;
            instruction.Operand = added[0].Operand;
            var last = instruction;
            var processor = body.GetILProcessor();
            foreach (var next in added.Skip(1))
            {
                processor.InsertAfter(last, next);
                last = next;
            }
        }

        private static void Disable(ModuleDefinition module, Mono.Cecil.Cil.MethodBody body, Instruction instruction, MethodReference call)
        {
            var code = instruction.OpCode.Code;
            if (code != Code.Call && code != Code.Callvirt && code != Code.Newobj) return;
            if (call.Name == ".ctor" && code != Code.Newobj) return;
            var result = code == Code.Newobj ? call.DeclaringType : call.ReturnType;
            if (result.ContainsGenericParameter) return;
            var pops = call.Parameters.Count + (call.HasThis && code != Code.Newobj ? 1 : 0);
            var added = Enumerable.Range(0, pops).Select(_ => Instruction.Create(OpCodes.Pop)).ToList();
            if (code == Code.Newobj && !result.IsValueType) added.Add(Instruction.Create(OpCodes.Ldnull));
            else if (result.FullName != "System.Void") added.AddRange(Empty(body, result, false));
            Replace(body, instruction, added);
        }

        private static void Disable(ModuleDefinition module, Mono.Cecil.Cil.MethodBody body, Instruction instruction, FieldReference field)
        {
            var type = field.FieldType;
            if (type.ContainsGenericParameter) return;
            var code = instruction.OpCode.Code;
            var pops = code == Code.Ldfld || code == Code.Ldflda || code == Code.Stsfld ? 1 : code == Code.Stfld ? 2 : 0;
            var added = Enumerable.Range(0, pops).Select(_ => Instruction.Create(OpCodes.Pop)).ToList();
            if (code == Code.Ldfld || code == Code.Ldsfld) added.AddRange(Empty(body, type, false));
            else if (code == Code.Ldflda || code == Code.Ldsflda) added.AddRange(Empty(body, type, true));
            else if (code != Code.Stfld && code != Code.Stsfld) return;
            Replace(body, instruction, added);
        }

        private static IEnumerable<Instruction> Empty(Mono.Cecil.Cil.MethodBody body, TypeReference type, bool address)
        {
            if (!address && !type.IsValueType)
            {
                if (IsCollection(type))
                {
                    yield return Instruction.Create(OpCodes.Call, StandIn(body.Method.Module, "Default", type));
                    yield break;
                }
                yield return Instruction.Create(OpCodes.Ldnull);
                yield break;
            }
            var local = new VariableDefinition(type);
            body.Variables.Add(local);
            body.InitLocals = true;
            yield return Instruction.Create(OpCodes.Ldloca, local);
            yield return Instruction.Create(OpCodes.Initobj, type);
            yield return Instruction.Create(address ? OpCodes.Ldloca : OpCodes.Ldloc, local);
        }

        private static bool IsCollection(TypeReference type)
        {
            if (!(type is ArrayType) && !(type is GenericInstanceType)) return false;
            return (type is ArrayType || type.Namespace == "System.Collections.Generic"
                || type.GetElementType().Namespace == "System.Collections.Generic") && Usable(type);
        }

        private static void Replace(Mono.Cecil.Cil.MethodBody body, Instruction instruction, List<Instruction> added)
        {
            var previous = instruction.Previous?.OpCode.Code;
            if (previous == Code.Constrained || previous == Code.Tail || previous == Code.Volatile) Clear(instruction.Previous);
            foreach (var other in body.Instructions)
            {
                if (longBranches.TryGetValue(other.OpCode.Code, out var longer)) other.OpCode = longer;
            }
            if (added.Count == 0)
            {
                Clear(instruction);
                return;
            }
            instruction.OpCode = added[0].OpCode;
            instruction.Operand = added[0].Operand;
            var processor = body.GetILProcessor();
            var last = instruction;
            foreach (var next in added.Skip(1))
            {
                processor.InsertAfter(last, next);
                last = next;
            }
        }

        private static bool Widen(ModuleDefinition module, Instruction instruction, MethodReference call)
        {
            const string wider = "System.Collections.Generic.IList`1<";
            var wanted = Sig(call.ReturnType);
            if (!wanted.StartsWith(wider) || call.DeclaringType is GenericInstanceType || call is GenericInstanceMethod) return false;
            var real = Find(call.DeclaringType.FullName);
            if (real == null) return false;
            var narrower = "System.Collections.Generic.List`1<" + wanted.Substring(wider.Length);
            var found = Chain(real).SelectMany(type => type.GetMethods(Declared)).FirstOrDefault(method =>
                method.Name == call.Name && method.IsStatic != call.HasThis && Sig(method.ReturnType) == narrower
                && method.GetParameters().Length == call.Parameters.Count
                && !method.GetParameters().Where((p, i) => Sig(p.ParameterType) != Sig(call.Parameters[i].ParameterType)).Any());
            if (found == null) return false;
            instruction.Operand = module.ImportReference(found);
            return true;
        }

        private static bool Trim(ModuleDefinition module, Mono.Cecil.Cil.MethodBody body, Instruction instruction, MethodReference call)
        {
            var key = call.DeclaringType.FullName + "::" + call.Name + "/" + call.Parameters.Count;
            var listed = trimmed.TryGetValue(key, out var limit);
            if (instruction.OpCode == OpCodes.Ldftn || instruction.OpCode == OpCodes.Ldvirtftn) return false;
            var real = Find(call.DeclaringType.FullName);
            if (real == null) return false;
            IEnumerable<MethodBase> candidates = call.Name == ".ctor"
                ? real.GetConstructors(Declared).Cast<MethodBase>()
                : Chain(real).SelectMany(type => type.GetMethods(Declared)).Where(method => method.Name == call.Name);
            int Leading(MethodBase method)
            {
                var parameters = method.GetParameters();
                var length = Math.Min(listed ? limit : call.Parameters.Count, parameters.Length);
                var same = 0;
                while (same < length && Sig(parameters[same].ParameterType) == Sig(call.Parameters[same].ParameterType)) same++;
                return same;
            }
            var best = candidates
                .Where(method => !method.IsGenericMethod && method.IsStatic != call.HasThis
                    && (!(method is MethodInfo info) || Sig(info.ReturnType) == Sig(call.ReturnType)))
                .Where(method => Leading(method) < call.Parameters.Count && (listed ? Leading(method) == limit : Leading(method) > 0)
                    && method.GetParameters().Skip(Leading(method)).All(p => p.IsOptional))
                .OrderByDescending(Leading)
                .FirstOrDefault();
            if (best == null) return false;
            var keep = Leading(best);
            var added = Enumerable.Range(0, call.Parameters.Count - keep).Select(_ => Instruction.Create(OpCodes.Pop))
                .Concat(best.GetParameters().Skip(keep).SelectMany(parameter => Default(module, body, parameter)))
                .ToList();
            Splice(module, body, instruction, added, best);
            return true;
        }

        private static IEnumerable<Instruction> Default(ModuleDefinition module, Mono.Cecil.Cil.MethodBody body, ParameterInfo parameter)
        {
            var type = parameter.ParameterType;
            var inner = Nullable.GetUnderlyingType(type);
            var value = parameter.HasDefaultValue ? parameter.DefaultValue : null;
            if (value != null && value != DBNull.Value && value != Type.Missing)
            {
                var load = Constant(inner ?? type, value);
                if (load != null)
                {
                    yield return load;
                    if (inner != null) yield return Instruction.Create(OpCodes.Newobj, module.ImportReference(type.GetConstructor(new[] { inner })));
                    yield break;
                }
            }
            if (!type.IsValueType)
            {
                yield return Instruction.Create(OpCodes.Ldnull);
                yield break;
            }
            var reference = module.ImportReference(type);
            var local = new VariableDefinition(reference);
            body.Variables.Add(local);
            body.InitLocals = true;
            yield return Instruction.Create(OpCodes.Ldloca, local);
            yield return Instruction.Create(OpCodes.Initobj, reference);
            yield return Instruction.Create(OpCodes.Ldloc, local);
        }

        private static Instruction Constant(Type type, object value)
        {
            if (type == typeof(string)) return Instruction.Create(OpCodes.Ldstr, (string)value);
            if (type == typeof(float)) return Instruction.Create(OpCodes.Ldc_R4, Convert.ToSingle(value));
            if (type == typeof(double)) return Instruction.Create(OpCodes.Ldc_R8, Convert.ToDouble(value));
            if (type == typeof(long)) return Instruction.Create(OpCodes.Ldc_I8, Convert.ToInt64(value));
            if (type == typeof(ulong)) return Instruction.Create(OpCodes.Ldc_I8, unchecked((long)Convert.ToUInt64(value)));
            if (type == typeof(uint)) return Instruction.Create(OpCodes.Ldc_I4, unchecked((int)Convert.ToUInt32(value)));
            if (type.IsEnum || type.IsPrimitive) return Instruction.Create(OpCodes.Ldc_I4, Convert.ToInt32(value));
            return null;
        }

        private static int RewriteField(ModuleDefinition module, Mono.Cecil.Cil.MethodBody body, Instruction instruction, FieldReference field, ISet<string> unresolved)
        {
            if (!IsGame(field.DeclaringType)) return 0;
            var real = Find(field.DeclaringType.GetElementType().FullName);
            var existing = real == null ? null : Chain(real).Select(type => type.GetField(field.Name, Declared)).FirstOrDefault(found => found != null);
            var code = instruction.OpCode.Code;
            if (existing != null)
            {
                if (existing.IsLiteral) return code == Code.Ldsfld && UseConstant(instruction, existing) ? 1 : 0;
                var expected = Sig(field.FieldType);
                var actual = Sig(existing.FieldType);
                if (expected == actual) return 0;
                const string wider = "System.Collections.Generic.IList`1<";
                if ((code == Code.Ldfld || code == Code.Ldsfld) && !(field.DeclaringType is GenericInstanceType)
                    && expected.StartsWith(wider) && actual == "System.Collections.Generic.List`1<" + expected.Substring(wider.Length))
                {
                    instruction.Operand = module.ImportReference(existing);
                    return 1;
                }
                if (!(field.DeclaringType is GenericInstanceType) && !(field.FieldType is GenericInstanceType) && !field.FieldType.IsValueType)
                {
                    var asked = Find(field.FieldType.FullName);
                    if (asked != null && !existing.FieldType.IsValueType)
                    {
                        var load = code == Code.Ldfld || code == Code.Ldsfld;
                        var store = code == Code.Stfld || code == Code.Stsfld;
                        if (load && existing.FieldType.IsAssignableFrom(asked))
                        {
                            instruction.Operand = module.ImportReference(existing);
                            foreach (var other in body.Instructions)
                            {
                                if (longBranches.TryGetValue(other.OpCode.Code, out var longer)) other.OpCode = longer;
                            }
                            var cast = Instruction.Create(OpCodes.Isinst, field.FieldType);
                            var processor = body.GetILProcessor();
                            processor.InsertAfter(instruction, cast);
                            var next = cast.Next;
                            if (next != null && field.FieldType.Name.StartsWith("Clickable"))
                            {
                                var copy = Instruction.Create(OpCodes.Dup);
                                var found = Instruction.Create(OpCodes.Brtrue, next);
                                var drop = Instruction.Create(OpCodes.Pop);
                                processor.InsertAfter(cast, copy);
                                processor.InsertAfter(copy, found);
                                processor.InsertAfter(found, drop);
                                processor.InsertAfter(drop, Instruction.Create(OpCodes.Call, StandIn(module, "Default", field.FieldType)));
                            }
                            return 1;
                        }
                        if ((load && asked.IsAssignableFrom(existing.FieldType)) || (store && existing.FieldType.IsAssignableFrom(asked)))
                        {
                            instruction.Operand = module.ImportReference(existing);
                            return 1;
                        }
                    }
                }
                unresolved.Add(field.FullName + " (is " + actual + " on Android)");
                return 0;
            }

            var read = code == Code.Ldfld || code == Code.Ldsfld;
            var write = code == Code.Stfld || code == Code.Stsfld;
            var isStatic = code == Code.Ldsfld || code == Code.Stsfld;
            if (read || write)
            {
                var wanted = Sig(field.FieldType);
                MethodReference accessor = null;
                var virtualCall = false;
                var property = real == null ? null : Chain(real)
                    .Select(type => type.GetProperty(field.Name, Declared))
                    .FirstOrDefault(found => found != null);
                var method = read ? property?.GetGetMethod(true) : property?.GetSetMethod(true);
                if (method != null && method.IsStatic == isStatic && (isStatic || !real.IsValueType) && Sig(property.PropertyType) == wanted && !(field.DeclaringType is GenericInstanceType))
                {
                    accessor = module.ImportReference(method);
                    virtualCall = !isStatic;
                }
                else
                {
                    var name = (read ? "get_" : "set_") + field.Name;
                    var target = Names(field.DeclaringType)
                        .Where(facades.ContainsKey)
                        .SelectMany(key => facades[key])
                        .SelectMany(type => type.Methods)
                        .FirstOrDefault(found => found.Name == name && found.IsStatic == isStatic
                            && Sig(read ? found.ReturnType : found.Parameters[0].ParameterType) == wanted);
                    if (target != null) accessor = module.ImportReference(target);
                }
                if (accessor != null)
                {
                    if (instruction.Previous?.OpCode == OpCodes.Volatile) Clear(instruction.Previous);
                    instruction.OpCode = virtualCall ? OpCodes.Callvirt : OpCodes.Call;
                    instruction.Operand = accessor;
                    return 1;
                }
            }
            if (UseStandIn(module, body, instruction, field)) return 1;
            unresolved.Add(field.FullName);
            return 0;
        }
    }
}
