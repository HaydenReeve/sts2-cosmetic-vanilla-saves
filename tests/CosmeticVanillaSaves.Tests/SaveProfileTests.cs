using System.Collections.Generic;

using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;

using Xunit;

namespace CosmeticVanillaSaves.Tests;

/// <summary>
///     Starts the built mod in a fake game, then asks the game which save profile it would open.
/// </summary>
public sealed class SaveProfileTests
{
    static SaveProfileTests()
    {
        ModEntry.Initialize();
    }

    public SaveProfileTests()
    {
        UserDataPathProvider.IsRunningModded = true;
    }

    [Theory]
    [InlineData(null)]
    [InlineData(new object[] { new string[0] })]
    public void With_only_cosmetic_mods_the_game_stays_on_your_vanilla_saves(string[]? gameplayMods)
    {
        LoadMods(gameplayMods);

        Assert.Equal("vanilla", UserDataPathProvider.GetAccountDir());

        // The game asks again later in the session, and the answer has to hold.
        Assert.Equal("vanilla", UserDataPathProvider.GetAccountDir());
    }

    [Fact]
    public void With_one_gameplay_mod_the_game_keeps_your_modded_saves()
    {
        LoadMods(["Big Cards"]);

        Assert.Equal("vanilla", UserDataPathProvider.GetAccountDir());
    }

    [Fact]
    public void Until_your_mods_finish_loading_the_game_keeps_your_modded_saves()
    {
        ModManager.State = ModManagerState.None;
        ModManager.GameplayMods = null;

        Assert.Equal("modded", UserDataPathProvider.GetAccountDir());
    }

    [Fact]
    public void When_the_game_asks_for_one_profile_it_gets_that_profile()
    {
        LoadMods([]);
        Assert.Equal("modded", UserDataPathProvider.GetAccountDir(true));

        LoadMods(["Big Cards"]);
        Assert.Equal("vanilla", UserDataPathProvider.GetAccountDir(false));
    }

    private static void LoadMods(string[]? gameplayMods)
    {
        ModManager.State = ModManagerState.Initialized;
        ModManager.GameplayMods = gameplayMods == null ? null : new List<string>(gameplayMods);
    }
}
