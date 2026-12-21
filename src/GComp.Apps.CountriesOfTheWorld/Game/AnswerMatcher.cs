using System.Globalization;
using System.Text;

namespace GComp.Apps.CountriesOfTheWorld.Game;

/// <summary>
/// Vergleicht getippte Antworten. Groß-/Kleinschreibung, Akzente, Umlaute, Leer- und Satzzeichen
/// sind egal, kleine Tippfehler werden verziehen, solange kein anderes Land gleich gut passt.
/// </summary>
public static class AnswerMatcher
{
    public static bool IsMatch(string? input, IEnumerable<string> accepted, IEnumerable<string> others)
    {
        var typed = Keys(input ?? "");
        if (typed.All(k => k.Length == 0)) return false;

        var right = accepted.SelectMany(Keys).ToHashSet();
        if (typed.Any(right.Contains)) return true;

        // "Sambia" ist kein Tippfehler von "Gambia".
        var wrong = others.SelectMany(Keys).Where(k => !right.Contains(k)).ToHashSet();
        if (typed.Any(wrong.Contains)) return false;

        var best = right
            .Select(key => (Distance: Distance(typed, key), Allowed: AllowedTypos(key.Length)))
            .Where(x => x.Distance <= x.Allowed)
            .Select(x => (int?)x.Distance)
            .Min();
        return best is { } distance && wrong.All(key => Distance(typed, key) > distance);
    }

    private static int AllowedTypos(int length) => length switch
    {
        < 5 => 0,
        < 9 => 1,
        _ => 2,
    };

    private static int Distance(string[] typed, string key) => typed.Min(t => Levenshtein(t, key));

    /// <summary>Beide üblichen Schreibweisen ohne Umlaut: "osterreich" und "oesterreich".</summary>
    private static string[] Keys(string text)
    {
        var lower = text.ToLowerInvariant().Replace("ß", "ss");
        return
        [
            Fold(lower),
            Fold(lower.Normalize(NormalizationForm.FormC).Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue")),
        ];
    }

    private static string Fold(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (char.GetUnicodeCategory(c) is UnicodeCategory.LowercaseLetter or UnicodeCategory.DecimalDigitNumber)
                result.Append(c);
        }

        var folded = result.ToString();
        foreach (var prefix in (string[])["sankt", "saint"])
        {
            if (folded.StartsWith(prefix, StringComparison.Ordinal)) return "st" + folded[prefix.Length..];
        }
        return folded;
    }

    private static int Levenshtein(string a, string b)
    {
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) previous[j] = j;

        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var substitution = previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                current[j] = Math.Min(substitution, Math.Min(previous[j], current[j - 1]) + 1);
            }
            (previous, current) = (current, previous);
        }
        return previous[b.Length];
    }
}
