using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.MindTheGaps.Configuration;
using Jellyfin.Plugin.MindTheGaps.Model;
using Jellyfin.Plugin.MindTheGaps.Services;
using Jellyfin.Plugin.MindTheGaps.Services.Http;
using Jellyfin.Plugin.MindTheGaps.Services.Trakt;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MindTheGaps.Gaps.Sources.Trakt;

/// <summary>
/// Independent filmography cross-check via Trakt. Emits the same gap ids as the TMDB source
/// (<c>filmography:movie:{tmdbId}</c>), so the engine de-dupes; Trakt only contributes movies
/// TMDB missed. Opt-in: requires <see cref="PluginConfiguration.TraktEnabled"/> and a client id.
/// </summary>
internal sealed class TraktFilmographyGapSource : IGapSource
{
    private readonly ILibraryManager _libraryManager;
    private readonly TraktClient _traktClient;
    private readonly ScanCursorStore _cursors;
    private readonly ILogger<TraktFilmographyGapSource> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TraktFilmographyGapSource"/> class.
    /// </summary>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="traktClient">The Trakt client.</param>
    /// <param name="cursors">Tracks which people were cross-checked, for the rotation.</param>
    /// <param name="logger">The logger.</param>
    public TraktFilmographyGapSource(
        ILibraryManager libraryManager,
        TraktClient traktClient,
        ScanCursorStore cursors,
        ILogger<TraktFilmographyGapSource> logger)
    {
        _libraryManager = libraryManager;
        _traktClient = traktClient;
        _cursors = cursors;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "Filmography (Trakt)";

    /// <inheritdoc />
    public IReadOnlyCollection<BaseItemKind> OwnedKinds { get; } = new[] { BaseItemKind.Movie };

    /// <inheritdoc />
    public bool IsEnabled(PluginConfiguration config)
        => config.ScanPeople && config.TraktEnabled && !string.IsNullOrWhiteSpace(config.TraktClientId);

    /// <inheritdoc />
    public async IAsyncEnumerable<GapItem> FindGapsAsync(
        GapScanContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var clientId = context.Config.TraktClientId;

        var people = _libraryManager.GetItemList(new InternalItemsQuery
        {
            DtoOptions = LibraryQueryOptions.WithProviderIds(),
            IncludeItemTypes = new[] { BaseItemKind.Person },
            Recursive = true
        });

        // Only a person with an id Trakt can look up costs a call, so only those take a place in the rotation.
        var pool = people
            .Where(p => p.HasProviderId(ProviderIds.Tmdb) || p.HasProviderId(ProviderIds.Imdb))
            .Select(p => (Person: p, Key: p.Id.ToString("N", CultureInfo.InvariantCulture)))
            .ToList();
        _cursors.RetainOnly(Name, pool.Select(x => x.Key).ToHashSet(StringComparer.Ordinal));

        // Trakt costs about two calls per person and allows 1000 in five minutes.
        var lastScanned = _cursors.GetLastScanned(Name);
        var appearances = OwnedAppearances.Count(_libraryManager, cancellationToken);
        var batch = pool
            .OrderByStalest(lastScanned, x => x.Key)
            .ThenByDescending(x => appearances.TryGetValue(x.Person.Name, out var count) ? count : 0)
            .ThenBy(x => x.Person.Name, StringComparer.OrdinalIgnoreCase)
            .Take(GapScanLimits.OrNoLimit(context.Config.MaxTraktPeoplePerRun))
            .ToList();

        var scannedKeys = new List<string>(batch.Count);
        for (var index = 0; index < batch.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.ReportProgress((double)index / batch.Count);

            if (ServiceCircuit.IsOpen(ServiceNames.Trakt))
            {
                _logger.LogWarning("Trakt filmography: Trakt is unavailable this run; skipping the remaining people");
                break;
            }

            var (person, key) = batch[index];
            scannedKeys.Add(key);

            var traktId = await ResolveTraktIdAsync(clientId, person, cancellationToken).ConfigureAwait(false);
            if (traktId is null)
            {
                continue;
            }

            var credits = await _traktClient.GetPersonMovieCreditsAsync(clientId, traktId, cancellationToken).ConfigureAwait(false);
            if (credits is null)
            {
                continue;
            }

            var gaps = TraktFilmographyMapper.Build(
                credits,
                key,
                person.Name,
                context.Ownership,
                GapScanLimits.OrNoLimit(context.Config.MaxCreditsPerPerson));

            foreach (var gap in gaps)
            {
                yield return gap;
            }
        }

        _cursors.MarkScanned(Name, scannedKeys);
    }

    private async Task<string?> ResolveTraktIdAsync(string clientId, BaseItem person, CancellationToken cancellationToken)
    {
        if (person.TryGetProviderId(ProviderIds.Tmdb, out var tmdb) && !string.IsNullOrEmpty(tmdb))
        {
            var id = await _traktClient.FindPersonTraktIdAsync(clientId, "tmdb", tmdb, cancellationToken).ConfigureAwait(false);
            if (id is not null)
            {
                return id;
            }
        }

        if (person.TryGetProviderId(ProviderIds.Imdb, out var imdb) && !string.IsNullOrEmpty(imdb))
        {
            return await _traktClient.FindPersonTraktIdAsync(clientId, "imdb", imdb, cancellationToken).ConfigureAwait(false);
        }

        return null;
    }
}
