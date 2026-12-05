# Ready or Not Modpack Manager

by [Skatanic6996](https://github.com/Skatanic6996)

A Windows modpack manager for Ready or Not. Get your co-op group on the same setup and spend less time sorting out ZIPs. Share a catalog to track mod versions, dependencies, and the files the manager installs.

[Windows downloads](https://github.com/Skatanic6996/ready-or-not-mod-pack/releases) · [Customize a modpack](docs/Customize-Modpack.md)

## Features

- Recommended and manual selections, grouped by Weapons, Maps and Other mods.
- A browser download queue for the built-in Nexus catalog, with automatic archive import and installation.
- Dependency and conflict checks, SHA-256 verification and a disk space estimate before installation.
- Support for mods with multiple required ZIPs and for voice packs under `Content/VO_MOD`.
- Steam folder detection, manual folder selection, and removal of files managed by the app.
- English and Ukrainian interfaces. Change the language beside **Help**.

## Quick start

1. Extract the [Windows x64 ZIP](https://github.com/Skatanic6996/ready-or-not-mod-pack/releases) and run `RonModpack.exe`. It includes the .NET runtime.
2. Select the game folder with **Find in Steam** or **Browse**.
3. The app opens a valid `manifest.json` next to the executable or in `Catalogs`. When neither exists, it opens the built-in recommendation. The catalog list shows valid manifests in those folders and in the folder selected with **Catalog folder**. You can also open a single manifest with **Open catalog**.
4. Close the game and pick **Recommended pack** or **Choose manually**. Use **Next** to finish manual selection. If any built-in archives are missing, select **Download and install**. In your signed-in Nexus browser, select **Manual Download** and **Slow Download** for each requested file. The app opens mod pages, reads completed downloads and installs the pack once all files are ready.
5. Use **Remove modpack** to remove files installed by the manager.

### Try it without changing your game

Run `scripts/New-DemoCatalog.ps1` in PowerShell 7. Use the `FakeGame` folder and `Manifest` path printed by the script. The demo creates test files in a separate folder.

## Create a catalog

The [recommended recipe](examples/recommended.json) is Skatanic6996's personal selection. Edit a copy or start with the [demo recipe](examples/manifest.json). The [customization guide](docs/Customize-Modpack.md) documents ZIP layouts, dependencies and SHA-256 generation. See [AGENTS.md](AGENTS.md) for repository and local catalog work.

The queue watches the Windows Downloads folder. Use **Downloads folder** in the queue for a different browser location or **Choose file** for an archive the app cannot match. ZIP, RAR and 7z downloads are imported as installable ZIPs into `ModArchives` or the folder selected with **ZIP folder**. Imported ZIPs are reused when retrying. The app computes hashes from local archives at install time. Use a custom manifest to pin filenames and hashes for your group.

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
