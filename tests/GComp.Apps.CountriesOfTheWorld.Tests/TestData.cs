using System.Text.Json;
using GComp.Apps.CountriesOfTheWorld.Game;

namespace GComp.Apps.CountriesOfTheWorld.Tests;

/// <summary>Die echten Länderdaten der App.</summary>
internal static class TestData
{
    public static CountryCatalog Catalog { get; } = new(
        JsonSerializer.Deserialize(Read("countries.json"), CountryJsonContext.Default.ListCountry)!,
        JsonSerializer.Deserialize(Read("outlines.json"), CountryJsonContext.Default.DictionaryStringOutline)!,
        JsonSerializer.Deserialize(Read("flags.json"), FlagJsonContext.Default.DictionaryStringFlagSpec)!,
        JsonSerializer.Deserialize(Read("emblems.json"), FlagJsonContext.Default.DictionaryStringEmblemPosition)!);

    public static Country Country(string code) => Catalog.Countries.Single(c => c.Code == code);

    public static GameModeInfo Mode(GameMode mode) => GameModeInfo.All.Single(m => m.Mode == mode);

    private static string Read(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", file));
}
