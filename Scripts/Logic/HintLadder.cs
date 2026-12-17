using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MatikaHrou.Logic;

/// <summary>Stupne nápovedy k úlohe: od jemného tipu po takmer celý postup. Správna odpoveď sa v nápovede neukáže.</summary>
public static class HintLadder
{
    /// <summary>Najväčší počet stupňov nápovedy.</summary>
    public const int Levels = 3;

    private static readonly Regex Number = new(@"\d+", RegexOptions.CultureInvariant);

    /// <summary>
    /// Stupne nápovedy pre úlohu: 1. tip, 2. prvý krok, 3. celý postup s „?“ namiesto odpovede.
    /// Keď má postup jediný krok, druhý a tretí stupeň by boli rovnaké, preto sú len dva.
    /// </summary>
    public static IReadOnlyList<string> All(MathTask task)
    {
        // Pri porovnávaní posledný krok („4 je menej ako 6“) prezrádza znamienko, nápoveda ho vynechá.
        bool signs = task.Answers.All(a => a is "<" or ">" or "=");
        var steps = signs && task.Steps.Count > 1 ? task.Steps.Take(task.Steps.Count - 1).ToList() : task.Steps.ToList();
        var hints = new List<string>
        {
            Tip(task),
            Mask(task, steps[0]),
            string.Join("\n", steps.Select(step => Mask(task, step))),
        };
        return hints.Distinct().ToArray();
    }

    /// <summary>Všeobecný tip, ako na úlohu ísť, bez konkrétnych výpočtov.</summary>
    public static string Tip(MathTask task)
    {
        string q = task.Question;
        string prompt = task.Prompt;
        if (q.Contains('('))
        {
            return "Najprv vypočítaj to, čo je v zátvorke.";
        }

        if (task.Category == TaskCategory.Geometry)
        {
            return "Pozorne si prezri obrázok a prečítaj si zadanie.";
        }

        if (prompt.StartsWith("Doplň znamienko"))
        {
            return "Najprv vypočítaj ľavú stranu, potom ju porovnaj s pravou.";
        }

        if (prompt.StartsWith("Ktoré číslo chýba"))
        {
            return task.Steps.Count > 1
                ? "Počítaj odzadu: začni od výsledku."
                : "Skús dosadiť číslo a over si, či rovnosť platí.";
        }

        if (prompt.Contains("dvojnásobok"))
        {
            return "Dvojnásobok znamená vziať to isté číslo dvakrát.";
        }

        if (prompt.Contains("polovica"))
        {
            return "Polovica znamená rozdeliť číslo na dve rovnaké časti.";
        }

        if (q.Contains("minút"))
        {
            return "Počítaj najprv do celej hodiny, potom pridaj zvyšok.";
        }

        if (q.Contains('×'))
        {
            return "Násobenie je opakované sčítanie. Pomôž si príkladom, ktorý už poznáš.";
        }

        if (q.Contains(':'))
        {
            return "Delenie je opak násobenia. Ktoré číslo vynásobené deliteľom dá delenca?";
        }

        if (task.Steps.Count > 1)
        {
            return "Rieš to po krokoch, jeden za druhým.";
        }

        bool small = Number.Matches(q).All(m => m.Value.Length == 1);
        return small
            ? "Pomôž si prstami alebo si nakresli bodky."
            : "Pomôž si rozkladom čísel na desiatky a jednotky.";
    }

    /// <summary>
    /// Nahradí správnu odpoveď otáznikom, aby ju nápoveda neprezradila. Číslo, ktoré je aj v zadaní
    /// (napr. 2 v príklade 1 × 2), sa skryje len ako výsledok za „=“; inak sa skryje všade.
    /// </summary>
    public static string Mask(MathTask task, string text)
    {
        foreach (string token in AnswerTokens(task))
        {
            string whole = $@"(?<!\w){Regex.Escape(token)}(?!\w)";
            bool given = Regex.IsMatch(task.Question, whole);
            text = given
                ? Regex.Replace(text, $@"=\s*{Regex.Escape(token)}(?!\w)", "= ?")
                : Regex.Replace(text, whole, "?");
        }

        return text;
    }

    /// <summary>Časti správnej odpovede, ktoré treba skryť: čísla (pri delení so zvyškom dve), inak celé slovo.</summary>
    public static IReadOnlyList<string> AnswerTokens(MathTask task)
    {
        // Čas (7:40) sa skrýva ako celok, inak by nápoveda prišla aj o hodiny na ciferníku.
        if (Regex.IsMatch(task.CorrectAnswer, @"^\d+:\d+$"))
        {
            return new[] { task.CorrectAnswer };
        }

        var numbers = Number.Matches(task.CorrectAnswer).Select(m => m.Value).ToArray();
        return numbers.Length > 0 ? numbers : new[] { task.CorrectAnswer };
    }
}
