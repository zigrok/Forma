// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

#:package Mono.Cecil@0.11.6

using Mono.Cecil;
using Mono.Cecil.Cil;

using var assembly = AssemblyDefinition.ReadAssembly(args.Single());
var module = assembly.MainModule;
var initializer = module.Types.Single(type => type.Name == "<Module>").Methods.Single(method => method.Name == ".cctor");
const string fixture = "Forma.CompiledWeb.PackageConsumer.";
var view = module.GetType($"{fixture}ProbeView");
var generated = module.Types.Where(type => type.Namespace == "Forma.Xaml.Generated").SelectMany(Flatten)
    .SelectMany(type => type.Methods).Where(method => method.HasBody)
    .Concat(view.Methods.Where(method => method.Name.StartsWith("__Forma", StringComparison.Ordinal)))
    .Append(initializer).ToArray();
var instructions = initializer.Body.Instructions;
const string loader = "Forma.Xaml.FormaXamlLoader";
if (instructions[0].OpCode != OpCodes.Ldc_I4 || (int)instructions[0].Operand != 1 ||
    instructions[1].OpCode != OpCodes.Ldstr || (string)instructions[1].Operand != assembly.Name.Name ||
    instructions[2].OpCode != OpCodes.Call ||
    instructions[2].Operand is not MethodReference guard || guard.DeclaringType.FullName != loader ||
    guard.Name != "RequireCompiledViewVersion")
    throw new InvalidDataException("Expected the version 1 guard before generated registrations.");

var calls = generated.SelectMany(method => method.Body.Instructions)
    .Select(instruction => instruction.Operand).OfType<MethodReference>()
    .Select(method => $"{method.DeclaringType.FullName}.{method.Name}").ToHashSet(StringComparer.Ordinal);
foreach (var expected in new[]
{
    $"{loader}.RegisterPopulate",
    "Forma.Xaml.CompiledBinding.AttachOneWay",
    "Forma.Xaml.CompiledEvent.Attach",
    $"{fixture}ProbeModel.get_Status",
    $"{fixture}ProbeModel.get_Rows",
    $"{fixture}ProbeRow.get_Name",
    $"{fixture}ProbeView.Activate",
    $"{fixture}ProbeView.DrawSample",
    "Forma.CanvasView.add_Rendering",
    "Forma.DataGridColumn.set_CellTemplate",
})
    if (!calls.Contains(expected))
        throw new InvalidDataException($"Missing typed reference: {expected}");

if (calls.Any(call => call.StartsWith("System.Reflection.", StringComparison.Ordinal) ||
                      call.StartsWith("System.Activator.", StringComparison.Ordinal) ||
                      call == "System.Type.GetType"))
    throw new InvalidDataException("Unexpected reflection dispatch in generated code.");
if (module.Resources.Any(resource => resource.Name.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase) ||
                                    resource.Name.EndsWith(".html", StringComparison.OrdinalIgnoreCase)))
    throw new InvalidDataException("Authoring markup leaked into the production assembly.");

foreach (var method in generated.OrderBy(method => method.FullName, StringComparer.Ordinal))
{
    Console.WriteLine(method.FullName);
    foreach (var instruction in method.Body.Instructions)
        Console.WriteLine($"  {instruction}");
}

static IEnumerable<TypeDefinition> Flatten(TypeDefinition type) => new[] { type }.Concat(type.NestedTypes.SelectMany(Flatten));
