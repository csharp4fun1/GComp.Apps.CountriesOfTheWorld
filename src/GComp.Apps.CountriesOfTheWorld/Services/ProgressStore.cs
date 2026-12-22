using System.Text.Json;
using System.Text.Json.Serialization;
using GComp.Apps.CountriesOfTheWorld.Game;
using Microsoft.JSInterop;

namespace GComp.Apps.CountriesOfTheWorld.Services;

public sealed class Progress
{
    /// <summary>Je Spielmodus die Codes der Länder, deren letzte Antwort richtig war.</summary>
    public Dictionary<GameMode, HashSet<string>> Known { get; set; } = [];

    public RoundSettings Settings { get; set; } = new();

    /// <summary>Die meisten richtigen Antworten je Turnier. Fehlt, solange es nicht zu Ende gespielt wurde.</summary>
    public Dictionary<TournamentLevel, int> TournamentBest { get; set; } = [];
}

[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(Progress))]
public sealed partial class ProgressJsonContext : JsonSerializerContext;

/// <summary>Speichert den Lernstand im localStorage des Browsers.</summary>
public sealed class ProgressStore(IJSRuntime js)
{
    private const string Key = "laender-der-welt/v1";
    private Progress? progress;

    public async Task<Progress> LoadAsync()
    {
        if (progress is not null) return progress;
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", Key);
            if (json is not null) progress = JsonSerializer.Deserialize(json, ProgressJsonContext.Default.Progress);
        }
        catch (Exception e) when (e is JSException or JsonException)
        {
            // Speicher gesperrt oder beschädigt: mit leerem Lernstand weiterspielen.
        }
        return progress ??= new Progress();
    }

    public async Task<IReadOnlySet<string>> KnownAsync(GameMode mode) =>
        (await LoadAsync()).Known.GetValueOrDefault(mode) ?? [];

    public async Task RecordAsync(GameMode mode, Country country, bool isCorrect)
    {
        var known = (await LoadAsync()).Known;
        if (!known.TryGetValue(mode, out var codes)) known[mode] = codes = [];
        if (isCorrect) codes.Add(country.Code);
        else codes.Remove(country.Code);
        await SaveAsync();
    }

    public async Task SaveSettingsAsync(RoundSettings settings)
    {
        (await LoadAsync()).Settings = settings;
        await SaveAsync();
    }

    public async Task RecordTournamentAsync(TournamentLevel level, int correct)
    {
        var best = (await LoadAsync()).TournamentBest;
        best[level] = Math.Max(correct, best.GetValueOrDefault(level));
        await SaveAsync();
    }

    private async Task SaveAsync()
    {
        try
        {
            var json = JsonSerializer.Serialize(progress!, ProgressJsonContext.Default.Progress);
            await js.InvokeVoidAsync("localStorage.setItem", Key, json);
        }
        catch (JSException)
        {
            // Ohne Speicher gilt der Lernstand nur bis zum Schließen der App.
        }
    }
}
