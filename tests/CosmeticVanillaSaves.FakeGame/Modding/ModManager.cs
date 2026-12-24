using System.Collections.Generic;

namespace MegaCrit.Sts2.Core.Modding;

/// <summary>Stands in for the game's list of mods.</summary>
public static class ModManager
{
    /// <summary>
    ///     The loaded mods that change gameplay, as each test sets them.
    /// </summary>
    public static List<string>? GameplayMods { get; set; }

    /// <summary>
    ///     The stage that the game reports to the mod.
    /// </summary>
    // The built mod reads this property.
    // ReSharper disable once UnusedAutoPropertyAccessor.Global
    public static ModManagerState State { get; set; }

    /// <summary>
    ///     Gives the mod the list that the test set.
    /// </summary>
    public static List<string>? GetGameplayRelevantModNameList()
    {
        return GameplayMods;
    }
}
