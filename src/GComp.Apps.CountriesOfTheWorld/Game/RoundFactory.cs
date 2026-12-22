namespace GComp.Apps.CountriesOfTheWorld.Game;

public sealed class RoundFactory(CountryCatalog catalog, Random random)
{
    public const int QuestionsPerRound = 10;
    public const int OptionsPerQuestion = 4;

    /// <summary>Ohne "Kein Emblem", das immer dabei ist.</summary>
    public const int EmblemsPerQuestion = 5;

    /// <summary>Länder, die noch nicht gewusst wurden, kommen so viel wahrscheinlicher dran.</summary>
    private const double UnknownWeight = 3;

    public Round Create(GameModeInfo mode, RoundSettings settings, IReadOnlySet<string> known)
    {
        var targets = Pool(mode.Mode, settings)
            .OrderByDescending(c => Math.Pow(random.NextDouble(), known.Contains(c.Code) ? 1 : 1 / UnknownWeight))
            .Take(QuestionsPerRound)
            .ToList();
        return Create(mode, settings, targets);
    }

    /// <summary>Eine Runde aus genau diesen Ländern, zum Beispiel den Fehlern der letzten Runde.</summary>
    public Round Create(GameModeInfo mode, RoundSettings settings, IEnumerable<Country> targets)
    {
        var questions = Shuffle(targets)
            .Select(t => CreateQuestion(mode, t, settings.Difficulty))
            .ToList();
        return new Round(questions, catalog.Countries, settings.Typing);
    }

    /// <summary>Ein Turnier mit gemischten Aufgaben. Jedes Land kommt höchstens einmal vor.</summary>
    public Round Create(TournamentInfo tournament)
    {
        var used = new HashSet<Country>();
        var questions = new List<Question>();
        foreach (var tasks in tournament.Tasks)
        {
            var mode = GameModeInfo.All.First(m => m.Mode == tasks.Mode);
            var targets = Shuffle(catalog.PlayableIn(tasks.Mode).Where(c => tasks.Fits(c) && !used.Contains(c))).Take(tasks.Count);
            foreach (var target in targets)
            {
                used.Add(target);
                questions.Add(CreateQuestion(mode, target, target.Difficulty, tournament.WrongAnswers));
            }
        }
        return new Round(Shuffle(questions), catalog.Countries, tournament.Typing);
    }

    private Question CreateQuestion(GameModeInfo mode, Country target, Difficulty difficulty, Func<Country, bool>? wrongAnswers = null) =>
        mode.Mode == GameMode.BuildFlag
            ? BuildQuestion(mode, target)
            : new Question(mode, target, OptionsFor(mode.Mode, difficulty, target, wrongAnswers));

    /// <summary>
    /// Länder der gewählten Schwierigkeit und aller leichteren. Reicht das nicht für eine Runde
    /// (Ozeanien hat nur zwei leichte), kommt die nächste Stufe dazu.
    /// </summary>
    private List<Country> Pool(GameMode mode, RoundSettings settings)
    {
        var candidates = catalog.PlayableIn(mode)
            .Where(c => settings.Continent is null || c.Continent == settings.Continent)
            .ToList();

        var level = settings.Difficulty;
        while (level < Difficulty.Hard && candidates.Count(c => c.Difficulty <= level) < QuestionsPerRound) level++;
        return candidates.Where(c => c.Difficulty <= level).ToList();
    }

    private List<Country> OptionsFor(GameMode mode, Difficulty difficulty, Country target, Func<Country, bool>? allowed)
    {
        // Falsche Antworten vom selben Kontinent sind plausibler. Zu schwere Länder nur, wenn nötig.
        var wrong = Shuffle(catalog.PlayableIn(mode))
            .Where(c => c != target && allowed?.Invoke(c) != false && !CountryCatalog.IsAmbiguous(mode, target, c))
            .OrderByDescending(c => c.Continent == target.Continent)
            .ThenBy(c => c.Difficulty <= difficulty ? 0 : 1)
            .Take(OptionsPerQuestion - 1);
        return Shuffle(wrong.Append(target)).ToList();
    }

    private Question BuildQuestion(GameModeInfo mode, Country target)
    {
        var flag = catalog.FlagOf(target) ?? throw new ArgumentException($"Flagge lässt sich nicht bauen: {target.Name}");
        var right = catalog.Emblems.FirstOrDefault(e => e.Code == target.Code);

        // Zwei ähnliche Embleme machen es schwer, der Rest ist zufällig. Gleich aussehende kommen nur einmal vor.
        var wrong = Shuffle(catalog.Emblems.Where(e => e.Name != right?.Name)).DistinctBy(e => e.Name).ToList();
        var similar = wrong.Where(e => right is not null && e.IsSimilarTo(right)).Take(2).ToList();
        var chosen = similar.Concat(wrong.Except(similar));
        if (right is not null) chosen = chosen.Prepend(right);
        return new Question(mode, target, []) { Flag = flag, Emblems = Shuffle(chosen.Take(EmblemsPerQuestion)) };
    }

    private T[] Shuffle<T>(IEnumerable<T> source)
    {
        var items = source.ToArray();
        random.Shuffle(items);
        return items;
    }
}
