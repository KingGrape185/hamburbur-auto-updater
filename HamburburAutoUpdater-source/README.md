# Hamburbur Auto Updater

A hamburbur plugin for Gorilla Tag. It checks the [hamburbur GitHub releases](https://github.com/hamburbur-org/hamburbur/releases)
and installs a new `hamburbur.dll` for you.

## Install

1. Put `HamburburAutoUpdater.dll` in `Gorilla Tag/hamburbur/Plugins/`.
2. Start the game. The plugin loads with the hamburbur menu.

The prebuilt DLL is in the `HamburburAutoUpdater-v1.0.0.zip` release, or you can build it yourself.

## Use

Open the hamburbur menu, then **Settings**:

- **Auto Update** (on by default): checks once when the menu loads, then every 6 hours.
- **Check For Updates**: runs a check now.

A check reads the latest release from GitHub and compares the tag (for example `V7.6.0`)
with the version of the running hamburbur. When there is a new release, the plugin:

1. Downloads `hamburbur.dll` to `Gorilla Tag/hamburbur/UpdateCache/`.
2. Checks the file size, the `MZ` header and the `sha256` checksum from GitHub.
3. Copies it over the installed `hamburbur.dll`.

If the game holds the file open, the plugin starts a hidden script. That script waits for
`Gorilla Tag.exe` to close, then copies the file and deletes itself.

Start the game again to load the new hamburbur version. The plugin shows a notification for each step.

## Build

You need the game, BepInEx and hamburbur installed. Set the game folder, then build:

```
GorillaTag_GamePath="C:\Program Files (x86)\Steam\steamapps\common\Gorilla Tag" dotnet build -c Release
```

The build copies the DLL to `hamburbur/Plugins/` in the game folder.

To make a release zip, run `MakeRelease.ps1` in the project folder.

## Layout

| File | Purpose |
| --- | --- |
| `Plugin.cs` | BepInEx entry point and hamburbur plugin entry point |
| `UpdaterBehaviour.cs` | Update check, download and notifications |
| `ModUpdater.cs` | Version read, checksum, install and the deferred install script |
| `GitHubRelease.cs` | JSON shape of the GitHub release response |
| `Mods/AutoUpdateMod.cs` | `Auto Update` toggle |
| `Mods/CheckForUpdatesMod.cs` | `Check For Updates` button |
| `Constants.cs` | Plugin name, version and the release URLs |
