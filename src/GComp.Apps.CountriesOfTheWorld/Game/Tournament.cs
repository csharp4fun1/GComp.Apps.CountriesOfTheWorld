namespace GComp.Apps.CountriesOfTheWorld.Game;

public enum TournamentLevel
{
    Baby,
    Easy,
    Medium,
    Hard,
    Hero,
}

/// <summary><paramref name="Count"/> Aufgaben eines Spielmodus mit Ländern, für die <paramref name="Fits"/> gilt.</summary>
public sealed record TournamentTasks(GameMode Mode, int Count, Func<Country, bool> Fits);

/// <summary>Ein Turnier: zehn gemischte Aufgaben einer Schwierigkeit.</summary>
public sealed record TournamentInfo(TournamentLevel Level, string Title, string Description, IReadOnlyList<TournamentTasks> Tasks)
{
    /// <summary>Länder, die schon kleine Kinder kennen können. Die leichte Stufe der Länderdaten ist dafür zu breit.</summary>
    private static readonly string[] FamousInEurope =
        ["AT", "CH", "DE", "DK", "ES", "FR", "GB", "GR", "IT", "NL", "NO", "PL", "PT", "SE"];

    private static readonly string[] FamousElsewhere = ["AU", "BR", "CA", "CN", "JP", "US"];

    public static IReadOnlyList<TournamentInfo> All { get; } =
    [
        new(TournamentLevel.Baby, "Baby-einfach", "Flaggen und Umrisse, fast nur aus Europa",
        [
            new(GameMode.CountryByFlag, 4, c => FamousInEurope.Contains(c.Code)),
            new(GameMode.CountryByOutline, 4, c => FamousInEurope.Contains(c.Code)),
            new(GameMode.CountryByFlag, 1, c => FamousElsewhere.Contains(c.Code)),
            new(GameMode.CountryByOutline, 1, c => FamousElsewhere.Contains(c.Code)),
        ])
        {
            WrongAnswers = c => FamousInEurope.Contains(c.Code) || FamousElsewhere.Contains(c.Code),
        },
        new(TournamentLevel.Easy, "Einfach", "Bekannte Länder der ganzen Welt, dazu Hauptstädte",
        [
            new(GameMode.CountryByFlag, 4, IsEasy),
            new(GameMode.CountryByOutline, 3, IsEasy),
            new(GameMode.CapitalOfCountry, 3, IsEasy),
        ]),
        new(TournamentLevel.Medium, "Mittel", "Weniger bekannte Länder, Hauptstädte in beide Richtungen",
        [
            new(GameMode.CountryByFlag, 3, IsMedium),
            new(GameMode.CountryByOutline, 3, IsMedium),
            new(GameMode.CapitalOfCountry, 2, IsMedium),
            new(GameMode.CountryOfCapital, 2, IsMedium),
        ]),
        new(TournamentLevel.Hard, "Schwer", "Nur Länder, die wenige kennen",
        [
            new(GameMode.CountryByFlag, 3, IsHard),
            new(GameMode.CountryByOutline, 3, IsHard),
            new(GameMode.CapitalOfCountry, 2, IsHard),
            new(GameMode.CountryOfCapital, 2, IsHard),
        ]),
        new(TournamentLevel.Hero, "Super-Hero der Geografie", "Schwerste Länder, alles eintippen und zwei Flaggen selbst bauen",
        [
            new(GameMode.CountryByFlag, 2, IsHard),
            new(GameMode.CountryByOutline, 2, IsHard),
            new(GameMode.CapitalOfCountry, 2, IsHard),
            new(GameMode.CountryOfCapital, 2, IsHard),
            new(GameMode.BuildFlag, 2, IsHard),
        ])
        {
            Typing = true,
        },
    ];

    /// <summary>Antworten eintippen statt aus vier auswählen.</summary>
    public bool Typing { get; init; }

    /// <summary>Welche Länder als falsche Antworten erlaubt sind. Null heißt: alle.</summary>
    public Func<Country, bool>? WrongAnswers { get; init; }

    private static bool IsEasy(Country country) => country.Difficulty == Difficulty.Easy;
    private static bool IsMedium(Country country) => country.Difficulty == Difficulty.Medium;
    private static bool IsHard(Country country) => country.Difficulty == Difficulty.Hard;
}
