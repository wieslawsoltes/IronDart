using IronDart.Kernel;
using IronDart.Backend;
using System;
using System.IO;
using System.Reflection;

// Load the dill file directly
var dillPath = "bin/Debug/net8.0/dart/hello.dill";
using var stream = File.OpenRead(dillPath);
var reader = new KernelReader();

Console.WriteLine("Reading component...");
var component = reader.ReadComponent(stream);

Console.WriteLine($"Format version: {component.FormatVersion}");
Console.WriteLine($"SDK hash: {component.SdkHash}");
Console.WriteLine($"Libraries: {component.Libraries.Count}");

foreach (var lib in component.Libraries)
{
    Console.WriteLine($"  Library: {lib.ImportUri}");
    Console.WriteLine($"    Procedures: {lib.Procedures.Count}");
    foreach (var proc in lib.Procedures)
    {
        Console.WriteLine($"      - {proc.Name}");
    }
}

Console.WriteLine();
Console.WriteLine($"Main method: {component.MainMethod?.Name ?? "null"}");
