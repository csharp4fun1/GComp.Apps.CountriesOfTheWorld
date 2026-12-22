using GComp.Apps.CountriesOfTheWorld.Game;

namespace GComp.Apps.CountriesOfTheWorld.Tests;

public class RoundTests
{
    private static readonly HashSet<string> NothingKnown = [];

    private static RoundFactory Factory(int seed = 1) => new(TestData.Catalog, new Random(seed));

    public static TheoryData<GameMode, Continent?, Difficulty> AllSettings()
    {
        var data = new TheoryData<GameMode, Continent?, Difficulty>();
        foreach (var mode in Enum.GetValues<GameMode>().Where(m => m != GameMode.BuildFlag))
            foreach (var continent in Enum.GetValues<Continent>().Cast<Continent?>().Prepend(null))
                foreach (var difficulty in Enum.GetValues<Difficulty>())
                    data.Add(mode, continent, difficulty);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllSettings))]
    public void Every_question_has_four_options_and_exactly_one_right_answer(GameMode mode, Continent? continent, Difficulty difficulty)
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var round = Factory(seed).Create(TestData.Mode(mode), new RoundSettings(continent, difficulty), NothingKnown);

            // Ozeanien hat weniger als zehn Länder mit erkennbarem Umriss.
            var expected = mode == GameMode.CountryByOutline && continent == Continent.Oceania ? 7 : 10;
            Assert.Equal(expected, round.Questions.Count);
            Assert.Equal(expected, round.Questions.DistinctBy(q => q.Target.Code).Count());
            Assert.All(round.Questions, q =>
            {
                Assert.True(continent is null || q.Target.Continent == continent);
                Assert.Equal(4, q.Options.Distinct().Count());
                Assert.Single(q.Options, o => o == q.Target);
                Assert.DoesNotContain(q.Options, o => o != q.Target && CountryCatalog.IsAmbiguous(mode, q.Target, o));
            });
        }
    }

    [Fact]
    public void Easy_world_rounds_stay_with_well_known_countries()
    {
        var round = Factory().Create(TestData.Mode(GameMode.CountryByFlag), new RoundSettings(), NothingKnown);
        Assert.All(round.Questions, q => Assert.Equal(Difficulty.Easy, q.Target.Difficulty));
    }

    [Fact]
    public void Unknown_countries_come_up_more_often()
    {
        var known = TestData.Catalog.Countries.Where((_, i) => i % 2 == 0).Select(c => c.Code).ToHashSet();
        var factory = Factory();
        var targets = Enumerable.Range(0, 300)
            .SelectMany(_ => factory.Create(TestData.Mode(GameMode.CountryByFlag), new RoundSettings(Difficulty: Difficulty.Hard), known).Questions)
            .ToList();
        var unknownShare = targets.Count(q => !known.Contains(q.Target.Code)) / (double)targets.Count;
        Assert.InRange(unknownShare, 0.65, 0.85);
    }

    [Fact]
    public void Counts_answers_and_collects_mistakes()
    {
        var round = Factory().Create(TestData.Mode(GameMode.CapitalOfCountry), new RoundSettings(),
            [TestData.Country("AT"), TestData.Country("TH")]);

        var first = round.Current.Target;
        Assert.True(round.Choose(first).IsCorrect);
        Assert.Throws<InvalidOperationException>(() => round.Choose(first));
        round.Next();
        Assert.Throws<InvalidOperationException>(round.Next);

        var second = round.Current.Target;
        Assert.False(round.Type("Atlantis").IsCorrect);
        round.Next();

        Assert.True(round.IsFinished);
        Assert.Equal(1, round.CorrectCount);
        Assert.Equal([second], round.Missed);
    }

    [Fact]
    public void Typing_the_name_of_a_lookalike_flag_counts()
    {
        var round = Factory().Create(TestData.Mode(GameMode.CountryByFlag), new RoundSettings(), [TestData.Country("TD")]);
        Assert.True(round.Type("Rumänien").IsCorrect);
    }
}
