using System;
using System.Collections.Generic;
using System.Linq;

namespace MatikaHrou.Logic;

/// <summary>Ako hráč úlohu zvládol.</summary>
public enum TaskOutcome
{
    /// <summary>Správne na prvý pokus a bez nápovedy: celá hviezdička.</summary>
    Alone,

    /// <summary>Správne, ale s nápovedou alebo po chybe: polovička hviezdičky.</summary>
    WithHelp,

    /// <summary>Správnu odpoveď ukázala hra: bez hviezdičky.</summary>
    Revealed,

    /// <summary>Nesprávne (Testovanie): bez hviezdičky.</summary>
    Wrong,
}

/// <summary>Záznam jednej úlohy v kole.</summary>
public sealed record TaskResult(string Question, string Given, string Correct, TaskOutcome Outcome)
{
    /// <summary>Hviezdičky za úlohu: 1, ½ alebo 0.</summary>
    public double Stars => Outcome switch
    {
        TaskOutcome.Alone => 1.0,
        TaskOutcome.WithHelp => 0.5,
        _ => 0.0,
    };

    /// <summary>Výsledok úlohy podľa pokusu. Testovanie pozná len správne a nesprávne.</summary>
    public static TaskOutcome OutcomeOf(TaskAttempt attempt) =>
        attempt.SolvedAlone ? TaskOutcome.Alone
        : attempt.SolvedWithHelp ? TaskOutcome.WithHelp
        : attempt.AnswerRevealed ? TaskOutcome.Revealed
        : TaskOutcome.Wrong;
}

/// <summary>Výsledok celého kola: hviezdičky za úlohy a hodnotenie 0 až 3 veľkými hviezdami.</summary>
public sealed class RoundResult
{
    private readonly List<TaskResult> _tasks = new();

    public RoundResult(PlayMode mode, int total)
    {
        Mode = mode;
        Total = total;
    }

    public PlayMode Mode { get; }

    /// <summary>Počet úloh v kole.</summary>
    public int Total { get; }

    public IReadOnlyList<TaskResult> Tasks => _tasks;

    /// <summary>Súčet hviezdičiek (môže mať polovičky).</summary>
    public double Stars => _tasks.Sum(t => t.Stars);

    public int Count(TaskOutcome outcome) => _tasks.Count(t => t.Outcome == outcome);

    public void Add(TaskResult result) => _tasks.Add(result);

    /// <summary>0 až 3 veľké hviezdy podľa podielu získaných hviezdičiek.</summary>
    public int Rating => RatingFor(Stars, Total);

    public static int RatingFor(double stars, int total)
    {
        if (total <= 0)
        {
            return 0;
        }

        double ratio = stars / total;
        return ratio >= 0.9 ? 3 : ratio >= 0.6 ? 2 : ratio >= 0.3 ? 1 : 0;
    }

    /// <summary>Hviezdičky ako text pre deti: „7“, „7½“, „½“.</summary>
    public static string FormatStars(double stars)
    {
        int whole = (int)Math.Floor(stars);
        bool half = stars - whole >= 0.5;
        return half ? (whole == 0 ? "½" : $"{whole}½") : whole.ToString();
    }
}
