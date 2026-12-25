using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace StardewModdingAPI
{
    internal static class PcCodeView
    {
        private const string Id = "StarModding.PcCodeView";

        private enum Kind { Load, Address, Store }

        private sealed class Change
        {
            internal OpCode OldCode;
            internal object OldOperand;
            internal OpCode NewCode;
            internal object NewOperand;
        }

        private sealed class State
        {
            internal readonly Dictionary<int, int> ToAndroid = new Dictionary<int, int>();
            internal readonly Dictionary<int, LocalBuilder> Android = new Dictionary<int, LocalBuilder>();
            internal readonly HashSet<object> Views = new HashSet<object>();
            internal readonly Dictionary<CodeInstruction, Change> Changes = new Dictionary<CodeInstruction, Change>();
        }

        internal static readonly HashSet<string> AndroidBuilt = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static Dictionary<string, string> rows;
        private static State state;

        internal static void Install()
        {
            var functions = typeof(Harmony).Assembly.GetType("HarmonyLib.PatchFunctions", true);
            var update = AccessTools.Method(functions, "UpdateWrapper")
                ?? throw new MissingMethodException("HarmonyLib.PatchFunctions", "UpdateWrapper");
            new Harmony(Id).Patch(update, prefix: new HarmonyMethod(AccessTools.Method(typeof(PcCodeView), nameof(BeforeUpdateWrapper))));
        }

        private static void BeforeUpdateWrapper(MethodBase original, PatchInfo patchInfo)
        {
            try
            {
                if (Find(original) == null) return;
                var others = patchInfo.transpilers.Where(patch => patch.owner != Id).ToList();
                var present = patchInfo.transpilers.Length != others.Count;
                var wanted = others.Count > 0 && !others.Any(patch => AndroidBuilt.Contains(patch.PatchMethod.DeclaringType?.Assembly.GetName().Name ?? ""));
                if (wanted && !present)
                {
                    AccessTools.Method(typeof(PatchInfo), "AddTranspilers").Invoke(patchInfo, new object[]
                    {
                        Id, new[] { Step(nameof(ShowPc), int.MaxValue), Step(nameof(ShowAndroid), int.MinValue) }
                    });
                }
                else if (!wanted && present)
                {
                    AccessTools.Method(typeof(PatchInfo), "RemoveTranspiler").Invoke(patchInfo, new object[] { Id });
                }
            }
            catch (Exception e)
            {
                Log.Once("PC code view failed: " + e);
            }
        }

        private static HarmonyMethod Step(string name, int priority) =>
            new HarmonyMethod(AccessTools.Method(typeof(PcCodeView), name)) { priority = priority };

        private static string Find(MethodBase method)
        {
            if (method?.DeclaringType == null) return null;
            if (rows == null)
            {
                rows = PcLocalTable.Rows.Split('\n')
                    .Select(line => line.Trim())
                    .Where(line => line.Length > 0)
                    .ToDictionary(line => line.Substring(0, line.LastIndexOf('|')), line => line.Substring(line.LastIndexOf('|') + 1));
            }
            var body = method.GetMethodBody();
            var code = body?.GetILAsByteArray();
            if (code == null) return null;
            var key = method.DeclaringType.FullName.Replace('+', '/') + "|" + method.Name + "|" + method.GetParameters().Length
                + "|" + code.Length + "|" + body.LocalVariables.Count;
            return rows.TryGetValue(key, out var found) ? found : null;
        }

        private static IEnumerable<CodeInstruction> ShowPc(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            var codes = instructions.ToList();
            state = null;
            try
            {
                var row = Find(__originalMethod);
                if (row == null) return codes;

                var moved = row.Split(',').Select(pair => pair.Split(':')).ToDictionary(pair => int.Parse(pair[0]), pair => int.Parse(pair[1]));
                var locals = __originalMethod.GetMethodBody().LocalVariables;
                var next = new State();
                var types = new Dictionary<int, Type>();
                foreach (var local in locals)
                {
                    var view = moved.TryGetValue(local.LocalIndex, out var other) ? other : local.LocalIndex;
                    next.ToAndroid[view] = local.LocalIndex;
                    types[view] = local.LocalType;
                }

                var generator = new DynamicMethod("PcLocals", typeof(void), Type.EmptyTypes).GetILGenerator();
                var views = new List<LocalBuilder>();
                for (var i = 0; i <= types.Keys.Max(); i++)
                {
                    var made = generator.DeclareLocal(types.TryGetValue(i, out var type) ? type : typeof(object));
                    views.Add(made);
                    next.Views.Add(made);
                }

                foreach (var code in codes)
                {
                    if (!Read(code, out var kind, out var slot)) continue;
                    if (code.operand is LocalBuilder builder) next.Android[slot] = builder;
                    if (!moved.TryGetValue(slot, out var view) || view == slot) continue;
                    var change = new Change { OldCode = code.opcode, OldOperand = code.operand };
                    Write(code, kind, view, views[view]);
                    change.NewCode = code.opcode;
                    change.NewOperand = code.operand;
                    next.Changes[code] = change;
                }
                state = next;
            }
            catch (Exception e)
            {
                Log.Once("PC code view failed: " + e);
            }
            return codes;
        }

        private static IEnumerable<CodeInstruction> ShowAndroid(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            var current = state;
            state = null;
            if (current == null) return codes;
            foreach (var code in codes)
            {
                if (current.Changes.TryGetValue(code, out var change) && code.opcode == change.NewCode && Equals(code.operand, change.NewOperand))
                {
                    code.opcode = change.OldCode;
                    code.operand = change.OldOperand;
                    continue;
                }
                if (!Read(code, out var kind, out var view)) continue;
                if (code.operand is LocalBuilder && !current.Views.Contains(code.operand)) continue;
                if (!current.ToAndroid.TryGetValue(view, out var slot)) continue;
                current.Android.TryGetValue(slot, out var builder);
                if (builder == null && (slot > 3 || kind == Kind.Address)) continue;
                Write(code, kind, slot, builder);
            }
            return codes;
        }

        private static bool Read(CodeInstruction code, out Kind kind, out int slot)
        {
            var op = code.opcode;
            kind = Kind.Load;
            slot = -1;
            if (op == OpCodes.Ldloc_0) slot = 0;
            else if (op == OpCodes.Ldloc_1) slot = 1;
            else if (op == OpCodes.Ldloc_2) slot = 2;
            else if (op == OpCodes.Ldloc_3) slot = 3;
            else if (op == OpCodes.Stloc_0) { kind = Kind.Store; slot = 0; }
            else if (op == OpCodes.Stloc_1) { kind = Kind.Store; slot = 1; }
            else if (op == OpCodes.Stloc_2) { kind = Kind.Store; slot = 2; }
            else if (op == OpCodes.Stloc_3) { kind = Kind.Store; slot = 3; }
            else
            {
                if (op == OpCodes.Ldloca || op == OpCodes.Ldloca_S) kind = Kind.Address;
                else if (op == OpCodes.Stloc || op == OpCodes.Stloc_S) kind = Kind.Store;
                else if (op != OpCodes.Ldloc && op != OpCodes.Ldloc_S) return false;
                if (code.operand is LocalVariableInfo local) slot = local.LocalIndex;
                else if (code.operand is IConvertible number) slot = number.ToInt32(null);
            }
            return slot >= 0;
        }

        private static void Write(CodeInstruction code, Kind kind, int slot, LocalBuilder builder)
        {
            if (kind == Kind.Address)
            {
                code.opcode = slot < 256 ? OpCodes.Ldloca_S : OpCodes.Ldloca;
                code.operand = builder;
                return;
            }
            var load = kind == Kind.Load;
            if (slot < 4)
            {
                var shorts = load
                    ? new[] { OpCodes.Ldloc_0, OpCodes.Ldloc_1, OpCodes.Ldloc_2, OpCodes.Ldloc_3 }
                    : new[] { OpCodes.Stloc_0, OpCodes.Stloc_1, OpCodes.Stloc_2, OpCodes.Stloc_3 };
                code.opcode = shorts[slot];
                code.operand = null;
                return;
            }
            if (slot < 256) code.opcode = load ? OpCodes.Ldloc_S : OpCodes.Stloc_S;
            else code.opcode = load ? OpCodes.Ldloc : OpCodes.Stloc;
            code.operand = builder;
        }
    }
}
