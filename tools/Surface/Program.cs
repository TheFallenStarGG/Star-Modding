using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;

var files = new[] { "StardewModdingAPI.dll", "SMAPI.Toolkit.dll", "SMAPI.Toolkit.CoreInterfaces.dll" };
var official = Read(args[0], true);
var ours = Read(args[1], false);
var missing = official.Where(entry => !ours.Contains(entry)).ToList();
var missingTypes = missing.Count(entry => entry.Member.Length == 0);
var totalTypes = official.Count(entry => entry.Member.Length == 0);

var summary = new List<string>
{
    "## Modding API checklist",
    "",
    $"Types missing: {missingTypes} of {totalTypes}",
    $"Entries missing: {missing.Count} of {official.Count}",
    "",
    "| Namespace | Missing |",
    "| --- | --- |"
};
summary.AddRange(missing.GroupBy(entry => entry.Namespace)
    .OrderByDescending(group => group.Count())
    .Select(group => $"| {group.Key} | {group.Count()} |"));

var report = new List<string>
{
    $"Types missing: {missingTypes} of {totalTypes}",
    $"Entries missing: {missing.Count} of {official.Count}",
    ""
};
report.AddRange(missing.Select(entry => $"{entry.Assembly} | {entry.Type} | {(entry.Member.Length == 0 ? entry.Shape : entry.Member)}"));
File.WriteAllLines(args[2], report);

var page = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
if (page != null) File.AppendAllLines(page, summary);
Console.WriteLine(string.Join(Environment.NewLine, summary));

SortedSet<Entry> Read(string folder, bool required)
{
    var entries = new SortedSet<Entry>(Comparer<Entry>.Create((a, b) => string.CompareOrdinal(a.Key, b.Key)));
    foreach (var file in files)
    {
        var path = Path.Combine(folder, file);
        if (!File.Exists(path))
        {
            if (required) throw new FileNotFoundException("Official reference file not found", path);
            continue;
        }
        using var module = ModuleDefinition.ReadModule(path);
        var assembly = Path.GetFileNameWithoutExtension(file);
        foreach (var type in module.Types.Where(type => type.IsPublic))
        {
            Add(entries, assembly, type.Namespace, type);
        }
    }
    return entries;
}

void Add(SortedSet<Entry> entries, string assembly, string space, TypeDefinition type)
{
    var kind = type.IsInterface ? "interface" : type.IsEnum ? "enum" : type.IsValueType ? "struct" : "class";
    var shape = $"{kind} : {(type.BaseType == null ? "none" : Name(type.BaseType))}";
    void Put(string member) => entries.Add(new Entry(assembly, space, type.FullName, shape, member));

    Put("");
    foreach (var implemented in type.Interfaces)
    {
        Put("implements " + Name(implemented.InterfaceType));
    }
    foreach (var field in type.Fields.Where(field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly))
    {
        var prefix = field.HasConstant ? $"const {field.Constant} " : field.IsStatic ? "static " : "";
        Put($"field {prefix}{Name(field.FieldType)} {field.Name}");
    }
    foreach (var method in type.Methods.Where(method => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly))
    {
        var prefix = method.IsStatic ? "static " : method.IsVirtual && !method.IsFinal ? "virtual " : "";
        var generic = method.HasGenericParameters ? "`" + method.GenericParameters.Count : "";
        var parameters = string.Join(", ", method.Parameters.Select(parameter => Name(parameter.ParameterType)));
        Put($"method {prefix}{Name(method.ReturnType)} {method.Name}{generic}({parameters})");
    }
    foreach (var nested in type.NestedTypes.Where(nested => nested.IsNestedPublic || nested.IsNestedFamily || nested.IsNestedFamilyOrAssembly))
    {
        Add(entries, assembly, space, nested);
    }
}

string Name(TypeReference type)
{
    switch (type)
    {
        case GenericParameter parameter:
            return (parameter.Type == GenericParameterType.Method ? "!!" : "!") + parameter.Position;
        case GenericInstanceType generic:
            return Name(generic.ElementType) + "<" + string.Join(",", generic.GenericArguments.Select(Name)) + ">";
        case ByReferenceType reference:
            return Name(reference.ElementType) + "&";
        case ArrayType array:
            return Name(array.ElementType) + "[" + new string(',', array.Rank - 1) + "]";
        case RequiredModifierType modified:
            return Name(modified.ElementType) + " modreq(" + Name(modified.ModifierType) + ")";
        default:
            return type.FullName;
    }
}

record Entry(string Assembly, string Namespace, string Type, string Shape, string Member)
{
    public string Key => $"{Assembly}|{Type}|{Member}|{(Member.Length == 0 ? Shape : "")}";
}
