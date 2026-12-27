using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

using Xunit;

namespace CosmeticVanillaSaves.Tests;

/// <summary>
///     Checks the built mod against rules 1 to 3 of Mega Crit's
///     <see href="https://megacrit.com/sts2-mod-rules/">Workshop rules</see>. Mega Crit doesn't
///     publish its scanner's list, so a pass doesn't promise approval.
/// </summary>
public sealed class WorkshopRulesTests
{
    /// <summary>
    ///     Types and calls that use native code, start or stop a program, or load or create code at run
    ///     time.
    /// </summary>
    private static readonly string[] refused =
    [
        "Godot.GDExtensionManager", "System.Runtime.InteropServices.NativeLibrary", "System.Diagnostics.Process",
        "Godot.ProjectSettings.LoadResourcePack", "Godot.Script.set_SourceCode",
        "Microsoft.CodeAnalysis.CSharp.CSharpCompilation", "MonoMod.Utils.DynamicMethodDefinition",
        "System.Reflection.Assembly.Load", "System.Reflection.Assembly.LoadFile",
        "System.Reflection.Assembly.LoadFrom", "System.Reflection.Assembly.UnsafeLoadFrom",
        "System.Reflection.Emit.AssemblyBuilder", "System.Reflection.Emit.DynamicMethod",
        "System.Runtime.Loader.AssemblyLoadContext",
    ];

    /// <summary>
    ///     The only Godot OS calls the mod may use, because they don't start a program on any system. A
    ///     call's name can hide that it starts one, as <c>MoveToTrash</c> does on Linux, so read Godot's
    ///     source for every system before you add one.
    /// </summary>
    private static readonly string[] safeOnEverySystem = ["Godot.OS.GetUserDataDir"];

    [Theory]
    [InlineData("CosmeticVanillaSaves.dll")]
    public void The_mod_keeps_to_the_workshop_rules(string file)
    {
        using PEReader dll = new(File.OpenRead(Path.Combine(AppContext.BaseDirectory, file)));
        MetadataReader mod = dll.GetMetadataReader();

        IEnumerable<string> native = mod
            .MethodDefinitions.Select(mod.GetMethodDefinition)
            .Where(method => method.Attributes.HasFlag(MethodAttributes.PinvokeImpl))
            .Select(method => $"DllImport {mod.GetString(method.Name)}");
        IEnumerable<string> types = mod.TypeReferences.Select(type => NameOf(mod, type));
        IEnumerable<string> calls = mod
            .MemberReferences.Select(mod.GetMemberReference)
            .Where(call => call.Parent.Kind == HandleKind.TypeReference)
            .Select(call => $"{NameOf(mod, (TypeReferenceHandle)call.Parent)}.{mod.GetString(call.Name)}");

        Assert.Empty(native.Concat(types.Concat(calls).Where(IsRefused)));
    }

    private static bool IsRefused(string name)
    {
        return refused.Contains(name) || (name.StartsWith("Godot.OS.") && !safeOnEverySystem.Contains(name));
    }

    private static string NameOf(MetadataReader mod, TypeReferenceHandle handle)
    {
        TypeReference type = mod.GetTypeReference(handle);
        return $"{mod.GetString(type.Namespace)}.{mod.GetString(type.Name)}";
    }
}
