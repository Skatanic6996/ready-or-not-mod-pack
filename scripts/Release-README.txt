Ready or Not Modpack Manager | Windows x64
Skatanic6996 | https://github.com/Skatanic6996

1. Extract the ZIP and run RonModpack.exe. English is the default.
   Use Language next to Help to switch to Ukrainian.
2. Find the Steam installation or select the game folder.
3. The app opens manifest.json beside the executable or in Catalogs when
   available. Otherwise it opens the built-in catalog. Use Catalog folder
   to list manifests from another directory.
4. Close the game. Choose a recommended pack or use Next and Back to pick
   mods by category. Click Download and install if files are missing.
5. Sign in to Nexus in your browser if needed. Click Manual Download and
   Slow Download for the requested files. The app watches Downloads,
   prepares the archives and installs when all of them are ready.
   If your browser saves elsewhere, use Downloads folder in the queue.
   Choose file lets you select an archive directly.

Already have prepared ZIPs? Put them in ModArchives or select ZIP folder.
The information button shows the expected filenames.

To test with a separate game folder, run scripts/New-DemoCatalog.ps1
in PowerShell 7 and use the FakeGame and Manifest paths it prints.

docs/Customize-Modpack.md covers local catalogs and the recommended recipe.
AGENTS.md covers repository changes and local verification.
