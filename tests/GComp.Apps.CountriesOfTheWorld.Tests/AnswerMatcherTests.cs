using GComp.Apps.CountriesOfTheWorld.Game;

namespace GComp.Apps.CountriesOfTheWorld.Tests;

public class AnswerMatcherTests
{
    private static bool Matches(GameMode mode, string code, string input)
    {
        var info = TestData.Mode(mode);
        var target = TestData.Country(code);
        return AnswerMatcher.IsMatch(
            input,
            info.AcceptedAnswers(target),
            TestData.Catalog.Countries.Where(c => c != target).SelectMany(info.AcceptedAnswers));
    }

    [Theory]
    [InlineData("AT", "österreich")]
    [InlineData("AT", "Oesterreich")]
    [InlineData("AT", "Osterreich")]
    [InlineData("AT", "Östereich")]
    [InlineData("US", " vereinigte staaten ")]
    [InlineData("LC", "Sankt Lucia")]
    [InlineData("CI", "Cote d'Ivoire")]
    [InlineData("BY", "Weissrussland")]
    [InlineData("NR", "Nauru")]
    [InlineData("KG", "Kirgistan")]
    public void Accepts_country_spellings(string code, string input) =>
        Assert.True(Matches(GameMode.CountryByOutline, code, input));

    [Theory]
    [InlineData("GM", "Sambia")]
    [InlineData("IR", "Irak")]
    [InlineData("NE", "Nigeria")]
    [InlineData("SK", "Slowenien")]
    [InlineData("CD", "Kongo")]
    [InlineData("ML", "Malo")]
    [InlineData("AT", "")]
    [InlineData("AT", "?!")]
    public void Rejects_other_countries_and_empty_input(string code, string input) =>
        Assert.False(Matches(GameMode.CountryByOutline, code, input));

    [Theory]
    [InlineData("MD", "Chisinau")]
    [InlineData("UA", "Kiew")]
    [InlineData("US", "Washington DC")]
    [InlineData("TO", "Nuku'alofa")]
    [InlineData("AG", "Saint Johns")]
    [InlineData("BO", "La Paz")]
    public void Accepts_capital_spellings(string code, string input) =>
        Assert.True(Matches(GameMode.CapitalOfCountry, code, input));

    [Fact]
    public void Every_official_answer_is_accepted() =>
        Assert.All(GameModeInfo.All, mode => Assert.All(TestData.Catalog.Countries,
            c => Assert.All(mode.AcceptedAnswers(c), text => Assert.True(Matches(mode.Mode, c.Code, text), text))));
}
