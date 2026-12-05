using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace RonModpack
{
    public partial class MainWindow : Window
    {
        private readonly Dictionary<Mod, CheckBox> modChecks = new Dictionary<Mod, CheckBox>();
        private readonly Dictionary<Mod, Button> modInfoButtons = new Dictionary<Mod, Button>();
        private readonly Dictionary<string, (string? Name, bool Ambiguous)> archiveMatches = new(StringComparer.OrdinalIgnoreCase);
        private static readonly string[] Categories = { "Weapons", "Maps", "OtherMods" };
        private string[] manualPages = Array.Empty<string>();
        private int manualPage;
        private const string CreatorUrl = "https://github.com/Skatanic6996";
        private Catalog? activeCatalog;
        private string? catalogDirectory;
        private string bundledDirectory = Path.Combine(AppContext.BaseDirectory, "ModArchives");
        private string? activeCatalogPath;
        private string? catalogBrowseDirectory;
        private bool busy;
        private bool bundledCatalog;
        private bool refreshingCatalogs;

        private sealed record CatalogChoice(string? Path, string Caption);

        public MainWindow()
        {
            InitializeComponent();
            ApplyLanguage(false);
            InstallButton.IsEnabled = false;
            RecommendedMode.IsChecked = true;
            GamePath.Text = SteamGame.Find() ?? "";
            Status.Text = UiText.Get("OpenManifest");
            FindCatalogs(selectDefault: true);
            if (activeCatalog == null)
            {
                LoadBundledCatalog();
            }
        }

        private void LoadBundledCatalog()
        {
            using var stream = typeof(MainWindow).Assembly.GetManifestResourceStream("RecommendedPack.json")
                               ?? throw new InvalidOperationException("RecommendedPack.json is missing.");
            activeCatalogPath = null;
            SetCatalog(Catalog.LoadRecommended(stream), bundledDirectory, bundled: true);
            SelectActiveCatalog();
        }

        private void BrowseCatalogFolderClick(object sender, RoutedEventArgs e)
        {
            using var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = UiText.Get("SelectCatalogFolder"),
                SelectedPath = catalogBrowseDirectory ?? AppContext.BaseDirectory
            };
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                catalogBrowseDirectory = dialog.SelectedPath;
                FindCatalogs(selectDefault: true);
            }
        }

        private void FindCatalogs(bool selectDefault)
        {
            if (CatalogPicker == null)
            {
                return;
            }
            var roots = new[] { catalogBrowseDirectory, AppContext.BaseDirectory, Path.Combine(AppContext.BaseDirectory, "Catalogs") };
            var options = new List<CatalogChoice> { new(null, UiText.Get("UseBundledPack")) };
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var root in roots.OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    foreach (var path in Directory.GetFiles(root, "*.json").OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                    {
                        if (!found.Add(path))
                        {
                            continue;
                        }
                        try
                        {
                            var catalog = Catalog.Load(path);
                            options.Add(new CatalogChoice(path, $"{Path.GetFileName(path)} · {catalog.Revision}"));
                        }
                        catch (Exception error) when (IsExpected(error))
                        {
                            // Recipes and unrelated JSON files are not installable manifests.
                        }
                    }
                }
                catch (Exception error) when (IsExpected(error))
                {
                    // A missing or inaccessible catalog folder does not hide the bundled catalog.
                }
            }
            refreshingCatalogs = true;
            try
            {
                CatalogPicker.ItemsSource = options;
                SelectActiveCatalog();
            }
            finally
            {
                refreshingCatalogs = false;
            }
            if (selectDefault)
            {
                var preferred = options.FirstOrDefault(option =>
                    option.Path != null && Path.GetFileName(option.Path).Equals("manifest.json", StringComparison.OrdinalIgnoreCase));
                if (catalogBrowseDirectory != null)
                {
                    var inFolder = options.Where(option => string.Equals(Path.GetDirectoryName(option.Path),
                        catalogBrowseDirectory, StringComparison.OrdinalIgnoreCase)).ToArray();
                    preferred = inFolder.FirstOrDefault(option =>
                        string.Equals(Path.GetFileName(option.Path), "manifest.json", StringComparison.OrdinalIgnoreCase))
                        ?? inFolder.FirstOrDefault();
                }
                if (preferred?.Path != null)
                {
                    LoadCatalog(preferred.Path);
                }
                else if (catalogBrowseDirectory != null)
                {
                    LoadBundledCatalog();
                }
            }
        }

        private void SelectActiveCatalog()
        {
            if (CatalogPicker.ItemsSource is IEnumerable<CatalogChoice> choices)
            {
                bool previous = refreshingCatalogs;
                refreshingCatalogs = true;
                try
                {
                    CatalogPicker.SelectedItem = choices.FirstOrDefault(choice =>
                        string.Equals(choice.Path, activeCatalogPath, StringComparison.OrdinalIgnoreCase));
                }
                finally
                {
                    refreshingCatalogs = previous;
                }
            }
        }

        private void CatalogChanged(object sender, SelectionChangedEventArgs e)
        {
            if (refreshingCatalogs || CatalogPicker.SelectedItem is not CatalogChoice choice)
            {
                return;
            }
            if (choice.Path == null)
            {
                LoadBundledCatalog();
            }
            else
            {
                LoadCatalog(choice.Path);
            }
        }

        private void BrowseArchivesClick(object sender, RoutedEventArgs e)
        {
            using var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = UiText.Get("SelectArchiveFolder"),
                SelectedPath = Directory.Exists(catalogDirectory) ? catalogDirectory! : "",
                ShowNewFolderButton = true
            };
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                catalogDirectory = dialog.SelectedPath;
                if (bundledCatalog)
                {
                    bundledDirectory = dialog.SelectedPath;
                }
                ShowSelection();
            }
        }

        private void BrowseGameClick(object sender, RoutedEventArgs e)
        {
            using var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = UiText.Get("SelectGame"),
                ShowNewFolderButton = false
            };
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                GamePath.Text = dialog.SelectedPath;
            }
        }

        private void FindGameClick(object sender, RoutedEventArgs e)
        {
            var path = SteamGame.Find();
            if (path != null)
            {
                GamePath.Text = path;
            }
            if (path == null)
            {
                Status.Text = UiText.Get("SteamNotFound");
            }
            else if (activeCatalog == null)
            {
                Status.Text = UiText.Get("GameFound");
            }
        }

        private void BrowseCatalogClick(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = UiText.Get("OpenModCatalog"),
                FileName = "manifest.json",
                Filter = UiText.Get("JsonFilter")
            };
            if (dialog.ShowDialog(this) == true)
            {
                LoadCatalog(dialog.FileName);
                catalogBrowseDirectory = Path.GetDirectoryName(dialog.FileName);
                FindCatalogs(selectDefault: false);
            }
        }

        private void LoadCatalog(string path)
        {
            try
            {
                var catalog = Catalog.Load(path);
                activeCatalogPath = path;
                SetCatalog(catalog, Path.GetDirectoryName(path)!, bundled: false);
                SelectActiveCatalog();
            }
            catch (Exception error) when (IsExpected(error))
            {
                Status.Text = UiText.Get("CatalogOpenError", error.Message);
                SelectActiveCatalog();
            }
        }

        private void SetCatalog(Catalog catalog, string directory, bool bundled)
        {
            activeCatalog = catalog;
            catalogDirectory = directory;
            bundledCatalog = bundled;
            Revision.Text = CatalogTitle(catalog);
            ModRows.Children.Clear();
            modChecks.Clear();
            modInfoButtons.Clear();
            manualPage = 0;
            manualPages = Categories.Where(category => catalog.Mods.Any(mod => mod.CategoryKey == category)).ToArray();
            foreach (var category in Categories)
            {
                var group = catalog.Mods.Where(mod => mod.CategoryKey == category).ToArray();
                if (group.Length == 0)
                {
                    continue;
                }
                var heading = new TextBlock
                {
                    Tag = category,
                    Margin = new Thickness(4, 8, 4, 6),
                    FontWeight = FontWeights.SemiBold,
                    Foreground = (Brush)FindResource("TextSecondary")
                };
                heading.SetResourceReference(TextBlock.TextProperty, category);
                System.Windows.Automation.AutomationProperties.SetHeadingLevel(heading,
                    System.Windows.Automation.AutomationHeadingLevel.Level2);
                ModRows.Children.Add(heading);
                foreach (var mod in group)
                {
                    AddModRow(mod, catalog);
                }
            }
            RecommendedMode.Tag = new HashSet<string>(catalog.Recommended, StringComparer.OrdinalIgnoreCase);
            UpdateManualPage();
            ShowSelection();
        }

        private string CatalogTitle(Catalog catalog) => bundledCatalog
            ? UiText.Get("BundledPackTitle", catalog.Mods.Count)
            : UiText.Get("Revision", catalog.Revision);

        private void AddModRow(Mod mod, Catalog catalog)
        {
            var row = new DockPanel { Margin = new Thickness(4, 0, 4, 6), Tag = mod.CategoryKey };
            var details = ModDetails(mod);
            var info = new Button { Content = "ⓘ", ToolTip = details, Padding = new Thickness(6, 2, 6, 2) };
            System.Windows.Automation.AutomationProperties.SetName(info, UiText.Get("ModInfo", mod.DisplayName));
            info.Click += (sender, e) => MessageBox.Show(this, ModDetails(mod), mod.DisplayName);
            DockPanel.SetDock(info, Dock.Right);
            row.Children.Add(info);
            if (Uri.TryCreate(mod.SourceUrl, UriKind.Absolute, out var source) && source.Scheme == Uri.UriSchemeHttps)
            {
                var link = new Button { ToolTip = source.AbsoluteUri, Padding = new Thickness(8, 2, 8, 2) };
                link.SetResourceReference(ContentControl.ContentProperty,
                    source.Host.Equals("www.nexusmods.com", StringComparison.OrdinalIgnoreCase) ? "Nexus" : "ModSource");
                DockPanel.SetDock(link, Dock.Right);
                link.Click += (_, _) => OpenUrl(source.AbsoluteUri);
                row.Children.Add(link);
            }
            var check = new CheckBox
            {
                Content = mod.DisplayName,
                VerticalAlignment = VerticalAlignment.Center,
                IsChecked = catalog.Recommended.Contains(mod.Id, StringComparer.OrdinalIgnoreCase),
                IsEnabled = ManualMode.IsChecked == true
            };
            check.Checked += SelectionChanged;
            check.Unchecked += SelectionChanged;
            row.Children.Add(check);
            ModRows.Children.Add(row);
            modChecks.Add(mod, check);
            modInfoButtons.Add(mod, info);
        }

        private void ModeChanged(object sender, RoutedEventArgs e)
        {
            if (ManualMode == null || RecommendedMode == null)
            {
                return;
            }
            bool manual = ManualMode.IsChecked == true;
            foreach (var entry in modChecks)
            {
                entry.Value.IsEnabled = manual;
                if (!manual && RecommendedMode.Tag is HashSet<string> recommended)
                {
                    entry.Value.IsChecked = recommended.Contains(entry.Key.Id);
                }
            }
            UpdateManualPage();
            ShowSelection();
        }

        private void PreviousPageClick(object sender, RoutedEventArgs e) => ChangeManualPage(-1);
        private void NextPageClick(object sender, RoutedEventArgs e) => ChangeManualPage(1);

        private void ChangeManualPage(int direction)
        {
            if (manualPages.Length == 0)
            {
                return;
            }
            manualPage = Math.Clamp(manualPage + direction, 0, manualPages.Length - 1);
            UpdateManualPage();
            ModScroll.ScrollToTop();
        }

        private void UpdateManualPage()
        {
            if (ManualStep == null)
            {
                return;
            }
            bool manual = ManualMode.IsChecked == true && manualPages.Length > 0;
            var category = manual ? manualPages[manualPage] : null;
            foreach (FrameworkElement element in ModRows.Children)
            {
                element.Visibility = !manual || (element is DockPanel && Equals(element.Tag, category))
                    ? Visibility.Visible : Visibility.Collapsed;
            }
            ManualStep.Visibility = manual ? Visibility.Visible : Visibility.Collapsed;
            ManualStep.Text = manual ? UiText.Get("ManualStep", UiText.Get(category!), manualPage + 1, manualPages.Length) : "";
            PreviousPage.Visibility = manual && manualPage > 0 ? Visibility.Visible : Visibility.Collapsed;
            NextPage.Visibility = manual && manualPage < manualPages.Length - 1 ? Visibility.Visible : Visibility.Collapsed;
            InstallButton.Visibility = NextPage.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        }

        private void SelectionChanged(object sender, RoutedEventArgs e) => ShowSelection();
        private void GameFolderChanged(object sender, TextChangedEventArgs e) => ShowSelection();
        private void WindowActivated(object? sender, EventArgs e) => ShowSelection();

        private void LanguageChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Status != null)
            {
                ApplyLanguage(LanguagePicker.SelectedIndex == 1);
            }
        }

        private void ApplyLanguage(bool ukrainian)
        {
            UiText.Apply(Resources, ukrainian);
            Language = System.Windows.Markup.XmlLanguage.GetLanguage(ukrainian ? "uk-UA" : "en-US");
            if (activeCatalog != null)
            {
                FindCatalogs(selectDefault: false);
                Revision.Text = CatalogTitle(activeCatalog);
                UpdateManualPage();
                ShowSelection();
            }
            else
            {
                Status.Text = UiText.Get("OpenManifest");
            }
        }

        private string ModDetails(Mod mod)
        {
            var lines = new List<string> { mod.DisplayDescription, UiText.Get("Coop", mod.DisplayCoop) };
            if (!string.IsNullOrWhiteSpace(mod.Group))
            {
                lines.Add(UiText.Get("ModKind", mod.Group));
            }
            lines.AddRange(mod.InstallPackages.Select(package =>
            {
                var match = archiveMatches.GetValueOrDefault(package.Archive);
                if (match.Name != null)
                {
                    return match.Name;
                }
                var name = bundledCatalog ? LocalArchiveIndex.NamingPattern(package.Archive) : package.Archive;
                return match.Ambiguous ? UiText.Get("MultipleVersions", name) : name;
            }));
            return string.Join(Environment.NewLine, lines);
        }

        private SelectionPlan? PlanSelection() => activeCatalog?.Plan(
            modChecks.Where(entry => entry.Value.IsChecked == true).Select(entry => entry.Key.Id));

        private void ShowSelection()
        {
            if (busy || catalogDirectory == null)
            {
                return;
            }
            var plan = PlanSelection();
            if (plan == null)
            {
                return;
            }

            InstallButton.IsEnabled = false;
            InstallButton.Content = UiText.Get(RecommendedMode.IsChecked == true ? "InstallRecommended" : "Install");
            DiskStatus.Text = "";
            archiveMatches.Clear();
            try
            {
                var index = new LocalArchiveIndex(catalogDirectory, bundledCatalog);
                foreach (var name in modChecks.Keys.SelectMany(mod => mod.InstallPackages)
                             .Select(package => package.Archive).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    archiveMatches[name] = index.Find(name);
                }
            }
            catch (Exception error) when (IsExpected(error))
            {
                DiskStatus.Text = error.Message;
                return;
            }

            var dependencies = new HashSet<Mod>(plan.Dependencies);
            Revision.ToolTip = catalogDirectory;
            foreach (var entry in modChecks)
            {
                var mod = entry.Key;
                var label = mod.Version == "local" ? mod.DisplayName : mod.DisplayName + " · " + mod.Version;
                if (dependencies.Contains(mod))
                {
                    label += UiText.Get("Required");
                }
                if (mod.InstallPackages.Any(package => archiveMatches[package.Archive].Ambiguous))
                {
                    label += UiText.Get("VersionConflict");
                }
                else if (mod.InstallPackages.Any(package => archiveMatches[package.Archive].Name == null))
                {
                    label += UiText.Get("PackageMissing");
                }
                entry.Value.Content = label;
                var info = modInfoButtons[mod];
                info.ToolTip = ModDetails(mod);
                System.Windows.Automation.AutomationProperties.SetName(info, UiText.Get("ModInfo", mod.DisplayName));
            }

            long bytes = 0;
            int missing = 0;
            int ambiguous = 0;
            foreach (var archiveName in plan.Mods.SelectMany(mod => mod.InstallPackages)
                         .Select(package => package.Archive).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var match = archiveMatches[archiveName];
                if (match.Ambiguous)
                {
                    ambiguous++;
                }
                else if (match.Name != null)
                {
                    var archive = new FileInfo(Path.Combine(catalogDirectory, match.Name));
                    if (archive.Exists)
                    {
                        bytes += archive.Length;
                    }
                    else
                    {
                        missing++;
                    }
                }
                else
                {
                    missing++;
                }
            }
            Status.Text = UiText.Get("Selection", plan.Mods.Count, bytes / 1048576d);
            if (missing > 0)
            {
                Status.Text += UiText.Get(bundledCatalog ? "BundledMissingArchives" : "MissingArchives", missing);
            }
            if (plan.Conflicts.Count > 0)
            {
                Status.Text += UiText.Get("Conflicts", plan.Conflicts.Count, plan.Conflicts[0]);
            }
            if (ambiguous > 0)
            {
                Status.Text += UiText.Get("AmbiguousArchives", ambiguous);
            }
            if (plan.Mods.Count == 0 || ambiguous > 0 || plan.Conflicts.Count > 0)
            {
                return;
            }
            if (missing > 0)
            {
                if (bundledCatalog && MissingNexusDownloads(plan).Count == missing)
                {
                    InstallButton.Content = UiText.Get("DownloadAndInstall");
                    InstallButton.IsEnabled = SteamGame.IsGameDirectory(GamePath.Text.Trim());
                    DiskStatus.Text = UiText.Get(InstallButton.IsEnabled ? "DownloadReady" : "SelectGame");
                }
                return;
            }
            try
            {
                var names = ResolvedArchiveNames();
                var selected = bundledCatalog ? plan.Mods.Select(mod => mod.WithArchiveNames(names)).ToArray() : plan.Mods;
                var estimate = LocalInstaller.Estimate(GamePath.Text.Trim(), catalogDirectory, selected);
                DiskStatus.Text = estimate.Shortfall == 0
                    ? UiText.Get("DiskSummary", estimate.Volume, estimate.Required / 1048576d, estimate.Available / 1048576d)
                    : UiText.Get("DiskShortfall", estimate.Volume, estimate.Shortfall / 1048576d,
                        estimate.Required / 1048576d, estimate.Available / 1048576d);
                InstallButton.IsEnabled = estimate.Shortfall == 0;
            }
            catch (Exception error) when (IsExpected(error))
            {
                DiskStatus.Text = error.Message;
            }
        }

        private async void InstallClick(object sender, RoutedEventArgs e)
        {
            ShowSelection();
            var plan = PlanSelection();
            if (InstallButton.IsEnabled && plan != null && plan.Mods.Count > 0 && plan.Conflicts.Count == 0)
            {
                var downloads = MissingNexusDownloads(plan);
                if (downloads.Count > 0)
                {
                    try
                    {
                        LocalInstaller.EnsureGameClosed();
                        var complete = new NexusQueueWindow(this, downloads, catalogDirectory!).ShowDialog() == true;
                        ShowSelection();
                        if (!complete || !InstallButton.IsEnabled || MissingNexusDownloads(plan).Count != 0)
                        {
                            return;
                        }
                    }
                    catch (Exception error) when (IsExpected(error) || error is InvalidOperationException)
                    {
                        Status.Text = UiText.Get("OperationFailed", error.Message);
                        return;
                    }
                }
                await ApplyAsync(plan.Mods.ToArray());
            }
        }

        private List<NexusDownload> MissingNexusDownloads(SelectionPlan plan)
        {
            return plan.Mods.SelectMany(mod => mod.InstallPackages.Select(package => (mod, package)))
                .Where(item => archiveMatches.GetValueOrDefault(item.package.Archive) is (null, false))
                .DistinctBy(item => item.package.Archive, StringComparer.OrdinalIgnoreCase)
                .Select(item => NexusDownload.From(item.mod, item.package)).OfType<NexusDownload>().ToList();
        }

        private async void RemoveClick(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, UiText.Get("ConfirmRemove"), UiText.Get("Remove"),
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
            {
                await ApplyAsync(Array.Empty<Mod>());
            }
        }

        private async Task ApplyAsync(Mod[] mods)
        {
            var game = GamePath.Text.Trim();
            var directory = catalogDirectory ?? "";
            var useLocalHashes = bundledCatalog;
            var archiveNames = ResolvedArchiveNames();
            busy = true;
            IsEnabled = false;
            var progress = new Progress<string>(message => Status.Text = message);
            var report = (IProgress<string>)progress;
            string result;
            try
            {
                await Task.Run(() =>
                {
                    var selected = useLocalHashes
                        ? mods.Select(mod => mod.WithArchiveNames(archiveNames).UseLocalHashes(directory)).ToArray()
                        : mods;
                    LocalInstaller.Apply(game, directory, selected, report.Report);
                });
                result = mods.Length == 0 ? UiText.Get("Removed") : UiText.Get("Installed", mods.Length);
            }
            catch (Exception error) when (IsExpected(error) || error is InvalidOperationException)
            {
                result = UiText.Get("OperationFailed", error.Message);
            }
            finally
            {
                busy = false;
                IsEnabled = true;
                ShowSelection();
            }
            Status.Text = result;
        }

        private Dictionary<string, string> ResolvedArchiveNames() => archiveMatches
            .Where(entry => entry.Value.Name != null)
            .ToDictionary(entry => entry.Key, entry => entry.Value.Name!, StringComparer.OrdinalIgnoreCase);

        private static bool IsExpected(Exception error) =>
            error is IOException || error is InvalidDataException || error is UnauthorizedAccessException || error is JsonException ||
            error is ArgumentException || error is NotSupportedException;

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            base.OnClosing(e);
            if (busy)
            {
                e.Cancel = true;
            }
        }

        private void HelpClick(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(this, UiText.Get("Instructions"), UiText.Get("Help"));
        }

        private void CreatorClick(object sender, RoutedEventArgs e) => OpenUrl(CreatorUrl);

        private void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception error) when (error is System.ComponentModel.Win32Exception || error is InvalidOperationException)
            {
                MessageBox.Show(this, UiText.Get("LinkFailed"), UiText.Get("About"));
            }
        }

        private void AboutClick(object sender, RoutedEventArgs e)
        {
            var foreground = (Brush)FindResource("TextPrimary");
            var panel = new StackPanel { Margin = new Thickness(24) };
            panel.Children.Add(new TextBlock
            {
                Text = Title, FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = foreground
            });
            panel.Children.Add(new TextBlock
            {
                Text = UiText.Get("AboutText"), TextWrapping = TextWrapping.Wrap, Foreground = foreground,
                Margin = new Thickness(0, 12, 0, 12)
            });
            var link = new Hyperlink(new Run("by Skatanic6996")) { Foreground = (Brush)FindResource("TextLink") };
            link.Click += CreatorClick;
            panel.Children.Add(new TextBlock(link));
            new Window
            {
                Owner = this, Title = UiText.Get("About"), Width = 450, SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Background = (Brush)FindResource("Panel"), Content = panel
            }.ShowDialog();
        }
    }
}
