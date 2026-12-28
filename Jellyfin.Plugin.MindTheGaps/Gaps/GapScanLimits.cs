using System;
using Jellyfin.Plugin.MindTheGaps.Configuration;

namespace Jellyfin.Plugin.MindTheGaps.Gaps;

/// <summary>
/// Turns the configured limits into the caps the sources apply. A limit of 0 or less means no limit, except
/// where the provider or a read loop needs a ceiling.
/// </summary>
internal static class GapScanLimits
{
    /// <summary>
    /// The default for the most credits emitted per person.
    /// </summary>
    public const int MaxCreditsPerPerson = 100;

    /// <summary>
    /// The most entries read from one personal list, whatever is configured.
    /// </summary>
    public const int PersonalListCeiling = 20000;

    /// <summary>
    /// The most works OpenLibrary returns for one subject request. It rejects a larger limit.
    /// </summary>
    public const int BookSubjectCeiling = 1000;

    /// <summary>
    /// The last page TMDB serves for a discover query or a feed.
    /// </summary>
    public const int TmdbPageCeiling = 500;

    private const int TmdbPageSize = 20;

    /// <summary>
    /// Reads a configured limit, where 0 or less means no limit.
    /// </summary>
    /// <param name="configured">The configured value.</param>
    /// <returns>The cap to apply.</returns>
    public static int OrNoLimit(int configured)
        => configured > 0 ? configured : int.MaxValue;

    /// <summary>
    /// Gets how many TMDB pages to read for one studio, keyword or feed.
    /// </summary>
    /// <param name="config">The configuration.</param>
    /// <returns>The page cap.</returns>
    public static int TmdbPages(PluginConfiguration config)
        => Math.Min(TmdbPageCeiling, ((OrNoLimit(config.MaxTmdbResultsPerSet) - 1) / TmdbPageSize) + 1);

    /// <summary>
    /// Gets how many entries to take from one watchlist, wantlist, shelf, favorites list or IMDb list.
    /// </summary>
    /// <param name="config">The configuration.</param>
    /// <returns>The entry cap.</returns>
    public static int PersonalList(PluginConfiguration config)
        => Math.Min(PersonalListCeiling, OrNoLimit(config.MaxTitlesPerPersonalList));

    /// <summary>
    /// Gets how many works to read for one OpenLibrary subject.
    /// </summary>
    /// <param name="config">The configuration.</param>
    /// <returns>The work cap.</returns>
    public static int BookSubject(PluginConfiguration config)
        => Math.Min(BookSubjectCeiling, OrNoLimit(config.MaxBooksPerSubject));
}
