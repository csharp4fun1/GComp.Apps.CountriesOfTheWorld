namespace GComp.Apps.CountriesOfTheWorld.Game;

public sealed class RoundFactory(CountryCatalog catalog, Random random)
{
    public const int QuestionsPerRound = 10;
    public const int OptionsPerQuestion = 4;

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
        var questions = Shuffle(targets).Select(t => new Question(t, OptionsFor(mode.Mode, settings, t))).ToList();
        return new Round(mode, questions, catalog.Countries);
    }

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

    private List<Country> OptionsFor(GameMode mode, RoundSettings settings, Country target)
    {
        // Falsche Antworten vom selben Kontinent sind plausibler. Zu schwere Länder nur, wenn nötig.
        var wrong = Shuffle(catalog.PlayableIn(mode))
            .Where(c => c != target && !CountryCatalog.IsAmbiguous(mode, target, c))
            .OrderByDescending(c => c.Continent == target.Continent)
            .ThenBy(c => c.Difficulty <= settings.Difficulty ? 0 : 1)
            .Take(OptionsPerQuestion - 1);
        return Shuffle(wrong.Append(target)).ToList();
    }

    private Country[] Shuffle(IEnumerable<Country> countries)
    {
        var items = countries.ToArray();
        random.Shuffle(items);
        return items;
    }
}
