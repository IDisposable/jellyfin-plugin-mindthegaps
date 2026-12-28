using Jellyfin.Plugin.MindTheGaps.Configuration;
using Jellyfin.Plugin.MindTheGaps.Gaps.Sources.Tmdb;
using Xunit;

namespace Jellyfin.Plugin.MindTheGaps.Tests;

public class CuratedSetGapSourceTests
{
    [Fact]
    public void GapCap_DefaultsTo150()
        => Assert.Equal(150, CuratedSetGapSource.GapCap(new PluginConfiguration()));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1006, 1006)]
    [InlineData(0, int.MaxValue)]
    [InlineData(-5, int.MaxValue)]
    public void GapCap_UsesConfig_ZeroOrLessIsNoLimit(int configured, int expected)
        => Assert.Equal(expected, CuratedSetGapSource.GapCap(new PluginConfiguration { MaxGapsPerCuratedSet = configured }));
}
