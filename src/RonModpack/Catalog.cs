using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Security.Cryptography;

namespace RonModpack
{
    public sealed class Catalog
    {
        public string Revision { get; set; } = "";
        public List<string> Recommended { get; set; } = new List<string>();
        public List<Mod> Mods { get; set; } = new List<Mod>();

        public static Catalog Load(string path) => Parse(File.ReadAllText(path), allowUnpinned: false);

        internal static Catalog LoadRecommended(Stream recipe)
        {
            using var reader = new StreamReader(recipe);
            return Parse(reader.ReadToEnd(), allowUnpinned: true);
        }

        private static Catalog Parse(string json, bool allowUnpinned)
        {
            var catalog = JsonSerializer.Deserialize<Catalog>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (catalog == null || string.IsNullOrWhiteSpace(catalog.Revision) ||
                catalog.Mods == null || catalog.Recommended == null ||
                catalog.Mods.Any(mod => mod == null || string.IsNullOrWhiteSpace(mod.Id) ||
                    string.IsNullOrWhiteSpace(mod.Name) || string.IsNullOrWhiteSpace(mod.Description) ||
                    string.IsNullOrWhiteSpace(mod.Coop) || string.IsNullOrWhiteSpace(mod.Version) ||
                    mod.InstallPackages.Count == 0 || mod.InstallPackages.Any(package => package == null ||
                        !IsSimpleName(package.Archive) || !package.Archive.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ||
                        (!IsHash(package.Sha256) && !(allowUnpinned && string.IsNullOrEmpty(package.Sha256))) ||
                        package.Target is not ("paks" or "voice"))))
            {
                throw new InvalidDataException(UiText.Get("CatalogInvalid"));
            }

            var ids = new HashSet<string>(catalog.Mods.Select(mod => mod.Id), StringComparer.OrdinalIgnoreCase);
            if (ids.Count != catalog.Mods.Count || !catalog.Recommended.All(ids.Contains))
            {
                throw new InvalidDataException(UiText.Get("CatalogIds"));
            }

            foreach (var mod in catalog.Mods)
            {
                if (!ValidReferences(mod.Requires, mod.Id, ids) || !ValidReferences(mod.Conflicts, mod.Id, ids))
                {
                    throw new InvalidDataException(UiText.Get("CatalogReferences", mod.DisplayName));
                }
            }

            var recommended = catalog.Plan(catalog.Recommended);
            if (recommended.Conflicts.Count > 0)
            {
                throw new InvalidDataException(UiText.Get("CatalogConflict", recommended.Conflicts[0]));
            }

            return catalog;
        }

        public SelectionPlan Plan(IEnumerable<string> requestedIds)
        {
            var requested = new HashSet<string>(requestedIds, StringComparer.OrdinalIgnoreCase);
            var byId = Mods.ToDictionary(mod => mod.Id, StringComparer.OrdinalIgnoreCase);
            var included = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var pending = new Queue<string>(requested);
            while (pending.Count > 0)
            {
                var id = pending.Dequeue();
                if (!included.Add(id))
                {
                    continue;
                }
                if (!byId.TryGetValue(id, out var mod))
                {
                    throw new InvalidDataException(UiText.Get("MissingMod", id));
                }
                foreach (var required in mod.Requires)
                {
                    pending.Enqueue(required);
                }
            }

            var mods = Mods.Where(mod => included.Contains(mod.Id)).ToArray();
            var dependencies = mods.Where(mod => !requested.Contains(mod.Id)).ToArray();
            var conflicts = new List<string>();
            var seen = new HashSet<(Mod, Mod)>();
            foreach (var mod in mods)
            {
                foreach (var incompatibleId in mod.Conflicts.Where(included.Contains))
                {
                    var incompatible = byId[incompatibleId];
                    if (seen.Add((mod, incompatible)))
                    {
                        seen.Add((incompatible, mod));
                        conflicts.Add(UiText.Get("ModConflict", mod.DisplayName, incompatible.DisplayName));
                    }
                }
            }
            return new SelectionPlan(mods, dependencies, conflicts);
        }

        private static bool ValidReferences(List<string>? references, string modId, HashSet<string> ids) =>
            references != null && references.All(id => !string.IsNullOrWhiteSpace(id) && ids.Contains(id) &&
                !StringComparer.OrdinalIgnoreCase.Equals(id, modId)) &&
            references.Distinct(StringComparer.OrdinalIgnoreCase).Count() == references.Count;

        internal static bool IsHash(string? value) =>
            value != null && value.Length == 64 && value.All(Uri.IsHexDigit);

        internal static bool IsSimpleName(string? value) =>
            !string.IsNullOrWhiteSpace(value) && value != "." && value != ".." &&
            value == Path.GetFileName(value) && value.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
            !value.EndsWith(".") && !value.EndsWith(" ");
    }

    public sealed class Mod
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Version { get; set; } = "";
        public string Description { get; set; } = "";
        public string Coop { get; set; } = "";
        public string? Category { get; set; }
        public string? Group { get; set; }
        public string? NameUk { get; set; }
        public string? DescriptionUk { get; set; }
        public string? CoopUk { get; set; }
        public string Archive { get; set; } = "";
        public string Sha256 { get; set; } = "";
        public List<ModPackage>? Packages { get; set; }
        public string? SourceUrl { get; set; }
        public List<string> Requires { get; set; } = new List<string>();
        public List<string> Conflicts { get; set; } = new List<string>();
        internal string DisplayName => UiText.CatalogText(Name, NameUk);
        internal string DisplayDescription => UiText.CatalogText(Description, DescriptionUk);
        internal string DisplayCoop => UiText.CatalogText(Coop, CoopUk);
        internal string CategoryKey => Category?.Trim().ToLowerInvariant() switch
        {
            "weapons" => "Weapons",
            "maps" => "Maps",
            _ => "OtherMods"
        };
        internal IReadOnlyList<ModPackage> InstallPackages => Packages ??
            (IReadOnlyList<ModPackage>)new[] { new ModPackage { Archive = Archive, Sha256 = Sha256 } };

        internal Mod WithArchiveNames(IReadOnlyDictionary<string, string> archiveNames)
        {
            var copy = (Mod)MemberwiseClone();
            copy.Packages = InstallPackages.Select(package => new ModPackage
            {
                Archive = archiveNames[package.Archive],
                Sha256 = package.Sha256,
                Target = package.Target,
                Label = package.Label
            }).ToList();
            return copy;
        }

        internal Mod UseLocalHashes(string directory)
        {
            var copy = (Mod)MemberwiseClone();
            copy.Packages = InstallPackages.Select(package =>
            {
                if (Catalog.IsHash(package.Sha256))
                {
                    return package;
                }
                using var file = File.OpenRead(Path.Combine(directory, package.Archive));
                return new ModPackage
                {
                    Archive = package.Archive,
                    Sha256 = Convert.ToHexString(SHA256.HashData(file)),
                    Target = package.Target,
                    Label = package.Label
                };
            }).ToList();
            return copy;
        }
    }

    public sealed class ModPackage
    {
        public string Archive { get; set; } = "";
        public string Sha256 { get; set; } = "";
        public string Target { get; set; } = "paks";
        public string? Label { get; set; }
    }

    public sealed class SelectionPlan
    {
        internal SelectionPlan(IReadOnlyList<Mod> mods, IReadOnlyList<Mod> dependencies, IReadOnlyList<string> conflicts)
        {
            Mods = mods;
            Dependencies = dependencies;
            Conflicts = conflicts;
        }

        public IReadOnlyList<Mod> Mods { get; }
        public IReadOnlyList<Mod> Dependencies { get; }
        public IReadOnlyList<string> Conflicts { get; }
    }
}
