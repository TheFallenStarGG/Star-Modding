using System;
using System.IO;
using Mono.Cecil;

var path = Path.GetFullPath(args[0]);
var placeholder = "starlibc".PadRight(256, '_');
var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(Path.GetDirectoryName(path));
var redirected = 0;

using (var module = ModuleDefinition.ReadModule(path,
    new ReaderParameters { AssemblyResolver = resolver, InMemory = true }))
{
    foreach (var reference in module.ModuleReferences)
    {
        if (reference.Name == "c" || reference.Name == "libc" || reference.Name == "libc.so.6")
        {
            reference.Name = placeholder;
            redirected++;
        }
    }
    if (redirected == 0)
    {
        Console.Error.WriteLine("No libc imports found in " + path);
        return 1;
    }
    module.Write(path);
}

Console.WriteLine("Redirected " + redirected + " libc reference(s)");
return 0;
