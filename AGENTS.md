# AGENTS.md

Windows x64 desktop app for Ready or Not, written in C# and WPF on .NET 10.

## Repository

- App and installer: `src/RonModpack`.
- Catalog and release scripts: `scripts`.
- Catalog guide: `docs/Customize-Modpack.md`.
- Recipes: `examples/manifest.json` (demo) and `examples/recommended.json` (Skatanic6996's selection).

## Build and test

~~~powershell
dotnet build src/RonModpack/RonModpack.csproj -c Release
pwsh -File scripts/New-DemoCatalog.ps1
~~~

Run installer tests with the `FakeGame` and `Manifest` paths printed by the script. Check both selection modes, required parts, conflicts, disk estimates, and install/remove behaviour. See the README for the portable publish command.

Check startup with an adjacent `manifest.json`, a default in `Catalogs`, and the built-in fallback. The bundled recipe is embedded from `examples/recommended.json`. Its hashes are computed from local ZIPs at install time. Opened manifests must already contain hashes.

## Edit a local catalog

1. Use the player's chosen catalog and Steam library. Keep the current manifest and its ZIPs.
2. Check the version, dependencies, archive layout and target for each mod. Check the author's file requirements for multipart downloads.
3. Edit a copy of the recipe. Use `scripts/Build-LocalCatalog.ps1` to generate SHA-256 values from the ZIPs. Use `packages` for multiple required archives. Preserve support for legacy `archive` and `sha256`.
4. Use `paks` for Paks packages and `voice` for ZIPs with a `VO_MOD` tree. Verify the selected revision and test it with the demo before touching the player's game folder.
5. Use the app's managed install/remove for authorized changes. Preserve manual mods, saves, and unrelated files. Keep credentials and local archives out of commits. Distribute mod files only with the author's permission.
