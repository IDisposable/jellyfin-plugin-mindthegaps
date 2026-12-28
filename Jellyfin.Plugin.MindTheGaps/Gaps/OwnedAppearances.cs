using System;
using System.Collections.Generic;
using System.Threading;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.MindTheGaps.Services;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.MindTheGaps.Gaps;

/// <summary>
/// Counts how many owned movies and series credit each person. The people sources use it as the tiebreak in
/// their rotation, so a per-run cap favors the creators the library has the most work from.
/// </summary>
internal static class OwnedAppearances
{
    /// <summary>
    /// Counts the owned movies and series each person is credited on, by name.
    /// </summary>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The person-name to credit-count map.</returns>
    public static IReadOnlyDictionary<string, int> Count(ILibraryManager libraryManager, CancellationToken cancellationToken)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var owned = libraryManager.GetItemList(new InternalItemsQuery
        {
            DtoOptions = LibraryQueryOptions.Minimal(),
            IncludeItemTypes = new[] { BaseItemKind.Movie, BaseItemKind.Series },
            Recursive = true
        });

        foreach (var item in owned)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var credit in libraryManager.GetPeople(item))
            {
                if (string.IsNullOrEmpty(credit.Name))
                {
                    continue;
                }

                counts.TryGetValue(credit.Name, out var current);
                counts[credit.Name] = current + 1;
            }
        }

        return counts;
    }
}
