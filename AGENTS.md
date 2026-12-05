# AGENTS.md

## Project

Ready or Not Modpack Manager is a .NET 10 WPF application for Windows x64. The public repository and releases are at https://github.com/Skatanic6996/ready-or-not-mod-pack. The personal recommended configuration is `examples/recommended.json`; the lightweight schema and installer fixture is `examples/manifest.json`.

## Work on the repository

- UI and installer code are in `src/RonModpack`. Catalog generation and release packaging are in `scripts`; user instructions are in `docs/Customize-Modpack.md`.
- Build with `dotnet build src/RonModpack/RonModpack.csproj -c Release`. For a portable build use `dotnet publish src/RonModpack/RonModpack.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`.
- Exercise changes on Windows using `pwsh -File scripts/New-DemoCatalog.ps1` and the emitted `FakeGame` and `Manifest`. The checked-in recipes are inputs to the build script. Generated manifests contain the SHA-256 values.
- Preserve compatibility with flat `archive` and `sha256` entries. For multiple required archives use `packages`. Use existing categories and target names unless the change requires expanding them.

## Work with a player's local modpack

1. Locate the catalog revision and the Steam library specified by the player. Keep a copy of the current manifest and its input archives.
2. Inspect each mod’s version, dependency IDs, archive layout and intended target. Check file requirements on the author’s page, especially for multipart mods. Keep source archives and credentials out of the repository and release artifacts.
3. Edit a copy of the catalog or recipe. Build hashes from the actual ZIPs with `Build-LocalCatalog.ps1`. The accepted targets are `paks` and `voice`; voice packs preserve their `VO_MOD` tree.
4. Verify the recommended and manual selections, missing parts, conflicts, disk estimate and install/remove behaviour with the fixture before applying changes to the player's game. Show which catalog revision and packages will change. Use the manager’s managed install/remove to apply authorized changes.
5. Preserve manual mods, saves and unrelated files. Keep distributions as source links and metadata unless you have the right to distribute the mod files.

