using System.Text.Json.Serialization;

namespace GComp.Apps.CountriesOfTheWorld.Game;

[JsonConverter(typeof(JsonStringEnumConverter<Continent>))]
public enum Continent
{
    Europe,
    Asia,
    Africa,
    NorthAmerica,
    SouthAmerica,
    Oceania,
}

public static class ContinentNames
{
    public static string Label(this Continent continent) => continent switch
    {
        Continent.Europe => "Europa",
        Continent.Asia => "Asien",
        Continent.Africa => "Afrika",
        Continent.NorthAmerica => "Nord- und Mittelamerika",
        Continent.SouthAmerica => "Südamerika",
        _ => "Australien und Ozeanien",
    };
}

public enum Difficulty
{
    Easy = 1,
    Medium = 2,
    Hard = 3,
}

/// <summary>Ein Land aus <c>wwwroot/data/countries.json</c>.</summary>
public sealed record Country
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public required string Capital { get; init; }
    public required Continent Continent { get; init; }
    public required Difficulty Difficulty { get; init; }

    /// <summary>Weitere Namen, die beim Eintippen als richtig gelten.</summary>
    public IReadOnlyList<string>? NameAliases { get; init; }

    /// <summary>Weitere Hauptstadtnamen, die beim Eintippen als richtig gelten.</summary>
    public IReadOnlyList<string>? CapitalAliases { get; init; }

    /// <summary>Hinweis, der erst nach der Antwort gezeigt wird.</summary>
    public string? Note { get; init; }

    [JsonIgnore] public IEnumerable<string> AllNames => (NameAliases ?? []).Prepend(Name);
    [JsonIgnore] public IEnumerable<string> AllCapitals => (CapitalAliases ?? []).Prepend(Capital);
    [JsonIgnore] public string FlagUrl => $"flags/{Code.ToLowerInvariant()}.svg";
}

/// <summary>Umriss als SVG-Pfad in einem Feld der Größe W × H.</summary>
public sealed record Outline(int W, int H, string D);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(List<Country>))]
[JsonSerializable(typeof(Dictionary<string, Outline>))]
public sealed partial class CountryJsonContext : JsonSerializerContext;
