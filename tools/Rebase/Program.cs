using System;
using System.IO;
using System.Linq;
using Mono.Cecil;

var path = Path.GetFullPath(args[0]);

using (var module = ModuleDefinition.ReadModule(path, new ReaderParameters { InMemory = true }))
{
    var type = module.GetType(args[1]);
    var scope = module.AssemblyReferences.FirstOrDefault(reference => reference.Name == args[2]);
    if (type == null || scope == null)
    {
        Console.Error.WriteLine("Missing type or assembly reference in " + path);
        return 1;
    }
    var cut = args[3].LastIndexOf('.');
    type.BaseType = new TypeReference(args[3].Substring(0, cut), args[3].Substring(cut + 1), module, scope);
    module.Write(path);
}

Console.WriteLine("Rebased " + args[1]);
return 0;
