using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace RonModpack
{
    internal sealed class LocalArchiveIndex(string directory, bool allowVersionSuffix)
    {
        private static readonly Regex VersionSuffix = new(@"-v[0-9][A-Za-z0-9.+_-]*\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private readonly HashSet<string> zipNames = Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, "*.zip").Select(Path.GetFileName)
                .OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new(StringComparer.OrdinalIgnoreCase);

        internal static string NamingPattern(string archive) => Path.GetFileNameWithoutExtension(archive) + "-v<VERSION>.zip";

        internal (string? Name, bool Ambiguous) Find(string archive)
        {
            var stem = Path.GetFileNameWithoutExtension(archive);
            if (allowVersionSuffix && !VersionSuffix.IsMatch(stem))
            {
                var matches = zipNames.Where(name =>
                {
                    var nameStem = Path.GetFileNameWithoutExtension(name);
                    if (!nameStem.StartsWith(stem + "-v", StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                    var suffix = VersionSuffix.Match(nameStem[stem.Length..]);
                    return suffix.Success && suffix.Index == 0;
                }).Take(2).ToArray();

                if (matches.Length > 0)
                {
                    return matches.Length == 1 ? (matches[0], false) : (null, true);
                }
            }
            return zipNames.TryGetValue(archive, out var found) ? (found, false) : (null, false);
        }
    }
}
