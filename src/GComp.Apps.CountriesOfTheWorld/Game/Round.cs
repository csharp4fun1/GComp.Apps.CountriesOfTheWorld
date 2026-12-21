namespace GComp.Apps.CountriesOfTheWorld.Game;

/// <summary>Auswahl vor dem Start einer Runde. <see cref="Continent"/> ist null für die ganze Welt.</summary>
public sealed record RoundSettings(Continent? Continent = null, Difficulty Difficulty = Difficulty.Easy, bool Typing = false);

public sealed record Question(Country Target, IReadOnlyList<Country> Options)
{
    /// <summary>Die gesuchte Flagge, nur beim Bauen.</summary>
    public FlagSpec? Flag { get; init; }

    /// <summary>Embleme zur Auswahl, nur beim Bauen. "Kein Emblem" ist immer zusätzlich möglich.</summary>
    public IReadOnlyList<Emblem> Emblems { get; init; } = [];
}

public sealed record Answer(Question Question, bool IsCorrect, string? Given);

/// <summary>Eine laufende Spielrunde.</summary>
public sealed class Round(GameModeInfo mode, IReadOnlyList<Question> questions, IReadOnlyList<Country> allCountries)
{
    private readonly List<Answer> answers = [];

    public GameModeInfo Mode { get; } = mode;
    public IReadOnlyList<Question> Questions { get; } = questions;
    public IReadOnlyList<Answer> Answers => answers;
    public int Index { get; private set; }
    public bool IsFinished => Index >= Questions.Count;
    public Question Current => Questions[Index];

    /// <summary>Die Antwort auf die aktuelle Frage, sobald sie gegeben wurde.</summary>
    public Answer? CurrentAnswer => answers.Count > Index ? answers[Index] : null;

    public int CorrectCount => answers.Count(a => a.IsCorrect);
    public IEnumerable<Country> Missed => answers.Where(a => !a.IsCorrect).Select(a => a.Question.Target);

    public Answer Choose(Country option) =>
        Record(option.Code == Current.Target.Code, Mode.AnswerText(option));

    public Answer Type(string? text)
    {
        var target = Current.Target;
        var alsoRight = allCountries.Where(c => c == target || CountryCatalog.IsAmbiguous(Mode.Mode, target, c)).ToList();
        var correct = AnswerMatcher.IsMatch(
            text,
            alsoRight.SelectMany(Mode.AcceptedAnswers),
            allCountries.Except(alsoRight).SelectMany(Mode.AcceptedAnswers));
        return Record(correct, string.IsNullOrWhiteSpace(text) ? null : text.Trim());
    }

    public FlagCheck Build(FlagDesign design)
    {
        var flag = Current.Flag ?? throw new InvalidOperationException("In diesem Modus wird keine Flagge gebaut.");
        var check = flag.Check(design);
        Record(check.IsCorrect, null);
        return check;
    }

    public void Next()
    {
        if (CurrentAnswer is null) throw new InvalidOperationException("Die aktuelle Frage ist noch offen.");
        Index++;
    }

    private Answer Record(bool isCorrect, string? given)
    {
        if (CurrentAnswer is not null) throw new InvalidOperationException("Die Frage wurde schon beantwortet.");
        var answer = new Answer(Current, isCorrect, given);
        answers.Add(answer);
        return answer;
    }
}
