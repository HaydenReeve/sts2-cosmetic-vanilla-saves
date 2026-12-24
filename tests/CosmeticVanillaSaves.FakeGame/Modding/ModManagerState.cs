namespace MegaCrit.Sts2.Core.Modding;

/// <summary>
///     How far the game has got with loading mods.
/// </summary>
public enum ModManagerState
{
    /// <summary>Loading hasn't started.</summary>
    None,

    /// <summary>Every mod has loaded.</summary>
    Initialized,

    /// <summary>The game skipped its mods.</summary>
    Skipped,
}
