using System;
using System.Collections.Generic;

namespace MatikaHrou.Logic;

/// <summary>Vyberá úlohy podľa zvoleného režimu a stráži, aby sa v kole neopakovali.</summary>
public sealed class TaskGenerator
{
    private readonly Random _rng;
    private readonly ArithmeticGenerator _arithmetic;
    private readonly GeometryGenerator _geometry;
    private readonly HashSet<string> _used = new();

    public TaskGenerator(GameSettings settings, Random? rng = null)
    {
        _rng = rng ?? new Random();
        _arithmetic = new ArithmeticGenerator(_rng, settings);
        _geometry = new GeometryGenerator(_rng, settings);
    }

    /// <summary>Zabudne použité úlohy (volá sa na začiatku kola).</summary>
    public void Reset() => _used.Clear();

    public MathTask Next(GameMode mode)
    {
        MathTask task = Create(mode);
        for (int attempt = 0; attempt < 20 && !_used.Add(Key(task)); attempt++)
        {
            task = Create(mode);
        }

        return task;
    }

    private static string Key(MathTask t) => t.Prompt + "|" + t.Question + "|" + t.CorrectAnswer + "|" + t.Explanation;

    private MathTask Create(GameMode mode)
    {
        var category = mode switch
        {
            GameMode.AddSub => TaskCategory.AddSub,
            GameMode.MulDiv => TaskCategory.MulDiv,
            GameMode.Geometry => TaskCategory.Geometry,
            _ => (TaskCategory)_rng.Next(3),
        };

        return category switch
        {
            TaskCategory.AddSub => _arithmetic.AddSub(),
            TaskCategory.MulDiv => _arithmetic.MulDiv(),
            _ => _geometry.Next(),
        };
    }
}
