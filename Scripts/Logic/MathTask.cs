using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace MatikaHrou.Logic;

public enum TaskCategory
{
    AddSub,
    MulDiv,
    Geometry,
}

public enum GameMode
{
    AddSub,
    MulDiv,
    Geometry,
    Mix,
}

/// <summary>Jedna úloha s možnosťami odpovedí.</summary>
public sealed class MathTask
{
    public MathTask(TaskCategory category, string prompt, string question, IReadOnlyList<string> answers, int correctIndex, string explanation, ShapeVisual? visual = null, IReadOnlyList<string>? steps = null)
    {
        Category = category;
        Prompt = prompt;
        Question = question;
        Answers = answers;
        CorrectIndex = correctIndex;
        Explanation = explanation;
        Visual = visual;
        Steps = steps is { Count: > 0 } ? steps : SolutionSteps.Split(explanation);
    }

    /// <summary>Postup riešenia krok za krokom (pre nápovedu a vysvetlenie v režimoch Skúšanie a Učenie).</summary>
    public IReadOnlyList<string> Steps { get; }

    public TaskCategory Category { get; }

    /// <summary>Krátky pokyn, napr. "Vypočítaj:".</summary>
    public string Prompt { get; }

    /// <summary>Samotná úloha, zobrazená veľkým písmom.</summary>
    public string Question { get; }

    public IReadOnlyList<string> Answers { get; }

    public int CorrectIndex { get; }

    public string CorrectAnswer => Answers[CorrectIndex];

    /// <summary>Vysvetlenie, ktoré sa ukáže pri nesprávnej odpovedi.</summary>
    public string Explanation { get; }

    /// <summary>Obrázok k úlohe (len pri geometrii).</summary>
    public ShapeVisual? Visual { get; }

    private static readonly Regex NumericPattern = new(@"^(\d+)\s?(cm²|cm|mm|dm|km|m|kg|g|h|min|€|c|°)?$", RegexOptions.CultureInvariant);

    /// <summary>Správna odpoveď ako číslo, ak sa dá napísať na klávesnici (napr. "12 cm" → 12); inak null.</summary>
    public int? NumericAnswer
    {
        get
        {
            var match = NumericPattern.Match(CorrectAnswer);
            return match.Success && int.TryParse(match.Groups[1].Value, out int value) ? value : null;
        }
    }

    /// <summary>Jednotka za číslom v odpovedi (napr. " cm"), aby sa dala ukázať pri písaní.</summary>
    public string AnswerUnit
    {
        get
        {
            var match = NumericPattern.Match(CorrectAnswer);
            return match.Success && match.Groups[2].Success ? (match.Groups[2].Value == "°" ? "°" : " " + match.Groups[2].Value) : "";
        }
    }
}
