using System.Collections.Generic;

using HarmonyLib;

using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;

namespace CosmeticVanillaSaves;

/// <summary>
///     Initialises Harmony patches that keep cosmetic-only mod sessions on the vanilla save profile.
/// </summary>
[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    private static bool loggedDecision;

    /// <summary>
    ///     Registers Harmony patches during Slay the Spire 2 mod initialisation.
    /// </summary>
    public static void Initialize()
    {
        Harmony harmony = new("HaydenReeve.sts2.cosmeticvanillasaves");
        harmony.PatchAll(typeof(ModEntry).Assembly);
        Log.Info("[CosmeticVanillaSaves] Initialized Harmony patch for UserDataPathProvider.GetAccountDir.");
    }

    internal static bool ShouldUseVanillaProfile()
    {
        if (ModManager.State != ModManagerState.Initialized)
            return false;

        List<string>? gameplayMods = ModManager.GetGameplayRelevantModNameList();
        return gameplayMods == null || gameplayMods.Count == 0;
    }

    internal static void LogDecisionOnce(bool usingVanilla)
    {
        if (loggedDecision)
            return;

        loggedDecision = true;

        if (usingVanilla)
        {
            Log.Info("[CosmeticVanillaSaves] All loaded mods have affects_gameplay=false; using vanilla save profile.");
            return;
        }

        List<string>? gameplayMods = ModManager.GetGameplayRelevantModNameList();
        string modNames = gameplayMods != null && gameplayMods.Count > 0 ? string.Join(", ", gameplayMods) : "unknown";
        Log.Info($"[CosmeticVanillaSaves] Gameplay-affecting mods active ({modNames}); keeping modded save profile.");
    }
}

[HarmonyPatch(typeof(UserDataPathProvider), nameof(UserDataPathProvider.GetAccountDir))]
internal static class UserDataPathProviderGetAccountDirPatch
{
    // ReSharper disable once UnusedMember.Local — invoked by Harmony via reflection.
    private static void Prefix(ref bool? forceModState)
    {
        if (forceModState.HasValue
            || !UserDataPathProvider.IsRunningModded
            || ModManager.State != ModManagerState.Initialized)
            return;

        if (ModEntry.ShouldUseVanillaProfile())
        {
            ModEntry.LogDecisionOnce(true);
            UserDataPathProvider.IsRunningModded = false;
            forceModState = false;
            return;
        }

        ModEntry.LogDecisionOnce(false);
    }
}
