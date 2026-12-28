using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.MindTheGaps.Configuration;

/// <summary>
/// Which gap categories the engine should scan for.
/// </summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PluginConfiguration"/> class.
    /// </summary>
    public PluginConfiguration()
    {
        ScanCollections = true;
        ScanSeries = true;
        ScanPeople = true;
        ScanRecommendations = false;
        ScanEveryoneWatchlist = false;
        ScanCuratedSets = false;
        ScanTmdbLists = false;
        CuratedCompanyIds = string.Empty;
        CuratedKeywordIds = string.Empty;
        CuratedTmdbListIds = string.Empty;
        AutoSeedStudios = false;
        ScanMusic = true;
        ScanMusicRecommendations = false;
        ScanBooks = true;
        ScanCuratedBooks = false;
        CuratedOpenLibrarySubjects = string.Empty;
        ScanDiscogs = false;
        DiscogsToken = string.Empty;
        DiscogsLabelIds = string.Empty;
        ScanMdbList = false;
        MdbListApiKey = string.Empty;
        MdbListListIds = string.Empty;
        MdbListPublicListIds = string.Empty;
        ScanTraktLists = false;
        CuratedTraktListIds = string.Empty;
        ScanImdbLists = false;
        ScanImdbPeopleLists = false;
        ImdbListIds = string.Empty;
        TmdbSessionId = string.Empty;
        ScanTmdbWatchlist = false;
        ScanTmdbFavorites = false;
        ScanTmdbTopRated = false;
        ScanTmdbPopular = false;
        ScanTmdbUpcoming = false;
        ScanTmdbNowPlaying = false;
        ScanTraktWatchlist = false;
        TraktUsername = string.Empty;
        ScanTvdbFavorites = false;
        TvdbPin = string.Empty;
        ScanMdbListWatchlist = false;
        ScanDiscogsWantlist = false;
        DiscogsUsername = string.Empty;
        ScanOpenLibraryWantToRead = false;
        OpenLibraryUsername = string.Empty;
        ScanJustWatchLists = false;
        ScanJustWatchLikes = false;
        JustWatchToken = string.Empty;
        IncludeAvailability = true;
        AvailabilityCacheHours = 24;
        ImageCacheEnabled = false;
        ImageCacheMaxMegabytes = 500;
        MaxRelatedPerItem = 20;
        MinRecommendationVotes = 100;
        WebUiEnabled = false;
        PersonPageEnabled = false;
        ItemPageEnabled = false;
        StudioPageEnabled = false;
        HomeRowEnabled = false;
        WantToWatchEnabled = false;
        WantToWatchPlaylistEnabled = false;
        WantToWatchPlaylistName = "Want to Watch";
        WantToWatchRowIncludesOwned = false;
        WantToWatchRemoveWatched = false;
        WantToWatchDetailBookmark = false;
        NotInterestedEnabled = false;
        HomeRowSize = 20;
        HomeRowPlacement = string.Empty;
        HomeDiscoverPlacement = string.Empty;
        HomeWantedPlacement = string.Empty;
        PersonPagePlacement = string.Empty;
        StudioPagePlacement = string.Empty;
        ItemPagePlacement = string.Empty;
        PersonPageMinVotes = 0;
        PersonPageMinEpisodes = 2;
        MaxMissingEpisodesPerShow = 200;
        MaxGapsPerCuratedSet = 150;
        MaxTmdbResultsPerSet = 200;
        MinOwnedForAutoStudio = 3;
        MaxAutoStudios = 20;
        MaxGapsPerDiscoverFeed = 150;
        MaxGapsPerCommunityList = 200;
        MaxTitlesPerPersonalList = 1000;
        MaxGapsPerDiscogsSet = 150;
        MaxBooksPerAuthor = 20;
        MaxBooksPerSubject = 200;
        MaxCreditsPerPerson = 100;
        MaxSeriesPerRun = 300;
        MaxRecommendationSeedsPerRun = 200;
        MaxMusicRecommendationSeedsPerRun = 100;
        MaxMusicArtistsPerRun = 200;
        MaxBookAuthorsPerRun = 100;
        MaxTraktPeoplePerRun = 200;
        MaxImdbPeoplePerRun = 50;
        MaxAvailabilityLookupsPerRun = 1000;
        MaxFilmographyPeople = 1000;
        MinFilmographyVotes = 100;
        MaxCastBillingOrder = 0;
        MetadataCountryCode = "US";
        MetadataLanguage = "en";
        TraktEnabled = false;
        TraktClientId = string.Empty;
        TvdbApiKey = string.Empty;
        TmdbApiKey = string.Empty;
        WebhookUrl = string.Empty;
        SeerrUrl = string.Empty;
        SeerrApiKey = string.Empty;
        RadarrUrl = string.Empty;
        RadarrApiKey = string.Empty;
        RadarrQualityProfileId = 0;
        RadarrRootFolderPath = string.Empty;
        SonarrUrl = string.Empty;
        SonarrApiKey = string.Empty;
        SonarrQualityProfileId = 0;
        SonarrRootFolderPath = string.Empty;
        SonarrMonitor = "all";
        SearchUrlTemplate = "https://www.google.com/search?q={0}";
        DetailedApiLogging = false;
    }

    /// <summary>
    /// Gets or sets a value indicating whether to scan partially-owned collections/franchises for missing movies.
    /// </summary>
    public bool ScanCollections { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to scan series for missing seasons/episodes.
    /// </summary>
    public bool ScanSeries { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to scan actor/director filmographies for unowned credits.
    /// </summary>
    public bool ScanPeople { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to include TMDB recommendations/similar titles as discovery gaps.
    /// </summary>
    public bool ScanRecommendations { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the union of every user's TODO list is surfaced as its own
    /// "Everyone's watchlist" section, first in the Discover tab of every domain it has entries for. Needs
    /// nothing else to configure: it reads the same per-user lists the report's TODO popup and the
    /// report's Fulfillment queue already show. Off by default, like every other discovery
    /// source.
    /// </summary>
    public bool ScanEveryoneWatchlist { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface missing movies from curated TMDB sets (studios
    /// and keywords listed in <see cref="CuratedCompanyIds"/> / <see cref="CuratedKeywordIds"/>).
    /// </summary>
    public bool ScanCuratedSets { get; set; }

    /// <summary>
    /// Gets or sets a comma-separated list of TMDB company (studio) ids to track as curated sets. The
    /// settings page maintains this from its studio chip picker; the ids are never shown directly.
    /// </summary>
    public string CuratedCompanyIds { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to auto-seed curated studio sets from the studios most
    /// common on owned movies and series, so studios are tracked without entering anything.
    /// </summary>
    public bool AutoSeedStudios { get; set; }

    /// <summary>
    /// Gets or sets a comma-separated list of TMDB keyword ids to track as curated sets. The settings page
    /// maintains this from its keyword chip picker; the ids are never shown directly.
    /// </summary>
    public string CuratedKeywordIds { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface discovery gaps from the TMDB lists in
    /// <see cref="CuratedTmdbListIds"/>. Separate from <see cref="ScanCuratedSets"/> so a discovery list
    /// can run without also running the studio and keyword set-completion sources.
    /// </summary>
    public bool ScanTmdbLists { get; set; }

    /// <summary>
    /// Gets or sets a comma-separated list of TMDB lists to surface as discovery (Recommendation) gaps. Each
    /// entry is a list id or a pasted themoviedb.org/list/{id} URL (TMDB has no list search), parsed by
    /// <see cref="Gaps.Sources.Tmdb.TmdbListInput"/>.
    /// </summary>
    public string CuratedTmdbListIds { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to scan owned music artists for missing studio-album
    /// release-groups (MusicBrainz discography). On by default.
    /// </summary>
    public bool ScanMusic { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface the artists ListenBrainz finds similar to each owned
    /// artist (with a MusicBrainz id) as discovery gaps. Keyless. Off by default.
    /// </summary>
    public bool ScanMusicRecommendations { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to scan owned books for other entries in the author's
    /// bibliography or the book's series (OpenLibrary). On by default.
    /// </summary>
    public bool ScanBooks { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to complete curated books sets from the OpenLibrary subjects
    /// in <see cref="CuratedOpenLibrarySubjects"/>. Separate from <see cref="ScanBooks"/> so the curated
    /// subject sets can run without the owned-book bibliography walk. Off by default.
    /// </summary>
    public bool ScanCuratedBooks { get; set; }

    /// <summary>
    /// Gets or sets a comma-separated list of OpenLibrary subject slugs to complete as curated sets (for
    /// example "science_fiction,fantasy"). A subject is fetched by slug, so the settings page takes the
    /// slugs directly.
    /// </summary>
    public string CuratedOpenLibrarySubjects { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface missing releases from curated Discogs record
    /// labels. Needs a Discogs token and at least one label id. Off by default.
    /// </summary>
    public bool ScanDiscogs { get; set; }

    /// <summary>
    /// Gets or sets the Discogs personal access token used to authenticate Discogs API calls. Without it
    /// the Discogs source stays off (Discogs requires authentication for catalog browsing).
    /// </summary>
    public string DiscogsToken { get; set; }

    /// <summary>
    /// Gets or sets a comma-separated list of Discogs label ids to complete as curated sets.
    /// </summary>
    public string DiscogsLabelIds { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface unowned titles from curated MDBList community
    /// lists as discovery (Recommendation) gaps. Needs an MDBList API key and at least one chosen list.
    /// Off by default.
    /// </summary>
    public bool ScanMdbList { get; set; }

    /// <summary>
    /// Gets or sets the MDBList API key used to authenticate MDBList API calls (a free key from
    /// mdblist.com). Without it the MDBList source and its list search stay off.
    /// </summary>
    public string MdbListApiKey { get; set; }

    /// <summary>
    /// Gets or sets a comma-separated list of MDBList list ids to surface as discovery gaps. The settings
    /// page maintains this from its MDBList chip picker; the ids are never shown directly.
    /// </summary>
    public string MdbListListIds { get; set; }

    /// <summary>
    /// Gets or sets a comma-separated subset of <see cref="MdbListListIds"/> the administrator marked public.
    /// Only titles from these lists may show on the home Discover row, since the API key also reads the
    /// account's own private lists. The settings page keeps this from each MDBList chip's toggle.
    /// </summary>
    public string MdbListPublicListIds { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface unowned titles from the Trakt lists in
    /// <see cref="CuratedTraktListIds"/> as discovery (Recommendation) gaps. Needs a Trakt client id and at
    /// least one chosen list. Off by default.
    /// </summary>
    public bool ScanTraktLists { get; set; }

    /// <summary>
    /// Gets or sets a comma-separated list of Trakt lists to surface as discovery (Recommendation) gaps. Each
    /// entry is a list's numeric id or its slug (Trakt accepts either on the lists endpoint).
    /// </summary>
    public string CuratedTraktListIds { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface the unowned titles on the IMDb watchlists and lists
    /// in <see cref="ImdbListIds"/> as discovery (Recommendation) gaps. Needs at least one id; IMDb's API
    /// needs no key. Off by default.
    /// </summary>
    public bool ScanImdbLists { get; set; }

    /// <summary>
    /// Gets or sets a comma-separated list of IMDb ids to read. Each entry is a list id ("ls055576446"), a
    /// user id ("ur1000000", meaning that user's watchlist), or a pasted imdb.com URL holding either, parsed
    /// by <see cref="Gaps.Sources.Imdb.ImdbListInput"/>. The list has to be public: IMDb serves nothing
    /// private without the owner's session.
    /// </summary>
    public string ImdbListIds { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether an IMDb <b>people</b> list in <see cref="ImdbListIds"/> is
    /// followed as a filmography seed, surfacing each named person's unowned credits as CreatorWorks gaps.
    /// This is the only creator source not seeded from the library, so it is what tracks a director you own
    /// nothing by. Separate from <see cref="ScanImdbLists"/> because one people list is many filmographies,
    /// which is a much larger result than a titles list of the same length. Off by default.
    /// </summary>
    public bool ScanImdbPeopleLists { get; set; }

    /// <summary>
    /// Gets or sets the TheMovieDb session id, minted by the connect flow on the settings page and used to
    /// read the account's watchlist and favorites. TMDB session ids do not expire, so this is a one-time
    /// setup, but the session can modify the account, so it is treated as a secret.
    /// </summary>
    /// <remarks>
    /// A session belongs to the application whose api key created it. The catalog reader falls back to the
    /// api key Jellyfin ships, which is registered to the Jellyfin project and shared by every install, so
    /// the connect flow refuses to run unless <see cref="TmdbApiKey"/> is set to the user's own key.
    /// </remarks>
    public string TmdbSessionId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface the unowned titles on the connected TheMovieDb
    /// account's watchlist as discovery (Recommendation) gaps. Needs <see cref="TmdbApiKey"/> and
    /// <see cref="TmdbSessionId"/>. Off by default.
    /// </summary>
    public bool ScanTmdbWatchlist { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the TheMovieDb pass also reads the account's favorites, not
    /// only its watchlist. Off by default, since a favorite is usually something already owned.
    /// </summary>
    public bool ScanTmdbFavorites { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface unowned movies from TMDB's official "Top Rated"
    /// feed as discovery (Recommendation) gaps. Needs no account, only the TMDB api key (the built-in
    /// default key works). Off by default.
    /// </summary>
    public bool ScanTmdbTopRated { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface unowned movies from TMDB's official "Popular"
    /// feed as discovery (Recommendation) gaps. Needs no account, only the TMDB api key (the built-in
    /// default key works). Off by default.
    /// </summary>
    public bool ScanTmdbPopular { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface unowned movies from TMDB's official "Upcoming"
    /// feed as discovery (Recommendation) gaps. Needs no account, only the TMDB api key (the built-in
    /// default key works). Off by default.
    /// </summary>
    public bool ScanTmdbUpcoming { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface unowned movies from TMDB's official "Now Playing"
    /// feed as discovery (Recommendation) gaps. Needs no account, only the TMDB api key (the built-in
    /// default key works). Off by default.
    /// </summary>
    public bool ScanTmdbNowPlaying { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface the unowned titles on a Trakt user's watchlist as
    /// discovery (Recommendation) gaps. Needs <see cref="TraktClientId"/> and <see cref="TraktUsername"/>;
    /// Trakt serves a public profile's watchlist without OAuth. Off by default.
    /// </summary>
    public bool ScanTraktWatchlist { get; set; }

    /// <summary>
    /// Gets or sets the Trakt username (or profile slug) whose watchlist is read. The profile has to be
    /// public: Trakt answers a private profile, an unknown username, and an empty watchlist identically, so a
    /// wrong value reads as "nothing on the list" rather than as an error.
    /// </summary>
    public string TraktUsername { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface the unowned series favorited on TheTVDB as
    /// discovery (Recommendation) gaps. Needs <see cref="TvdbApiKey"/> and <see cref="TvdbPin"/>. Yields far
    /// less than the other want-lists, since a favorite is usually something already owned. Off by default.
    /// </summary>
    public bool ScanTvdbFavorites { get; set; }

    /// <summary>
    /// Gets or sets the TheTVDB subscriber PIN. Optional for the episode cross-check, which reads the
    /// catalog, but required to read account data (the favorites), because a key-only token is not scoped to
    /// an account. When set it is sent on every login, and a PIN-scoped token serves the catalog reads too,
    /// so there is one login path either way.
    /// </summary>
    public string TvdbPin { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface the unowned titles on the MDBList account's own
    /// watchlist as discovery (Recommendation) gaps. Uses <see cref="MdbListApiKey"/>, which identifies the
    /// account, so it needs no username. Off by default.
    /// </summary>
    public bool ScanMdbListWatchlist { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface the unowned releases on a Discogs wantlist as
    /// discovery (Recommendation) gaps. Needs <see cref="DiscogsToken"/> and <see cref="DiscogsUsername"/>.
    /// Off by default.
    /// </summary>
    public bool ScanDiscogsWantlist { get; set; }

    /// <summary>
    /// Gets or sets the Discogs username whose wantlist is read. Discogs addresses a wantlist by username
    /// rather than by token, so the token authenticates and this says whose list to read; another user's is
    /// readable only if they have made it public.
    /// </summary>
    public string DiscogsUsername { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface the unowned works on an OpenLibrary "Want to Read"
    /// shelf as discovery (Recommendation) gaps. Needs only <see cref="OpenLibraryUsername"/>; OpenLibrary
    /// serves a public reading log without a key. Off by default.
    /// </summary>
    public bool ScanOpenLibraryWantToRead { get; set; }

    /// <summary>
    /// Gets or sets the OpenLibrary username whose "Want to Read" shelf is read (the part after /people/ in a
    /// profile URL). The reading log has to be public.
    /// </summary>
    public string OpenLibraryUsername { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to surface the unowned titles on the signed-in JustWatch
    /// account's watchlist as discovery (Recommendation) gaps. Needs <see cref="JustWatchToken"/>. Off by
    /// default.
    /// </summary>
    public bool ScanJustWatchLists { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the JustWatch pass also reads the account's liked titles, not
    /// only its watchlist. Off by default, since a like is weaker than a deliberate watchlist entry.
    /// </summary>
    public bool ScanJustWatchLikes { get; set; }

    /// <summary>
    /// Gets or sets the JustWatch account bearer token. JustWatch publishes no account API and issues no
    /// api keys, so the token is copied out of a signed-in browser session; it expires, and the JustWatch
    /// pass logs and skips rather than failing the scan when it does.
    /// </summary>
    public string JustWatchToken { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to enrich gaps with streaming-availability data ("where
    /// to watch"), both the per-item lookups and the background enrichment pass.
    /// </summary>
    public bool IncludeAvailability { get; set; }

    /// <summary>
    /// Gets or sets how many hours a cached "where to watch" lookup stays fresh before it is refreshed.
    /// A stale entry is still served immediately while a refresh runs behind the scenes, so this trades
    /// how current the data is against how often TMDB is hit, never against responsiveness. Minimum 1.
    /// </summary>
    public int AvailabilityCacheHours { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the pages' images (posters, cover art, service logos) are
    /// fetched by the server once and served from its cache folder, instead of each browser loading them from
    /// the provider. Off, the image route sends the browser to the provider.
    /// </summary>
    public bool ImageCacheEnabled { get; set; }

    /// <summary>
    /// Gets or sets the most the image cache may hold, in megabytes. Past it the oldest images are deleted.
    /// </summary>
    public int ImageCacheMaxMegabytes { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of related titles to surface per source item.
    /// </summary>
    public int MaxRelatedPerItem { get; set; }

    /// <summary>
    /// Gets or sets the minimum TMDB vote count a recommended ("similar") title must have to surface as a
    /// gap, which trims the obscure long tail of the discovery feed. 0 disables the gate (every result
    /// surfaces). Raise it to keep only well-known suggestions.
    /// </summary>
    public int MinRecommendationVotes { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the client script is added to jellyfin-web, which is what
    /// draws the web UI surfaces (sections on its own person, movie/series, and home pages, as opposed to this
    /// plugin's own Report/Settings pages). It governs only the script. Each surface's data endpoint is
    /// governed by its own placement (<see cref="PersonPagePlacement"/> and the others), <c>none</c> being off,
    /// so another client can use a surface without the script.
    /// </summary>
    public bool WebUiEnabled { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the person page section was on, the switch
    /// <see cref="PersonPagePlacement"/> replaced. Never written by the settings page; read only while that
    /// placement is empty, so a configuration saved before it existed keeps its page.
    /// </summary>
    public bool PersonPageEnabled { get; set; }

    /// <summary>
    /// Gets or sets whether a library person's page shows a "Missing from your library" section for their
    /// unowned filmography: <c>none</c> or <c>after:credits</c>, below the person's own titles. It joins a live
    /// TMDB lookup with the scanned report's Creator works gaps for the person, so it also lists what Trakt and
    /// IMDb people lists found. When shown, the data is served to any signed-in user. See
    /// <see cref="WebUi.PersonPlacement"/>.
    /// </summary>
    public string PersonPagePlacement { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the item page row was on, the switch
    /// <see cref="ItemPagePlacement"/>'s <c>none</c> replaced. Never written by the settings page; read only
    /// while that placement is empty.
    /// </summary>
    public bool ItemPageEnabled { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the studio page row was on, the switch
    /// <see cref="StudioPagePlacement"/> replaced. Never written by the settings page; read only while that
    /// placement is empty.
    /// </summary>
    public bool StudioPageEnabled { get; set; }

    /// <summary>
    /// Gets or sets whether a movie studio's list page (jellyfin-web's own generic list page, routed by
    /// <c>studioId</c>) shows a "Missing from &lt;studio&gt;" row of the studio's unowned movies: <c>none</c> or
    /// <c>after:movies</c>. When shown, the data is served to any signed-in user. Resolves the library studio's
    /// name to a TMDB company by search (the same resolution <see cref="AutoSeedStudios"/> uses), so a studio
    /// TMDB cannot match returns a reason rather than an empty row. Movies only: Jellyfin has no separate "TV
    /// network" concept (a series' network is the same <c>Studios</c> field), and TMDB has no way to resolve a
    /// network by name, only by an id already in hand, so this does not cover shows. See
    /// <see cref="WebUi.StudioPlacement"/>.
    /// </summary>
    public string StudioPagePlacement { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the home Discover row was on, the switch
    /// <see cref="HomeDiscoverPlacement"/>'s <c>none</c> replaced. Never written by the settings page; read only
    /// while that placement is empty.
    /// </summary>
    public bool HomeRowEnabled { get; set; }

    /// <summary>
    /// Gets or sets whether and where the home screen shows a "Discover: not in your library" row of the
    /// recommendations the scan has accumulated from owned titles and from public lists (TMDB lists, Trakt
    /// lists and TMDB's own feeds), never from a watchlist or an account: <c>none</c>, <c>bottom</c>,
    /// <c>top</c>, or after one of jellyfin-web's home section types. When shown, the data is served to any
    /// signed-in user. Unlike the person and item pages, this reads the scanned report rather than calling
    /// TMDB on demand. See <see cref="WebUi.HomePlacement"/>.
    /// </summary>
    public string HomeDiscoverPlacement { get; set; }

    /// <summary>
    /// Gets or sets whether and where the home screen shows the Want to watch row (with its title search), the
    /// same values as <see cref="HomeDiscoverPlacement"/>. Needs <see cref="WantToWatchEnabled"/>; <c>none</c>
    /// hides only the row, not the bookmarks.
    /// </summary>
    public string HomeWantedPlacement { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can keep their own "want to watch" list from the web UI: a
    /// bookmark on every card the surfaces show, and a home row of what is still on their list. Each user's
    /// list is their own; it needs a signed-in user, and a user with a parental rating limit does not get the
    /// surfaces to bookmark from.
    /// </summary>
    public bool WantToWatchEnabled { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a title moves into a real per-user Jellyfin playlist once the
    /// library actually holds it (a real, non-virtual item; minting one never counts). Requires
    /// <see cref="WantToWatchEnabled"/>. The move happens the next time the entry is verified (an
    /// administrator's Fulfillment queue "Verify all", or any future per-user verify), not the moment the
    /// file arrives.
    /// </summary>
    public bool WantToWatchPlaylistEnabled { get; set; }

    /// <summary>
    /// Gets or sets the name of the per-user playlist <see cref="WantToWatchPlaylistEnabled"/> adds arrived
    /// titles to. Each user gets their own playlist by this name, created the first time they need one.
    /// </summary>
    public string WantToWatchPlaylistName { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the home want-to-watch row also shows the titles already in the
    /// user's want-to-watch playlist (the ones they own), ahead of the ones still missing, so one row holds
    /// everything they want to watch. Each group shows up to <see cref="HomeRowSize"/> titles of its own. Requires <see cref="WantToWatchPlaylistEnabled"/>, since that playlist is
    /// where an owned title on the list lives.
    /// </summary>
    public bool WantToWatchRowIncludesOwned { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a title comes off the user's want-to-watch playlist once they
    /// have watched it: a movie when it is played, a series when every episode is. Done on the server when
    /// Jellyfin saves the played state, so it works from any client. Requires
    /// <see cref="WantToWatchPlaylistEnabled"/>.
    /// </summary>
    public bool WantToWatchRemoveWatched { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a movie or series page in the library gets a bookmark button
    /// beside its own buttons, which puts that title on the user's want-to-watch playlist and takes it off
    /// again. Requires <see cref="WantToWatchPlaylistEnabled"/>, since an owned title on the list lives there.
    /// </summary>
    public bool WantToWatchDetailBookmark { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a signed-in user can say they are not interested in a title on
    /// the web UI surfaces, which leaves it out of every surface for that user from then on. Each user's list is
    /// their own, an administrator's included; it never touches the report, whose own resolutions are the
    /// server-wide dismissal.
    /// </summary>
    public bool NotInterestedEnabled { get; set; }

    /// <summary>
    /// Gets or sets the most titles the home Discover row shows.
    /// </summary>
    public int HomeRowSize { get; set; }

    /// <summary>
    /// Gets or sets the one placement both home rows shared before <see cref="HomeDiscoverPlacement"/> and
    /// <see cref="HomeWantedPlacement"/>. Never written by the settings page; read only while those are empty.
    /// </summary>
    public string HomeRowPlacement { get; set; }

    /// <summary>
    /// Gets or sets whether and where an item page's "you don't have" row goes: <c>none</c>, or a side and one
    /// of jellyfin-web's own item page sections (<c>after:similar</c>, <c>before:similar</c>, <c>after:cast</c>,
    /// and so on). A page that does not have the named section gets the row after "More Like This". When
    /// shown, the data is served to any signed-in user. On a movie or series page it lists TMDB's
    /// recommendations, using the same <see cref="MaxRelatedPerItem"/>/<see cref="MinRecommendationVotes"/>
    /// limits the scan's recommendations source does; an artist page lists the albums the library lacks, and a
    /// book page the other works by its author, through the same sources the report's re-check runs, so they
    /// also need the Music and Books scans on. See <see cref="WebUi.ItemPlacement"/>.
    /// </summary>
    public string ItemPagePlacement { get; set; }

    /// <summary>
    /// Gets or sets the minimum TMDB vote count a movie credit needs to appear on the person page (0 shows
    /// every credit). Separate from <see cref="MinFilmographyVotes"/> because the page answers "what of this
    /// person's work don't I have?" for one person at a time, where the report's floor for a whole-library
    /// scan is too aggressive: TV credits carry no vote count, so any positive floor hides every series.
    /// </summary>
    public int PersonPageMinVotes { get; set; }

    /// <summary>
    /// Gets or sets the fewest episodes a TV acting credit must span to appear on the person page (0 shows
    /// every credit). One-episode credits are guest spots and talk-show appearances rather than the person's
    /// work, so the default of 2 keeps recurring roles and drops those.
    /// </summary>
    public int PersonPageMinEpisodes { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of missing episodes listed per show. 0 means no limit (list
    /// them all). Keeps a single prolific show from flooding the todo list.
    /// </summary>
    public int MaxMissingEpisodesPerShow { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of unowned movies listed per curated set (a studio, a keyword or a
    /// TMDB list). 0 means no limit (list them all). Keeps a broad studio from flooding the todo list.
    /// </summary>
    public int MaxGapsPerCuratedSet { get; set; }

    /// <summary>
    /// Gets or sets how many TMDB results are read per studio, keyword or discover feed, owned titles
    /// included. 0 reads as many as TMDB serves (10000). Each 20 results are one request.
    /// </summary>
    public int MaxTmdbResultsPerSet { get; set; }

    /// <summary>
    /// Gets or sets the fewest owned movies and series a studio must be credited on for
    /// <see cref="AutoSeedStudios"/> to track it.
    /// </summary>
    public int MinOwnedForAutoStudio { get; set; }

    /// <summary>
    /// Gets or sets how many studios <see cref="AutoSeedStudios"/> tracks, most-owned first. 0 means no
    /// limit.
    /// </summary>
    public int MaxAutoStudios { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of unowned movies listed per TMDB discover feed. 0 means no limit.
    /// </summary>
    public int MaxGapsPerDiscoverFeed { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of unowned titles listed per Trakt or MDBList community list. 0 means
    /// no limit.
    /// </summary>
    public int MaxGapsPerCommunityList { get; set; }

    /// <summary>
    /// Gets or sets how many titles are taken from each personal list (a watchlist, wantlist, shelf or
    /// favorites list) and each IMDb list. 0 takes as many as the plugin reads from one list (20000).
    /// </summary>
    public int MaxTitlesPerPersonalList { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of unowned albums listed per Discogs label or artist. 0 means no
    /// limit.
    /// </summary>
    public int MaxGapsPerDiscogsSet { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of unowned books listed per author. 0 means no limit.
    /// </summary>
    public int MaxBooksPerAuthor { get; set; }

    /// <summary>
    /// Gets or sets how many books are read per OpenLibrary subject, owned ones included. 0 reads as many as
    /// OpenLibrary returns (1000).
    /// </summary>
    public int MaxBooksPerSubject { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of unowned titles a scan lists per creator. 0 means no limit. Does not
    /// apply to the person page, which shows every credit.
    /// </summary>
    public int MaxCreditsPerPerson { get; set; }

    /// <summary>
    /// Gets or sets how many series are checked against the episode providers per run, stalest first. 0
    /// checks every series.
    /// </summary>
    public int MaxSeriesPerRun { get; set; }

    /// <summary>
    /// Gets or sets how many owned movies and series are used as recommendation seeds per run, stalest
    /// first. 0 uses every title.
    /// </summary>
    public int MaxRecommendationSeedsPerRun { get; set; }

    /// <summary>
    /// Gets or sets how many owned artists are used as music recommendation seeds per run, stalest first. 0
    /// uses every artist.
    /// </summary>
    public int MaxMusicRecommendationSeedsPerRun { get; set; }

    /// <summary>
    /// Gets or sets how many owned artists each music source scans per run, stalest first. 0 scans every
    /// artist.
    /// </summary>
    public int MaxMusicArtistsPerRun { get; set; }

    /// <summary>
    /// Gets or sets how many authors have their bibliography scanned per run, stalest first. 0 scans every
    /// author.
    /// </summary>
    public int MaxBookAuthorsPerRun { get; set; }

    /// <summary>
    /// Gets or sets how many people the Trakt filmography cross-check scans per run, stalest first. 0 scans
    /// everyone.
    /// </summary>
    public int MaxTraktPeoplePerRun { get; set; }

    /// <summary>
    /// Gets or sets how many people from IMDb people lists are scanned per run, stalest first. 0 scans
    /// everyone.
    /// </summary>
    public int MaxImdbPeoplePerRun { get; set; }

    /// <summary>
    /// Gets or sets how many titles one "where to watch" pass looks up. The next pass continues from there. 0
    /// looks up every title.
    /// </summary>
    public int MaxAvailabilityLookupsPerRun { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of owned people whose filmography is scanned per run. People are
    /// scanned most-credited-first, so a lower cap keeps the creators the library has the most work from.
    /// Raise it to cover more of a large cast/crew (each person is a single cached TMDB call).
    /// </summary>
    public int MaxFilmographyPeople { get; set; }

    /// <summary>
    /// Gets or sets the minimum TMDB vote count a filmography credit must have to surface as a gap, which
    /// keeps Creator works actionable for a large library by dropping obscure and unreleased titles. 0
    /// disables the gate (every credit surfaces). Raise it to trim the list to only well-known films.
    /// </summary>
    public int MinFilmographyVotes { get; set; }

    /// <summary>
    /// Gets or sets the deepest cast billing order a filmography role may have to surface as a gap, so a
    /// minor (deeply billed) appearance is not treated as the person's work. 0 disables the limit (any
    /// billing). Does not affect directing/writing credits, which are gated on votes only.
    /// </summary>
    public int MaxCastBillingOrder { get; set; }

    /// <summary>
    /// Gets or sets the metadata country code (ISO 3166-1 alpha-2) used for releases and availability.
    /// </summary>
    public string MetadataCountryCode { get; set; }

    /// <summary>
    /// Gets or sets the metadata language (ISO 639-1) used for titles and overviews.
    /// </summary>
    public string MetadataLanguage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the Trakt filmography cross-check is enabled.
    /// </summary>
    public bool TraktEnabled { get; set; }

    /// <summary>
    /// Gets or sets the user-supplied Trakt application client id (required for Trakt; opt-in per Trakt ToS).
    /// </summary>
    public string TraktClientId { get; set; }

    /// <summary>
    /// Gets or sets the user-supplied TheTVDB v4 API key (the credential for the TheTVDB cross-check; it runs
    /// only when the Shows library lists TheTVDB as a metadata fetcher and this key is set).
    /// </summary>
    public string TvdbApiKey { get; set; }

    /// <summary>
    /// Gets or sets an optional TMDB API key. When empty, the public default key is used.
    /// </summary>
    public string TmdbApiKey { get; set; }

    /// <summary>
    /// Gets or sets an optional webhook URL posted to when a scan or the background availability pass
    /// finishes. The payload leads with a Discord-friendly "content" string. Empty disables it.
    /// </summary>
    public string WebhookUrl { get; set; }

    /// <summary>
    /// Gets or sets the Jellyseerr/Overseerr base URL (for example http://localhost:5055). Empty disables
    /// the "Request" handoff.
    /// </summary>
    public string SeerrUrl { get; set; }

    /// <summary>
    /// Gets or sets the Jellyseerr/Overseerr API key. Required, with <see cref="SeerrUrl"/>, for the handoff.
    /// </summary>
    public string SeerrApiKey { get; set; }

    /// <summary>
    /// Gets or sets the Radarr base URL (for example http://localhost:7878). Empty disables the Radarr handoff.
    /// </summary>
    public string RadarrUrl { get; set; }

    /// <summary>
    /// Gets or sets the Radarr API key. Required, with <see cref="RadarrUrl"/>, for the Radarr handoff.
    /// </summary>
    public string RadarrApiKey { get; set; }

    /// <summary>
    /// Gets or sets the Radarr quality profile id a sent movie is added with. Must be set (greater than zero)
    /// for the Radarr handoff.
    /// </summary>
    public int RadarrQualityProfileId { get; set; }

    /// <summary>
    /// Gets or sets the Radarr root folder path a sent movie is added under (for example /movies). Required
    /// for the Radarr handoff.
    /// </summary>
    public string RadarrRootFolderPath { get; set; }

    /// <summary>
    /// Gets or sets the Sonarr base URL (for example http://localhost:8989). Empty disables the Sonarr handoff.
    /// </summary>
    public string SonarrUrl { get; set; }

    /// <summary>
    /// Gets or sets the Sonarr API key. Required, with <see cref="SonarrUrl"/>, for the Sonarr handoff.
    /// </summary>
    public string SonarrApiKey { get; set; }

    /// <summary>
    /// Gets or sets the Sonarr quality profile id a sent series is added with. Must be set (greater than zero)
    /// for the Sonarr handoff.
    /// </summary>
    public int SonarrQualityProfileId { get; set; }

    /// <summary>
    /// Gets or sets the Sonarr root folder path a sent series is added under (for example /tv). Required for
    /// the Sonarr handoff.
    /// </summary>
    public string SonarrRootFolderPath { get; set; }

    /// <summary>
    /// Gets or sets the Sonarr monitor option for a sent series (for example all, future, missing,
    /// firstSeason, latestSeason, pilot, none). Defaults to all.
    /// </summary>
    public string SonarrMonitor { get; set; }

    /// <summary>
    /// Gets or sets the web-search URL template the dashboard builds each todo row's search link from, so
    /// the user can point it at their preferred search engine. The {0} placeholder is replaced with the
    /// URL-encoded query (the title and year).
    /// </summary>
    public string SearchUrlTemplate { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the plugin logs every external API request and response, for
    /// debugging. Off by default to keep the log quiet; turn it on to follow an integration end to end in the
    /// server log. Api keys, tokens, and bearers ride in request headers; the few carried in a query string are
    /// redacted before logging, so no secret reaches the log.
    /// </summary>
    public bool DetailedApiLogging { get; set; }
}
