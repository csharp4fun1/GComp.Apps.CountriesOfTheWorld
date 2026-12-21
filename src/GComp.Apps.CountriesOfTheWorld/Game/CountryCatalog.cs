namespace GComp.Apps.CountriesOfTheWorld.Game;

public sealed class CountryCatalog(
    IReadOnlyList<Country> countries,
    IReadOnlyDictionary<string, Outline> outlines,
    IReadOnlyDictionary<string, FlagSpec> flags,
    IReadOnlyDictionary<string, EmblemPosition> emblemPositions)
{
    /// <summary>Flaggen, die sich nur im Farbton oder Seitenverhältnis unterscheiden.</summary>
    private static readonly string[][] LookalikeFlags = [["TD", "RO"], ["ID", "MC"]];

    public IReadOnlyList<Country> Countries { get; } = countries;

    /// <summary>Die Embleme aller Flaggen. Mehrere können denselben Namen haben, dann sehen sie gleich aus.</summary>
    public IReadOnlyList<Emblem> Emblems { get; } = flags
        .Where(f => f.Value.Emblem is not null)
        .Select(f => new Emblem(f.Key, f.Value.Emblem!, emblemPositions[f.Key]))
        .ToList();

    public FlagSpec? FlagOf(Country country) => flags.GetValueOrDefault(country.Code);

    public Outline? OutlineOf(Country country) => outlines.GetValueOrDefault(country.Code);

    /// <summary>Alle Länder, die in diesem Modus eine sinnvolle Frage ergeben.</summary>
    public IEnumerable<Country> PlayableIn(GameMode mode) => mode switch
    {
        // "Hauptstadt von Luxemburg?" verrät die Antwort schon in der Frage.
        GameMode.CapitalOfCountry or GameMode.CountryOfCapital => Countries.Where(c => c.Name != c.Capital),
        GameMode.CountryByOutline => Countries.Where(c => outlines.ContainsKey(c.Code)),
        GameMode.BuildFlag => Countries.Where(c => flags.ContainsKey(c.Code)),
        _ => Countries,
    };

    /// <summary>Ob <paramref name="other"/> bei der Frage nach <paramref name="target"/> ebenfalls richtig wäre.</summary>
    public static bool IsAmbiguous(GameMode mode, Country target, Country other) => mode switch
    {
        GameMode.CountryByFlag => LookalikeFlags.Any(g => g.Contains(target.Code) && g.Contains(other.Code)),
        GameMode.CapitalOfCountry => target.AllCapitals.Contains(other.Capital),
        GameMode.CountryOfCapital => other.AllCapitals.Contains(target.Capital),
        _ => false,
    };
}
