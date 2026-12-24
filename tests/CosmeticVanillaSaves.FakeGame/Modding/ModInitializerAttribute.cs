using System;

namespace MegaCrit.Sts2.Core.Modding;

/// <summary>
///     Marks the method that the game calls to start a mod.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ModInitializerAttribute(string initializerMethod) : Attribute
{
    /// <summary>The name of that method.</summary>
    public string InitializerMethod { get; } = initializerMethod;
}
