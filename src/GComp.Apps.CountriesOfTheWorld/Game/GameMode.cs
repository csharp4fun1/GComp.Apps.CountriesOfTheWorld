namespace GComp.Apps.CountriesOfTheWorld.Game;

public enum GameMode
{
    CapitalOfCountry,
    CountryOfCapital,
    CountryByOutline,
    CountryByFlag,
    BuildFlag,
}

/// <summary>Anzeigetexte und Adresse eines Spielmodus.</summary>
public sealed record GameModeInfo(GameMode Mode, string Slug, string Title, string Question, string InputLabel)
{
    public static IReadOnlyList<GameModeInfo> All { get; } =
    [
        new(GameMode.CapitalOfCountry, "hauptstadt", "Hauptstadt gesucht", "Wie heißt die Hauptstadt?", "Hauptstadt"),
        new(GameMode.CountryOfCapital, "land", "Land gesucht", "In welchem Land ist das die Hauptstadt?", "Land"),
        new(GameMode.CountryByOutline, "umriss", "Umriss erkennen", "Welches Land hat diesen Umriss?", "Land"),
        new(GameMode.CountryByFlag, "flagge", "Flagge erkennen", "Zu welchem Land gehört diese Flagge?", "Land"),
        new(GameMode.BuildFlag, "flagge-bauen", "Flagge selbst bauen", "Wie sieht die Flagge aus?", "Flagge"),
    ];

    public static GameModeInfo? BySlug(string? slug) => All.FirstOrDefault(m => m.Slug == slug);

    public string Url => $"spielen/{Slug}";

    /// <summary>Der Text, mit dem dieses Land als Antwort erscheint.</summary>
    public string AnswerText(Country country) => Mode == GameMode.CapitalOfCountry ? country.Capital : country.Name;

    public IEnumerable<string> AcceptedAnswers(Country country) =>
        Mode == GameMode.CapitalOfCountry ? country.AllCapitals : country.AllNames;
}
