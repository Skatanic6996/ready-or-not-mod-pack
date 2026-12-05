# Ready or Not Modpack Manager

A Windows tool for installing the same Ready or Not mod setup across a co-op group. Open a shared catalog, apply its recommended pack or pick individual mods, and see missing archives, dependencies and conflicts before changing the game folder.

[Download the Windows preview](https://github.com/Skatanic6996/ready-or-not-mod-pack/releases) · [Try the demo](#try-it-without-changing-your-game) · [Build from source](#build-from-source)

## Why it exists

This started with a familiar problem: getting friends into modded co-op meant sending a pile of links, explaining which files went where, and checking who had installed which version. Even a good mod list left everyone to repeat the same setup by hand. If someone had a different dependency or a conflicting archive, that often only came to light when the group tried to play.

The manager turns that list into a **versioned catalog**. One person decides what the recommended pack contains, and everyone can apply that selection or choose a subset. The app adds required dependencies, checks the archives against the catalog, and tracks its installed files so it can remove them later.

## What the preview can do

| Feature | What it does |
| --- | --- |
| Recommended pack and manual selection | Apply the catalog author's recommended setup, or pick mods one at a time. |
| Dependency and conflict checks | Includes required mods automatically and blocks combinations the catalog marks as incompatible. |
| Archive verification | Checks each local ZIP against its expected SHA-256 hash before installing it. |
| Steam detection | Looks for the Steam installation and offers a manual folder picker. |
| Managed installation and removal | Tracks files it installs, reports collisions with other files, and removes its own files. |
| English and Ukrainian | Starts in English. The language menu beside **Help** switches the interface without clearing your selection. |

## Quick start

1. Download the Windows x64 ZIP from [Releases](https://github.com/Skatanic6996/ready-or-not-mod-pack/releases), extract it and run `RonModpack.exe`. The executable includes the .NET runtime.
2. Choose **Find in Steam** or **Browse** to select the game folder.
3. Open the shared `manifest.json`. Keep the ZIP archives next to it.
4. Choose **Recommended pack** or **Choose manually**. Close the game and select **Install selected**.
5. Use **Remove modpack** to remove the files managed by the app.

### Try it without changing your game

The release ZIP includes `New-DemoCatalog.ps1`. Run it in PowerShell 7 and use the `FakeGame` and `Manifest` paths it prints. The demo uses test fixtures in a separate directory. Try selecting both demo mods to see how the conflict check works.

## Create a catalog

Start with the demo-generated `manifest.json`. Set `revision` to the catalog revision, list the recommended mod IDs in `recommended`, and describe each package in `mods`.

- Required mod fields are `id`, `name`, `version`, `description`, `coop`, `archive` and `sha256`.
- Use `requires` and `conflicts` for lists of related mod IDs. Declare a conflict in either mod.
- Use `nameUk`, `descriptionUk` and `coopUk` for optional Ukrainian catalog text.
- Place supported game packages (`.pak`, `.utoc`, `.ucas` or `.sig`) at the root of each ZIP. Get the hash with `Get-FileHash -Algorithm SHA256 -LiteralPath .\mod.zip`.

## Preview scope

This release works with local catalogs and archives that you supply. The demo contains no playable mods. Co-op compatibility depends on the game version and the mods in your catalog, so test the selected pack together before sharing it as a recommended setup. Automatic downloads, release channels and recovery after an interrupted process are planned.

## Build from source

On Windows with the .NET 10 SDK:

~~~powershell
dotnet run --project .\src\RonModpack\RonModpack.csproj
~~~

To build the standalone Windows x64 executable:

~~~powershell
dotnet publish .\src\RonModpack\RonModpack.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\artifacts\win-x64
~~~

Found a setup problem? [Open an issue](https://github.com/Skatanic6996/ready-or-not-mod-pack/issues) with your game version, catalog revision and the error message.
