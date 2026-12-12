# Nomad Mod Manager (in-game Mods menu)

A BepInEx 5 plugin for Nomad Drive by AkoRit that adds a **Mods** button to the main menu and pause menu: find, install,
update and switch mods on and off without a restart, and play online without getting kicked.
This repo has all of the Mods menu: its source (`Plugin/`, `Patcher/`, `Shared/`, `Lang/`) and its releases. (`NomadBrowser/`
is the in-game browser the website edition used until 1.19.0; it isn't used any more.) (It used to live in the
NomadModDownloader repo, which is no longer online.)

## Two editions

| | Website edition | Nexus edition |
|---|---|---|
| Where | [nomaddrivemods.online/mod/1](https://nomaddrivemods.online/mod/1) | [Nexus Mods](https://www.nexusmods.com/nomaddrive/mods/51) |
| Build | `dotnet build Plugin -c Release` | `dotnet build Plugin -c Release -p:NexusEdition=true` |
| Mods from | the website (Browse mods, packs, Subscribe) and Nexus | Nexus only (Browse mods) |
| Nexus installs | in your own web browser: the menu installs the file from your Downloads folder (.zip, .7z, .rar, .dll) | the same |
| Updates | updates itself from the website | never updates itself; shows Nexus updates |

**How it's laid out (1.19.0):** like Nomad Mod Downloader. `Plugin/Core/` holds what doesn't draw anything:
`Catalog.cs` (SiteApi: the website's API), `NexusApi.cs`, `DownloadWatch.cs` (the player's Downloads folders),
`ModInstaller.cs` (InstalledMod, Manifest over community.json and nexus.json, InstallPlan, Analyze, Install, Uninstall),
`SiteInstaller.cs` (website downloads and subscriptions), `MiniZip.cs` and `Unpack.cs`. The `ModsMenu.*` files are the pages.
| Internet | the website, GitHub, Nexus | Nexus Mods only |

Everything that differs is behind `Edition.Nexus` / `#if NEXUS_EDITION` (see `Plugin/Edition.cs`).
The Nexus zip (built by `bash nexus/build.sh`, see [`nexus/README.md`](nexus/README.md)) also carries BepInEx 6
Compatibility (`BepInEx/plugins/BepInEx6Compat`, source in [`BepInEx6Compat/`](BepInEx6Compat))
with BepInEx 6.0.0-be.697's runtime (LGPL-2.1, unchanged) in `BepInEx/compat/BepInEx6`, and
`NomadModManager.SharpCompress.dll` (SharpCompress 0.24.0, MIT, made by `tools/scpatch`).

**What it does** is in [`README.txt`](README.txt): the website edition's description in the site's BBCode, attached to
every release.

## Releases

Push a branch `menu-release/vX.Y.Z` with a `release-files/` folder (the zips, `README.txt`, an optional `notes.md`,
and **`SHA256SUMS` last**). `.github/workflows/menu-release.yml` checks the hashes, creates release
`mods-menu-vX.Y.Z` and deletes the branch. The in-game browser has its own: `.github/workflows/browser-release.yml`.

## Install

Unzip `NomadModManager-<version>-BepInEx5.zip` into the Nomad Drive folder (it contains a `BepInEx` folder). 

| File | Goes to |
|---|---|
| `NomadModManager.dll` | `BepInEx\plugins\NomadModManager\` |
| `NomadModManager.ModFiles.dll` | `BepInEx\patchers\` (applies queued changes at launch) |
| `libwebp.dll`, `libsharpyuv.dll` | `BepInEx\plugins\NomadModManager\data\native\` (decodes mod pictures, which are often WebP) |

## Mod authors

The menu checks a new DLL before starting it without a restart. To decide for your mod yourself, add one line:

```csharp
[assembly: System.Reflection.AssemblyMetadata("NomadHotLoad", "true")]   // or "false" to always ask for a restart
```

## What it does (1.1.0)

- **Browse mods** by category and sort. Open a mod for its full page: picture, description, every file and version
  with changelogs, and its requirements (install them together with "Install with requirements").
- **Installed**, grouped by author, with a search box and **Update all**. Mods that didn't start say why (missing or
  switched-off requirements, conflicts, a newer copy, Unity code the game left out, errors) with a one-click fix.
- **Settings** for each mod: switches, choices, numbers (with a drag bar when the mod gives a range), text and key
  rebinding. Running mods take changes right away; the rest read them from their config file at their next start.
- **Profiles**: save which mods are on and switch sets in one go (kept in `BepInEx\plugins\NomadModManager\data\profiles.json`).
- **Changes** waiting for a restart, with Undo.
- Opens from the **Mods** button on the main menu and in the pause (Esc) menu. An optional hotkey (`Hotkey` in the config) opens it anywhere.
  Works with a **controller**: d-pad/stick to move, A to press, B back, LB/RB to switch pages, right stick to scroll.

Installs, updates and specific versions are handed to Nomad Mod Downloader (2.6.8 or newer for several at once and
for specific versions).

## BepInEx 5 only

The menu is built for BepInEx 5 only. The BepInEx 6 builds (`Plugin6/`, `Patcher6/`) were removed in 1.6.2; mods built
for BepInEx 6 still load through BepInEx 6 support (`../BepInEx6Compat`), set up by Nomad Mod Downloader.

## Building

Needs the .NET 8 SDK. The game's own DLLs aren't in this repo, so copy them from your install first:

1. `lib/`: everything in `Nomad Drive_Data\Managed\` and a BepInEx 5 `BepInEx\core\`.
2. `lib/sys/` (see [`lib/README.md`](lib/README.md)): `mscorlib.dll`, `System.dll` and `System.Core.dll` from `Nomad Drive_Data\Managed\`, plus `netstandard.dll` from the .NET Framework 4.7.2 reference assemblies' `Facades` folder.

The plugin compiles against the game's own code-stripped system libraries on purpose, so anything Unity stripped fails at build time instead of in the game.

```
dotnet build Patcher -c Release -o out/Patcher     # BepInEx 5
dotnet build Plugin -c Release -o out/Plugin
```

The zip holds `BepInEx/plugins/NomadModManager/NomadModManager.dll`, `BepInEx/patchers/NomadModManager.ModFiles.dll`
and `BepInEx/plugins/NomadModManager/data/native/` (libwebp) from the build.

libwebp and libsharpyuv are Google's official builds (BSD 3-Clause), from the `Imazen.WebP.NativeRuntime.win-x64` 1.6.1 package.

## New in 1.2.0

- **Multiplayer**: in a lobby, every player who has this menu shares their mod list on their lobby membership (an EOS member attribute, like the game's display name), and everyone's mods are compared: what you're missing (with Install), what's on another version, what they're missing. Nothing is sent over the game's connection, so players without the menu aren't affected. Share codes ("NMM:…", copied to the clipboard) compare mod lists outside a lobby.
- **Conflict finder**: running mods that rewrite the same game method (Harmony prefixes/transpilers from two mods) are flagged on their Installed rows.
- **Save backups**: saves (Unity's persistent data folder) are copied to `BepInEx\plugins\NomadModManager\data\save-backups` before the menu changes mods (at most every 5 minutes; since 1.16.1 only the files that changed, and only a set number and size of automatic backups, see `Plugin/BackupStore.cs`), with Restore (main menu only; the current saves are backed up first).
- **Activity page**: what the menu did (`activity.log`), this session's errors and warnings from LogOutput.log, and the save backups.
- **Settings**: a find box and Reset all.
- **Languages**: the menu follows the game's language (config `General/Language`), using Nomad Mod Downloader's translations plus `Lang/*.json`.
- **Endorse** opens the mod in Nomad Mod Downloader 2.7.2+ (logged in, Endorse highlighted).
- The update count shows on the Mods button in the pause menu too, and Nexus is checked once at the main menu so the count is there before opening the menu.

## New in 1.17.0

- **Performance** page (`Plugin/PerfMonitor.cs`, `Plugin/ModsMenu.Performance.cs`): while measuring, every BepInEx plugin's
  `Update`/`LateUpdate`/`FixedUpdate`/`OnGUI` and every Harmony prefix/postfix/finalizer it owns gets a timing
  prefix + finalizer (Harmony id `akorit.nomadmodmanager.performance`, a few per frame so starting doesn't freeze). Times
  add up per mod per frame (outermost call only), are rolled up at end of frame into a 2-second average, worst frame,
  calls per frame and stutters (frames over 50 ms with the mods in them). Off until Start; taken off on Stop or after
  `Performance/MostMinutes`. Transpilers and coroutines aren't timed.
- **My mods** (`Plugin/AuthorStats.cs`, `Plugin/ModsMenu.Author.cs`): the player's own mods by author name
  (`Author/MyNames`, else the website account's name) from the site's public API and Nexus GraphQL (author filter, with a
  scan of the newest 400 Nomad Drive mods as a fallback). History in `data/author-stats.json` for "new since last time"
  and "this week".
- **Discord Rich Presence** (`Plugin/DiscordPresence.cs`): Discord's local IPC pipe (`\\.\pipe\discord-ipc-N`) on its
  own thread, `SET_ACTIVITY` every few seconds when it changes. Settings in `Discord/*`; the application id is
  `DiscordPresence.BuiltInAppId` (or `Discord/ApplicationId`).
- Carries 1.16.4's freeze fixes (thumbnails off the game's thread, memoised text measuring, website installs off the
  game's thread, cached folder listings).

