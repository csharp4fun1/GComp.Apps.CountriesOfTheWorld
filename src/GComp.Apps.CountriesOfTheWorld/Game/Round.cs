namespace GComp.Apps.CountriesOfTheWorld.Game;

/// <summary>Auswahl vor dem Start einer Runde. <see cref="Continent"/> ist null für die ganze Welt.</summary>
public sealed record RoundSettings(Continent? Continent = null, Difficulty Difficulty = Difficulty.Easy, bool Typing = false);

public sealed record Question(GameModeInfo Mode, Country Target, IReadOnlyList<Country> Options)
{
    /// <summary>Die gesuchte Flagge, nur beim Bauen.</summary>
    public FlagSpec? Flag { get; init; }

    /// <summary>Embleme zur Auswahl, nur beim Bauen. "Kein Emblem" ist immer zusätzlich möglich.</summary>
    public IReadOnlyList<Emblem> Emblems { get; init; } = [];
}

/// <summary><paramref name="Given"/> ist null, wenn nichts eingetippt oder eine Flagge gebaut wurde.</summary>
public sealed record Answer(Question Question, bool IsCorrect, string? Given)
{
    /// <summary>Die gebaute Flagge und ihre Prüfung, nur beim Bauen.</summary>
    public FlagDesign? Design { get; init; }

    public FlagCheck? Check { get; init; }
}

/// <summary>Eine laufende Spielrunde. Die Fragen können aus verschiedenen Spielmodi stammen.</summary>
public sealed class Round(IReadOnlyList<Question> questions, IReadOnlyList<Country> allCountries, bool typing)
{
    private readonly List<Answer> answers = [];

    public IReadOnlyList<Question> Questions { get; } = questions;

    /// <summary>Antworten eintippen statt aus vier auswählen. Flaggen werden immer gebaut.</summary>
    public bool Typing { get; } = typing;

    public IReadOnlyList<Answer> Answers => answers;
    public int Index { get; private set; }
    public bool IsFinished => Index >= Questions.Count;
    public Question Current => Questions[Index];

    /// <summary>Die Antwort auf die aktuelle Frage, sobald sie gegeben wurde.</summary>
    public Answer? CurrentAnswer => answers.Count > Index ? answers[Index] : null;

    public int CorrectCount => answers.Count(a => a.IsCorrect);
    public IEnumerable<Country> Missed => answers.Where(a => !a.IsCorrect).Select(a => a.Question.Target);

    public Answer Choose(Country option) =>
        Record(new Answer(Current, option.Code == Current.Target.Code, Current.Mode.AnswerText(option)));

    public Answer Type(string? text)
    {
        var (mode, target) = (Current.Mode, Current.Target);
        var alsoRight = allCountries.Where(c => c == target || CountryCatalog.IsAmbiguous(mode.Mode, target, c)).ToList();
        var correct = AnswerMatcher.IsMatch(
            text,
            alsoRight.SelectMany(mode.AcceptedAnswers),
            allCountries.Except(alsoRight).SelectMany(mode.AcceptedAnswers));
        return Record(new Answer(Current, correct, string.IsNullOrWhiteSpace(text) ? null : text.Trim()));
    }

    public Answer Build(FlagDesign design)
    {
        var flag = Current.Flag ?? throw new InvalidOperationException("In diesem Modus wird keine Flagge gebaut.");
        var check = flag.Check(design);
        return Record(new Answer(Current, check.IsCorrect, null) { Design = design, Check = check });
    }

    public void Next()
    {
        if (CurrentAnswer is null) throw new InvalidOperationException("Die aktuelle Frage ist noch offen.");
        Index++;
    }

    private Answer Record(Answer answer)
    {
        if (CurrentAnswer is not null) throw new InvalidOperationException("Die Frage wurde schon beantwortet.");
        answers.Add(answer);
        return answer;
    }
}
