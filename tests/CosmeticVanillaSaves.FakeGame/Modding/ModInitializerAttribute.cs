using System;

namespace MegaCrit.Sts2.Core.Modding;

[AttributeUsage(AttributeTargets.Class)]
public sealed class ModInitializerAttribute(string initializerMethod) : Attribute
{
    public string InitializerMethod { get; } = initializerMethod;
}
