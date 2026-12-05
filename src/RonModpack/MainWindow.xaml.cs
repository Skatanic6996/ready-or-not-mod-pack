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
        private static readonly string[] Categories = { "Weapons", "Maps", "OtherMods" };
        private const string CreatorUrl = "https://github.com/Skatanic6996";
        private Catalog? activeCatalog;
        private string? catalogDirectory;
        private bool busy;

        public MainWindow()
        {
            InitializeComponent();
            ApplyLanguage(false);
            InstallButton.IsEnabled = false;
            RecommendedMode.IsChecked = true;
            GamePath.Text = SteamGame.Find() ?? "";
            Status.Text = UiText.Get("OpenManifest");
            var defaultCatalog = Path.Combine(AppContext.BaseDirectory, "manifest.json");
            if (File.Exists(defaultCatalog))
            {
                LoadCatalog(defaultCatalog);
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
            }
        }

        private void LoadCatalog(string path)
        {
            try
            {
                var catalog = Catalog.Load(path);
                activeCatalog = catalog;
                catalogDirectory = Path.GetDirectoryName(path);
                Revision.Text = UiText.Get("Revision", catalog.Revision);
                Revision.ToolTip = path;
                ModRows.Children.Clear();
                modChecks.Clear();
                modInfoButtons.Clear();
                foreach (var category in Categories)
                {
                    var group = catalog.Mods.Where(mod => mod.CategoryKey == category).ToArray();
                    if (group.Length == 0)
                    {
                        continue;
                    }
                    var heading = new TextBlock
                    {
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
                ShowSelection();
            }
            catch (Exception error) when (IsExpected(error))
            {
                Status.Text = UiText.Get("CatalogOpenError", error.Message);
            }
        }

        private void AddModRow(Mod mod, Catalog catalog)
        {
            var row = new DockPanel { Margin = new Thickness(4, 0, 4, 6) };
            var details = ModDetails(mod);
            var info = new Button { Content = "ⓘ", ToolTip = details, Padding = new Thickness(6, 2, 6, 2) };
            System.Windows.Automation.AutomationProperties.SetName(info, UiText.Get("ModInfo", mod.DisplayName));
            info.Click += (sender, e) => MessageBox.Show(this, ModDetails(mod), mod.DisplayName);
            DockPanel.SetDock(info, Dock.Right);
            row.Children.Add(info);
            var check = new CheckBox
            {
                Content = mod.DisplayName + " · " + mod.Version,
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
            ShowSelection();
        }

        private void SelectionChanged(object sender, RoutedEventArgs e) => ShowSelection();
        private void GameFolderChanged(object sender, TextChangedEventArgs e) => ShowSelection();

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
                Revision.Text = UiText.Get("Revision", activeCatalog.Revision);
                ShowSelection();
            }
            else
            {
                Status.Text = UiText.Get("OpenManifest");
            }
        }

        private static string ModDetails(Mod mod)
        {
            var lines = new List<string> { mod.DisplayDescription, UiText.Get("Coop", mod.DisplayCoop) };
            if (!string.IsNullOrWhiteSpace(mod.Group))
            {
                lines.Add(UiText.Get("ModKind", mod.Group));
            }
            if (mod.InstallPackages.Count > 1)
            {
                lines.AddRange(mod.InstallPackages.Select(package => package.Archive));
            }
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

            var dependencies = new HashSet<Mod>(plan.Dependencies);
            foreach (var entry in modChecks)
            {
                var mod = entry.Key;
                var label = mod.DisplayName + " · " + mod.Version;
                entry.Value.Content = dependencies.Contains(mod) ? label + UiText.Get("Required") : label;
                var info = modInfoButtons[mod];
                info.ToolTip = ModDetails(mod);
                System.Windows.Automation.AutomationProperties.SetName(info, UiText.Get("ModInfo", mod.DisplayName));
            }

            long bytes = 0;
            int missing = 0;
            foreach (var archiveName in plan.Mods.SelectMany(mod => mod.InstallPackages)
                         .Select(package => package.Archive).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var archive = new FileInfo(Path.Combine(catalogDirectory, archiveName));
                if (archive.Exists)
                {
                    bytes += archive.Length;
                }
                else
                {
                    missing++;
                }
            }
            InstallButton.IsEnabled = false;
            DiskStatus.Text = "";
            Status.Text = UiText.Get("Selection", plan.Mods.Count, bytes / 1048576d);
            if (missing > 0)
            {
                Status.Text += UiText.Get("MissingArchives", missing);
            }
            if (plan.Conflicts.Count > 0)
            {
                Status.Text += UiText.Get("Conflicts", plan.Conflicts.Count, plan.Conflicts[0]);
            }
            if (plan.Mods.Count == 0 || missing > 0 || plan.Conflicts.Count > 0)
            {
                return;
            }
            try
            {
                var estimate = LocalInstaller.Estimate(GamePath.Text.Trim(), catalogDirectory, plan.Mods);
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
            var plan = PlanSelection();
            if (plan != null && plan.Mods.Count > 0 && plan.Conflicts.Count == 0)
            {
                await ApplyAsync(plan.Mods.ToArray());
            }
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
            busy = true;
            IsEnabled = false;
            var progress = new Progress<string>(message => Status.Text = message);
            var report = (IProgress<string>)progress;
            string result;
            try
            {
                await Task.Run(() => LocalInstaller.Apply(game, directory, mods, report.Report));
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

        private void CreatorClick(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(CreatorUrl) { UseShellExecute = true });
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
