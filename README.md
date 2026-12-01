# Cosmetic Vanilla Saves

Keep Slay the Spire 2 using your vanilla save profile and Steam Cloud sync when every loaded mod declares `affects_gameplay: false`.

By default, Slay the Spire 2 isolates saves in a `modded` folder whenever any mod loads, even for visual or UI tweaks. CosmeticVanillaSaves keeps cosmetic and UI sessions on your vanilla profile and falls back to the `modded` folder when a gameplay-affecting mod is active.

## Requirements

- Slay the Spire 2 (with mod loading enabled)
- .NET 9 SDK (to build from source)

## How it works

A Harmony prefix on `UserDataPathProvider.GetAccountDir` checks `ModManager.GetGameplayRelevantModNameList()` once `ModManager` finishes initialisation:

1. **Cosmetic-only sessions:** When no loaded mod affects gameplay, the patch sets `UserDataPathProvider.IsRunningModded = false` and the `forceModState` parameter to `false`, so local saves and Steam Cloud sync read from and write to your vanilla profile.
2. **Gameplay-modded sessions:** When any loaded mod sets `affects_gameplay` to `true`, the patch leaves `UserDataPathProvider.IsRunningModded` untouched so the game isolates saves in the `modded` folder.

`ModManager.IsRunningModded()` stays untouched, so Sentry crash reporting remains disabled and `ModelIdSerializationCache` keeps the exact vanilla ID database hash for multiplayer handshakes.

## Build and install

Copy `Directory.Build.user.props.example` to `Directory.Build.user.props` and set the `Sts2GameDir` property to your Slay the Spire 2 install directory, or set the `STS2_GAME_DIR` environment variable.

```sh
dotnet build CosmeticVanillaSaves.csproj -c Release
```

The build copies `CosmeticVanillaSaves.dll` and `CosmeticVanillaSaves.json` to `<game-dir>/mods/CosmeticVanillaSaves`.

## Verification

Launch Slay the Spire 2 through Steam with your cosmetic and UI mods enabled, then check `godot.log` in the Slay the Spire 2 user data directory:

- `[CosmeticVanillaSaves] All loaded mods have affects_gameplay=false; using vanilla save profile.` confirms the patch activated.
- `Profile-scoped data path initialized: user://steam/<steam-id>/profile1` confirms the vanilla profile is active.

If you enable a gameplay-affecting mod, the log lists the active gameplay mods and keeps the `modded` save profile.

## Versioning

Releases are Git tags (`vX.Y.Z`), and `version` in `CosmeticVanillaSaves.json` records the current release.

## Licence

Licensed under GPL-3.0; see [LICENSE](LICENSE).
