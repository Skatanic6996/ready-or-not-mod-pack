# Customize your Ready or Not modpack

The [recommended recipe](../examples/recommended.json) is a personal selection by [Skatanic6996](https://github.com/Skatanic6996). Use it as a starting point or create your own modpack. Keep a separate copy of each revision and its source ZIPs so you can reapply it later.

## Try the isolated example

1. Run [New-DemoCatalog.ps1](../scripts/New-DemoCatalog.ps1) with PowerShell 7. It creates three categories, a multipart package, a shared dependency, an alternative map that conflicts with the recommended map, and a voice ZIP.
2. In the app, set the game folder to the reported `FakeGame` and open the reported `Manifest`.
3. Select **Recommended pack**. The required shared files appear automatically. Switch to **Choose manually** and try the alternative map. Deselect the recommended map to resolve the conflict.
4. Install and check `ReadyOrNot/Content/Paks/~mods` and `ReadyOrNot/Content/VO_MOD` under the fake game. You can use **Remove modpack** to remove the files the example installed.

The [small recipe](../examples/manifest.json) shows the editable schema. The script fills the SHA-256 fields and writes the actual manifest the app opens.

## Build the personal recommended pack

1. Download the files for your game version from the **Files** tabs below. Keep original source archives separate from your working ZIPs. Use the mod authors' installation notes to confirm layout and dependencies.
2. Put the normalized ZIPs in a dedicated directory with the names listed below. For `target: paks` put the mod's `.pak`, `.utoc`, `.ucas` or `.sig` files directly at the root of the ZIP. For `target: voice` keep `VO_MOD` at the root of the ZIP and retain the audio subfolders. The manager writes these under `ReadyOrNot/Content/VO_MOD`.
3. For More Slots, choose one variant. RE9 Clatter Carbine requires EAA, including both Blueprints and Assets. Attachment Library also needs both parts. Keep each part in the corresponding ZIP. Check the requirement pages for extras such as scope packs and for differences between game builds.
4. Copy the recipe if you want to change the selection. Remove or replace mod records and update their IDs in `recommended`, `requires` and `conflicts` as needed. Set `version` to your downloaded version once known. The sources are listed by mod page while local manifests pin the exact archive bytes by SHA-256.
5. From the extracted release directory, run:

~~~powershell
.\scripts\Build-LocalCatalog.ps1 -Recipe .\examples\recommended.json -ArchiveDirectory .\MyArchives -Revision my-pack-1
~~~

Use the same command from the source tree. The command lists missing ZIPs and writes `MyArchives/manifest.json` only after every package in your recipe is present. Open that manifest in the app. For a smaller profile, remove unused records from your copy of the recipe or start with the small example above.

## Edit the catalog

- `category` is `weapons`, `maps` or `other`. Old catalogs without a category appear in Other mods. `group` can describe a narrower kind.
- `recommended` is the list of mod IDs checked by the author. `requires` adds IDs automatically and `conflicts` blocks combinations. A map can depend on a mod from another category.
- `packages` lists every required archive for one mod. Each package has an archive filename, target, and generated SHA-256. Legacy flat `archive` and `sha256` are still read as one Paks package.
- `nameUk`, `descriptionUk` and `coopUk` supply Ukrainian text. When a translation is absent, the default catalog text is shown.
- To reapply an earlier set, open its saved manifest and restore its matching ZIPs in that catalog directory. Install its selection.

## Personal recommended selection

These source pages are provided so you can get the authors’ files yourself. Confirm the selected versions in your co-op lobby before sharing a revision.

### Weapons

| Mod | Kind | Local ZIP names |
| --- | --- | --- |
| [Noveske Navy Rifle](https://www.nexusmods.com/readyornot/mods/5694?tab=files) | Rifles | `5694.zip` |
| [FN SCAR MREX MK2](https://www.nexusmods.com/readyornot/mods/6460?tab=files) | Rifles | `6460.zip` |
| [Vulcan (Malyuk)](https://www.nexusmods.com/readyornot/mods/6825?tab=files) | Rifles | `6825.zip` |
| [RE9 Clatter Carbine](https://www.nexusmods.com/readyornot/mods/7499?tab=files) | Rifles | `7499.zip` + both EAA archives |
| [MW2022 Kastov 762 / AK103](https://www.nexusmods.com/readyornot/mods/7795?tab=files) | Rifles | `7795.zip` |
| [LSSD SEB Engraved S2011-P](https://www.nexusmods.com/readyornot/mods/7636?tab=files) | Sidearm reskins | `7636.zip` |
| [UDM CCB](https://www.nexusmods.com/readyornot/mods/7879?tab=files) | Weapons | `7879.zip` |
| [CMMG MK47](https://www.nexusmods.com/readyornot/mods/6939?tab=files) | Rifles | `6939.zip` |
| [QJB-201 LMG](https://www.nexusmods.com/readyornot/mods/7273?tab=files) | Machine guns | `7273.zip` |

### Maps

| Mod | Kind | Local ZIP names |
| --- | --- | --- |
| [911 FIGUEROA](https://www.nexusmods.com/readyornot/mods/8090?tab=files) | Missions | `8090.zip` |
| [Maple Valley Highschool](https://www.nexusmods.com/readyornot/mods/4807?tab=files) | Missions | `4807.zip` |
| [Old Farm (2021)](https://www.nexusmods.com/readyornot/mods/5160?tab=files) | Missions | `5160.zip` |
| [Calderone Seafood Palace](https://www.nexusmods.com/readyornot/mods/7107?tab=files) | Missions | `7107.zip` |
| [Hell Comes to the Hills](https://www.nexusmods.com/readyornot/mods/3072?tab=files) | Missions | `3072.zip` |

### Other mods

| Mod | Kind | Local ZIP names |
| --- | --- | --- |
| [Weapon Memory](https://www.nexusmods.com/readyornot/mods/9027?tab=files) | Gameplay / quality of life | `9027.zip` |
| [More Slots](https://www.nexusmods.com/readyornot/mods/6123?tab=files) | Gameplay / loadout | `6123.zip` |
| [SPO – SBU Reskin](https://www.nexusmods.com/readyornot/mods/8458?tab=files) | Outfits | `8458.zip` |
| [Tactical Balaclava Mask Pack](https://www.nexusmods.com/readyornot/mods/6606?tab=files) | Outfits | `6606.zip` |
| [Fast Score Screen](https://www.nexusmods.com/readyornot/mods/7615?tab=files) | Gameplay / quality of life | `7615.zip` |
| [Rico’s Immersive T.O.C.](https://www.nexusmods.com/readyornot/mods/6360?tab=files) | Voice / audio | `6360.zip` |
| [ExsaitX’s Attachment Armory](https://www.nexusmods.com/readyornot/mods/5933?tab=files) | Libraries / loaders | `5933-blueprints.zip`, `5933-assets.zip` |
| [Visceral Blood](https://www.nexusmods.com/readyornot/mods/3311?tab=files) | Effects | `3311.zip` |
| [No Mercy for Terrorists – Relaxed ROE](https://www.nexusmods.com/readyornot/mods/3234?tab=files) | Gameplay / scoring | `3234.zip` |
| [WeaponAttachmentsLoader](https://www.nexusmods.com/readyornot/mods/6922?tab=files) | Libraries / loaders | `6922.zip` |
| [Attachment Library](https://www.nexusmods.com/readyornot/mods/6599?tab=files) | Libraries / loaders | `6599-part-1.zip`, `6599-part-2.zip` |
| [Realistic Civilian Behavior](https://www.nexusmods.com/readyornot/mods/6942?tab=files) | Gameplay / AI | `6942.zip` |

