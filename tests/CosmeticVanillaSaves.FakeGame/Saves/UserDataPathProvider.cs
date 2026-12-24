using System.Runtime.CompilerServices;

namespace MegaCrit.Sts2.Core.Saves;

/// <summary>
///     Stands in for the class that picks the save folder.
/// </summary>
public static class UserDataPathProvider
{
    /// <summary>
    ///     Whether the game counts itself as modded.
    /// </summary>
    public static bool IsRunningModded { get; set; }

    /// <summary>
    ///     Names the save profile the game would open. An inlined call would skip the mod's Harmony patch.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static string GetAccountDir(bool? forceModState = null)
    {
        return forceModState ?? IsRunningModded ? "modded" : "vanilla";
    }
}
