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
using Jellyfin.Plugin.MindTheGaps.Services.OpenLibrary;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MindTheGaps.Gaps.Sources.Books;

/// <summary>
/// Spike: finds other works in an owned book's author bibliography (OpenLibrary) that are missing from
/// the library. Jellyfin's Book metadata is thin (often no stable provider id, author carried only as a
/// person/tag), so this is a deliberately modest slice: it resolves the author (by the OpenLibrary key on the
/// author's own page, else the owned book's work, else the name), lists that author's works, and diffs them
/// against owned books by OpenLibrary work key.
/// </summary>
internal sealed class BooksBibliographyGapSource : IGapSource, ISetContentSource
{
    private readonly ILibraryManager _libraryManager;
    private readonly OpenLibraryClient _openLibrary;
    private readonly ScanCursorStore _cursors;
    private readonly ILogger<BooksBibliographyGapSource> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BooksBibliographyGapSource"/> class.
    /// </summary>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="openLibrary">The OpenLibrary client.</param>
    /// <param name="cursors">Tracks which authors were scanned, for the rotation.</param>
    /// <param name="logger">The logger.</param>
    public BooksBibliographyGapSource(
        ILibraryManager libraryManager,
        OpenLibraryClient openLibrary,
        ScanCursorStore cursors,
        ILogger<BooksBibliographyGapSource> logger)
    {
        _libraryManager = libraryManager;
        _openLibrary = openLibrary;
        _cursors = cursors;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "Bibliography";

    /// <inheritdoc />
    public IReadOnlyCollection<BaseItemKind> OwnedKinds { get; } = new[] { BaseItemKind.Book };

    /// <inheritdoc />
    public string GapIdPrefix => GapSourceKeys.Bibliography.GapPrefix;

    /// <inheritdoc />
    public bool IsEnabled(PluginConfiguration config) => config.ScanBooks;

    /// <inheritdoc />
    public bool Claims(BaseItem owner)
        => owner is not null && owner.GetBaseItemKind() == BaseItemKind.Book;

    /// <inheritdoc />
    public async IAsyncEnumerable<GapItem> FindGapsAsync(
        GapScanContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var books = _libraryManager.GetItemList(new InternalItemsQuery
        {
            DtoOptions = LibraryQueryOptions.WithProviderIds(),
            IncludeItemTypes = new[] { BaseItemKind.Book },
            Recursive = true
        });

        // One book per author is enough: every book by the same author yields the same bibliography.
        var pool = new Dictionary<string, (BaseItem Book, PersonInfo Author)>(StringComparer.Ordinal);
        foreach (var book in books)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (BookAuthor.ResolvePerson(_libraryManager.GetPeople(book)) is { } person)
            {
                pool.TryAdd(person.Name.ToUpperInvariant(), (book, person));
            }
        }

        _cursors.RetainOnly(Name, pool.Keys);

        // OpenLibrary is keyless but still rate-limited, and each author is two calls.
        var lastScanned = _cursors.GetLastScanned(Name);
        var batch = pool
            .OrderByStalest(lastScanned, x => x.Key)
            .ThenBy(x => x.Key, StringComparer.Ordinal)
            .Take(GapScanLimits.OrNoLimit(context.Config.MaxBookAuthorsPerRun))
            .ToList();

        var scannedKeys = new List<string>(batch.Count);
        for (var index = 0; index < batch.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.ReportProgress((double)index / batch.Count);

            if (ServiceCircuit.IsOpen(ServiceNames.OpenLibrary))
            {
                _logger.LogWarning("Bibliography: OpenLibrary is unavailable this run; skipping the remaining authors");
                break;
            }

            var (key, (book, author)) = batch[index];
            scannedKeys.Add(key);

            var gaps = await CheckAuthorAsync(book, author, context, cancellationToken).ConfigureAwait(false);
            if (gaps is null)
            {
                // Nothing determined for this author (unresolvable, or OpenLibrary failed). Skip to the
                // next one rather than ending the source's whole pass.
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
    public Task<IReadOnlyList<GapItem>?> CheckOneAsync(BaseItem owner, GapScanContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(context);

        var author = BookAuthor.ResolvePerson(_libraryManager.GetPeople(owner));
        return author is null
            ? Task.FromResult<IReadOnlyList<GapItem>?>(null)
            : CheckAuthorAsync(owner, author, context, cancellationToken);
    }

    private async Task<IReadOnlyList<GapItem>?> CheckAuthorAsync(BaseItem owner, PersonInfo author, GapScanContext context, CancellationToken cancellationToken)
    {
        var authorName = author.Name;
        string? authorKey;
        IReadOnlyList<OpenLibraryWork> works;
        try
        {
            // The most specific answer first: the key set on the author's own page, then the author of the
            // owned book's work, and the name search (which can pick a namesake) last.
            authorKey = BookAuthor.OpenLibraryKey(AuthorItem(author));
            var ownedWorkId = OwnedWorkId(owner);
            if (authorKey is null && !string.IsNullOrEmpty(ownedWorkId))
            {
                authorKey = await _openLibrary.GetWorkAuthorKeyAsync(ownedWorkId, cancellationToken).ConfigureAwait(false);
            }

            authorKey ??= await _openLibrary.ResolveAuthorKeyAsync(authorName, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrEmpty(authorKey))
            {
                return null;
            }

            works = await _openLibrary.GetAuthorWorksBySearchAsync(authorKey, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Bibliography: OpenLibrary lookup failed for author {Author}", authorName);
            return null;
        }

        if (works.Count == 0)
        {
            // OpenLibrary answered and listed nothing, which is a real answer.
            return [];
        }

        return OpenLibraryMapper.Build(
            authorKey,
            authorName,
            works,
            owner.Id.ToString("N", CultureInfo.InvariantCulture),
            context.Ownership,
            GapScanLimits.OrNoLimit(context.Config.MaxBooksPerAuthor)).ToList();
    }

    // The owned book's OpenLibrary work id, if its metadata carries one (the OpenLibrary metadata plugin
    // stores the work key under this provider id). Lets the author be resolved from the work directly.
    private static string? OwnedWorkId(BaseItem book)
        => book.ProviderIds.TryGetValue(ProviderIds.OpenLibrary, out var id) && !string.IsNullOrEmpty(id)
            ? id
            : null;

    private Person? AuthorItem(PersonInfo author)
        => (author.Id != Guid.Empty ? _libraryManager.GetItemById(author.Id) as Person : null)
            ?? _libraryManager.GetPerson(author.Name);
}
