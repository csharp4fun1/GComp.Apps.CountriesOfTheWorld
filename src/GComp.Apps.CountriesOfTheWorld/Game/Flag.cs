using System.Text.Json.Serialization;

namespace GComp.Apps.CountriesOfTheWorld.Game;

public enum FlagLayout
{
    Plain,
    Stripes,
    Columns,
}

public enum FlagColor
{
    Red,
    Orange,
    Yellow,
    Green,
    LightBlue,
    Blue,
    White,
    Black,
}

/// <summary>Aufbau einer Flagge aus <c>wwwroot/data/flags.json</c>. Streifen zählen von oben, Spalten von links.</summary>
public sealed record FlagSpec
{
    public required FlagLayout Layout { get; init; }
    public required IReadOnlyList<FlagColor> Colors { get; init; }

    /// <summary>Beschreibung des Emblems. Gleiche Beschreibung bedeutet: nicht zu unterscheiden.</summary>
    public string? Emblem { get; init; }

    /// <summary>Das Blau liegt zwischen Hell- und Dunkelblau, beides gilt.</summary>
    public bool AnyBlue { get; init; }

    public FlagCheck Check(FlagDesign design)
    {
        var layout = design.Layout == Layout && design.Colors.Count == Colors.Count;
        return new FlagCheck(
            layout,
            layout && design.Colors.Zip(Colors).All(pair => SameColor(pair.First, pair.Second)),
            design.Emblem?.Name == Emblem);
    }

    private bool SameColor(FlagColor chosen, FlagColor actual) =>
        chosen == actual || (AnyBlue && IsBlue(chosen) && IsBlue(actual));

    private static bool IsBlue(FlagColor color) => color is FlagColor.Blue or FlagColor.LightBlue;
}

/// <summary>Lage eines Emblems auf seiner Flagge in Prozent.</summary>
public sealed record EmblemPosition(double X, double Y, double W, double H);

public sealed record Emblem(string Code, string Name, EmblemPosition Position)
{
    private static readonly string[] Kinds = ["Halbmond", "Wappen", "Adler", "Sonne", "Scheibe", "Schrift", "Krone", "Stern", "Kreuz"];

    public string Url => $"emblems/{Code.ToLowerInvariant()}.svg";

    /// <summary>Embleme derselben Art sind die schwereren falschen Antworten.</summary>
    public bool IsSimilarTo(Emblem other) =>
        Kinds.Any(k => Name.Contains(k, StringComparison.OrdinalIgnoreCase) && other.Name.Contains(k, StringComparison.OrdinalIgnoreCase));
}

/// <summary>Eine vom Spieler zusammengestellte Flagge.</summary>
public sealed record FlagDesign(FlagLayout Layout, IReadOnlyList<FlagColor> Colors, Emblem? Emblem);

/// <summary>Welche Teile einer zusammengestellten Flagge stimmen.</summary>
public sealed record FlagCheck(bool Layout, bool Colors, bool Emblem)
{
    public bool IsCorrect => Layout && Colors && Emblem;
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
[JsonSerializable(typeof(Dictionary<string, FlagSpec>))]
[JsonSerializable(typeof(Dictionary<string, EmblemPosition>))]
public sealed partial class FlagJsonContext : JsonSerializerContext;
