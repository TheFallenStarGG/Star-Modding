# Star Modding

A from-scratch Android mod loader for Stardew Valley. It is its own launcher app with its own modding API, built as an APK by GitHub Actions.

Star Modding does not include the game. You need Stardew Valley (`com.chucklefish.stardewvalley`) installed on the same device.

## Project goals and rules

- Load any Android-compatible SMAPI mod for the latest game, with no per-mod wiring.
- Not a SMAPI wrapper. The modding API is written for this project, and no SMAPI code is shipped.
- Official SMAPI is used as a checklist for the API surface mods expect.
- Fixes should be general hooks that any mod can use, never special cases for one mod.

## Requirements

| Item | Requirement |
|---|---|
| Android | 11 or newer (`minSdk 30`, `targetSdk 30`) |
| CPU | 64-bit ARM (`arm64-v8a`) only |
| Game | Stardew Valley for Android, installed |

## Tested devices

| Device | Android | Status |
|---|---|---|
| Samsung Galaxy A16 5G (4 GB RAM) | 16 | Main test device |
| Not recorded | 11 | Confirmed working |

Other devices and Android versions are untested.

## Features

### Launcher

- Finds the installed game, unpacks its code and starts it with mods.
- Adds mods from one or more `.zip` files.
- Enables, disables and removes mods, and shows missing dependencies.
- Backs up farms and mods to `Download/StarModding` when file access is allowed.
- Shows the last session's log, including errors and why the game closed, with a copy button.
- Advanced tools: detailed logging, console commands and game DLL export.

Mods live in `Android/data/com.starmodding.app/files/Mods`. Disabled mods are moved to `DisabledMods` next to it. Removing a mod also deletes its settings.

Uninstalling the app without backups turned on deletes your farms and mods.

### Mod loading and API

- Hosts managed code inside the game process and patches it with Harmony 2.4.3.
- Replaces parts of the game's .NET runtime with a fuller Mono runtime (9.0.8) so mods have the libraries they expect.
- Rewrites old references in mod DLLs to match the Android game.
- Provides mod events, content loading and editing, translations, config and data files, reflection, multiplayer messages, console commands and input.
- Turns touches into left clicks for mods, and lets mods press buttons.
- Lets mods that patch PC game code see a PC-style view of it.

### Updates

The app checks the latest GitHub release on launch, and updating is required once a newer build is found.

- If only managed files changed, it downloads just those files and restarts.
- If the launcher itself changed, it downloads and installs a new APK.
- If nothing in the files changed, it moves to the new build without prompting.
- The file list is verified against the app's signing certificate.

## Benchmarks

No timed benchmarks have been recorded. Startup time, frame rate and memory use have not been measured, so no figures are given for them.

Load results from one session log on the Galaxy A16 5G:

| Measure | Result |
|---|---|
| Extra .NET files loaded | 176 |
| Runtime files replaced | 50 of 65 |
| Harmony patching | Working (Arm64) |

## Mods seen loading

These reported as loaded on the Galaxy A16 5G. Loading does not mean every feature of a mod has been tested.

- Generic Mod Config Menu
- Mobile Keyboard Bridge
- StardewHack
- Harvest With Scythe
- LadderLocator
- Mini Bars
- VirtualKeyboard
- SoManyElements
- SoManyToolbars
- TouchUI Enhanced
- Chests Anywhere
- Fast Animations
- NPC Map Locations for Android

VirtualKeyboard's button responds to touch. Its on-screen keys are not yet confirmed working.

## Repository layout

| Path | Contents |
|---|---|
| `app/` | Android launcher (Java) and native host (C) |
| `api/` | The modding API, mod loader and rewriter |
| `managed/` | Managed host that starts inside the game |
| `toolkit/`, `smapi-toolkit/` | Toolkit types that mods reference |
| `stubs/`, `xtile-stubs/`, `gamedata-stubs/` | Compile-time stand-ins for game assemblies |
| `tools/Redirect` | Prepares Harmony for Android |
| `tools/Rebase` | Adjusts facade base types after building |
| `tools/Surface` | Compares the API with the official list |
| `.github/workflows/` | Build and signing key workflows |
| `signing/` | Password-protected release key |

## Building

Builds run in GitHub Actions, so no PC is needed.

1. Add a repository secret named `SIGNING_PASSWORD`, at least 20 characters.
2. If `signing/release.p12` does not exist, run **Create signing key** once. A fork needs to delete the existing key first and use its own.
3. Run **Build Star Modding**.

With **publish** turned on (the default), the run creates a release tagged `build-<number>` containing `StarModding.apk` and `files.zip`. Every installed copy will be required to update to it. With publish off, the APK is only attached to the workflow run.

The workflow also uploads `api-checklist`, listing what is still missing compared with SMAPI 4.5.2.

Never replace the signing key of a released app. Installed copies would stop being able to update.

## Reporting a problem

Include:

- Device and Android version
- Star Modding build number
- The log, copied from **Last session**
- The mods involved, and the steps to reproduce

## Legal

This is an unofficial project, not affiliated with ConcernedApe, Chucklefish or SMAPI. Do not share exported game DLLs.
