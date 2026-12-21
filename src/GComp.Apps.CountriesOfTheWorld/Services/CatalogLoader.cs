using System.Net.Http.Json;
using GComp.Apps.CountriesOfTheWorld.Game;

namespace GComp.Apps.CountriesOfTheWorld.Services;

/// <summary>Lädt die Länderdaten einmal pro App-Start.</summary>
public sealed class CatalogLoader(HttpClient http)
{
    private CountryCatalog? catalog;

    public async Task<CountryCatalog> LoadAsync()
    {
        if (catalog is not null) return catalog;

        var countries = http.GetFromJsonAsync("data/countries.json", CountryJsonContext.Default.ListCountry);
        var outlines = http.GetFromJsonAsync("data/outlines.json", CountryJsonContext.Default.DictionaryStringOutline);
        return catalog = new CountryCatalog((await countries)!, (await outlines)!);
    }
}
