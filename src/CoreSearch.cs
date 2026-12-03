using System;
using System.Collections.Generic;
using System.Linq;

namespace BR_Libretro;

internal static class CoreSearch
{
    private static readonly StringComparer IgnoreCase = StringComparer.OrdinalIgnoreCase;

    private static readonly Dictionary<string, RomPlatform[]> PlatformsByCore = RomPlatformCatalog.All
        .SelectMany(platform => platform.PreferredCores.Select(core => (core, platform)))
        .GroupBy(pair => pair.core, IgnoreCase)
        .ToDictionary(group => group.Key, group => group.Select(pair => pair.platform).ToArray(), IgnoreCase);

    internal static IReadOnlyList<RomPlatform> LinkedPlatforms(string coreId) =>
        PlatformsByCore.TryGetValue(coreId, out RomPlatform[] platforms) ? platforms : Array.Empty<RomPlatform>();

    internal static string LinkedConsoleNames(string coreId) =>
        string.Join(" / ", LinkedPlatforms(coreId).Select(platform => platform.DisplayName).Distinct(IgnoreCase));

    internal static Func<string, string, string, IEnumerable<string>, bool> ForQuery(string query)
    {
        string filter = (query ?? string.Empty).Trim();
        if (filter.Length == 0) return (_, _, _, _) => true;

        if (!filter.StartsWith(".", StringComparison.Ordinal))
        {
            string alias = Key(filter);
            switch (alias)
            {
                case "ps1":
                case "psone":
                case "playstation1":
                case "sonyplaystation":
                case "sonyplaystation1":
                    alias = "psx";
                    break;
                case "n64": alias = Key("Nintendo 64"); break;
                case "gcn": alias = "gamecube"; break;
            }
            RomPlatform[] consoles = RomPlatformCatalog.All.Where(platform =>
                alias.Length > 0 && (alias == Key(platform.Id) || alias == Key(platform.DisplayName) ||
                    alias == Key(platform.FolderName))).ToArray();
            if (consoles.Length > 0)
            {
                var mapped = new HashSet<string>(consoles.SelectMany(platform => platform.PreferredCores), IgnoreCase);
                return (id, _, _, _) => mapped.Contains(id);
            }
        }

        string[] terms = filter.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        return (id, name, systems, extensions) =>
        {
            IReadOnlyList<RomPlatform> linked = LinkedPlatforms(id);
            return terms.All(term =>
            {
                bool extensionOnly = term.StartsWith(".", StringComparison.Ordinal);
                string ext = extensionOnly ? term.Substring(1) : term;
                bool matchesExtension = ext.Length > 0 && (extensions.Any(value => IgnoreCase.Equals(value, ext)) ||
                    ConfiguredCoreFormats.Supports(id, ext));
                return matchesExtension || (!extensionOnly && (Contains(id, term) || Contains(name, term) ||
                    Contains(systems, term) || linked.Any(platform => Contains(platform.DisplayName, term) ||
                        Contains(platform.FolderName, term) || Contains(platform.Id, term))));
            });
        };
    }

    private static bool Contains(string value, string term) =>
        value?.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
    private static string Key(string value) => new string((value ?? string.Empty)
        .Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
}
