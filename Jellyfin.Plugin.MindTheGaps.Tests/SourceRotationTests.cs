using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.MindTheGaps.Configuration;
using Jellyfin.Plugin.MindTheGaps.Gaps;
using Jellyfin.Plugin.MindTheGaps.Gaps.Sources.Books;
using Jellyfin.Plugin.MindTheGaps.Gaps.Sources.Music;
using Jellyfin.Plugin.MindTheGaps.Gaps.Sources.Trakt;
using Jellyfin.Plugin.MindTheGaps.Model;
using Jellyfin.Plugin.MindTheGaps.Services.Http;
using Jellyfin.Plugin.MindTheGaps.Services.OpenLibrary;
using Jellyfin.Plugin.MindTheGaps.Services.Trakt;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Jellyfin.Plugin.MindTheGaps.Tests;

// A per-run cap has to rotate: every item past it is reached by a later run, and then the oldest refresh.
public sealed class SourceRotationTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "mtg-rotation-" + Guid.NewGuid().ToString("N"));
    private readonly ScanCursorStore _cursors;
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());

    public SourceRotationTests()
    {
        _cursors = new ScanCursorStore(NullLogger<ScanCursorStore>.Instance, _dir);
    }

    public void Dispose()
    {
        _cache.Dispose();
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, true);
        }
    }

    [Fact]
    public async Task MusicArtists_PastTheCap_AreReachedByTheNextRuns()
    {
        var source = new RecordingArtistSource(Library(Artists("A", "B", "C", "D", "E")), _cursors);
        var config = new PluginConfiguration { MaxMusicArtistsPerRun = 2 };

        await RunAsync(source, config);
        await RunAsync(source, config);
        await RunAsync(source, config);
        await RunAsync(source, config);

        Assert.Equal(["A", "B", "C", "D", "E", "A", "B", "C"], source.Scanned);
    }

    [Fact]
    public async Task MusicArtists_WithNoLimit_AreAllScannedEachRun()
    {
        var source = new RecordingArtistSource(Library(Artists("A", "B", "C")), _cursors);
        var config = new PluginConfiguration { MaxMusicArtistsPerRun = 0 };

        await RunAsync(source, config);
        await RunAsync(source, config);

        Assert.Equal(["A", "B", "C", "A", "B", "C"], source.Scanned);
    }

    [Fact]
    public async Task MusicArtists_ThatCostNoCall_TakeNoPlaceInTheCap_AndGoFirstOnceTheyDo()
    {
        var source = new RecordingArtistSource(Library(Artists("A", "B", "C", "D")), _cursors) { Skip = { "A" } };
        var config = new PluginConfiguration { MaxMusicArtistsPerRun = 2 };

        await RunAsync(source, config);
        Assert.Equal(["B", "C"], source.Scanned);

        source.Skip.Clear();
        await RunAsync(source, config);
        Assert.Equal(["B", "C", "A", "D"], source.Scanned);
    }

    [Fact]
    public async Task BookAuthors_PastTheCap_AreReachedByTheNextRuns_OncePerAuthor()
    {
        var people = new Dictionary<Guid, string>();
        var books = new List<BaseItem>();
        foreach (var (title, author) in new[] { ("One", "Ann"), ("Two", "Ann"), ("Three", "Bob"), ("Four", "Cid") })
        {
            var book = new Book { Id = Guid.NewGuid(), Name = title };
            books.Add(book);
            people[book.Id] = author;
        }

        var asked = new List<string>();
        using var host = new FakeImageHost(request =>
        {
            asked.Add(Uri.UnescapeDataString(request.RequestUri!.Query));
            return Json("""{"docs":[]}""");
        });
        var source = new BooksBibliographyGapSource(Library(books, people), new OpenLibraryClient(Api(host)), _cursors, NullLogger<BooksBibliographyGapSource>.Instance);
        var config = new PluginConfiguration { MaxBookAuthorsPerRun = 1 };

        await RunAsync(source, config);
        await RunAsync(source, config);
        await RunAsync(source, config);

        Assert.Equal(["?q=Ann", "?q=Bob", "?q=Cid"], asked);
    }

    [Fact]
    public async Task TraktPeople_PastTheCap_AreReachedByTheNextRuns_MostOwnedFirst()
    {
        var movie = new Movie { Id = Guid.NewGuid(), Name = "Owned" };
        var items = new List<BaseItem>
        {
            Person("Ann", "1"),
            Person("Bob", "2"),
            Person("Cid", "3"),
            Person("No id", null),
            movie
        };
        using var host = new FakeImageHost(request =>
        {
            var path = request.RequestUri!.AbsolutePath;
            var id = path.Split('/')[path.StartsWith("/search", StringComparison.Ordinal) ? 3 : 2].TrimStart('p');
            return path.StartsWith("/search", StringComparison.Ordinal)
                ? Json($$$"""[{"type":"person","person":{"name":"P","ids":{"slug":"p{{{id}}}"} } }]""")
                : Json($$$"""{"cast":[{"character":"X","movie":{"title":"Film {{{id}}}","year":2000,"ids":{"tmdb":{{{id}}}00} } }] }""");
        });
        var library = Library(items, new Dictionary<Guid, string> { [movie.Id] = "Cid" });
        var source = new TraktFilmographyGapSource(library, new TraktClient(Api(host)), _cursors, NullLogger<TraktFilmographyGapSource>.Instance);
        var config = new PluginConfiguration { TraktClientId = "client", MaxTraktPeoplePerRun = 1 };

        var found = new List<GapItem>();
        for (var run = 0; run < 3; run++)
        {
            found.AddRange(await RunAsync(source, config));
        }

        Assert.Equal(["Film 3", "Film 1", "Film 2"], found.Select(g => g.Name));
    }

    private static async Task<List<GapItem>> RunAsync(IGapSource source, PluginConfiguration config)
    {
        var context = new GapScanContext(config, new OwnershipIndex(new HashSet<string>(StringComparer.Ordinal)));
        var gaps = new List<GapItem>();
        await foreach (var gap in source.FindGapsAsync(context, CancellationToken.None))
        {
            gaps.Add(gap);
        }

        // Runs that share a clock tick would tie, and the tiebreak would hide a missing rotation.
        await Task.Delay(20);
        return gaps;
    }

    private static List<BaseItem> Artists(params string[] names)
        => names.Select(BaseItem (n) => new MusicArtist { Id = Guid.NewGuid(), Name = n }).ToList();

    private static Person Person(string name, string? tmdbId)
    {
        var person = new Person { Id = Guid.NewGuid(), Name = name };
        if (tmdbId is not null)
        {
            person.ProviderIds["Tmdb"] = tmdbId;
        }

        return person;
    }

    private static HttpResponseMessage Json(string body)
        => new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private CachedApiClient Api(FakeImageHost host) => new(host, _cache, NullLogger<CachedApiClient>.Instance);

    private static ILibraryManager Library(IReadOnlyList<BaseItem> items, IReadOnlyDictionary<Guid, string>? creators = null)
    {
        var service = DispatchProxy.Create<ILibraryManager, LibraryProxy>();
        var proxy = (LibraryProxy)(object)service;
        proxy.Items = items;
        proxy.Creators = creators ?? new Dictionary<Guid, string>();
        return service;
    }

    // Records the artists a call would be spent on, in order.
    private sealed class RecordingArtistSource(ILibraryManager library, ScanCursorStore cursors)
        : MusicArtistGapSourceBase(library, cursors, NullLogger.Instance)
    {
        public List<string> Scanned { get; } = [];

        public HashSet<string> Skip { get; } = [];

        public override string Name => "Recording";

        public override string GapIdPrefix => "recording:";

        protected override string ServiceName => "rotation-test";

        public override bool IsEnabled(PluginConfiguration config) => true;

        protected override Task<(IReadOnlyList<GapItem>? Gaps, bool CallSpent)> ProcessArtistAsync(BaseItem artist, GapScanContext context, CancellationToken cancellationToken)
        {
            if (Skip.Contains(artist.Name))
            {
                return Task.FromResult<(IReadOnlyList<GapItem>?, bool)>((null, false));
            }

            Scanned.Add(artist.Name);
            return Task.FromResult<(IReadOnlyList<GapItem>?, bool)>(([], true));
        }
    }

    private class LibraryProxy : DispatchProxy
    {
        public IReadOnlyList<BaseItem> Items { get; set; } = [];

        public IReadOnlyDictionary<Guid, string> Creators { get; set; } = new Dictionary<Guid, string>();

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(ILibraryManager.GetItemList) && args?[0] is InternalItemsQuery query)
            {
                return Items.Where(i => query.IncludeItemTypes.Contains(i.GetBaseItemKind())).ToList();
            }

            if (targetMethod?.Name == nameof(ILibraryManager.GetPeople) && args?[0] is BaseItem item)
            {
                return Creators.TryGetValue(item.Id, out var name)
                    ? new List<PersonInfo> { new() { Name = name, Type = PersonKind.Author } }
                    : new List<PersonInfo>();
            }

            return targetMethod?.ReturnType == typeof(void)
                ? null
                : targetMethod?.ReturnType.IsValueType == true
                    ? Activator.CreateInstance(targetMethod.ReturnType)
                    : null;
        }
    }
}
