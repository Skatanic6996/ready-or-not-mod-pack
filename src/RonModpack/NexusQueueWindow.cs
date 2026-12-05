using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace RonModpack;

internal sealed class NexusQueueWindow : Window
{
    private readonly IReadOnlyList<NexusDownload> downloads;
    private readonly string archiveFolder;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly CancellationTokenSource cancellation = new();
    private readonly DateTime started = DateTime.UtcNow;
    private readonly HashSet<string> used = new(StringComparer.OrdinalIgnoreCase);
    private readonly TextBlock step = new() { FontSize = 18, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock hint = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 12) };
    private readonly ProgressBar progress = new() { Height = 5, Margin = new Thickness(0, 12, 0, 0) };
    private readonly Button openPage;
    private readonly Button pickFolder;
    private readonly Button pickFile;
    private string folder = NexusArchives.DownloadsFolder();
    private Uri? opened;
    private FileCandidate? rejected;
    private int position;
    private bool importing;

    private sealed record FileCandidate(string Path, DateTime Modified, long Size);

    internal NexusQueueWindow(Window owner, IReadOnlyList<NexusDownload> downloads, string archiveFolder)
    {
        Owner = owner;
        this.downloads = downloads;
        this.archiveFolder = archiveFolder;
        Title = UiText.Get("DownloadQueue");
        Width = 640;
        MinWidth = 520;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (Brush)owner.FindResource("Panel");
        Foreground = (Brush)owner.FindResource("TextPrimary");
        progress.Maximum = downloads.Count;
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);

        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(step);
        panel.Children.Add(progress);
        panel.Children.Add(hint);
        panel.Children.Add(status);
        var controls = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        openPage = AddButton("DownloadOpenPage", (_, _) => OpenPage(force: true));
        pickFolder = AddButton("DownloadFolder", (_, _) => PickFolder());
        pickFile = AddButton("DownloadPickFile", async (_, _) => await PickFile());
        AddButton("DownloadCancel", (_, _) => Close());
        panel.Children.Add(controls);
        Content = panel;

        Button AddButton(string label, RoutedEventHandler click)
        {
            var button = new Button { Content = UiText.Get(label), Style = (Style)owner.FindResource(typeof(Button)) };
            button.Click += click;
            controls.Children.Add(button);
            return button;
        }

        timer.Tick += async (_, _) => await CheckDownloads();
        Loaded += async (_, _) =>
        {
            UpdateStep();
            await CheckDownloads();
            if (position < downloads.Count && !cancellation.IsCancellationRequested)
            {
                timer.Start();
            }
        };
    }

    private void UpdateStep()
    {
        var next = downloads[position];
        var name = string.IsNullOrWhiteSpace(next.Package.Label) ? next.Mod.DisplayName
            : $"{next.Mod.DisplayName} · {next.Package.Label}";
        step.Text = UiText.Get("DownloadStep", position + 1, downloads.Count, name);
        progress.Value = position;
        hint.Text = UiText.Get("DownloadHint", folder);
        status.Text = "";
    }

    private void OpenPage(bool force = false)
    {
        var page = downloads[position].Page;
        if (force || opened != page)
        {
            opened = page;
            try
            {
                Process.Start(new ProcessStartInfo(page.AbsoluteUri) { UseShellExecute = true });
            }
            catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                status.Text = UiText.Get("LinkFailed");
            }
        }
    }

    private async Task CheckDownloads()
    {
        if (importing || cancellation.IsCancellationRequested)
        {
            return;
        }
        try
        {
            var current = downloads[position];
            var candidates = Directory.Exists(folder) ? Directory.EnumerateFiles(folder)
                .Where(path => current.Matches(path) && !used.Contains(path))
                .Select(path => new FileInfo(path)).Where(file => file.Exists)
                .Select(file => new FileCandidate(file.FullName, file.LastWriteTimeUtc, file.Length)).ToArray()
                : Array.Empty<FileCandidate>();
            var fresh = candidates.Where(file => file.Modified >= started).ToArray();
            var matching = fresh.Length > 0 ? fresh : candidates;
            if (matching.Length == 1 && matching[0] != rejected)
            {
                await Import(matching[0]);
            }
            else if (matching.Length > 1)
            {
                status.Text = UiText.Get("DownloadChooseVersion");
            }
            else if (matching.Length == 0)
            {
                OpenPage();
            }
        }
        catch (Exception error) when (IsImportError(error))
        {
            status.Text = UiText.Get("OperationFailed", error.Message);
        }
    }

    private void PickFolder()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog { SelectedPath = folder, ShowNewFolderButton = false };
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            folder = dialog.SelectedPath;
            rejected = null;
            UpdateStep();
        }
    }

    private async Task PickFile()
    {
        timer.Stop();
        try
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                InitialDirectory = folder, Title = step.Text, Filter = "Archives (*.zip;*.rar;*.7z)|*.zip;*.rar;*.7z"
            };
            if (dialog.ShowDialog(this) == true)
            {
                var file = new FileInfo(dialog.FileName);
                if (used.Contains(file.FullName))
                {
                    status.Text = UiText.Get("DownloadAlreadyUsed");
                    return;
                }
                await Import(new FileCandidate(file.FullName, file.LastWriteTimeUtc, file.Length));
            }
        }
        catch (Exception error) when (IsImportError(error))
        {
            status.Text = UiText.Get("OperationFailed", error.Message);
        }
        finally
        {
            if (position < downloads.Count && !cancellation.IsCancellationRequested)
            {
                timer.Start();
            }
        }
    }

    private async Task Import(FileCandidate file)
    {
        importing = true;
        openPage.IsEnabled = pickFolder.IsEnabled = pickFile.IsEnabled = false;
        status.Text = UiText.Get("DownloadImporting", Path.GetFileName(file.Path));
        var current = downloads[position];
        try
        {
            await Task.Run(() => NexusArchives.Import(current, file.Path, archiveFolder, cancellation.Token));
            used.Add(file.Path);
            rejected = null;
            position++;
        }
        catch (IOException error) when ((error.HResult & 0xffff) is 32 or 33 || error is FileNotFoundException)
        {
            status.Text = UiText.Get("DownloadWaiting");
            return;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error) when (IsImportError(error))
        {
            rejected = file;
            status.Text = UiText.Get("OperationFailed", error.Message);
            return;
        }
        finally
        {
            importing = false;
            openPage.IsEnabled = pickFolder.IsEnabled = pickFile.IsEnabled = true;
            if (cancellation.IsCancellationRequested)
            {
                Close();
            }
        }

        if (!cancellation.IsCancellationRequested)
        {
            if (position == downloads.Count)
            {
                timer.Stop();
                DialogResult = true;
            }
            else
            {
                UpdateStep();
            }
        }
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        timer.Stop();
        cancellation.Cancel();
        base.OnClosing(e);
        e.Cancel |= importing;
    }

    protected override void OnClosed(EventArgs e)
    {
        cancellation.Dispose();
        base.OnClosed(e);
    }

    private static bool IsImportError(Exception error) => error is IOException or InvalidDataException or
        UnauthorizedAccessException or ArgumentException or NotSupportedException or System.ComponentModel.Win32Exception;
}
