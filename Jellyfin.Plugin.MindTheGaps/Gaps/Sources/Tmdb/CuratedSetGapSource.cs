using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.MindTheGaps.Configuration;
using Jellyfin.Plugin.MindTheGaps.Model;
using Jellyfin.Plugin.MindTheGaps.Services;
using Jellyfin.Plugin.MindTheGaps.Services.Tmdb;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Logging;
using TMDbLib.Objects.Search;

namespace Jellyfin.Plugin.MindTheGaps.Gaps.Sources.Tmdb;

/// <summary>
/// Widens SetCompletion beyond formal TMDB BoxSets to curated sets: the movies of a studio (TMDB
/// company) or tagged with a keyword. Tracks the studios/keywords the user configures (by TMDB id) and
/// surfaces the ones the library does not own, grouped by the set's name. Opt-in (off by default).
/// </summary>
internal sealed class CuratedSetGapSource : IGapSource, IDiscoverSource, IExploreSource, IConfiguredScopeSource
{
    // 20 results per discover page; cap pages so a broad studio does not flood the list. TMDB lists are
    // read in full. Emitted gaps per set are capped by PluginConfiguration.MaxGapsPerCuratedSet.
    private const int MaxPagesPerSet = 10;

    // Auto-seed bounds: a studio must credit at least this many owned items to be worth tracking, and at
    // most this many auto-seeded studios are taken (most-owned first).
    private const int MinOwnedForStudio = 3;
    private const int MaxAutoStudios = 20;

    private readonly TmdbClient _tmdb;
    private readonly ILibraryManager _libraryManager;
    private readonly ILogger<CuratedSetGapSource> _logger;
    private readonly IReadOnlyCollection<ExploreDescriptor> _exploreDescriptors;

    /// <summary>
    /// Initializes a new instance of the <see cref="CuratedSetGapSource"/> class.
    /// </summary>
    /// <param name="tmdb">The TMDB client.</param>
    /// <param name="libraryManager">The library manager (for auto-seeding studios from owned items).</param>
    /// <param name="logger">The logger.</param>
    public CuratedSetGapSource(TmdbClient tmdb, ILibraryManager libraryManager, ILogger<CuratedSetGapSource> logger)
    {
        _tmdb = tmdb;
        _libraryManager = libraryManager;
        _logger = logger;
        _exploreDescriptors = new[]
        {
            new ExploreDescriptor
            {
                Kind = "studio",
                Label = SourceItemTypes.Studio,
                Source = this,
                Run = (context, ids, ct) => FindGapsForSetsAsync(context, "studio", ids.Select(ConfigIds.ParseInt).ToList(), ct),
                Search = (query, ct) => _tmdb.SearchCompaniesAsync(query, ct),
                Resolve = (id, ct) => _tmdb.GetCompanyNameAsync(ConfigIds.ParseInt(id), ct)
            },
            new ExploreDescriptor
            {
                Kind = "keyword",
                Label = SourceItemTypes.Keyword,
                Source = this,
                Run = (context, ids, ct) => FindGapsForSetsAsync(context, "keyword", ids.Select(ConfigIds.ParseInt).ToList(), ct),
                Search = (query, ct) => _tmdb.SearchKeywordsAsync(query, ct),
                Resolve = (id, ct) => _tmdb.GetKeywordNameAsync(ConfigIds.ParseInt(id), ct)
            },
            new ExploreDescriptor
            {
                // TMDB has no list-name search, so a list is entered by raw id or a pasted list URL
                // (TmdbListInput), confirmed by pasting it into the chip and letting Resolve name it.
                Kind = "tmdblist",
                Label = "TMDB list",
                Source = this,
                Run = (context, ids, ct) => FindGapsForSetsAsync(context, "tmdblist", ids.Select(ConfigIds.ParseInt).ToList(), ct),
                Resolve = (id, ct) => _tmdb.GetListNameAsync(ConfigIds.ParseInt(id), ct)
            }
        };
    }

    /// <inheritdoc />
    public string Name => "Curated sets";

    /// <inheritdoc />
    public string DiscoverKind => SourceItemTypes.TmdbList;

    /// <inheritdoc />
    public IReadOnlyCollection<BaseItemKind> OwnedKinds { get; } = new[] { BaseItemKind.Movie };

    /// <inheritdoc />
    public IReadOnlyCollection<ExploreDescriptor> ExploreDescriptors => _exploreDescriptors;

    /// <inheritdoc />
    public string GapIdPrefix => GapSourceKeys.Curated.GapPrefix;

    /// <inheritdoc />
    public bool IsEnabled(PluginConfiguration config)
        => (config.ScanCuratedSets
                && (ConfigIds.ParseInts(config.CuratedCompanyIds).Count > 0
                    || ConfigIds.ParseInts(config.CuratedKeywordIds).Count > 0
                    || config.AutoSeedStudios))
            || (config.ScanTmdbLists && TmdbListInput.ParseIds(config.CuratedTmdbListIds).Count > 0);

    /// <inheritdoc />
    public bool StillInScope(GapItem item, PluginConfiguration config)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(config);

        // A TMDB-list gap's SourceItemId is always "tmdblist-{listId}": that key is declared OwnerOnly and
        // only ever built via Owner(listId) (never the bare, suffix-less Owner()), so a single StartsWith
        // is the whole test, no exact-match case to also cover.
        var listStemPrefix = GapSourceKeys.TmdbList.OwnerStem + "-";
        if (item.SourceItemId?.StartsWith(listStemPrefix, StringComparison.Ordinal) == true)
        {
            return config.ScanTmdbLists
                && int.TryParse(item.SourceItemId[listStemPrefix.Length..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var listId)
                && TmdbListInput.ParseIds(config.CuratedTmdbListIds).Contains(listId);
        }

        // A keyword/company gap carries no synthetic owner id (grouped by set name/type instead, see
        // CuratedSetGapMapper); the set's kind and TMDB id live in the gap id itself: "curated:{kind}:{id}:{movieId}".
        var rest = item.Id.Length > GapIdPrefix.Length ? item.Id[GapIdPrefix.Length..] : string.Empty;
        var firstColon = rest.IndexOf(':', StringComparison.Ordinal);
        var secondColon = firstColon < 0 ? -1 : rest.IndexOf(':', firstColon + 1);
        if (firstColon < 0 || secondColon < 0)
        {
            return true;
        }

        var kind = rest[..firstColon];
        if (!int.TryParse(rest[(firstColon + 1)..secondColon], NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
        {
            return true;
        }

        if (!config.ScanCuratedSets)
        {
            return false;
        }

        return kind switch
        {
            "keyword" => ConfigIds.ParseInts(config.CuratedKeywordIds).Contains(id),

            // Auto-seeded studios are picked live each scan (most-owned-first, resolved by a TMDB search),
            // so which company ids currently qualify cannot be determined without that same network call -
            // exactly what a pure, config-only prune must not do. While auto-seed is on, a company id is
            // left alone rather than risk deleting a legitimately still-active auto-seeded studio's gaps;
            // only an explicitly configured company id can be confidently pruned once removed.
            "company" => config.AutoSeedStudios || ConfigIds.ParseInts(config.CuratedCompanyIds).Contains(id),
            _ => true
        };
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<GapItem> FindGapsAsync(
        GapScanContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // Studio/keyword set-completion and TMDB-list discovery have separate toggles, so one can run
        // without the other; an off portion contributes no ids and skips its lookups.
        var scanSets = context.Config.ScanCuratedSets;
        var scanLists = context.Config.ScanTmdbLists;
        var companySets = scanSets
            ? await BuildCompanySetsAsync(context.Config, cancellationToken).ConfigureAwait(false)
            : new List<(int Id, string Label)>();
        var keywordIds = ConfigIds.ParseInts(scanSets ? context.Config.CuratedKeywordIds : string.Empty);
        var listIds = TmdbListInput.ParseIds(scanLists ? context.Config.CuratedTmdbListIds : string.Empty);
        var total = Math.Max(1, companySets.Count + keywordIds.Count + listIds.Count);
        var done = 0;
        _logger.LogInformation("Curated sets: scanning {Companies} studios, {Keywords} keywords, and {Lists} TMDB lists", companySets.Count, keywordIds.Count, listIds.Count);

        // Each studio, keyword and list is read on its own: one TMDB answers "unauthorized" for (a private
        // list, say) is logged and skipped, and its gaps from an earlier scan are carried forward, rather
        // than ending the source and leaving everything after it unread.
        var attempted = 0;
        var failed = 0;
        Exception? lastFailure = null;
        IAsyncEnumerable<GapItem> Guard(IAsyncEnumerable<GapItem> stream, string what)
        {
            attempted++;
            return IsolatedStream.RunAsync(
                stream,
                ex =>
                {
                    failed++;
                    lastFailure = ex;
                    _logger.LogWarning(ex, "Curated sets: {What} could not be read; the rest are still scanned", what);
                },
                cancellationToken);
        }

        foreach (var (companyId, label) in companySets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var stream = Guard(EmitCompanyAsync(context, companyId, label, cancellationToken), string.Create(CultureInfo.InvariantCulture, $"studio '{label}' ({companyId})"));
            await foreach (var gap in stream.ConfigureAwait(false))
            {
                yield return gap;
            }

            context.ReportProgress((double)++done / total);
        }

        foreach (var keywordId in keywordIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var stream = Guard(EmitKeywordAsync(context, keywordId, cancellationToken), string.Create(CultureInfo.InvariantCulture, $"keyword {keywordId}"));
            await foreach (var gap in stream.ConfigureAwait(false))
            {
                yield return gap;
            }

            context.ReportProgress((double)++done / total);
        }

        foreach (var listId in listIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var stream = Guard(EmitListAsync(context, listId, cancellationToken), string.Create(CultureInfo.InvariantCulture, $"TMDB list {listId}"));
            await foreach (var gap in stream.ConfigureAwait(false))
            {
                yield return gap;
            }

            context.ReportProgress((double)++done / total);
        }

        // Every set failing is an outage or bad credentials, not one bad id, so the source still reads as
        // failed and the report says it could not be read rather than that it found nothing.
        if (attempted > 0 && failed == attempted && lastFailure is not null)
        {
            ExceptionDispatchInfo.Capture(lastFailure).Throw();
        }
    }

    /// <summary>
    /// Streams the gaps for an explicit set of ids of one curated kind ("studio", "keyword", or
    /// "tmdblist"), diffed against the context's ownership index. The scan path runs the configured ids of
    /// every kind; an ad-hoc "explore a source" run calls this with one kind and the ids the user picked,
    /// so a single studio, keyword, or TMDB list can be surfaced without a full rescan. Auto-seeded studios
    /// are a scan-only concern and are not consulted here.
    /// </summary>
    /// <param name="context">The scan context.</param>
    /// <param name="kind">The curated kind: "studio", "keyword", or "tmdblist".</param>
    /// <param name="ids">The TMDB ids to fetch and diff for that kind.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>An async stream of gaps.</returns>
    public async IAsyncEnumerable<GapItem> FindGapsForSetsAsync(
        GapScanContext context,
        string kind,
        IReadOnlyList<int> ids,
        [EnumeratorCancellation] CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(ids);

        var total = Math.Max(1, ids.Count);
        var done = 0;

        foreach (var id in ids)
        {
            ct.ThrowIfCancellationRequested();

            IAsyncEnumerable<GapItem> stream;
            if (string.Equals(kind, "keyword", StringComparison.OrdinalIgnoreCase))
            {
                var label = await SafeKeywordName(id, ct).ConfigureAwait(false)
                    ?? string.Create(CultureInfo.InvariantCulture, $"Keyword {id}");
                stream = EmitKeywordAsync(context, id, label, ct);
            }
            else if (string.Equals(kind, "tmdblist", StringComparison.OrdinalIgnoreCase))
            {
                stream = EmitListAsync(context, id, ct);
            }
            else
            {
                var label = await SafeCompanyName(id, ct).ConfigureAwait(false)
                    ?? string.Create(CultureInfo.InvariantCulture, $"Studio {id}");
                stream = EmitCompanyAsync(context, id, label, ct);
            }

            await foreach (var gap in stream.ConfigureAwait(false))
            {
                yield return gap;
            }

            context.ReportProgress((double)++done / total);
        }
    }

    private async IAsyncEnumerable<GapItem> EmitCompanyAsync(
        GapScanContext context,
        int companyId,
        string label,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var language = context.Config.MetadataLanguage;
        var results = await CollectAsync(
            (page, ct) => _tmdb.DiscoverMoviesByCompanyAsync(companyId, page, language, ct),
            cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Curated sets: studio '{Label}' ({Id}) has {Count} movies on TMDB", label, companyId, results.Count);

        foreach (var gap in CuratedSetGapMapper.BuildMovies(
            results,
            CuratedSetKeys.Company(companyId),
            label,
            SourceItemTypes.Studio,
            context.Ownership,
            _tmdb.GetPosterUrl,
            GapCap(context.Config)))
        {
            yield return gap;
        }
    }

    private IAsyncEnumerable<GapItem> EmitKeywordAsync(
        GapScanContext context,
        int keywordId,
        CancellationToken cancellationToken)
        => EmitKeywordAsync(context, keywordId, label: null, cancellationToken);

    private async IAsyncEnumerable<GapItem> EmitKeywordAsync(
        GapScanContext context,
        int keywordId,
        string? label,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var language = context.Config.MetadataLanguage;
        label ??= await SafeKeywordName(keywordId, cancellationToken).ConfigureAwait(false)
            ?? string.Create(CultureInfo.InvariantCulture, $"Keyword {keywordId}");
        var results = await CollectAsync(
            (page, ct) => _tmdb.DiscoverMoviesByKeywordAsync(keywordId, page, language, ct),
            cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Curated sets: keyword '{Label}' ({Id}) has {Count} movies on TMDB", label, keywordId, results.Count);

        foreach (var gap in CuratedSetGapMapper.BuildMovies(
            results,
            CuratedSetKeys.Keyword(keywordId),
            label,
            SourceItemTypes.Keyword,
            context.Ownership,
            _tmdb.GetPosterUrl,
            GapCap(context.Config)))
        {
            yield return gap;
        }
    }

    private async IAsyncEnumerable<GapItem> EmitListAsync(
        GapScanContext context,
        int listId,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var language = context.Config.MetadataLanguage;
        var list = await _tmdb.GetListMoviesAsync(listId, language, cancellationToken).ConfigureAwait(false);
        var label = string.IsNullOrEmpty(list.Name)
            ? string.Create(CultureInfo.InvariantCulture, $"List {listId}")
            : list.Name;
        _logger.LogInformation("Curated sets: TMDB list '{Label}' ({Id}) has {Count} movies", label, listId, list.Movies.Count);

        foreach (var gap in CuratedSetGapMapper.BuildMovies(
            list.Movies,
            CuratedSetKeys.List(listId),
            label,
            SourceItemTypes.TmdbList,
            context.Ownership,
            _tmdb.GetPosterUrl,
            GapCap(context.Config),
            GapPattern.Recommendation,
            GapSourceKeys.TmdbList.Owner(listId)))
        {
            yield return gap;
        }
    }

    // 0 or less means no limit.
    internal static int GapCap(PluginConfiguration config)
        => config.MaxGapsPerCuratedSet <= 0 ? int.MaxValue : config.MaxGapsPerCuratedSet;

    // Page through a discover query up to the page cap, accumulating the results.
    private static async Task<List<SearchMovie>> CollectAsync(
        Func<int, CancellationToken, Task<(IReadOnlyList<SearchMovie> Results, int TotalPages)>> fetch,
        CancellationToken cancellationToken)
    {
        var all = new List<SearchMovie>();
        var page = 1;
        var totalPages = 1;
        while (page <= totalPages && page <= MaxPagesPerSet)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (results, pages) = await fetch(page, cancellationToken).ConfigureAwait(false);
            if (results.Count == 0)
            {
                break;
            }

            all.AddRange(results);
            totalPages = pages;
            page++;
        }

        return all;
    }

    // Build the studios to scan from: the configured ids and, when auto-seed is on, the most-owned studios.
    // De-duped by company id, first label wins.
    private async Task<List<(int Id, string Label)>> BuildCompanySetsAsync(PluginConfiguration config, CancellationToken cancellationToken)
    {
        var sets = new List<(int Id, string Label)>();
        var seen = new HashSet<int>();

        foreach (var id in ConfigIds.ParseInts(config.CuratedCompanyIds))
        {
            if (!seen.Add(id))
            {
                continue;
            }

            var name = await SafeCompanyName(id, cancellationToken).ConfigureAwait(false)
                ?? string.Create(CultureInfo.InvariantCulture, $"Studio {id}");
            sets.Add((id, name));
        }

        if (config.AutoSeedStudios)
        {
            foreach (var studio in TopOwnedStudios())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var resolved = await SafeSearchCompany(studio, cancellationToken).ConfigureAwait(false);
                if (resolved is { } match && seen.Add(match.Id))
                {
                    sets.Add((match.Id, match.Name));
                }
            }
        }

        return sets;
    }

    // The studios crediting the most owned movies/series (above a floor), most-owned first.
    private IReadOnlyList<string> TopOwnedStudios()
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var owned = _libraryManager.GetItemList(new InternalItemsQuery
        {
            DtoOptions = LibraryQueryOptions.Minimal(),
            IncludeItemTypes = new[] { BaseItemKind.Movie, BaseItemKind.Series },
            Recursive = true
        });

        foreach (var item in owned)
        {
            foreach (var studio in item.Studios)
            {
                if (!string.IsNullOrWhiteSpace(studio))
                {
                    counts.TryGetValue(studio, out var current);
                    counts[studio] = current + 1;
                }
            }
        }

        return counts
            .Where(kv => kv.Value >= MinOwnedForStudio)
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .Take(MaxAutoStudios)
            .Select(kv => kv.Key)
            .ToList();
    }

    private async Task<(int Id, string Name)?> SafeSearchCompany(string name, CancellationToken cancellationToken)
    {
        try
        {
            return await _tmdb.SearchCompanyAsync(name, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Curated sets: studio search failed for '{Name}'", name);
            return null;
        }
    }

    private async Task<string?> SafeCompanyName(int companyId, CancellationToken cancellationToken)
    {
        try
        {
            return await _tmdb.GetCompanyNameAsync(companyId, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Curated sets: failed to fetch company name for {Id}", companyId);
            return null;
        }
    }

    private async Task<string?> SafeKeywordName(int keywordId, CancellationToken cancellationToken)
    {
        try
        {
            return await _tmdb.GetKeywordNameAsync(keywordId, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Curated sets: failed to fetch keyword name for {Id}", keywordId);
            return null;
        }
    }
}
