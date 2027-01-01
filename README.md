# Cosmetic Vanilla Saves

<p align="center">
  <img src="assets/readme/hero.webp" width="100%" alt="The Ironclad in a tower of relic hats beside two doors: Light Door for cosmetic mods only, Dark Door for any gameplay mod.">
</p>

Play Slay the Spire 2 with cosmetic mods on your vanilla save profile.

Slay the Spire 2 switches to a separate `modded` save profile whenever any mod loads, even a mod that only changes the UI or the art. Cosmetic Vanilla Saves keeps the game on your vanilla profile while every loaded mod declares `affects_gameplay: false` in its manifest.

Load one mod that declares `affects_gameplay: true`, and the game uses the `modded` profile as usual.

![With only cosmetic mods loaded, the game uses the vanilla profile1. With one gameplay mod loaded, it keeps modded/profile1.](assets/readme/profile-choice.svg)

## Requirements

You need the game to play with the mod, and the .NET SDK to build it.

- Slay the Spire 2, installed for Windows, with mods turned on in the game
- The .NET 9 SDK or later, to build the mod

The build compiles against the `lamali.StS2.RefLib` reference assemblies from NuGet, so it doesn't need a game install to compile.

## Build and install

To install the mod as you build it, point the build at the Slay the Spire 2 install folder, the one that holds `data_sts2_windows_x86_64`, in one of two ways.

- Set the `STS2_GAME_DIR` environment variable to that folder.
- Copy `Directory.Build.user.props.example` to `Directory.Build.user.props`, and set `Sts2GameDir` in it to that folder.

Then build from the repository root.

```sh
dotnet build -c Release
```

With the game folder set, the build copies `CosmeticVanillaSaves.dll` and `CosmeticVanillaSaves.json` into the game's `mods/CosmeticVanillaSaves` folder. Without it, or when that folder doesn't exist, the build skips that copy.

A Release build also assembles the Steam Workshop upload in `artifacts/workshop/`, the workspace that MegaCrit's [mod uploader](https://github.com/megacrit/sts2-mod-uploader) reads. It stops with an error when an image in `assets/workshop/` is 1 MB or larger, because Steam refuses those.

## Check it works

Launch the game through Steam with your mods enabled, then open `%APPDATA%\SlayTheSpire2\logs\godot.log`. The mod writes its decision once per launch.

When no `[CosmeticVanillaSaves]` line appears, check that the game has mods turned on and that its `mods/CosmeticVanillaSaves` folder holds `CosmeticVanillaSaves.dll` and `CosmeticVanillaSaves.json`.

| Log line | Meaning |
| --- | --- |
| `[CosmeticVanillaSaves] Initialized Harmony patch for UserDataPathProvider.GetAccountDir.` | The mod loaded. |
| `[CosmeticVanillaSaves] All loaded mods have affects_gameplay=false; using vanilla save profile.` | Every loaded mod is cosmetic. The game therefore uses your vanilla profile. |
| `[CosmeticVanillaSaves] Gameplay-affecting mods active (<names>); keeping modded save profile.` | The named mods declare `affects_gameplay: true`. The game therefore keeps the `modded` profile. |
| `Profile-scoped data path initialized: user://steam/<steam-id>/profile1` | The game's own line naming the profile folder in use. The number is the active profile slot. |

## How it works

A Harmony prefix runs before `UserDataPathProvider.GetAccountDir`, the game method that picks the account folder for your profiles and saves.

1. **Wait for mods.** The prefix does nothing until the game's `ModManager` finishes loading mods, and it skips any call that already picks a profile through its `forceModState` argument.
2. **Read the flags.** The prefix asks `ModManager.GetGameplayRelevantModNameList()` for the loaded mods that declare `affects_gameplay: true`.
3. **Pick the profile.** With no such mod, the prefix sets `forceModState` to `false` and clears `UserDataPathProvider.IsRunningModded`. This call and every later call that leaves `forceModState` unset then resolve to the vanilla profile. With one or more such mods, the prefix leaves the flag set and the game keeps the `modded` profile.

## Limits

Check these limits before you trust the mod with your vanilla saves.

- The mod trusts each mod's `affects_gameplay` flag. A mod that changes gameplay but declares `false` still runs on your vanilla profile.
- The mod moves no saves, so progress made in the `modded` profile stays there.

## Layout

The mod's code and tests sit in separate folders from the art and the upload settings.

- `src/CosmeticVanillaSaves/` holds the mod's project, source, and manifest.
- `tests/` holds the tests and the stand-in for the game that they run against.
- `assets/readme/` holds the README art.
- `assets/workshop/` holds the Steam Workshop image, gallery previews, and upload settings.
- `.config/` holds the local .NET tool manifest.
- `.github/workflows/` holds the test, code quality, prose quality, issue prose, leak guard, release, and Dependabot merge workflows.
- `.github/actions/` holds the versions of the shared checks, and `.github/dependabot.yml` keeps them current.
- `scripts/` holds the Steam Workshop upload script.
- `artifacts/` receives the build output and stays out of git.

Slay the Spire 2 loads the mod from its own `mods/` folder. The game therefore doesn't require a file at a fixed path in this repository.

## Tests

The tests start the built mod in a small stand-in for the game and check which save profile a player gets. One more test checks the mod against the first three of Mega Crit's [Workshop rules](https://megacrit.com/sts2-mod-rules/).

Run them from the repository root with the .NET 9 SDK, or with a later SDK and the .NET 9 runtime.

```sh
dotnet test tests/CosmeticVanillaSaves.Tests
```

The command runs without the game installed. It never copies the mod into your game, even with the game folder set.

The tests can't tell you whether a game update breaks the mod. After an update, follow [Check it works](#check-it-works) in the game.

## Code quality

The code quality workflow runs the shared check in [`HaydenReeve/.github`](https://github.com/HaydenReeve/.github) on every pull request that changes code, build files, or workflows, and posts the result as a comment.

It fails a pull request that introduces an error or a warning, adds an untidy file, makes a tidy file untidy, or doesn't build. A file is untidy when `jb cleanupcode` would change it. Older findings don't block, unless the pull request edits the code they point at.

To run the tools locally, install the .NET 9 SDK for the build and the .NET 10 SDK for the JetBrains tools.

1. `dotnet tool restore`
2. `dotnet build --no-incremental` lists the compiler warnings.
3. `dotnet jb inspectcode CosmeticVanillaSaves.sln --no-build --severity=WARNING --output=artifacts/inspection.sarif --disable-settings-layers="GlobalAll;GlobalPerProduct"` writes the inspection warnings to a report.
4. `dotnet jb cleanupcode CosmeticVanillaSaves.sln --no-build --profile="Custom: Full Cleanup" --disable-settings-layers="GlobalAll;GlobalPerProduct"` cleans up the code. Commit your own changes first.

The check uses the rules in `HaydenReeve/.github`. `.editorconfig`, `CosmeticVanillaSaves.sln.DotSettings`, and `.config/dotnet-tools.json` are copies for Rider and for these commands.

## Contributing

The repository's leak guard blocks commits and pushes that hold personal or machine-specific data.

Set it up once in each clone, as the [hooks README](https://github.com/HaydenReeve/.github/blob/main/.githooks/README.md#setup) describes. The shared checks in [`HaydenReeve/.github`](https://github.com/HaydenReeve/.github) read every pull request, and a leak, a failing unit test, or new text that breaks the prose rules blocks the merge.

## Releasing

A version tag starts the release workflow, and you upload the release to the Steam Workshop from your own PC.

1. Set `version` in `src/CosmeticVanillaSaves/CosmeticVanillaSaves.json` to the release version in a pull request, and squash-merge it.
2. Tag that commit `vX.Y.Z`.
3. Push the tag. The release workflow checks the manifest version against the tag, builds the mod, and creates a draft GitHub release with two packages: the mod files and the Steam Workshop upload.
4. Review the draft's notes. They list the squash-merged pull requests since the previous tag. The Workshop upload already holds the same list as its Steam change note, so an edit to the draft changes only the GitHub release.
5. Publish the release.
6. With Steam running, set `STS2_MOD_UPLOADER_DIR` to the folder that holds MegaCrit's `ModUploader.exe`, then upload the release to the Workshop from PowerShell 7.

```powershell
./scripts/Publish-Workshop.ps1 -Tag vX.Y.Z
```

The script refuses to upload without a Workshop item ID, taken from the package or from `assets/workshop/mod_id.txt`, so a release can't create a second Workshop item.

The first release creates the item. Run the script with `-FirstUpload`, which uploads the item as private and writes its ID to `assets/workshop/mod_id.txt`, and commit that file before the next release. Make the item public on its Steam page. Later uploads leave its visibility as you set it.

For a dry run, start the release workflow by hand from the Actions tab. It builds both packages and attaches them to the workflow run. It leaves tags and releases alone.

## Licence

The mod uses the GNU Affero General Public License, version 3 only (`AGPL-3.0-only`). See [LICENSE](LICENSE).

Cosmetic Vanilla Saves is an unofficial fan mod. Mega Crit doesn't endorse or support it. Mega Crit owns the game art in `assets/readme/hero.webp` and in the images under `assets/workshop/`. The `AGPL-3.0` licence doesn't cover that art.
