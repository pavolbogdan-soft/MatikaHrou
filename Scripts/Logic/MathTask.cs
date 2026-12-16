using System.Collections.Generic;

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
    public MathTask(TaskCategory category, string prompt, string question, IReadOnlyList<string> answers, int correctIndex, string explanation, ShapeVisual? visual = null)
    {
        Category = category;
        Prompt = prompt;
        Question = question;
        Answers = answers;
        CorrectIndex = correctIndex;
        Explanation = explanation;
        Visual = visual;
    }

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
}
