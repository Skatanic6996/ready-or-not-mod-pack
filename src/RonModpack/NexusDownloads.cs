using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;

namespace RonModpack;

internal sealed record NexusDownload(Mod Mod, ModPackage Package, string Id, Uri Page)
{
    private static readonly Regex FileName = new(
        @"^(?<title>.+?)-(?<id>[0-9]+)-(?<version>[A-Za-z0-9][A-Za-z0-9._+\-]*)-[0-9]{9,12}(?:\s*\([0-9]+\))?\.(?:zip|7z|rar)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal static NexusDownload? From(Mod mod, ModPackage package)
    {
        if (!Uri.TryCreate(mod.SourceUrl, UriKind.Absolute, out var page) || page.Scheme != Uri.UriSchemeHttps ||
            !page.IsDefaultPort || page.UserInfo.Length != 0 || page.Host != "www.nexusmods.com")
        {
            return null;
        }
        var match = Regex.Match(page.AbsolutePath, @"^/readyornot/mods/([0-9]+)/?$");
        return match.Success ? new NexusDownload(mod, package, match.Groups[1].Value, page) : null;
    }

    internal bool Matches(string file)
    {
        var name = FileName.Match(Path.GetFileName(file));
        if (!name.Success || name.Groups["id"].Value != Id)
        {
            return false;
        }
        var title = name.Groups["title"].Value;
        return Package.Archive.ToLowerInvariant() switch
        {
            "5933-blueprints.zip" => title.Contains("blueprint", StringComparison.OrdinalIgnoreCase),
            "5933-assets.zip" => title.Contains("asset", StringComparison.OrdinalIgnoreCase),
            "6599-part-1.zip" => IsPart(title, 1),
            "6599-part-2.zip" => IsPart(title, 2),
            _ => Mod.InstallPackages.Count == 1
        };
    }

    private static bool IsPart(string title, int part) => Regex.IsMatch(title, $@"^\s*{part}\s*$|\bpart[\s_\-]*{part}\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal string ArchiveName(string source)
    {
        var version = FileName.Match(Path.GetFileName(source)).Groups["version"].Value;
        return version.Length > 0 && char.IsAsciiDigit(version[0]) && version.Length <= 48
            ? $"{Path.GetFileNameWithoutExtension(Package.Archive)}-v{version}.zip" : Package.Archive;
    }
}

internal static class NexusArchives
{
    internal static string DownloadsFolder()
    {
        var id = new Guid("374DE290-123F-4565-9164-39C4925E467B");
        var result = SHGetKnownFolderPath(in id, 0, IntPtr.Zero, out var path);
        try
        {
            return result == 0 && Marshal.PtrToStringUni(path) is { Length: > 0 } folder
                ? folder : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }
        finally
        {
            Marshal.FreeCoTaskMem(path);
        }
    }

    internal static bool IsArchive(string file) => Path.GetExtension(file).ToLowerInvariant() is ".zip" or ".rar" or ".7z";

    internal static void Import(NexusDownload download, string source, string directory, CancellationToken cancellation)
    {
        if (!IsArchive(source))
        {
            throw new InvalidDataException(UiText.Get("DownloadBadArchive"));
        }
        Directory.CreateDirectory(directory);
        if (new LocalArchiveIndex(directory, true).Find(download.Package.Archive) is { Name: not null })
        {
            return;
        }
        var temporary = Path.Combine(directory, $".ron-download-{Guid.NewGuid():N}.tmp");
        var target = Path.Combine(directory, download.ArchiveName(source));
        try
        {
            using (var sourceStream = File.Open(source, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var file = File.Open(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                using (var output = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
                {
                    void Copy(string name, long length, Stream input)
                    {
                        cancellation.ThrowIfCancellationRequested();
                        var key = LocalInstaller.ImportEntryName(name, download.Package);
                        if (key == null)
                        {
                            return;
                        }
                        DiskSpace.Read(directory, (ulong)length).Ensure();
                        using var entry = output.CreateEntry(key, CompressionLevel.Fastest).Open();
                        input.CopyToAsync(entry, cancellation).GetAwaiter().GetResult();
                    }

                    if (Path.GetExtension(source).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        using var input = new ZipArchive(sourceStream, ZipArchiveMode.Read);
                        foreach (var entry in input.Entries.Where(entry => entry.Name.Length > 0))
                        {
                            using var entryStream = entry.Open();
                            Copy(entry.FullName, entry.Length, entryStream);
                        }
                    }
                    else
                    {
                        ReadCompressed(source, cancellation, Copy);
                    }
                }
                file.Position = 0;
                using var archive = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: true);
                LocalInstaller.ValidateImportedArchive(archive, download.Package);
            }
            cancellation.ThrowIfCancellationRequested();
            File.Move(temporary, target);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static void ReadCompressed(string source, CancellationToken cancellation, Action<string, long, Stream> copy)
    {
        // Stream entries from Windows' libarchive-based tar without extracting paths to disk.
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "tar.exe"))
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (var arg in new[] { "-cf", "-", "--format", "pax", "--", "@" + source })
        {
            start.ArgumentList.Add(arg);
        }
        using var process = Process.Start(start) ?? throw new IOException(UiText.Get("DownloadBadArchive"));
        var errors = process.StandardError.ReadToEndAsync();
        try
        {
            using var tar = new TarReader(process.StandardOutput.BaseStream, leaveOpen: true);
            while (tar.GetNextEntry() is { } entry)
            {
                cancellation.ThrowIfCancellationRequested();
                if (entry.EntryType is TarEntryType.RegularFile or TarEntryType.V7RegularFile && entry.DataStream != null)
                {
                    copy(entry.Name, entry.Length, entry.DataStream);
                }
            }
            process.StandardOutput.BaseStream.CopyTo(Stream.Null);
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                throw new InvalidDataException(UiText.Get("DownloadBadArchive") + " " + errors.GetAwaiter().GetResult().Trim());
            }
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill();
                process.WaitForExit();
            }
        }
    }

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern int SHGetKnownFolderPath(in Guid id, uint flags, IntPtr token, out IntPtr path);
}
