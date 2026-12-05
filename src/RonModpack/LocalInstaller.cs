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

        public static void Apply(string gameDirectory, string catalogDirectory, IReadOnlyList<Mod> selected,
            Action<string> progress)
        {
            if (!SteamGame.IsGameDirectory(gameDirectory) || !Path.IsPathFullyQualified(gameDirectory))
            {
                throw new InvalidDataException(UiText.Get("SelectGame"));
            }
            EnsureGameClosed();

            var content = Path.Combine(gameDirectory, "ReadyOrNot", "Content");
            var destination = Path.Combine(content, "Paks", "~mods");
            var stateDirectory = Path.Combine(content, ".ron-modpack");
            RejectRedirectedPaths(destination);
            RejectRedirectedPaths(stateDirectory);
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
                    StageArchive(catalogDirectory, newFiles, mod, next);
                }

                foreach (var previousFile in previous)
                {
                    var path = Path.Combine(destination, previousFile.Key);
                    RejectRedirectedPaths(path);
                    if (File.Exists(path) && !HashFile(path).Equals(previousFile.Value, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new IOException(UiText.Get("ChangedFile", previousFile.Key));
                    }
                }

                foreach (var name in next.Keys)
                {
                    var path = Path.Combine(destination, name);
                    RejectRedirectedPaths(path);
                    if (Directory.Exists(path) || (File.Exists(path) && !previous.ContainsKey(name)))
                    {
                        throw new IOException(UiText.Get("ForeignFile", name));
                    }
                }

                EnsureGameClosed();
                progress(UiText.Get("Applying"));
                Directory.CreateDirectory(backup);
                if (next.Count > 0)
                {
                    Directory.CreateDirectory(destination);
                }
                foreach (var name in previous.Keys)
                {
                    var path = Path.Combine(destination, name);
                    if (File.Exists(path))
                    {
                        File.Move(path, Path.Combine(backup, name));
                        backedUp.Add(name);
                    }
                }
                foreach (var name in next.Keys)
                {
                    File.Move(Path.Combine(newFiles, name), Path.Combine(destination, name));
                    placed.Add(name);
                }
                var newState = Path.Combine(staging, "installed.json");
                File.WriteAllText(newState, JsonSerializer.Serialize(next));
                File.Move(newState, statePath, overwrite: true);
            }
            catch
            {
                try
                {
                    foreach (var name in placed)
                    {
                        File.Delete(Path.Combine(destination, name));
                    }
                    foreach (var name in backedUp)
                    {
                        File.Move(Path.Combine(backup, name), Path.Combine(destination, name));
                    }
                }
                catch (Exception recoveryError) when (recoveryError is IOException || recoveryError is UnauthorizedAccessException)
                {
                    preserveStaging = true;
                    throw new IOException(UiText.Get("RecoveryFailed", backup), recoveryError);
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
                if (!IsPackageFile(file.Key) || !Catalog.IsHash(file.Value) || !state.TryAdd(file.Key, file.Value))
                {
                    throw new InvalidDataException(UiText.Get("StateInvalid"));
                }
            }
            return state;
        }

        private static void StageArchive(string catalogDirectory, string destination, Mod mod,
            Dictionary<string, string> files)
        {
            using var archiveStream = File.OpenRead(Path.Combine(catalogDirectory, mod.Archive));
            if (!Hash(archiveStream).Equals(mod.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(UiText.Get("HashMismatch", mod.Archive));
            }
            archiveStream.Position = 0;
            using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read);
            if (archive.Entries.Count == 0)
            {
                throw new InvalidDataException(UiText.Get("EmptyArchive", mod.Archive));
            }
            foreach (var entry in archive.Entries)
            {
                if (!IsPackageFile(entry.FullName) || files.ContainsKey(entry.FullName))
                {
                    throw new InvalidDataException(UiText.Get("PackagePath", entry.FullName));
                }
                var path = Path.Combine(destination, entry.FullName);
                entry.ExtractToFile(path);
                files.Add(entry.FullName, HashFile(path));
            }
        }

        private static bool IsPackageFile(string name)
        {
            if (!Catalog.IsSimpleName(name) || !PackageExtensions.Contains(Path.GetExtension(name)))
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

        private static void EnsureGameClosed()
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
