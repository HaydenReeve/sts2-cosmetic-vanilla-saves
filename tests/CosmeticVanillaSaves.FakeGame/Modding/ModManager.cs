using System.Collections.Generic;

namespace MegaCrit.Sts2.Core.Modding;

public static class ModManager
{
    public static List<string>? GameplayMods { get; set; }

    // ReSharper disable once UnusedAutoPropertyAccessor.Global — read by the built mod.
    public static ModManagerState State { get; set; }

    public static List<string>? GetGameplayRelevantModNameList()
    {
        return GameplayMods;
    }
}
