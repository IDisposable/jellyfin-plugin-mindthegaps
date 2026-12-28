using System;
using System.Collections.Generic;
using System.Linq;
using Jellyfin.Plugin.MindTheGaps.Configuration;
using Jellyfin.Plugin.MindTheGaps.Gaps;
using Jellyfin.Plugin.MindTheGaps.Gaps.Sources.Trakt;
using Jellyfin.Plugin.MindTheGaps.Services.Trakt;
using Xunit;

namespace Jellyfin.Plugin.MindTheGaps.Tests;

public class GapScanLimitsTests
{
    [Fact]
    public void ACuratedSetIsCappedAt150ByDefault()
        => Assert.Equal(150, new PluginConfiguration().MaxGapsPerCuratedSet);

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1006, 1006)]
    [InlineData(0, int.MaxValue)]
    [InlineData(-5, int.MaxValue)]
    public void OrNoLimit_ZeroOrLessIsNoLimit(int configured, int expected)
        => Assert.Equal(expected, GapScanLimits.OrNoLimit(configured));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(20, 1)]
    [InlineData(21, 2)]
    [InlineData(200, 10)]
    [InlineData(10000, 500)]
    [InlineData(100000, 500)]
    [InlineData(0, 500)]
    public void TmdbPages_CoversTheResults_AndStopsAtTheLastPageTmdbServes(int results, int expected)
        => Assert.Equal(expected, GapScanLimits.TmdbPages(new PluginConfiguration { MaxTmdbResultsPerSet = results }));

    [Theory]
    [InlineData(1500, 1500)]
    [InlineData(0, GapScanLimits.PersonalListCeiling)]
    [InlineData(int.MaxValue, GapScanLimits.PersonalListCeiling)]
    public void PersonalList_NeverPassesTheCeiling(int configured, int expected)
        => Assert.Equal(expected, GapScanLimits.PersonalList(new PluginConfiguration { MaxTitlesPerPersonalList = configured }));

    [Theory]
    [InlineData(200, 200)]
    [InlineData(0, GapScanLimits.BookSubjectCeiling)]
    [InlineData(2000, GapScanLimits.BookSubjectCeiling)]
    public void BookSubject_NeverAsksForMoreThanOpenLibraryReturns(int configured, int expected)
        => Assert.Equal(expected, GapScanLimits.BookSubject(new PluginConfiguration { MaxBooksPerSubject = configured }));

    [Fact]
    public void TheDefaultCreditCapMatchesTheMappers()
        => Assert.Equal(GapScanLimits.MaxCreditsPerPerson, new PluginConfiguration().MaxCreditsPerPerson);

    [Fact]
    public void TraktFilmography_StopsAtTheCreditCap_AcrossCastAndCrew()
    {
        var credits = new TraktPersonMovieCredits
        {
            Cast = [Cast(1), Cast(2)],
            Crew = new TraktCrew { Directing = [Crew(3), Crew(4)] }
        };
        var nothingOwned = new OwnershipIndex(new HashSet<string>(StringComparer.Ordinal));

        Assert.Equal(3, TraktFilmographyMapper.Build(credits, "person-id", "Someone", nothingOwned, 3).Count());
        Assert.Equal(4, TraktFilmographyMapper.Build(credits, "person-id", "Someone", nothingOwned, int.MaxValue).Count());
    }

    private static TraktMovie Movie(int id)
        => new() { Title = "Movie", Ids = new TraktIds { Tmdb = id } };

    private static TraktMovieCastCredit Cast(int id) => new() { Movie = Movie(id) };

    private static TraktMovieCrewCredit Crew(int id) => new() { Movie = Movie(id) };
}
