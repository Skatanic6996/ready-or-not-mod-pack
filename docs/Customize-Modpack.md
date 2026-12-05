# Customize a Ready or Not modpack

A recipe lists the mods, their required ZIPs, and which mods the app selects by default. The [recommended recipe](../examples/recommended.json) is Skatanic6996's own list. Keep each finished manifest with its ZIPs so you can reinstall that revision.

For the bundled recommendation, launch the app, use the **Nexus** buttons to get the archives and prepare them using the ZIP names in the table below. The **ⓘ** button also shows these names. Use `ModArchives` next to the executable or choose **ZIP folder**. The app computes hashes from the local files at install time. Use the catalog builder below if you need to share a manifest with pinned hashes.

## Choose a manifest

On startup the app looks for a valid `manifest.json` next to the executable, then in `Catalogs`. It opens the built-in catalog if neither exists. The drop-down lists the built-in catalog and valid JSON manifests from both locations.

**Catalog folder** also lists manifests in a folder you select. It opens that folder's `manifest.json` first, or the first valid manifest by filename. **Open catalog** opens a specific manifest. By default the app reads a custom manifest's ZIPs from the same folder. **ZIP folder** sets the archive folder for the current selection.

## Test with the demo

1. In PowerShell 7, run [scripts/New-DemoCatalog.ps1](../scripts/New-DemoCatalog.ps1).
2. Set the game folder to the printed `FakeGame` path and open the printed `Manifest`.
3. Select **Recommended pack** to see the shared dependency. Switch to **Choose manually** and select the alternative map to see the conflict. Clear one of the maps before installing.
4. Install and check `ReadyOrNot/Content/Paks/~mods` and `ReadyOrNot/Content/VO_MOD` under the fake game. Use **Remove modpack** to remove the installed test files.

The [demo recipe](../examples/manifest.json) uses the same format as the personal recipe. The script generates its ZIPs and hashes.

## Build a catalog

1. Get the files for your game version from the mod authors. Keep their original archives separately.
2. Prepare the ZIPs with the names in the recipe. For `paks`, put `.pak`, `.utoc`, `.ucas` or `.sig` files at the ZIP root. For `voice`, keep the `VO_MOD` directory and its subfolders at the ZIP root.
3. Check multipart requirements. Clatter Carbine requires EAA with both Blueprints and Assets. Attachment Library also has two required parts. For More Slots, choose one variant. Check the authors' pages for game-version requirements and extras such as scope packs.
4. To change the selection, edit a copy of the recipe. Update the IDs in `recommended`, `requires` and `conflicts` when adding or removing mods. Set `version` to the version you downloaded.
5. Run this from the extracted ZIP or repository root:

~~~powershell
.\scripts\Build-LocalCatalog.ps1 -Recipe .\examples\recommended.json -ArchiveDirectory .\MyArchives -Revision my-pack-1
~~~

The script reports missing files before writing `MyArchives/manifest.json`. It records the SHA-256 hash of each local ZIP. Open that manifest in the app.

## Catalog fields

| Field | Use |
| --- | --- |
| `category`, `group` | Choose `weapons`, `maps` or `other` as the category. Use `group` for an optional label. Older entries without a category appear under Other mods. |
| `recommended` | Mod IDs selected by default. |
| `requires`, `conflicts` | Required and incompatible mod IDs. Dependencies can cross categories. |
| `packages` | All required ZIPs for a mod. Each entry records a filename, target and generated SHA-256. Legacy `archive` and `sha256` fields describe a single Paks package. |
| `nameUk`, `descriptionUk`, `coopUk` | Optional Ukrainian text. The app uses the default catalog text when a translation is missing. |

To reinstall an earlier revision, open its saved manifest with the matching ZIPs.

## Personal recommended selection

Check the selected mod versions together in co-op before sharing a revision.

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
