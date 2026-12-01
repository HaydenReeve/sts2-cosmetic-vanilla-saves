using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;

namespace CosmeticVanillaSaves
{
    /// <summary>
    /// Initializes Harmony patches that keep cosmetic-only mod sessions on the vanilla save profile.
    /// </summary>
    [ModInitializer(nameof(Initialize))]
    public static class ModEntry
    {
        private static bool _loggedDecision;

        /// <summary>
        /// Registers Harmony patches during Slay the Spire 2 mod initialization.
        /// </summary>
        public static void Initialize()
        {
            Harmony harmony = new Harmony("HaydenReeve.sts2.cosmeticvanillasaves");
            harmony.PatchAll(typeof(ModEntry).Assembly);
            Log.Info("[CosmeticVanillaSaves] Initialized Harmony patch for UserDataPathProvider.GetAccountDir.");
        }

        internal static bool ShouldUseVanillaProfile()
        {
            if (ModManager.State != ModManagerState.Initialized)
            {
                return false;
            }

            var gameplayMods = ModManager.GetGameplayRelevantModNameList();
            return gameplayMods == null || gameplayMods.Count == 0;
        }

        internal static void LogDecisionOnce(bool usingVanilla)
        {
            if (_loggedDecision)
            {
                return;
            }

            _loggedDecision = true;
            if (usingVanilla)
            {
                Log.Info("[CosmeticVanillaSaves] All loaded mods have affects_gameplay=false; using vanilla save profile.");
                return;
            }

            var gameplayMods = ModManager.GetGameplayRelevantModNameList();
            string modNames = gameplayMods != null && gameplayMods.Count > 0
                ? string.Join(", ", gameplayMods)
                : "unknown";
            Log.Info($"[CosmeticVanillaSaves] Gameplay-affecting mods active ({modNames}); keeping modded save profile.");
        }
    }

    [HarmonyPatch(typeof(UserDataPathProvider), nameof(UserDataPathProvider.GetAccountDir))]
    internal static class UserDataPathProviderGetAccountDirPatch
    {
        private static void Prefix(ref bool? forceModState)
        {
            if (forceModState.HasValue || !UserDataPathProvider.IsRunningModded || ModManager.State != ModManagerState.Initialized)
            {
                return;
            }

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
}
