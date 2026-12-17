using System;
using System.Collections.Generic;

namespace MatikaHrou.Logic;

/// <summary>Výsledok jednej odpovede.</summary>
public enum AttemptResult
{
    /// <summary>Správne, úloha je vyriešená.</summary>
    Correct,

    /// <summary>Nesprávne, ale dá sa skúsiť znova.</summary>
    TryAgain,

    /// <summary>Nesprávne a pokusy sa minuli; ponúknuť „Chceš vidieť správnu odpoveď?“ (Skúšanie s učením).</summary>
    OfferAnswer,

    /// <summary>Nesprávne a úloha sa končí (Testovanie).</summary>
    Failed,
}

/// <summary>Riešenie jednej úlohy v zvolenom režime: pokusy, použité nápovedy a odhalená odpoveď.</summary>
public sealed class TaskAttempt
{
    public TaskAttempt(MathTask task, PlayMode mode)
    {
        Task = task;
        Rules = PlayModeRules.For(mode);
        Hints = HintLadder.All(task);
    }

    /// <summary>Stupne nápovedy k tejto úlohe (dva alebo tri).</summary>
    public IReadOnlyList<string> Hints { get; }

    public MathTask Task { get; }

    public PlayModeRules Rules { get; }

    /// <summary>Počet nesprávnych odpovedí.</summary>
    public int Mistakes { get; private set; }

    /// <summary>Koľko stupňov nápovedy hráč už videl (0 až počet <see cref="Hints"/>).</summary>
    public int HintsUsed { get; private set; }

    /// <summary>Hráč si nechal ukázať správnu odpoveď.</summary>
    public bool AnswerRevealed { get; private set; }

    public bool Solved { get; private set; }

    /// <summary>Úloha je uzavretá: vyriešená, odpoveď odhalená alebo (v Testovaní) zle zodpovedaná.</summary>
    public bool Finished => Solved || AnswerRevealed || (Rules.AnswerOnRequest == false && OutOfAttempts);

    /// <summary>Vyriešené hneď na prvý pokus a bez pomoci.</summary>
    public bool SolvedAlone => Solved && Mistakes == 0 && HintsUsed == 0;

    /// <summary>Vyriešené, ale s nápovedou alebo po chybe.</summary>
    public bool SolvedWithHelp => Solved && !SolvedAlone;

    /// <summary>Či sa dá ešte požiadať o ďalší stupeň nápovedy.</summary>
    public bool CanHint => Rules.HintsAllowed && !Finished && HintsUsed < Hints.Count;

    /// <summary>Či ukázať vysvetlenie s postupom po úlohe.</summary>
    public bool ShowExplanation => Finished && (Rules.ExplainEveryTask || AnswerRevealed || (Rules.HintsAllowed && SolvedWithHelp));

    private bool OutOfAttempts => Rules.MaxAttempts is int max && Mistakes >= max;

    /// <summary>Zaznamená odpoveď hráča.</summary>
    public AttemptResult Submit(bool correct)
    {
        if (Finished)
        {
            throw new InvalidOperationException("Úloha je už uzavretá.");
        }

        if (correct)
        {
            Solved = true;
            return AttemptResult.Correct;
        }

        Mistakes++;
        if (!OutOfAttempts)
        {
            return AttemptResult.TryAgain;
        }

        return Rules.AnswerOnRequest ? AttemptResult.OfferAnswer : AttemptResult.Failed;
    }

    /// <summary>Zaznamená odpoveď podľa indexu zvoleného tlačidla.</summary>
    public AttemptResult Submit(int answerIndex) => Submit(answerIndex == Task.CorrectIndex);

    /// <summary>Vráti ďalší stupeň nápovedy, alebo null, ak už nie je dostupný.</summary>
    public string? NextHint()
    {
        if (!CanHint)
        {
            return null;
        }

        return Hints[HintsUsed++];
    }

    /// <summary>Hráč chce vidieť správnu odpoveď (po vyčerpaní pokusov v Skúšaní, kedykoľvek v Učení).</summary>
    public string RevealAnswer()
    {
        if (Rules.Mode == PlayMode.Test)
        {
            throw new InvalidOperationException("V Testovaní sa správna odpoveď ukáže až vo výsledkoch.");
        }

        if (Rules.Mode == PlayMode.Practice && !OutOfAttempts)
        {
            throw new InvalidOperationException("Správnu odpoveď ukážeme až po troch pokusoch.");
        }

        AnswerRevealed = true;
        return Task.CorrectAnswer;
    }
}
