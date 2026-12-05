Ready or Not Modpack Manager | Windows x64
Skatanic6996 | https://github.com/Skatanic6996

1. Extract the ZIP and run RonModpack.exe. English is the default.
   Use Language next to Help to switch to Ukrainian.
2. Find the Steam installation or select the game folder.
3. The app opens manifest.json beside the executable or in Catalogs when
   available. Otherwise it opens the built-in catalog. Use Catalog folder
   to list manifests from another directory.
   For the built-in catalog, use Nexus for the source files and the
   information button for the ZIP naming pattern (e.g. 9027-v1.2.3.zip).
   Put prepared ZIPs in ModArchives
   or choose ZIP folder.
4. Close the game. Choose a recommended pack or use Next and Back to pick
   mods by category. Click Install selected on the last page.

To test with a separate game folder, run scripts/New-DemoCatalog.ps1
in PowerShell 7 and use the FakeGame and Manifest paths it prints.

docs/Customize-Modpack.md covers local catalogs and the recommended recipe.
AGENTS.md covers repository changes and local verification.
