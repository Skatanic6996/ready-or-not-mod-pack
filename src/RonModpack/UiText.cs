using System.Collections.Generic;
using System.Globalization;
using System.Windows;

namespace RonModpack
{
    internal static class UiText
    {
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
        private static readonly CultureInfo Ukrainian = CultureInfo.GetCultureInfo("uk-UA");

        private static readonly IReadOnlyDictionary<string, (string English, string Ukrainian)> Strings =
            new Dictionary<string, (string, string)>
        {
            ["Help"] = ("Help", "Довідка"),
            ["About"] = ("About", "Про програму"),
            ["UseBundledPack"] = ("Built-in catalog", "Вбудований каталог"),
            ["BundledPackTitle"] = ("Recommended catalog · {0} mods", "Рекомендований каталог · модів: {0}"),
            ["CatalogFolder"] = ("Catalog folder", "Папка каталогів"),
            ["SelectCatalogFolder"] = ("Select a folder with modpack manifests.", "Виберіть папку з маніфестами модпаків."),
            ["ChooseArchiveFolder"] = ("ZIP folder", "Папка ZIP"),
            ["SelectArchiveFolder"] = ("Select the folder containing the mod ZIPs.", "Виберіть папку з ZIP-архівами модів."),
            ["PackageMissing"] = (" · ZIP needed", " · потрібен ZIP"),
            ["Nexus"] = ("Nexus", "Nexus"),
            ["ModSource"] = ("Source", "Джерело"),
            ["AboutText"] = ("Install a shared Ready or Not modpack or choose your own mods.", "Встановлюйте спільний модпак Ready or Not або вибирайте власні моди."),
            ["Weapons"] = ("Weapons", "Зброя"),
            ["Maps"] = ("Maps", "Мапи"),
            ["OtherMods"] = ("Other mods", "Інші моди"),
            ["ModKind"] = ("Type: {0}", "Тип: {0}"),
            ["DiskSummary"] = ("{0} · peak needed: {1:0.##} MiB · available: {2:0.##} MiB", "{0} · потрібно на піку: {1:0.##} МіБ · доступно: {2:0.##} МіБ"),
            ["DiskShortfall"] = ("Not enough space on {0}: {1:0.##} MiB short (need {2:0.##} MiB; available {3:0.##} MiB).", "Замало місця на {0}: бракує {1:0.##} МіБ (потрібно {2:0.##} МіБ, доступно {3:0.##} МіБ)."),
            ["DiskUnavailable"] = ("Could not read available space on {0}.", "Не вдалося перевірити вільне місце на {0}."),
            ["DiskFilled"] = ("The drive {0} ran out of space. Free some space and try again.", "На диску {0} закінчилося місце. Звільніть його і повторіть спробу."),
            ["ArchiveSizeInvalid"] = ("The ZIP entries do not match the uncompressed size estimate.", "Розмір файлів у ZIP не збігається з оцінкою розпакування."),
            ["LinkFailed"] = ("Could not open the link in the default browser.", "Не вдалося відкрити посилання у браузері."),
            ["Subtitle"] = ("Modpack Manager", "Менеджер модпаку"),
            ["GameFolder"] = ("Game folder", "Папка гри"),
            ["FindSteam"] = ("Find in Steam", "Знайти в Steam"),
            ["Browse"] = ("Browse", "Огляд"),
            ["OpenCatalog"] = ("Open catalog", "Відкрити каталог"),
            ["NoCatalog"] = ("No catalog open", "Каталог ще не відкрито"),
            ["Recommended"] = ("Recommended pack", "Рекомендована збірка"),
            ["Manual"] = ("Choose manually", "Вибрати вручну"),
            ["PreviousPage"] = ("Back", "Назад"),
            ["NextPage"] = ("Next", "Далі"),
            ["ManualStep"] = ("{0} · {1}/{2}", "{0} · {1}/{2}"),
            ["MultipleVersions"] = ("{0} (keep one version in the ZIP folder)", "{0} (залиште одну версію в папці ZIP)"),
            ["VersionConflict"] = (" · multiple ZIP versions", " · кілька версій ZIP"),
            ["AmbiguousArchives"] = (" ZIPs with multiple versions: {0}. Keep one version per package.", " Пакетів із кількома версіями ZIP: {0}. Залиште по одній версії."),
            ["Remove"] = ("Remove modpack", "Видалити модпак"),
            ["Install"] = ("Install selected", "Встановити вибране"),
            ["InstallRecommended"] = ("Install recommended", "Встановити рекомендоване"),
            ["DownloadAndInstall"] = ("Download and install", "Завантажити й встановити"),
            ["DownloadReady"] = ("Open the download queue. Confirm downloads in your Nexus browser session and the manager will install the pack.", "Відкрийте чергу. Підтвердьте завантаження в Nexus у браузері, і менеджер встановить збірку."),
            ["DownloadQueue"] = ("Nexus downloads", "Завантаження з Nexus"),
            ["DownloadStep"] = ("{0} / {1} · {2}", "{0} / {1} · {2}"),
            ["DownloadHint"] = ("In Nexus, sign in if needed and choose Manual Download, then Slow Download for the required file. The manager watches {0} and advances automatically.", "За потреби увійдіть у Nexus. Для потрібного файла натисніть Manual Download, потім Slow Download. Менеджер стежить за папкою {0} і продовжує автоматично."),
            ["DownloadOpenPage"] = ("Open Nexus page", "Відкрити Nexus"),
            ["DownloadFolder"] = ("Downloads folder", "Папка завантажень"),
            ["DownloadPickFile"] = ("Choose file", "Вибрати файл"),
            ["DownloadCancel"] = ("Cancel", "Скасувати"),
            ["DownloadBadArchive"] = ("Could not read this ZIP, RAR or 7z archive.", "Не вдалося прочитати цей архів ZIP, RAR або 7z."),
            ["DownloadChooseVersion"] = ("Several matching archives were found. Choose the file you want to install.", "Знайдено кілька архівів. Виберіть потрібний файл для встановлення."),
            ["DownloadAlreadyUsed"] = ("That file has already been used for another package.", "Цей файл уже використано для іншого пакета."),
            ["DownloadImporting"] = ("Preparing {0}…", "Підготовка {0}…"),
            ["DownloadWaiting"] = ("Waiting for the browser to finish writing the archive.", "Очікуємо, поки браузер завершить запис архіву."),
            ["Language"] = ("Language", "Мова"),
            ["CatalogInvalid"] = ("Check the catalog revision, descriptions, and ZIP package details.", "Перевірте ревізію каталогу, описи й дані ZIP-пакетів."),
            ["CatalogIds"] = ("The catalog has duplicate IDs or references unknown recommended mods.", "Каталог має дублікати ID або посилається на невідомі рекомендовані моди."),
            ["CatalogReferences"] = ("Invalid dependencies or conflicts for “{0}”.", "Некоректні залежності або конфлікти мода «{0}»."),
            ["CatalogConflict"] = ("The recommended pack contains incompatible mods. {0}", "Рекомендована збірка містить несумісні моди. {0}"),
            ["MissingMod"] = ("The catalog has no mod with ID “{0}”.", "У каталозі немає мода з ID «{0}»."),
            ["ModConflict"] = ("“{0}” conflicts with “{1}”.", "«{0}» несумісний із «{1}»."),
            ["SelectGame"] = ("Select the Ready or Not game folder.", "Виберіть кореневу папку Ready or Not."),
            ["CheckingPackage"] = ("Checking “{0}”…", "Перевіряємо пакет «{0}»…"),
            ["ChangedFile"] = ("This modpack file was changed manually: {0}", "Файл модпаку змінено вручну: {0}"),
            ["ForeignFile"] = ("A file or folder with this name already exists in the game directory: {0}", "У грі вже є сторонній файл або папка з таким іменем: {0}"),
            ["Applying"] = ("Applying changes…", "Застосовуємо зміни…"),
            ["RecoveryFailed"] = ("Automatic recovery was interrupted. Backup files: {0}", "Автоматичне відновлення перервано. Резервні файли: {0}"),
            ["StateCorrupt"] = ("The modpack registry is corrupt.", "Реєстр модпаку пошкоджений."),
            ["StateInvalid"] = ("The modpack registry contains invalid files.", "Реєстр модпаку містить некоректні файли."),
            ["HashMismatch"] = ("Archive SHA-256 does not match: {0}", "SHA-256 архіву не збігається: {0}"),
            ["EmptyArchive"] = ("The archive is empty: {0}", "Архів порожній: {0}"),
            ["PackagePath"] = ("Invalid path or conflicting file: {0}", "Некоректний шлях або конфлікт файлів: {0}"),
            ["RedirectedPath"] = ("A file or folder is redirected through a link: {0}", "Папка або файл перенаправляється через посилання: {0}"),
            ["GameRunning"] = ("Close Ready or Not before changing mods.", "Закрийте Ready or Not перед зміною модів."),
            ["OpenManifest"] = ("Open manifest.json from a local catalog.", "Відкрийте manifest.json із локального каталогу."),
            ["SteamNotFound"] = ("No Steam installation found. Use Browse to select the game folder.", "Steam-інсталяцію не знайдено. Виберіть папку через «Огляд»."),
            ["GameFound"] = ("Game folder found.", "Папку гри знайдено."),
            ["OpenModCatalog"] = ("Open mod catalog", "Відкрити каталог модів"),
            ["JsonFilter"] = ("JSON catalog (*.json)|*.json", "Каталог JSON (*.json)|*.json"),
            ["Revision"] = ("Revision {0}", "Ревізія {0}"),
            ["Coop"] = ("Co-op: {0}", "Кооп: {0}"),
            ["ModInfo"] = ("About {0}", "Інформація про {0}"),
            ["CatalogOpenError"] = ("Could not open the catalog. {0}", "Не вдалося відкрити каталог. {0}"),
            ["Required"] = (" · required dependency", " · потрібна залежність"),
            ["Selection"] = ("Mods to install: {0}. Local archives: {1:0.##} MB.", "До встановлення: {0}. Локальні архіви: {1:0.##} МБ."),
            ["MissingArchives"] = (" Missing archives: {0}. Place them next to the catalog.", " Відсутні архіви: {0}. Покладіть їх поруч із каталогом."),
            ["BundledMissingArchives"] = (" Missing ZIPs: {0}.", " Відсутні ZIP: {0}."),
            ["Conflicts"] = (" Conflicts: {0}. {1}", " Конфліктів: {0}. {1}"),
            ["ConfirmRemove"] = ("Remove the files installed by Modpack Manager?", "Видалити файли, встановлені менеджером?"),
            ["Removed"] = ("Modpack files removed.", "Файли модпаку видалено."),
            ["Installed"] = ("Mods installed: {0}.", "Встановлено модів: {0}."),
            ["OperationFailed"] = ("Operation failed. {0}", "Операцію не виконано. {0}"),
            ["Instructions"] = ("1. Find the game through Steam or Browse.\n2. Use the built-in catalog or select a manifest from the list. Use Catalog folder to find more manifests.\n3. For missing built-in files, click Download and install. Confirm each download on Nexus. The queue imports completed downloads and continues automatically. Use ZIP folder for prepared ZIPs.\n4. Close the game and choose the recommended pack or use Next and Back to pick mods by category. Install from the last page.\n5. Use Remove modpack to remove files installed by the manager.", "1. Знайдіть гру через Steam або «Огляд».\n2. Виберіть вбудований каталог або маніфест зі списку. Інші маніфести можна знайти через «Папка каталогів».\n3. Якщо бракує файлів, натисніть «Завантажити й встановити». Підтвердьте кожен файл у Nexus. Черга підхопить архіви й продовжить автоматично. Для готових ZIP скористайтеся кнопкою «Папка ZIP».\n4. Оберіть рекомендовану збірку або пройдіть категорії кнопками «Далі» й «Назад». Закрийте гру та запустіть встановлення з останньої сторінки.\n5. «Видалити модпак» прибирає файли, встановлені менеджером."),
        };

        internal static bool IsUkrainian { get; private set; }

        internal static string Get(string key, params object[] arguments)
        {
            var pair = Strings[key];
            var text = IsUkrainian ? pair.Ukrainian : pair.English;
            return arguments.Length == 0 ? text : string.Format(IsUkrainian ? Ukrainian : English, text, arguments);
        }

        internal static void Apply(ResourceDictionary resources, bool ukrainian)
        {
            IsUkrainian = ukrainian;
            foreach (var key in Strings.Keys)
            {
                resources[key] = Get(key);
            }
        }

        internal static string CatalogText(string english, string? ukrainian) =>
            IsUkrainian && !string.IsNullOrWhiteSpace(ukrainian) ? ukrainian : english;
    }
}
