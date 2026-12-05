using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

namespace RonModpack
{
    public static class LocalInstaller
    {
        private static readonly HashSet<string> PackageExtensions = new HashSet<string>(
            new[] { ".pak", ".utoc", ".ucas", ".sig" }, StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> VoiceExtensions = new HashSet<string>(
            new[] { ".ogg", ".wav", ".mp3", ".flac" }, StringComparer.OrdinalIgnoreCase);
        private const ulong MetadataReserve = 4 * 1024 * 1024;

        internal static DiskSpace Estimate(string gameDirectory, string catalogDirectory, IReadOnlyList<Mod> selected)
        {
            var content = GetContentDirectory(gameDirectory);
            var unit = DiskSpace.AllocationUnit(content);
            return DiskSpace.Read(content, RequiredBytes(catalogDirectory, selected, unit));
        }

        public static void Apply(string gameDirectory, string catalogDirectory, IReadOnlyList<Mod> selected,
            Action<string> progress) => ApplyCore(gameDirectory, catalogDirectory, selected, progress, DiskSpace.Read);

        internal static void ApplyCore(string gameDirectory, string catalogDirectory, IReadOnlyList<Mod> selected,
            Action<string> progress, Func<string, ulong, DiskSpace> readSpace)
        {
            var content = GetContentDirectory(gameDirectory);
            EnsureGameClosed();

            var destination = Path.Combine(content, "Paks", "~mods");
            var stateDirectory = Path.Combine(content, ".ron-modpack");
            RejectRedirectedPaths(destination);
            RejectRedirectedPaths(stateDirectory);

            // Staging, the installed files and the rename-based backup share one volume.
            var unit = DiskSpace.AllocationUnit(content);
            var remaining = RequiredBytes(catalogDirectory, selected, unit);
            void CheckSpace(ulong bytes) => readSpace(content, bytes).Ensure();
            CheckSpace(remaining);
            Directory.CreateDirectory(stateDirectory);

            var lockPath = Path.Combine(stateDirectory, "operation.lock");
            RejectRedirectedPaths(lockPath);
            using var operationLock = File.Open(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var statePath = Path.Combine(stateDirectory, "installed.json");
            RejectRedirectedPaths(statePath);
            var previous = ReadState(statePath);
            var staging = Path.Combine(stateDirectory, "operation-" + Guid.NewGuid().ToString("N"));
            var newFiles = Path.Combine(staging, "new");
            var backup = Path.Combine(staging, "backup");
            var backedUp = new List<string>();
            var placed = new List<string>();
            bool preserveStaging = false;

            try
            {
                var next = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                Directory.CreateDirectory(newFiles);
                foreach (var mod in selected)
                {
                    progress(UiText.Get("CheckingPackage", mod.DisplayName));
                    foreach (var package in mod.InstallPackages)
                    {
                        StageArchive(catalogDirectory, newFiles, package, next, CheckSpace, unit, ref remaining);
                    }
                }

                foreach (var previousFile in previous)
                {
                    var path = TargetPath(content, previousFile.Key);
                    RejectRedirectedPaths(path);
                    if (File.Exists(path) && !HashFile(path).Equals(previousFile.Value, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new IOException(UiText.Get("ChangedFile", previousFile.Key));
                    }
                }

                foreach (var name in next.Keys)
                {
                    var path = TargetPath(content, name);
                    RejectRedirectedPaths(path);
                    if (Directory.Exists(path) || (File.Exists(path) && !previous.ContainsKey(name)))
                    {
                        throw new IOException(UiText.Get("ForeignFile", name));
                    }
                }

                EnsureGameClosed();
                CheckSpace(remaining);
                progress(UiText.Get("Applying"));
                Directory.CreateDirectory(backup);
                if (next.Count > 0)
                {
                    Directory.CreateDirectory(destination);
                }
                foreach (var name in previous.Keys)
                {
                    var path = TargetPath(content, name);
                    if (File.Exists(path))
                    {
                        var saved = Path.Combine(backup, name);
                        Directory.CreateDirectory(Path.GetDirectoryName(saved)!);
                        File.Move(path, saved);
                        backedUp.Add(name);
                    }
                }
                foreach (var name in next.Keys)
                {
                    var path = TargetPath(content, name);
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    File.Move(Path.Combine(newFiles, name), path);
                    placed.Add(name);
                }
                var newState = Path.Combine(staging, "installed.json");
                File.WriteAllText(newState, JsonSerializer.Serialize(next));
                File.Move(newState, statePath, overwrite: true);
            }
            catch (Exception error)
            {
                try
                {
                    foreach (var name in placed)
                    {
                        File.Delete(TargetPath(content, name));
                    }
                    foreach (var name in backedUp)
                    {
                        File.Move(Path.Combine(backup, name), TargetPath(content, name));
                    }
                }
                catch (Exception recoveryError) when (recoveryError is IOException || recoveryError is UnauthorizedAccessException)
                {
                    preserveStaging = true;
                    throw new IOException(UiText.Get("RecoveryFailed", backup), recoveryError);
                }
                if (error is IOException ioError && DiskSpace.IsDiskFull(ioError))
                {
                    throw new IOException(UiText.Get("DiskFilled", Path.GetPathRoot(content)!), error);
                }
                throw;
            }
            finally
            {
                if (!preserveStaging)
                {
                    TryCleanStaging(staging);
                }
            }
        }

        private static string GetContentDirectory(string gameDirectory)
        {
            if (!Path.IsPathFullyQualified(gameDirectory) || !SteamGame.IsGameDirectory(gameDirectory))
            {
                throw new InvalidDataException(UiText.Get("SelectGame"));
            }
            var content = Path.Combine(gameDirectory, "ReadyOrNot", "Content");
            RejectRedirectedPaths(content);
            return content;
        }

        private static ulong RequiredBytes(string directory, IReadOnlyList<Mod> mods, ulong unit)
        {
            ulong total = MetadataReserve;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var package in mods.SelectMany(mod => mod.InstallPackages))
                {
                    using var archive = ZipFile.OpenRead(Path.Combine(directory, package.Archive));
                    foreach (var (entry, key) in PackageEntries(archive, package))
                    {
                        if (!names.Add(key))
                        {
                            throw new InvalidDataException(UiText.Get("PackagePath", entry.FullName));
                        }
                        // Allow one more allocation unit per entry for filesystem overhead.
                        total = checked(total + AllocatedBytes(entry.Length, unit) + unit);
                    }
                }
                return total;
            }
            catch (OverflowException error)
            {
                throw new InvalidDataException(UiText.Get("ArchiveSizeInvalid"), error);
            }
        }

        private static ulong AllocatedBytes(long length, ulong unit) =>
            checked(((ulong)length + unit - 1) / unit * unit);

        private static Dictionary<string, string> ReadState(string path)
        {
            var state = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(path))
            {
                return state;
            }
            var saved = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path));
            if (saved == null)
            {
                throw new InvalidDataException(UiText.Get("StateCorrupt"));
            }
            foreach (var file in saved)
            {
                if ((!IsPackageFile(file.Key) && !IsVoicePath(file.Key, directory: false)) ||
                    !Catalog.IsHash(file.Value) || !state.TryAdd(file.Key, file.Value))
                {
                    throw new InvalidDataException(UiText.Get("StateInvalid"));
                }
            }
            return state;
        }

        private static void StageArchive(string catalogDirectory, string destination, ModPackage package,
            Dictionary<string, string> files, Action<ulong> checkSpace, ulong unit, ref ulong remaining)
        {
            using var archiveStream = File.OpenRead(Path.Combine(catalogDirectory, package.Archive));
            if (!Hash(archiveStream).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(UiText.Get("HashMismatch", package.Archive));
            }
            archiveStream.Position = 0;
            using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read);
            foreach (var (entry, key) in PackageEntries(archive, package))
            {
                if (files.ContainsKey(key))
                {
                    throw new InvalidDataException(UiText.Get("PackagePath", entry.FullName));
                }
                var allocation = AllocatedBytes(entry.Length, unit);
                if (remaining < MetadataReserve || checked(allocation + unit) > remaining - MetadataReserve)
                {
                    throw new InvalidDataException(UiText.Get("ArchiveSizeInvalid"));
                }
                var path = Path.Combine(destination, key);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                Extract(entry, path, checkSpace, unit, remaining);
                remaining -= allocation + unit;
                files.Add(key, HashFile(path));
            }
        }

        private static IEnumerable<(ZipArchiveEntry Entry, string Key)> PackageEntries(ZipArchive archive, ModPackage package)
        {
            bool hasFiles = false;
            foreach (var entry in archive.Entries)
            {
                var key = entry.FullName.Replace('\\', '/');
                var voice = package.Target == "voice";
                if (voice && key.EndsWith('/') && entry.Length == 0 && IsVoicePath(key[..^1], directory: true))
                {
                    continue;
                }
                if (!(voice ? IsVoicePath(key, directory: false) : IsPackageFile(key)) || entry.Length < 0)
                {
                    throw new InvalidDataException(UiText.Get("PackagePath", entry.FullName));
                }
                hasFiles = true;
                yield return (entry, key);
            }
            if (!hasFiles)
            {
                throw new InvalidDataException(UiText.Get("EmptyArchive", package.Archive));
            }
        }

        internal static string? ImportEntryName(string name, ModPackage package)
        {
            var key = name.Replace('\\', '/');
            if (key.StartsWith("./", StringComparison.Ordinal))
            {
                key = key[2..];
            }
            var parts = key.Split('/');
            if (!parts.All(IsSafeName))
            {
                throw new InvalidDataException(UiText.Get("PackagePath", name));
            }
            if (Path.GetExtension(key).ToLowerInvariant() is ".txt" or ".md" or ".pdf" or ".png" or ".jpg" or ".jpeg" ||
                parts[^1].Equals("LICENSE", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            if (package.Target != "voice" && IsPackageFile(parts[^1]))
            {
                return parts[^1];
            }
            var voiceRoot = Array.FindIndex(parts, part => part.Equals("VO_MOD", StringComparison.OrdinalIgnoreCase));
            if (package.Target == "voice" && voiceRoot >= 0)
            {
                key = string.Join('/', parts.Skip(voiceRoot));
                if (IsVoicePath(key, directory: false))
                {
                    return key;
                }
            }
            throw new InvalidDataException(UiText.Get("PackagePath", name));
        }

        internal static void ValidateImportedArchive(ZipArchive archive, ModPackage package)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (entry, key) in PackageEntries(archive, package))
            {
                if (!names.Add(key))
                {
                    throw new InvalidDataException(UiText.Get("PackagePath", entry.FullName));
                }
            }
        }

        private static string TargetPath(string content, string key) => key.StartsWith("VO_MOD/", StringComparison.OrdinalIgnoreCase)
            ? Path.Combine(content, key)
            : Path.Combine(content, "Paks", "~mods", key);

        private static bool IsVoicePath(string path, bool directory)
        {
            var parts = path.Split('/');
            return parts[0].Equals("VO_MOD", StringComparison.OrdinalIgnoreCase) &&
                parts.All(IsSafeName) && (directory || parts.Length > 1 && VoiceExtensions.Contains(Path.GetExtension(parts[^1])));
        }

        private static void Extract(ZipArchiveEntry entry, string path, Action<ulong> checkSpace, ulong unit, ulong remaining)
        {
            const int checkInterval = 8 * 1024 * 1024;
            checkSpace(remaining);
            using var input = entry.Open();
            using var output = File.Open(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            var buffer = new byte[128 * 1024];
            long written = 0;
            long sinceCheck = 0;
            int count;
            while ((count = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (count > entry.Length - written)
                {
                    throw new InvalidDataException(UiText.Get("ArchiveSizeInvalid"));
                }
                if (sinceCheck >= checkInterval)
                {
                    // Round down the credit so a partially filled cluster is still reserved.
                    checkSpace(remaining - (ulong)written / unit * unit);
                    sinceCheck = 0;
                }
                output.Write(buffer, 0, count);
                written += count;
                sinceCheck += count;
            }
            if (written != entry.Length)
            {
                throw new InvalidDataException(UiText.Get("ArchiveSizeInvalid"));
            }
        }

        private static bool IsPackageFile(string name) => IsSafeName(name) && PackageExtensions.Contains(Path.GetExtension(name));

        private static bool IsSafeName(string name)
        {
            if (!Catalog.IsSimpleName(name))
            {
                return false;
            }
            var stem = name.Split('.')[0].ToUpperInvariant();
            return stem != "CON" && stem != "PRN" && stem != "AUX" && stem != "NUL" &&
                !System.Text.RegularExpressions.Regex.IsMatch(stem, @"^(COM|LPT)[0-9¹²³]$");
        }

        private static void RejectRedirectedPaths(string path)
        {
            for (string? component = path; !string.IsNullOrEmpty(component); component = Path.GetDirectoryName(component))
            {
                try
                {
                    if ((File.GetAttributes(component) & FileAttributes.ReparsePoint) != 0)
                    {
                        throw new IOException(UiText.Get("RedirectedPath", component));
                    }
                }
                catch (FileNotFoundException)
                {
                    // This component will be created if needed.
                }
                catch (DirectoryNotFoundException)
                {
                    // Check the existing ancestors of this component.
                }
            }
        }

        internal static void EnsureGameClosed()
        {
            var processes = Process.GetProcesses();
            try
            {
                if (processes.Any(process => process.ProcessName.StartsWith("ReadyOrNot", StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidOperationException(UiText.Get("GameRunning"));
                }
            }
            finally
            {
                foreach (var process in processes)
                {
                    process.Dispose();
                }
            }
        }

        private static string HashFile(string path)
        {
            using var file = File.OpenRead(path);
            return Hash(file);
        }

        private static string Hash(Stream stream)
        {
            using var algorithm = SHA256.Create();
            return BitConverter.ToString(algorithm.ComputeHash(stream)).Replace("-", "");
        }

        private static void TryCleanStaging(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, recursive: true);
                }
            }
            catch (IOException)
            {
                // A locked temporary file does not undo the completed operation.
            }
            catch (UnauthorizedAccessException)
            {
                // The temporary directory can be cleaned up manually.
            }
        }
    }
}
