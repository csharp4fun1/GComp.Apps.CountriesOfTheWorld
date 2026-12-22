using GComp.Apps.CountriesOfTheWorld.Game;

namespace GComp.Apps.CountriesOfTheWorld.Tests;

public class TournamentTests
{
    private static Round Create(TournamentLevel level, int seed) =>
        new RoundFactory(TestData.Catalog, new Random(seed)).Create(TournamentInfo.All.Single(t => t.Level == level));

    private static IEnumerable<Round> Many(TournamentLevel level) => Enumerable.Range(0, 100).Select(seed => Create(level, seed));

    public static TheoryData<TournamentLevel> Levels() => new(Enum.GetValues<TournamentLevel>());

    [Theory]
    [MemberData(nameof(Levels))]
    public void Has_ten_tasks_about_different_countries_with_one_right_answer_each(TournamentLevel level) =>
        Assert.All(Many(level), round =>
        {
            Assert.Equal(10, round.Questions.Count);
            Assert.Equal(10, round.Questions.DistinctBy(q => q.Target.Code).Count());
            Assert.All(round.Questions.Where(q => q.Mode.Mode != GameMode.BuildFlag), q =>
            {
                Assert.Contains(q.Target, TestData.Catalog.PlayableIn(q.Mode.Mode));
                Assert.Equal(4, q.Options.Distinct().Count());
                Assert.Single(q.Options, o => o == q.Target);
                Assert.DoesNotContain(q.Options, o => o != q.Target && CountryCatalog.IsAmbiguous(q.Mode.Mode, q.Target, o));
            });
        });

    [Fact]
    public void Baby_level_shows_flags_and_outlines_of_famous_mostly_european_countries() =>
        Assert.All(Many(TournamentLevel.Baby), round =>
        {
            Assert.False(round.Typing);
            Assert.Equal(5, round.Questions.Count(q => q.Mode.Mode == GameMode.CountryByFlag));
            Assert.Equal(5, round.Questions.Count(q => q.Mode.Mode == GameMode.CountryByOutline));
            Assert.Equal(8, round.Questions.Count(q => q.Target.Continent == Continent.Europe));
            Assert.All(round.Questions.SelectMany(q => q.Options), c => Assert.Equal(Difficulty.Easy, c.Difficulty));
        });

    [Theory]
    [InlineData(TournamentLevel.Easy, Difficulty.Easy)]
    [InlineData(TournamentLevel.Medium, Difficulty.Medium)]
    [InlineData(TournamentLevel.Hard, Difficulty.Hard)]
    [InlineData(TournamentLevel.Hero, Difficulty.Hard)]
    public void Asks_only_for_countries_of_its_difficulty(TournamentLevel level, Difficulty difficulty) =>
        Assert.All(Many(level).SelectMany(r => r.Questions), q => Assert.Equal(difficulty, q.Target.Difficulty));

    [Fact]
    public void Hero_level_has_two_typed_or_built_tasks_of_every_mode() =>
        Assert.All(Many(TournamentLevel.Hero), round =>
        {
            Assert.True(round.Typing);
            Assert.All(Enum.GetValues<GameMode>(), mode => Assert.Equal(2, round.Questions.Count(q => q.Mode.Mode == mode)));
        });

    [Fact]
    public void Keeps_every_answer_for_the_summary()
    {
        var round = Create(TournamentLevel.Hero, 1);
        while (!round.IsFinished)
        {
            var question = round.Current;
            if (question.Flag is { } flag)
            {
                var emblem = question.Emblems.FirstOrDefault(e => e.Name == flag.Emblem);
                Assert.True(round.Build(new FlagDesign(flag.Layout, flag.Colors, emblem)).IsCorrect);
            }
            else if (round.Index % 2 == 0) Assert.True(round.Type(question.Mode.AnswerText(question.Target)).IsCorrect);
            else Assert.False(round.Type("Atlantis").IsCorrect);
            round.Next();
        }

        Assert.Equal(round.Questions, round.Answers.Select(a => a.Question));
        Assert.All(round.Answers, a => Assert.True(a.Question.Flag is null ? a.Given is not null : a.Design is not null && a.Check is not null));
        Assert.Equal(round.Answers.Count(a => a.IsCorrect), round.CorrectCount);
    }
}
