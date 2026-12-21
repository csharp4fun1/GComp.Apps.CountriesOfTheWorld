using GComp.Apps.CountriesOfTheWorld.Game;

namespace GComp.Apps.CountriesOfTheWorld.Tests;

public class FlagTests
{
    private static readonly CountryCatalog Catalog = TestData.Catalog;

    private static FlagSpec Flag(string code) => Catalog.FlagOf(TestData.Country(code))!;

    private static Emblem Emblem(string code) => Catalog.Emblems.Single(e => e.Code == code);

    [Fact]
    public void Every_flag_can_be_built_with_the_offered_layouts() =>
        Assert.All(Catalog.PlayableIn(GameMode.BuildFlag), country =>
        {
            var flag = Catalog.FlagOf(country)!;
            var (min, max) = flag.Layout == FlagLayout.Plain ? (1, 1) : (2, 5);
            Assert.InRange(flag.Colors.Count, min, max);
        });

    [Fact]
    public void Every_emblem_has_an_image() =>
        Assert.All(Catalog.Emblems, e => Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, e.Url)), e.Code));

    [Fact]
    public void Every_question_offers_the_right_emblem_once_among_distinct_ones()
    {
        var factory = new RoundFactory(Catalog, new Random(1));
        var round = factory.Create(TestData.Mode(GameMode.BuildFlag), new RoundSettings(), Catalog.PlayableIn(GameMode.BuildFlag));
        Assert.All(round.Questions, q =>
        {
            Assert.Equal(5, q.Emblems.DistinctBy(e => e.Name).Count());
            Assert.Equal(q.Flag!.Emblem is null ? 0 : 1, q.Emblems.Count(e => e.Name == q.Flag.Emblem));
        });
    }

    [Fact]
    public void Checks_each_part_separately()
    {
        FlagColor[] austria = [FlagColor.Red, FlagColor.White, FlagColor.Red];
        Assert.True(Flag("AT").Check(new(FlagLayout.Stripes, austria, null)).IsCorrect);
        Assert.Equal(new FlagCheck(false, false, true), Flag("AT").Check(new(FlagLayout.Columns, austria, null)));
        Assert.Equal(new FlagCheck(true, false, true), Flag("AT").Check(new(FlagLayout.Stripes, [FlagColor.Red, FlagColor.White, FlagColor.Black], null)));
        Assert.Equal(new FlagCheck(true, true, false), Flag("AT").Check(new(FlagLayout.Stripes, austria, Emblem("CA"))));
    }

    [Fact]
    public void Identical_looking_emblems_are_interchangeable() =>
        Assert.True(Flag("VN").Check(new(FlagLayout.Plain, [FlagColor.Red], Emblem("CM"))).IsCorrect);

    [Fact]
    public void In_between_blues_accept_both_but_clear_ones_do_not()
    {
        Assert.True(Flag("EE").Check(new(FlagLayout.Stripes, [FlagColor.LightBlue, FlagColor.Black, FlagColor.White], null)).IsCorrect);
        Assert.False(Flag("NL").Check(new(FlagLayout.Stripes, [FlagColor.Red, FlagColor.White, FlagColor.LightBlue], null)).Colors);
        Assert.False(Flag("LU").Check(new(FlagLayout.Stripes, [FlagColor.Red, FlagColor.White, FlagColor.Blue], null)).Colors);
    }
}
