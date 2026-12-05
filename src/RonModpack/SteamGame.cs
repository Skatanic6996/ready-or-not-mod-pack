using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace RonModpack
{
    internal static class SteamGame
    {
        private const string Manifest = "appmanifest_1144200.acf";

        internal static string? Find()
        {
            var steamRoots = new[]
            {
                ReadSteamPath(RegistryHive.CurrentUser, @"Software\Valve\Steam", "SteamPath"),
                ReadSteamPath(RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam")
            };

            foreach (var root in steamRoots.OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase))
            {
                foreach (var library in Libraries(root))
                {
                    try
                    {
                        var steamApps = Path.Combine(library, "steamapps");
                        var manifest = Path.Combine(steamApps, Manifest);
                        if (!File.Exists(manifest))
                        {
                            continue;
                        }
                        var installDir = Regex.Match(File.ReadAllText(manifest), @"""installdir""\s*""([^""]+)""");
                        if (!installDir.Success || !Catalog.IsSimpleName(installDir.Groups[1].Value))
                        {
                            continue;
                        }
                        var game = Path.Combine(steamApps, "common", installDir.Groups[1].Value);
                        if (IsGameDirectory(game))
                        {
                            return game;
                        }
                    }
                    catch (IOException)
                    {
                        // Try the other Steam libraries if this one disappeared or is unavailable.
                    }
                    catch (UnauthorizedAccessException)
                    {
                        // Try the other Steam libraries.
                    }
                }
            }

            return null;
        }

        private static string? ReadSteamPath(RegistryHive hive, string path, string value)
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
                using var key = root.OpenSubKey(path);
                return key?.GetValue(value) as string;
            }
            catch (Exception error) when (error is SecurityException || error is UnauthorizedAccessException || error is IOException)
            {
                return null;
            }
        }

        internal static bool IsGameDirectory(string root) =>
            !string.IsNullOrWhiteSpace(root) &&
            (File.Exists(Path.Combine(root, "ReadyOrNot.exe")) ||
             File.Exists(Path.Combine(root, "ReadyOrNot", "Binaries", "Win64", "ReadyOrNot-Win64-Shipping.exe"))) &&
            Directory.Exists(Path.Combine(root, "ReadyOrNot", "Content", "Paks"));

        private static IEnumerable<string> Libraries(string root)
        {
            var libraries = new List<string> { root };
            var file = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            try
            {
                if (File.Exists(file))
                {
                    libraries.AddRange(Regex.Matches(File.ReadAllText(file), @"""path""\s*""([^""]+)""")
                        .Cast<Match>().Select(match => match.Groups[1].Value.Replace(@"\\", @"\")));
                }
            }
            catch (IOException)
            {
                // The main Steam library remains available as a candidate.
            }
            catch (UnauthorizedAccessException)
            {
                // The main Steam library remains available as a candidate.
            }
            return libraries.Distinct(StringComparer.OrdinalIgnoreCase);
        }
    }
}
