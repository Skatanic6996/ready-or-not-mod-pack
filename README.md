# Ready or Not Modpack Manager

by [Skatanic6996](https://github.com/Skatanic6996)

A Windows tool for setting up Ready or Not mods for co-op. Share a catalog so everyone knows which mod versions to install. The manager checks the selected files, adds dependencies, and records what it installs so it can remove those files later.

[Windows downloads](https://github.com/Skatanic6996/ready-or-not-mod-pack/releases) · [Customize a modpack](docs/Customize-Modpack.md)

## Features

- Recommended and manual selections, grouped by Weapons, Maps and Other mods.
- Dependency and conflict checks, SHA-256 verification and a disk space estimate before installation.
- Support for mods with multiple required ZIPs and for voice packs under `Content/VO_MOD`.
- Steam folder detection, manual folder selection, and removal of files managed by the app.
- English and Ukrainian interfaces. Change the language beside **Help**.

## Quick start

1. Extract the [Windows x64 ZIP](https://github.com/Skatanic6996/ready-or-not-mod-pack/releases) and run `RonModpack.exe`. It includes the .NET runtime.
2. Select the game folder with **Find in Steam** or **Browse**.
3. Open `manifest.json`. Keep its ZIP archives in the same folder.
4. Close the game, pick **Recommended pack** or **Choose manually**, and select **Install selected**.
5. Use **Remove modpack** to remove files installed by the manager.

### Try it without changing your game

Run `scripts/New-DemoCatalog.ps1` in PowerShell 7. Use the `FakeGame` folder and `Manifest` path printed by the script. The demo creates test files in a separate folder.

## Create a catalog

The [recommended recipe](examples/recommended.json) is Skatanic6996's personal selection. Edit a copy or start with the [demo recipe](examples/manifest.json). The [customization guide](docs/Customize-Modpack.md) documents ZIP layouts, dependencies and SHA-256 generation. See [AGENTS.md](AGENTS.md) for repository and local catalog work.

The preview uses local archives. Check your game and mod versions with your co-op group before settling on a catalog revision.

## Build from source

On Windows with the .NET 10 SDK:

~~~powershell
dotnet run --project .\src\RonModpack\RonModpack.csproj
~~~

To build the standalone Windows x64 executable:

~~~powershell
dotnet publish .\src\RonModpack\RonModpack.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\artifacts\win-x64
~~~

Include the game version, catalog revision and error message when [reporting an issue](https://github.com/Skatanic6996/ready-or-not-mod-pack/issues).

Artwork reference: [“Chemlight out!” discussion](https://www.reddit.com/r/ReadyOrNotGame/comments/1ik7rd2).
