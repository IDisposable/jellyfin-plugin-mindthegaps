// ---- The settings page ----
// The settings form. Saves through the plugin-configuration API; touches nothing but its own DOM.

// Enable/disable and dim a secret field based on its toggle checkbox.
function bindSettingsToggle(page, toggleId, inputId) {
    const on = page.querySelector('#' + toggleId).checked;
    const input = page.querySelector('#' + inputId);
    input.disabled = !on;
    input.required = on;
    const container = input.closest('.inputContainer');
    if (container) { container.style.opacity = on ? '' : '0.5'; }
}

// Every provider <details> group, and the config fields that mark it "configured" (any toggle on,
// or a credential set). Drives both the collapsed summary's on/off badge and which groups start
// open, so a fresh install sees a clean menu of provider names and a configured one opens already
// showing what it does.
const PROVIDER_GROUPS = [
    { id: 'cgProvTmdb', on: function (c) { return !!(c.ScanCuratedSets || c.ScanTmdbLists || c.ScanTmdbTopRated || c.ScanTmdbPopular || c.ScanTmdbUpcoming || c.ScanTmdbNowPlaying || c.ScanTmdbWatchlist || c.ScanTmdbFavorites || c.TmdbApiKey); } },
    { id: 'cgProvTrakt', on: function (c) { return !!(c.TraktEnabled || c.ScanTraktLists || c.ScanTraktWatchlist); } },
    { id: 'cgProvMdbList', on: function (c) { return !!(c.ScanMdbList || c.ScanMdbListWatchlist); } },
    { id: 'cgProvDiscogs', on: function (c) { return !!(c.ScanDiscogs || c.ScanDiscogsWantlist); } },
    { id: 'cgProvOpenLibrary', on: function (c) { return !!(c.ScanCuratedBooks || c.ScanOpenLibraryWantToRead); } },
    { id: 'cgProvTvdb', on: function (c) { return !!(c.ScanTvdbFavorites || c.TvdbApiKey); } },
    { id: 'cgProvImdb', on: function (c) { return !!(c.ScanImdbLists || c.ScanImdbPeopleLists); } },
    { id: 'cgProvJustWatch', on: function (c) { return !!c.ScanJustWatchLists; } },
    { id: 'cgProvSeerr', on: function (c) { return !!c.SeerrUrl; } },
    { id: 'cgProvRadarr', on: function (c) { return !!c.RadarrUrl; } },
    { id: 'cgProvSonarr', on: function (c) { return !!c.SonarrUrl; } }
];

function updateProviderGroups(page, config) {
    PROVIDER_GROUPS.forEach(function (g) {
        const isOn = g.on(config);
        const details = page.querySelector('#' + g.id);
        const badge = page.querySelector('#' + g.id + 'Badge');
        if (details) { details.open = isOn; }
        if (badge) {
            badge.textContent = isOn ? 'on' : 'off';
            badge.className = 'cgProvBadge ' + (isOn ? 'cgProvBadgeOn' : 'cgProvBadgeOff');
        }
    });
}

const FIELD_CONTAINERS = '#MindTheGapsConfigForm .checkboxContainer, #MindTheGapsConfigForm .inputContainer, #MindTheGapsConfigForm .selectContainer';

function setSectionOpen(section, open) {
    section.classList.toggle('cgCollapsed', !open);
    section.querySelector('.cgSectionToggle').setAttribute('aria-expanded', open ? 'true' : 'false');
}

// The settings search box: a plain-text filter over every field's own container. Matching text opens
// the section and provider group it is in, so a hit is never hidden behind a collapsed heading;
// clearing the box restores every container without touching what the user opened or closed by hand.
// The count goes to a status region a beat after typing stops, so a screen reader hears one result
// rather than one per keystroke.
function filterSettings(page, query) {
    const q = (query || '').trim().toLowerCase();
    const containers = page.querySelectorAll(FIELD_CONTAINERS);
    let matches = 0;
    for (let i = 0; i < containers.length; i++) {
        const c = containers[i];
        if (!q) { c.style.display = ''; continue; }
        const match = (c.textContent || '').toLowerCase().indexOf(q) !== -1;
        c.style.display = match ? '' : 'none';
        if (match) {
            matches++;
            const section = c.closest('.cgSection');
            if (section) { setSectionOpen(section, true); }
            const details = c.closest('details.cgProvGroup');
            if (details) { details.open = true; }
        }
    }
    const status = page.querySelector('#cgSettingsSearchStatus');
    clearTimeout(page._searchStatusTimer);
    page._searchStatusTimer = setTimeout(function () {
        status.textContent = !q ? '' : matches === 0 ? 'No settings match.' : matches === 1 ? '1 setting matches.' : matches + ' settings match.';
    }, 500);
}

// Ties each field to the help text beneath it, so a screen reader reads the description along with
// the label when the field takes focus. Done here rather than by hand on some seventy elements, so a
// new field picks it up just by sitting in a container beside its description.
function linkDescriptions(page) {
    const containers = page.querySelectorAll(FIELD_CONTAINERS);
    for (let i = 0; i < containers.length; i++) {
        const descs = containers[i].querySelectorAll(':scope > .fieldDescription');
        if (!descs.length) { continue; }
        const ids = [];
        for (let d = 0; d < descs.length; d++) {
            if (!descs[d].id) { descs[d].id = 'cgDesc' + i + '_' + d; }
            ids.push(descs[d].id);
        }
        const fields = containers[i].querySelectorAll('input, select, button:not(.cgReveal)');
        for (let f = 0; f < fields.length; f++) { fields[f].setAttribute('aria-describedby', ids.join(' ')); }
    }
}

// Every reveal button reads "Show", so its accessible name says which secret it reveals, and
// aria-pressed carries the state the visible Show/Hide text shows.
function labelRevealButton(page, btn) {
    const id = btn.getAttribute('data-target');
    const label = page.querySelector('label[for="' + id + '"]');
    btn.setAttribute('aria-label', 'Show ' + (label ? label.textContent.trim() : id));
    btn.setAttribute('aria-controls', id);
    btn.setAttribute('aria-pressed', 'false');
}

// Floating "back to top" button: shown once scrolled down. jellyfin-web scrolls either the window or
// an ancestor of the page, depending on layout, so the nearest scrolling ancestor is found once.
function bindScrollTop(page) {
    const topBtn = page.querySelector('#cgSettingsScrollTop');
    let scroller = document.scrollingElement || document.documentElement;
    for (let n = page.querySelector('#MindTheGapsConfigForm'); n && n !== document.body; n = n.parentElement) {
        const oy = getComputedStyle(n).overflowY;
        if (oy === 'auto' || oy === 'scroll') { scroller = n; break; }
    }
    const listenOn = (scroller === document.scrollingElement || scroller === document.documentElement) ? window : scroller;
    function onScroll() {
        const y = scroller.scrollTop || window.pageYOffset || 0;
        topBtn.style.display = y > 300 ? 'inline-flex' : 'none';
    }
    listenOn.addEventListener('scroll', onScroll, { passive: true });
    topBtn.addEventListener('click', function () { scroller.scrollTo({ top: 0, behavior: 'smooth' }); });
    onScroll();
}

// Shows a placement in its dropdown. An empty or unknown value is a configuration saved before the placement
// existed, so the dropdown shows what the server reads for it (the fallback, from the switch it replaced);
// showing the first option instead would switch the surface off on the next save.
function setPlacement(page, id, value, fallback) {
    const select = page.querySelector('#' + id);
    const wanted = String(value || '').trim().toLowerCase();
    const known = Array.prototype.some.call(select.options, (o) => o.value === wanted);
    select.value = known ? wanted : fallback;
}

function loadConfig(page, config) {
    page.querySelector('#ScanCollections').checked = config.ScanCollections;
    page.querySelector('#ScanSeries').checked = config.ScanSeries;
    page.querySelector('#ScanPeople').checked = config.ScanPeople;
    page.querySelector('#ScanRecommendations').checked = config.ScanRecommendations;
    page.querySelector('#ScanEveryoneWatchlist').checked = config.ScanEveryoneWatchlist;
    page.querySelector('#ScanCuratedSets').checked = config.ScanCuratedSets;
    page.querySelector('#ScanTmdbLists').checked = config.ScanTmdbLists;
    page.querySelector('#AutoSeedStudios').checked = config.AutoSeedStudios;
    loadChips(page, config);
    page.querySelector('#ScanMusic').checked = config.ScanMusic;
    page.querySelector('#ScanMusicRecommendations').checked = config.ScanMusicRecommendations;
    page.querySelector('#ScanBooks').checked = config.ScanBooks;
    page.querySelector('#ScanCuratedBooks').checked = config.ScanCuratedBooks;
    page.querySelector('#ScanDiscogs').checked = config.ScanDiscogs;
    page.querySelector('#DiscogsToken').value = config.DiscogsToken || '';
    page.querySelector('#ScanMdbList').checked = config.ScanMdbList;
    page.querySelector('#MdbListApiKey').value = config.MdbListApiKey || '';
    page.querySelector('#ScanTraktLists').checked = config.ScanTraktLists;
    page.querySelector('#ScanTmdbWatchlist').checked = config.ScanTmdbWatchlist;
    page.querySelector('#ScanTmdbFavorites').checked = config.ScanTmdbFavorites;
    page.querySelector('#ScanTmdbTopRated').checked = config.ScanTmdbTopRated;
    page.querySelector('#ScanTmdbPopular').checked = config.ScanTmdbPopular;
    page.querySelector('#ScanTmdbUpcoming').checked = config.ScanTmdbUpcoming;
    page.querySelector('#ScanTmdbNowPlaying').checked = config.ScanTmdbNowPlaying;
    page.querySelector('#ScanTraktWatchlist').checked = config.ScanTraktWatchlist;
    page.querySelector('#TraktUsername').value = config.TraktUsername || '';
    page.querySelector('#ScanMdbListWatchlist').checked = config.ScanMdbListWatchlist;
    page.querySelector('#ScanDiscogsWantlist').checked = config.ScanDiscogsWantlist;
    page.querySelector('#DiscogsUsername').value = config.DiscogsUsername || '';
    page.querySelector('#ScanOpenLibraryWantToRead').checked = config.ScanOpenLibraryWantToRead;
    page.querySelector('#OpenLibraryUsername').value = config.OpenLibraryUsername || '';
    page.querySelector('#ScanImdbLists').checked = config.ScanImdbLists;
    page.querySelector('#ImdbListIds').value = config.ImdbListIds || '';
    page.querySelector('#ScanImdbPeopleLists').checked = config.ScanImdbPeopleLists;
    page.querySelector('#ScanJustWatchLists').checked = config.ScanJustWatchLists;
    page.querySelector('#ScanJustWatchLikes').checked = config.ScanJustWatchLikes;
    page.querySelector('#JustWatchToken').value = config.JustWatchToken || '';
    page.querySelector('#IncludeAvailability').checked = config.IncludeAvailability;
    page.querySelector('#AvailabilityCacheHours').value = config.AvailabilityCacheHours;
    page.querySelector('#ImageCacheEnabled').checked = config.ImageCacheEnabled;
    page.querySelector('#ImageCacheMaxMegabytes').value = config.ImageCacheMaxMegabytes;
    page.querySelector('#TraktEnabled').checked = config.TraktEnabled;
    page.querySelector('#TraktClientId').value = config.TraktClientId || '';
    page.querySelector('#TvdbApiKey').value = config.TvdbApiKey || '';
    page.querySelector('#TvdbPin').value = config.TvdbPin || '';
    page.querySelector('#ScanTvdbFavorites').checked = config.ScanTvdbFavorites;
    page.querySelector('#SearchUrlTemplate').value = config.SearchUrlTemplate || 'https://www.google.com/search?q={0}';
    page.querySelector('#MetadataCountryCode').value = config.MetadataCountryCode || '';
    page.querySelector('#MetadataLanguage').value = config.MetadataLanguage || '';
    page.querySelector('#TmdbApiKey').value = config.TmdbApiKey || '';
    page.querySelector('#WebhookUrl').value = config.WebhookUrl || '';
    page.querySelector('#DetailedApiLogging').checked = config.DetailedApiLogging;
    page.querySelector('#WebUiEnabled').checked = config.WebUiEnabled;
    setPlacement(page, 'PersonPagePlacement', config.PersonPagePlacement, config.PersonPageEnabled ? 'after:credits' : 'none');
    setPlacement(page, 'ItemPagePlacement', config.ItemPagePlacement, config.ItemPageEnabled ? 'after:similar' : 'none');
    setPlacement(page, 'StudioPagePlacement', config.StudioPagePlacement, config.StudioPageEnabled ? 'after:movies' : 'none');

    // Both home rows shared one placement, where empty or anything unknown was the bottom.
    const homeSelect = page.querySelector('#HomeWantedPlacement');
    const shared = String(config.HomeRowPlacement || '').trim().toLowerCase();
    const sharedPlacement = shared !== 'none' && Array.prototype.some.call(homeSelect.options, (o) => o.value === shared) ? shared : 'bottom';
    setPlacement(page, 'HomeDiscoverPlacement', config.HomeDiscoverPlacement, config.HomeRowEnabled ? sharedPlacement : 'none');
    setPlacement(page, 'HomeWantedPlacement', config.HomeWantedPlacement, sharedPlacement);
    page.querySelector('#WantToWatchEnabled').checked = config.WantToWatchEnabled;
    page.querySelector('#WantToWatchPlaylistEnabled').checked = config.WantToWatchPlaylistEnabled;
    page.querySelector('#WantToWatchPlaylistName').value = config.WantToWatchPlaylistName || '';
    page.querySelector('#WantToWatchRowIncludesOwned').checked = config.WantToWatchRowIncludesOwned;
    page.querySelector('#WantToWatchRemoveWatched').checked = config.WantToWatchRemoveWatched;
    page.querySelector('#WantToWatchDetailBookmark').checked = config.WantToWatchDetailBookmark;
    page.querySelector('#NotInterestedEnabled').checked = config.NotInterestedEnabled;
    page.querySelector('#HomeRowSize').value = config.HomeRowSize;
    page.querySelector('#SeerrUrl').value = config.SeerrUrl || '';
    page.querySelector('#SeerrApiKey').value = config.SeerrApiKey || '';
    page.querySelector('#RadarrUrl').value = config.RadarrUrl || '';
    page.querySelector('#RadarrApiKey').value = config.RadarrApiKey || '';
    page.querySelector('#RadarrQualityProfileId').value = config.RadarrQualityProfileId || 0;
    page.querySelector('#RadarrRootFolderPath').value = config.RadarrRootFolderPath || '';
    page.querySelector('#SonarrUrl').value = config.SonarrUrl || '';
    page.querySelector('#SonarrApiKey').value = config.SonarrApiKey || '';
    page.querySelector('#SonarrQualityProfileId').value = config.SonarrQualityProfileId || 0;
    page.querySelector('#SonarrRootFolderPath').value = config.SonarrRootFolderPath || '';
    page.querySelector('#SonarrMonitor').value = config.SonarrMonitor || 'all';
    page.querySelector('#MaxRelatedPerItem').value = config.MaxRelatedPerItem;
    page.querySelector('#MinRecommendationVotes').value = config.MinRecommendationVotes;
    page.querySelector('#PersonPageMinVotes').value = config.PersonPageMinVotes || 0;
    page.querySelector('#PersonPageMinEpisodes').value = config.PersonPageMinEpisodes || 0;
    page.querySelector('#MaxMissingEpisodesPerShow').value = config.MaxMissingEpisodesPerShow;
    page.querySelector('#MaxGapsPerCuratedSet').value = config.MaxGapsPerCuratedSet;
    page.querySelector('#MaxTmdbResultsPerSet').value = config.MaxTmdbResultsPerSet;
    page.querySelector('#MinOwnedForAutoStudio').value = config.MinOwnedForAutoStudio;
    page.querySelector('#MaxAutoStudios').value = config.MaxAutoStudios;
    page.querySelector('#MaxGapsPerDiscoverFeed').value = config.MaxGapsPerDiscoverFeed;
    page.querySelector('#MaxGapsPerCommunityList').value = config.MaxGapsPerCommunityList;
    page.querySelector('#MaxTitlesPerPersonalList').value = config.MaxTitlesPerPersonalList;
    page.querySelector('#MaxGapsPerDiscogsSet').value = config.MaxGapsPerDiscogsSet;
    page.querySelector('#MaxBooksPerAuthor').value = config.MaxBooksPerAuthor;
    page.querySelector('#MaxBooksPerSubject').value = config.MaxBooksPerSubject;
    page.querySelector('#MaxCreditsPerPerson').value = config.MaxCreditsPerPerson;
    page.querySelector('#MaxSeriesPerRun').value = config.MaxSeriesPerRun;
    page.querySelector('#MaxRecommendationSeedsPerRun').value = config.MaxRecommendationSeedsPerRun;
    page.querySelector('#MaxMusicRecommendationSeedsPerRun').value = config.MaxMusicRecommendationSeedsPerRun;
    page.querySelector('#MaxMusicArtistsPerRun').value = config.MaxMusicArtistsPerRun;
    page.querySelector('#MaxBookAuthorsPerRun').value = config.MaxBookAuthorsPerRun;
    page.querySelector('#MaxTraktPeoplePerRun').value = config.MaxTraktPeoplePerRun;
    page.querySelector('#MaxImdbPeoplePerRun').value = config.MaxImdbPeoplePerRun;
    page.querySelector('#MaxAvailabilityLookupsPerRun').value = config.MaxAvailabilityLookupsPerRun;
    page.querySelector('#MaxFilmographyPeople').value = config.MaxFilmographyPeople;
    page.querySelector('#MinFilmographyVotes').value = config.MinFilmographyVotes;
    page.querySelector('#MaxCastBillingOrder').value = config.MaxCastBillingOrder;
    bindSettingsToggle(page, 'TraktEnabled', 'TraktClientId');
    updateProviderGroups(page, config);
    // Freshly loaded values are not unsaved edits (assigning .value/.checked fires no events).
    page._settingsDirty = false;
}

function saveConfig(page, e) {
    if (e) { e.preventDefault(); }
    const form = page.querySelector('#MindTheGapsConfigForm');

    // Validate a secret only when its cross-check is on; bypass entirely when off.
    if (form.querySelector('#TraktEnabled').checked && !form.querySelector('#TraktClientId').value.trim()) {
        Dashboard.alert('Enter a Trakt client id, or turn off the Trakt cross-check.');
        return false;
    }
    Dashboard.showLoadingMsg();
    ApiClient.getPluginConfiguration(pluginId).then(function (config) {
        config.ScanCollections = form.querySelector('#ScanCollections').checked;
        config.ScanSeries = form.querySelector('#ScanSeries').checked;
        config.ScanPeople = form.querySelector('#ScanPeople').checked;
        config.ScanRecommendations = form.querySelector('#ScanRecommendations').checked;
        config.ScanEveryoneWatchlist = form.querySelector('#ScanEveryoneWatchlist').checked;
        config.ScanCuratedSets = form.querySelector('#ScanCuratedSets').checked;
        config.ScanTmdbLists = form.querySelector('#ScanTmdbLists').checked;
        config.AutoSeedStudios = form.querySelector('#AutoSeedStudios').checked;
        // The chips hold the ids; nothing else to persist for these curated sets.
        const chips = page._chipState || {};
        config.CuratedCompanyIds = chips.studio ? chips.studio.ids() : (config.CuratedCompanyIds || '');
        config.CuratedKeywordIds = chips.keyword ? chips.keyword.ids() : (config.CuratedKeywordIds || '');
        config.CuratedTmdbListIds = chips.tmdblist ? chips.tmdblist.ids() : (config.CuratedTmdbListIds || '');
        config.ScanMusic = form.querySelector('#ScanMusic').checked;
        config.ScanMusicRecommendations = form.querySelector('#ScanMusicRecommendations').checked;
        config.ScanBooks = form.querySelector('#ScanBooks').checked;
        config.ScanCuratedBooks = form.querySelector('#ScanCuratedBooks').checked;
        config.CuratedOpenLibrarySubjects = chips.openlibrarysubject ? chips.openlibrarysubject.ids() : (config.CuratedOpenLibrarySubjects || '');
        config.ScanDiscogs = form.querySelector('#ScanDiscogs').checked;
        config.DiscogsToken = form.querySelector('#DiscogsToken').value;
        config.DiscogsLabelIds = chips.label ? chips.label.ids() : (config.DiscogsLabelIds || '');
        config.ScanMdbList = form.querySelector('#ScanMdbList').checked;
        config.MdbListApiKey = form.querySelector('#MdbListApiKey').value.trim();
        config.MdbListListIds = chips.mdblist ? chips.mdblist.ids() : (config.MdbListListIds || '');
        config.MdbListPublicListIds = chips.mdblist ? chips.mdblist.publicIds() : (config.MdbListPublicListIds || '');
        config.ScanTraktLists = form.querySelector('#ScanTraktLists').checked;
        config.CuratedTraktListIds = chips.traktlist ? chips.traktlist.ids() : (config.CuratedTraktListIds || '');
        config.ScanTmdbWatchlist = form.querySelector('#ScanTmdbWatchlist').checked;
        config.ScanTmdbFavorites = form.querySelector('#ScanTmdbFavorites').checked;
        config.ScanTmdbTopRated = form.querySelector('#ScanTmdbTopRated').checked;
        config.ScanTmdbPopular = form.querySelector('#ScanTmdbPopular').checked;
        config.ScanTmdbUpcoming = form.querySelector('#ScanTmdbUpcoming').checked;
        config.ScanTmdbNowPlaying = form.querySelector('#ScanTmdbNowPlaying').checked;
        config.ScanTraktWatchlist = form.querySelector('#ScanTraktWatchlist').checked;
        config.TraktUsername = form.querySelector('#TraktUsername').value.trim();
        config.ScanMdbListWatchlist = form.querySelector('#ScanMdbListWatchlist').checked;
        config.ScanDiscogsWantlist = form.querySelector('#ScanDiscogsWantlist').checked;
        config.DiscogsUsername = form.querySelector('#DiscogsUsername').value.trim();
        config.ScanOpenLibraryWantToRead = form.querySelector('#ScanOpenLibraryWantToRead').checked;
        config.OpenLibraryUsername = form.querySelector('#OpenLibraryUsername').value.trim();
        config.ScanImdbLists = form.querySelector('#ScanImdbLists').checked;
        config.ImdbListIds = form.querySelector('#ImdbListIds').value.trim();
        config.ScanImdbPeopleLists = form.querySelector('#ScanImdbPeopleLists').checked;
        config.ScanJustWatchLists = form.querySelector('#ScanJustWatchLists').checked;
        config.ScanJustWatchLikes = form.querySelector('#ScanJustWatchLikes').checked;
        config.JustWatchToken = form.querySelector('#JustWatchToken').value.trim();
        config.IncludeAvailability = form.querySelector('#IncludeAvailability').checked;
        config.AvailabilityCacheHours = parseInt(form.querySelector('#AvailabilityCacheHours').value || '24', 10);
        config.ImageCacheEnabled = form.querySelector('#ImageCacheEnabled').checked;
        config.ImageCacheMaxMegabytes = parseInt(form.querySelector('#ImageCacheMaxMegabytes').value || '500', 10);
        config.TraktEnabled = form.querySelector('#TraktEnabled').checked;
        config.TraktClientId = form.querySelector('#TraktClientId').value;
        config.TvdbApiKey = form.querySelector('#TvdbApiKey').value;
        config.TvdbPin = form.querySelector('#TvdbPin').value.trim();
        config.ScanTvdbFavorites = form.querySelector('#ScanTvdbFavorites').checked;
        config.SearchUrlTemplate = form.querySelector('#SearchUrlTemplate').value.trim();
        config.MetadataCountryCode = form.querySelector('#MetadataCountryCode').value;
        config.MetadataLanguage = form.querySelector('#MetadataLanguage').value;
        config.TmdbApiKey = form.querySelector('#TmdbApiKey').value;
        config.WebhookUrl = form.querySelector('#WebhookUrl').value;
        config.DetailedApiLogging = form.querySelector('#DetailedApiLogging').checked;
        config.WebUiEnabled = form.querySelector('#WebUiEnabled').checked;
        config.PersonPagePlacement = form.querySelector('#PersonPagePlacement').value;
        config.ItemPagePlacement = form.querySelector('#ItemPagePlacement').value;
        config.StudioPagePlacement = form.querySelector('#StudioPagePlacement').value;
        config.HomeDiscoverPlacement = form.querySelector('#HomeDiscoverPlacement').value;
        config.HomeWantedPlacement = form.querySelector('#HomeWantedPlacement').value;
        config.WantToWatchEnabled = form.querySelector('#WantToWatchEnabled').checked;
        config.WantToWatchPlaylistEnabled = form.querySelector('#WantToWatchPlaylistEnabled').checked;
        config.WantToWatchPlaylistName = form.querySelector('#WantToWatchPlaylistName').value.trim() || 'Want to Watch';
        config.WantToWatchRowIncludesOwned = form.querySelector('#WantToWatchRowIncludesOwned').checked;
        config.WantToWatchRemoveWatched = form.querySelector('#WantToWatchRemoveWatched').checked;
        config.WantToWatchDetailBookmark = form.querySelector('#WantToWatchDetailBookmark').checked;
        config.NotInterestedEnabled = form.querySelector('#NotInterestedEnabled').checked;
        config.HomeRowSize = parseInt(form.querySelector('#HomeRowSize').value || '20', 10);
        config.SeerrUrl = form.querySelector('#SeerrUrl').value.trim();
        config.SeerrApiKey = form.querySelector('#SeerrApiKey').value.trim();
        config.RadarrUrl = form.querySelector('#RadarrUrl').value.trim();
        config.RadarrApiKey = form.querySelector('#RadarrApiKey').value.trim();
        config.RadarrQualityProfileId = parseInt(form.querySelector('#RadarrQualityProfileId').value || '0', 10);
        config.RadarrRootFolderPath = form.querySelector('#RadarrRootFolderPath').value.trim();
        config.SonarrUrl = form.querySelector('#SonarrUrl').value.trim();
        config.SonarrApiKey = form.querySelector('#SonarrApiKey').value.trim();
        config.SonarrQualityProfileId = parseInt(form.querySelector('#SonarrQualityProfileId').value || '0', 10);
        config.SonarrRootFolderPath = form.querySelector('#SonarrRootFolderPath').value.trim();
        config.SonarrMonitor = form.querySelector('#SonarrMonitor').value.trim() || 'all';
        config.MaxRelatedPerItem = parseInt(form.querySelector('#MaxRelatedPerItem').value || '20', 10);
        config.MinRecommendationVotes = parseInt(form.querySelector('#MinRecommendationVotes').value || '0', 10);
        config.PersonPageMinVotes = parseInt(form.querySelector('#PersonPageMinVotes').value || '0', 10);
        config.PersonPageMinEpisodes = parseInt(form.querySelector('#PersonPageMinEpisodes').value || '0', 10);
        config.MaxMissingEpisodesPerShow = parseInt(form.querySelector('#MaxMissingEpisodesPerShow').value || '200', 10);
        // 0 means no limit for these, so an emptied field saves the default instead.
        config.MaxGapsPerCuratedSet = parseInt(form.querySelector('#MaxGapsPerCuratedSet').value || '150', 10);
        config.MaxTmdbResultsPerSet = parseInt(form.querySelector('#MaxTmdbResultsPerSet').value || '200', 10);
        config.MinOwnedForAutoStudio = parseInt(form.querySelector('#MinOwnedForAutoStudio').value || '3', 10);
        config.MaxAutoStudios = parseInt(form.querySelector('#MaxAutoStudios').value || '20', 10);
        config.MaxGapsPerDiscoverFeed = parseInt(form.querySelector('#MaxGapsPerDiscoverFeed').value || '150', 10);
        config.MaxGapsPerCommunityList = parseInt(form.querySelector('#MaxGapsPerCommunityList').value || '200', 10);
        config.MaxTitlesPerPersonalList = parseInt(form.querySelector('#MaxTitlesPerPersonalList').value || '1000', 10);
        config.MaxGapsPerDiscogsSet = parseInt(form.querySelector('#MaxGapsPerDiscogsSet').value || '150', 10);
        config.MaxBooksPerAuthor = parseInt(form.querySelector('#MaxBooksPerAuthor').value || '20', 10);
        config.MaxBooksPerSubject = parseInt(form.querySelector('#MaxBooksPerSubject').value || '200', 10);
        config.MaxCreditsPerPerson = parseInt(form.querySelector('#MaxCreditsPerPerson').value || '100', 10);
        config.MaxSeriesPerRun = parseInt(form.querySelector('#MaxSeriesPerRun').value || '300', 10);
        config.MaxRecommendationSeedsPerRun = parseInt(form.querySelector('#MaxRecommendationSeedsPerRun').value || '200', 10);
        config.MaxMusicRecommendationSeedsPerRun = parseInt(form.querySelector('#MaxMusicRecommendationSeedsPerRun').value || '100', 10);
        config.MaxMusicArtistsPerRun = parseInt(form.querySelector('#MaxMusicArtistsPerRun').value || '200', 10);
        config.MaxBookAuthorsPerRun = parseInt(form.querySelector('#MaxBookAuthorsPerRun').value || '100', 10);
        config.MaxTraktPeoplePerRun = parseInt(form.querySelector('#MaxTraktPeoplePerRun').value || '200', 10);
        config.MaxImdbPeoplePerRun = parseInt(form.querySelector('#MaxImdbPeoplePerRun').value || '50', 10);
        config.MaxAvailabilityLookupsPerRun = parseInt(form.querySelector('#MaxAvailabilityLookupsPerRun').value || '1000', 10);
        config.MaxFilmographyPeople = parseInt(form.querySelector('#MaxFilmographyPeople').value || '1000', 10);
        config.MinFilmographyVotes = parseInt(form.querySelector('#MinFilmographyVotes').value || '0', 10);
        config.MaxCastBillingOrder = parseInt(form.querySelector('#MaxCastBillingOrder').value || '0', 10);
        return ApiClient.updatePluginConfiguration(pluginId, config).then(function (result) {
            page._settingsDirty = false;
            Dashboard.processPluginConfigurationUpdateResult(result);
        });
    }).then(function () {
        Dashboard.hideLoadingMsg();
    }).catch(function () {
        Dashboard.hideLoadingMsg();
        Dashboard.alert('Could not save the settings. Check the server logs and try again.');
    });
    return false;
}

// A type-ahead chip control over a curated-set kind ('studio' or 'keyword'). Each chip holds
// {Id, Name}: the name shows, the id is what gets saved, so the numeric id is never exposed.
// Suggestions come from the server's TheMovieDb search; wired once, populated by loadConfig.
// With publicToggle, each chip also carries a Public/Private toggle, private when added.
function setupChips(page, kind, boxId, listId, inputId, suggestId, publicToggle) {
    const box = page.querySelector('#' + boxId);
    const list = page.querySelector('#' + listId);
    const input = page.querySelector('#' + inputId);
    const suggest = page.querySelector('#' + suggestId);
    const state = { chips: [], items: [], sel: -1, seq: 0, timer: 0 };
    page._chipState = page._chipState || {};
    page._chipState[kind] = state;

    function announce(msg) { const live = page.querySelector('#cgChipLive'); if (live) { live.textContent = msg; } }
    function render() {
        list.innerHTML = state.chips.map(function (c, i) {
            const x = wrap('button', {
                type: 'button', 'class': 'cgChipX', 'data-i': i,
                'aria-label': 'Remove ' + (c.Name || ''), title: 'Remove ' + (c.Name || '')
            }, '&times;');
            const toggle = publicToggle ? wrap('button', {
                type: 'button', 'class': 'cgChipPublic', 'data-i': i, 'aria-pressed': c.Public ? 'true' : 'false',
                'aria-label': 'Public: ' + (c.Name || ''), title: 'Public lists may show on the home Discover row'
            }, c.Public ? 'Public' : 'Private') : '';
            return wrap('span', { 'class': 'cgChip', role: 'listitem' }, esc(c.Name) + toggle + x);
        }).join('');
    }
    function closeSuggest() {
        suggest.classList.remove('cgShown'); suggest.innerHTML = ''; state.items = []; state.sel = -1;
        input.setAttribute('aria-expanded', 'false'); input.removeAttribute('aria-activedescendant');
    }
    function has(id) { return state.chips.some(function (c) { return c.Id === id; }); }
    function addChip(c) {
        if (c && c.Id && !has(c.Id)) { state.chips.push({ Id: c.Id, Name: c.Name || String(c.Id) }); render(); page._settingsDirty = true; announce('Added ' + (c.Name || c.Id)); }
        input.value = ''; closeSuggest();
    }
    function removeAt(i) {
        const removed = state.chips[i];
        state.chips.splice(i, 1); render(); page._settingsDirty = true;
        if (removed) { announce('Removed ' + removed.Name); }
        input.focus();
    }
    function renderSuggest() {
        suggest.innerHTML = state.items.length
            ? state.items.map(function (it, i) {
                return h('div', {
                    'class': 'cgSuggestItem' + (i === state.sel ? ' cgSuggestSel' : ''), role: 'option',
                    id: suggestId + '-opt-' + i, 'aria-selected': i === state.sel ? 'true' : 'false', 'data-i': i
                }, it.Name).outerHTML;
            }).join('')
            : h('div', { 'class': 'cgSuggestEmpty' }, 'No matches').outerHTML;
        suggest.classList.add('cgShown');
        input.setAttribute('aria-expanded', 'true');
        input.setAttribute('aria-activedescendant', state.sel >= 0 ? (suggestId + '-opt-' + state.sel) : '');
    }
    function search() {
        const q = input.value.trim();
        if (q.length < 2) { closeSuggest(); return; }
        const mySeq = ++state.seq;
        ApiClient.ajax({ type: 'GET', url: ApiClient.getUrl('MindTheGaps/CuratedSearch', { kind: kind, query: q }), dataType: 'json' }).then(function (res) {
            if (mySeq !== state.seq) { return; } // a newer keystroke superseded this response
            state.items = (res || []).filter(function (it) { return !has(it.Id); });
            state.sel = state.items.length ? 0 : -1;
            renderSuggest();
        }, function () { closeSuggest(); });
    }

    input.addEventListener('input', function () { clearTimeout(state.timer); state.timer = setTimeout(search, 220); });
    input.addEventListener('keydown', function (e) {
        if (e.key === 'ArrowDown' && state.items.length) { state.sel = (state.sel + 1) % state.items.length; renderSuggest(); e.preventDefault(); }
        else if (e.key === 'ArrowUp' && state.items.length) { state.sel = (state.sel - 1 + state.items.length) % state.items.length; renderSuggest(); e.preventDefault(); }
        else if (e.key === 'Enter') { e.preventDefault(); if (state.sel >= 0 && state.items[state.sel]) { addChip(state.items[state.sel]); } }
        else if (e.key === 'Escape') { closeSuggest(); }
        else if (e.key === 'Backspace' && !input.value && state.chips.length) { removeAt(state.chips.length - 1); }
    });
    // A blur closes the dropdown, but after a beat so a click on a suggestion lands first.
    input.addEventListener('blur', function () { setTimeout(closeSuggest, 150); });
    suggest.addEventListener('mousedown', function (e) {
        const el = e.target.closest('.cgSuggestItem');
        if (el) { e.preventDefault(); addChip(state.items[parseInt(el.getAttribute('data-i'), 10)]); }
    });
    list.addEventListener('click', function (e) {
        const x = e.target.closest('.cgChipX');
        if (x) { removeAt(parseInt(x.getAttribute('data-i'), 10)); return; }
        const p = e.target.closest('.cgChipPublic');
        if (p) {
            const i = parseInt(p.getAttribute('data-i'), 10);
            const c = state.chips[i];
            if (!c) { return; }
            c.Public = !c.Public; render(); page._settingsDirty = true;
            announce((c.Name || c.Id) + (c.Public ? ' is public' : ' is private'));
            const again = list.querySelector('.cgChipPublic[data-i="' + i + '"]');
            if (again) { again.focus(); }
        }
    });
    box.addEventListener('click', function (e) { if (e.target === box || e.target === list) { input.focus(); } });

    state.set = function (chips, publicIds) {
        const seen = {};
        const pub = {};
        String(publicIds || '').split(',').forEach(function (s) { if (s.trim()) { pub[s.trim()] = 1; } });
        state.chips = [];
        (chips || []).forEach(function (c) {
            const k = String(c.Id);
            if (c.Id && !seen[k]) { seen[k] = 1; state.chips.push({ Id: c.Id, Name: c.Name || k, Public: !!pub[k] }); }
        });
        render();
    };
    state.ids = function () { return state.chips.map(function (c) { return c.Id; }).join(','); };
    state.publicIds = function () { return state.chips.filter(function (c) { return c.Public; }).map(function (c) { return c.Id; }).join(','); };
    return state;
}

// Extracts a TMDB list id from a pasted token: a bare positive numeric id, or a themoviedb.org/list/{id}
// URL (with or without a scheme, a www host, a name slug, or a query) - the same shapes
// TmdbListInput.ParseId accepts server-side. Null when the token holds neither.
function parseTmdbListToken(token) {
    const trimmed = (token || '').trim();
    if (/^[1-9]\d*$/.test(trimmed)) { return trimmed; }
    const m = trimmed.match(/\/list\/(\d+)/i);
    return m ? m[1] : null;
}

// A paste-and-confirm chip for a kind with no name search (TMDB has none for lists): typing a token and
// pressing Enter parses it (parseToken), adds it as a chip immediately with the id as a placeholder name,
// then resolves the real name through CuratedResolve (which also confirms the list exists) once it answers.
// Shares the chip render/remove/state shape setupChips uses, so loadChips/saveConfig can treat every kind
// the same way regardless of which of the two set it up.
function setupPasteChip(page, kind, boxId, listId, inputId, parseToken) {
    const box = page.querySelector('#' + boxId);
    const list = page.querySelector('#' + listId);
    const input = page.querySelector('#' + inputId);
    const state = { chips: [] };
    page._chipState = page._chipState || {};
    page._chipState[kind] = state;

    function announce(msg) { const live = page.querySelector('#cgChipLive'); if (live) { live.textContent = msg; } }
    function render() {
        list.innerHTML = state.chips.map(function (c, i) {
            const x = wrap('button', {
                type: 'button', 'class': 'cgChipX', 'data-i': i,
                'aria-label': 'Remove ' + (c.Name || ''), title: 'Remove ' + (c.Name || '')
            }, '&times;');
            return wrap('span', { 'class': 'cgChip', role: 'listitem' }, esc(c.Name) + x);
        }).join('');
    }
    function has(id) { return state.chips.some(function (c) { return c.Id === id; }); }
    function removeAt(i) {
        const removed = state.chips[i];
        state.chips.splice(i, 1); render(); page._settingsDirty = true;
        if (removed) { announce('Removed ' + removed.Name); }
        input.focus();
    }
    function addFromInput() {
        const id = parseToken(input.value);
        if (!id) { announce('Not a valid id or URL.'); return; }
        input.value = '';
        if (has(id)) { return; }

        state.chips.push({ Id: id, Name: id });
        render();
        page._settingsDirty = true;
        announce('Added ' + id);
        ApiClient.ajax({ type: 'GET', url: ApiClient.getUrl('MindTheGaps/CuratedResolve', { kind: kind, ids: id }), dataType: 'json' })
            .then(function (res) {
                const name = res && res[0] && res[0].Name;
                const chip = name && state.chips.find(function (c) { return c.Id === id; });
                if (chip) { chip.Name = name; render(); }
            }, function () { });
    }

    input.addEventListener('keydown', function (e) {
        if (e.key === 'Enter') { e.preventDefault(); addFromInput(); }
        else if (e.key === 'Backspace' && !input.value && state.chips.length) { removeAt(state.chips.length - 1); }
    });
    list.addEventListener('click', function (e) {
        const x = e.target.closest('.cgChipX');
        if (x) { removeAt(parseInt(x.getAttribute('data-i'), 10)); }
    });
    box.addEventListener('click', function (e) { if (e.target === box || e.target === list) { input.focus(); } });

    state.set = function (chips) {
        const seen = {};
        state.chips = [];
        (chips || []).forEach(function (c) {
            const k = String(c.Id);
            if (c.Id && !seen[k]) { seen[k] = 1; state.chips.push({ Id: c.Id, Name: c.Name || k }); }
        });
        render();
    };
    state.ids = function () { return state.chips.map(function (c) { return c.Id; }).join(','); };
    return state;
}

// Populate the studio/keyword chips from the saved config: resolve the stored ids to display
// names server-side, then hand them to the chip controls.
function loadChips(page, config) {
    const resolve = function (kind, ids, publicIds) {
        const st = page._chipState && page._chipState[kind];
        if (!st) { return; }
        st.set([]);
        if (!ids) { return; }
        ApiClient.ajax({ type: 'GET', url: ApiClient.getUrl('MindTheGaps/CuratedResolve', { kind: kind, ids: ids }), dataType: 'json' })
            .then(function (res) { st.set(res || [], publicIds); }, function () { });
    };
    resolve('studio', config.CuratedCompanyIds || '');
    resolve('keyword', config.CuratedKeywordIds || '');
    resolve('label', config.DiscogsLabelIds || '');
    resolve('mdblist', config.MdbListListIds || '', config.MdbListPublicListIds || '');
    resolve('tmdblist', config.CuratedTmdbListIds || '');
    resolve('traktlist', config.CuratedTraktListIds || '');
    resolve('openlibrarysubject', config.CuratedOpenLibrarySubjects || '');
}

// The TMDB account connect flow. Two steps, because TMDB has the user approve a request token in their own
// browser; the approval URL carries no redirect, so nothing calls back into this server.
function setupTmdbAccount(page) {
    const status = page.querySelector('#cgTmdbAccountStatus');
    const connect = page.querySelector('#cgTmdbConnect');
    const finish = page.querySelector('#cgTmdbFinish');
    const disconnect = page.querySelector('#cgTmdbDisconnect');
    let pendingToken = null;

    function show(s) {
        const connected = s && s.Connected;
        status.textContent = connected
            ? 'Connected as ' + s.Username + '.'
            : (s && s.Message ? s.Message : 'Not connected.');
        connect.style.display = connected ? 'none' : '';
        connect.disabled = !(s && s.CanConnect);
        disconnect.style.display = connected ? '' : 'none';
        finish.style.display = pendingToken && !connected ? '' : 'none';
    }
    function refresh() {
        ApiClient.ajax({ type: 'GET', url: ApiClient.getUrl('MindTheGaps/Tmdb/AccountStatus'), dataType: 'json' })
            .then(show, function () { status.textContent = 'Could not read the TMDB account status.'; });
    }
    function post(path, body) {
        return ApiClient.ajax({
            type: 'POST', url: ApiClient.getUrl(path), dataType: 'json',
            contentType: 'application/json', data: body ? JSON.stringify(body) : null
        });
    }

    connect.addEventListener('click', function () {
        // The key is read server-side from the saved config, so an unsaved edit would connect with the old
        // one. Saving first is less surprising than a confusing failure.
        if (page._settingsDirty) { Dashboard.alert('Save your settings first, so TMDB sees the API key you just entered.'); return; }
        post('MindTheGaps/Tmdb/AccountConnect').then(function (start) {
            pendingToken = start.RequestToken;
            window.open(start.ApprovalUrl, '_blank', 'noopener');
            status.textContent = 'Approve the plugin in the tab that just opened, then click "I approved it, finish".';
            finish.style.display = '';
        }, function () { status.textContent = 'TMDB refused to start the connection. Check your API key.'; });
    });
    finish.addEventListener('click', function () {
        if (!pendingToken) { return; }
        post('MindTheGaps/Tmdb/AccountFinish', { RequestToken: pendingToken }).then(function (s) {
            pendingToken = null;
            show(s);
        }, function () { status.textContent = 'TMDB has not seen the approval yet. Approve it, then click finish again.'; });
    });
    disconnect.addEventListener('click', function () {
        post('MindTheGaps/Tmdb/AccountDisconnect').then(function (s) { pendingToken = null; show(s); }, function () { });
    });

    page._refreshTmdbAccount = refresh;
}

function bindSettings(page) {
    // Any edit to a settings field marks the form dirty, so closing it can warn about unsaved
    // changes. loadConfig/save reset the flag; programmatic value assignment fires no events.
    const markDirty = function () { page._settingsDirty = true; };
    page.querySelector('#MindTheGapsConfigForm').addEventListener('input', markDirty);
    page.querySelector('#MindTheGapsConfigForm').addEventListener('change', markDirty);
    page.querySelector('#TraktEnabled').addEventListener('change', function () { bindSettingsToggle(page, 'TraktEnabled', 'TraktClientId'); });
    page.querySelector('#cgSettingsSearch').addEventListener('input', function () { filterSettings(page, this.value); });
    setupChips(page, 'studio', 'cgStudioBox', 'cgStudioChips', 'cgStudioInput', 'cgStudioSuggest');
    setupChips(page, 'keyword', 'cgKeywordBox', 'cgKeywordChips', 'cgKeywordInput', 'cgKeywordSuggest');
    setupChips(page, 'label', 'cgLabelBox', 'cgLabelChips', 'cgLabelInput', 'cgLabelSuggest');
    setupChips(page, 'mdblist', 'cgMdbListBox', 'cgMdbListChips', 'cgMdbListInput', 'cgMdbListSuggest', true);
    setupChips(page, 'traktlist', 'cgTraktListBox', 'cgTraktListChips', 'cgTraktListInput', 'cgTraktListSuggest');
    setupChips(page, 'openlibrarysubject', 'cgOpenLibrarySubjectBox', 'cgOpenLibrarySubjectChips', 'cgOpenLibrarySubjectInput', 'cgOpenLibrarySubjectSuggest');
    setupPasteChip(page, 'tmdblist', 'cgTmdbListBox', 'cgTmdbListChips', 'cgTmdbListInput', parseTmdbListToken);
    setupTmdbAccount(page);
    bindScrollTop(page);
    linkDescriptions(page);
    page.querySelector('#MindTheGapsConfigForm').addEventListener('click', function (e) {
        const toggle = e.target.closest('.cgSectionToggle');
        if (toggle) { setSectionOpen(toggle.closest('.cgSection'), toggle.getAttribute('aria-expanded') !== 'true'); }
    });
    // Reveal/hide a secret field. The inputs are type=text masked by the cgSecret CSS class, not
    // type=password, so the browser never treats the settings form as a login and never offers to
    // save the keys. Reveal toggles the mask rather than the input type.
    const revealBtns = page.querySelectorAll('.cgReveal');
    for (let rb = 0; rb < revealBtns.length; rb++) {
        labelRevealButton(page, revealBtns[rb]);
        revealBtns[rb].addEventListener('click', function () {
            const input = page.querySelector('#' + this.getAttribute('data-target'));
            if (!input) { return; }
            const shown = input.classList.toggle('cgSecretShown');
            this.setAttribute('aria-pressed', shown ? 'true' : 'false');
            const span = this.querySelector('span');
            if (span) { span.textContent = shown ? 'Hide' : 'Show'; }
        });
    }
    // Bind the save to the live form (per page show), so the native form never GET-submits
    // (which would leak API keys into the URL).
    page.querySelector('#MindTheGapsConfigForm').addEventListener('submit', function (e) { saveConfig(page, e); });
}
document.querySelector('#MindTheGapsSettingsPage').addEventListener('pageshow', function () {
    const page = this;
    // Jellyfin keeps the page element and re-fires pageshow on every navigation, so bind once or the
    // listeners stack and a delegated handler fires N times. The config is re-read on every show.
    if (!page._cgBound) {
        page._cgBound = true;
        bindSettings(page);
        page.querySelector('#cgBackToReport').addEventListener('click', function () {
            // Leaving with unsaved edits: warn before discarding.
            if (page._settingsDirty && !window.confirm('You have unsaved settings changes that will be lost. Click Cancel to go back and Save, or OK to discard them.')) {
                return;
            }
            page._settingsDirty = false;
            Dashboard.navigate('configurationpage?name=MindTheGaps');
        });
    }
    Dashboard.showLoadingMsg();
    ApiClient.getPluginConfiguration(pluginId).then(function (config) {
        loadConfig(page, config);
        if (page._refreshTmdbAccount) { page._refreshTmdbAccount(); }
        Dashboard.hideLoadingMsg();
    }).catch(function () {
        Dashboard.hideLoadingMsg();
        Dashboard.alert('Could not load the settings. Check the server logs and reload the page.');
    });
});
