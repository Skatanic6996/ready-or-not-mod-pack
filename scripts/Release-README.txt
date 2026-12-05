Ready or Not Modpack Manager | Windows x64
Skatanic6996 | https://github.com/Skatanic6996

1. Extract the ZIP and run RonModpack.exe. English is the default.
   Use Language next to Help to switch to Ukrainian.
2. Find the Steam installation or select the game folder.
3. The app opens manifest.json beside the executable or in Catalogs when
   available. Otherwise it opens the built-in catalog. Use Catalog folder
   to list manifests from another directory.
   For the built-in catalog, use Nexus for the source files and the
   information button for the ZIP names. Put prepared ZIPs in ModArchives
   or choose ZIP folder.
4. Close the game, select the mods, and click Install selected.

To test with a separate game folder, run scripts/New-DemoCatalog.ps1
in PowerShell 7 and use the FakeGame and Manifest paths it prints.

docs/Customize-Modpack.md covers local catalogs and the recommended recipe.
AGENTS.md covers repository changes and local verification.
