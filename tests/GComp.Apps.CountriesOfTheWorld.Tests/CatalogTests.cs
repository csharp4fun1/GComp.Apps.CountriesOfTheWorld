using GComp.Apps.CountriesOfTheWorld.Game;

namespace GComp.Apps.CountriesOfTheWorld.Tests;

public class CatalogTests
{
    private static readonly CountryCatalog Catalog = TestData.Catalog;

    [Fact]
    public void Contains_197_countries_with_unique_codes_names_and_capitals()
    {
        Assert.Equal(197, Catalog.Countries.Count);
        Assert.Equal(197, Catalog.Countries.DistinctBy(c => c.Code).Count());
        Assert.Equal(197, Catalog.Countries.DistinctBy(c => c.Name).Count());
        Assert.Equal(197, Catalog.Countries.DistinctBy(c => c.Capital).Count());
    }

    [Fact]
    public void Every_country_has_a_flag() =>
        Assert.All(Catalog.Countries, c => Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, c.FlagUrl)), c.Name));

    [Fact]
    public void Only_countries_without_recognizable_shape_lack_an_outline() =>
        Assert.Equal(
            ["FM", "KI", "MC", "MH", "MV", "NR", "PW", "SM", "TO", "TV", "VA"],
            Catalog.Countries.Where(c => Catalog.OutlineOf(c) is null).Select(c => c.Code).Order());

    [Fact]
    public void Capital_questions_never_contain_their_own_answer() =>
        Assert.All(Catalog.PlayableIn(GameMode.CapitalOfCountry), c => Assert.NotEqual(c.Name, c.Capital));
}
