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
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MindTheGaps.Gaps.Sources.Music;

/// <summary>
/// The scan loop shared by the music artist sources (MusicBrainz and Discogs). It walks owned
/// <see cref="BaseItemKind.MusicArtist"/> items stalest first, paces and caps the per-run work the way the people
/// source does (stopping once the provider's circuit opens or the artist cap is reached), and asks the subclass to
/// resolve, fetch, and map each artist's discography. The provider-specific parts (which service, and how to
/// process one artist) are abstract, so the providers share this loop rather than each re-implementing it.
/// </summary>
internal abstract class MusicArtistGapSourceBase : IGapSource, ISetContentSource
{
    private readonly ScanCursorStore _cursors;

    /// <summary>
    /// Initializes a new instance of the <see cref="MusicArtistGapSourceBase"/> class.
    /// </summary>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="cursors">Tracks which artists were scanned, for the rotation.</param>
    /// <param name="logger">The logger.</param>
    protected MusicArtistGapSourceBase(ILibraryManager libraryManager, ScanCursorStore cursors, ILogger logger)
    {
        _cursors = cursors;
        LibraryManager = libraryManager;
        Logger = logger;
    }

    /// <inheritdoc />
    public abstract string Name { get; }

    /// <inheritdoc />
    public IReadOnlyCollection<BaseItemKind> OwnedKinds { get; } = new[] { BaseItemKind.MusicAlbum };

    /// <inheritdoc />
    public abstract string GapIdPrefix { get; }

    /// <summary>
    /// Gets the library manager, so a subclass can classify an artist against the owned library.
    /// </summary>
    protected ILibraryManager LibraryManager { get; }

    /// <summary>
    /// Gets the logger, for a subclass to report a provider failure for one artist.
    /// </summary>
    protected ILogger Logger { get; }

    /// <summary>
    /// Gets the HTTP service this source calls, so the loop can stop once that service's circuit opens (it
    /// has been given up on for the run).
    /// </summary>
    protected abstract string ServiceName { get; }

    /// <inheritdoc />
    public abstract bool IsEnabled(PluginConfiguration config);

    /// <inheritdoc />
    public async IAsyncEnumerable<GapItem> FindGapsAsync(
        GapScanContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var artists = LibraryManager.GetItemList(new InternalItemsQuery
        {
            DtoOptions = LibraryQueryOptions.WithProviderIds(),
            IncludeItemTypes = new[] { BaseItemKind.MusicArtist },
            Recursive = true
        });

        _cursors.RetainOnly(Name, artists.Select(KeyOf).ToHashSet(StringComparer.Ordinal));
        var ordered = artists
            .OrderByStalest(_cursors.GetLastScanned(Name), KeyOf)
            .ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Each artist costs at least one paced request. The cap, and so the rotation, counts artists an API
        // call is spent on. One skipped early stays unmarked, so it goes first once this source can use it.
        var maxArtists = GapScanLimits.OrNoLimit(context.Config.MaxMusicArtistsPerRun);
        var scannedKeys = new List<string>();
        var index = 0;
        foreach (var artist in ordered)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.ReportProgress((double)index++ / Math.Max(1, artists.Count));

            // The service has been given up on for this run (its circuit is open); each remaining artist would
            // only fast-fail, so stop here rather than churn through them. Next run starts fresh.
            if (ServiceCircuit.IsOpen(ServiceName))
            {
                Logger.LogWarning("{Source}: {Service} is unavailable this run; skipping the remaining artists", Name, ServiceName);
                break;
            }

            if (scannedKeys.Count >= maxArtists)
            {
                Logger.LogInformation("{Source}: reached artist cap ({Cap}); the next runs scan the rest", Name, maxArtists);
                break;
            }

            var (gaps, callSpent) = await ProcessArtistAsync(artist, context, cancellationToken).ConfigureAwait(false);
            if (callSpent)
            {
                scannedKeys.Add(KeyOf(artist));
            }

            if (gaps is null)
            {
                // Nothing determined for this artist (not this source's to handle, no usable id, or the
                // provider failed). Move on to the next artist.
                continue;
            }

            foreach (var gap in gaps)
            {
                yield return gap;
            }
        }

        _cursors.MarkScanned(Name, scannedKeys);
    }

    /// <inheritdoc />
    public bool Claims(BaseItem owner)
        => owner is not null && owner.GetBaseItemKind() == BaseItemKind.MusicArtist;

    /// <inheritdoc />
    public async Task<IReadOnlyList<GapItem>?> CheckOneAsync(BaseItem owner, GapScanContext context, CancellationToken cancellationToken)
    {
        // The per-artist step the scan loop already calls; a re-check is that same step on its own, so the
        // per-run artist cap and the circuit check (both properties of a whole run) do not apply.
        var (gaps, _) = await ProcessArtistAsync(owner, context, cancellationToken).ConfigureAwait(false);
        return gaps;
    }

    /// <summary>
    /// Processes one owned artist: resolve it against the provider, fetch its discography, and map the
    /// unowned releases to gaps. Returns the gaps and whether an API call was spent (so the per-run cap
    /// bounds calls, not artists skipped before any call). An artist this source does not handle, or that
    /// has no usable id, returns no gaps and <see langword="false"/>.
    /// </summary>
    /// <param name="artist">The owned library artist.</param>
    /// <param name="context">The scan context.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    /// The gaps for this artist, empty when the provider answered and the artist is missing nothing, or
    /// <see langword="null"/> when nothing was determined (the provider failed, or the artist carries no id
    /// this source can resolve). A re-check replaces an artist's gaps, so the two must not be conflated.
    /// Also returns whether an API call was spent, so the per-run cap bounds calls rather than artists.
    /// </returns>
    protected abstract Task<(IReadOnlyList<GapItem>? Gaps, bool CallSpent)> ProcessArtistAsync(
        BaseItem artist,
        GapScanContext context,
        CancellationToken cancellationToken);

    /// <summary>
    /// Reports whether the library owns at least one album whose album artist is the given artist, which
    /// is what separates an artist you collect from one you only have the odd track by.
    /// </summary>
    /// <param name="artist">The owned library artist.</param>
    /// <returns><see langword="true"/> if an owned album credits the artist as an album artist.</returns>
    protected bool OwnsAlbumByArtist(BaseItem artist)
        => LibraryManager.GetItemList(new InternalItemsQuery
        {
            DtoOptions = LibraryQueryOptions.Minimal(),
            IncludeItemTypes = new[] { BaseItemKind.MusicAlbum },
            AlbumArtistIds = new[] { artist.Id },
            Limit = 1,
            Recursive = true
        }).Count > 0;

    private static string KeyOf(BaseItem artist) => artist.Id.ToString("N", CultureInfo.InvariantCulture);
}
