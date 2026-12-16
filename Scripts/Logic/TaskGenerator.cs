using System;
using System.Collections.Generic;

namespace MatikaHrou.Logic;

/// <summary>Vyberá úlohy podľa zvoleného režimu. V kole sa úloha nezopakuje a prednosť majú úlohy,
/// ktoré sa podľa histórie dlho neukázali alebo sa ukázali najmenej.</summary>
public sealed class TaskGenerator
{
    /// <summary>Koľko kandidátov skúsime, kým vezmeme najmenej videnú úlohu.</summary>
    private const int Candidates = 30;

    private readonly Random _rng;
    private readonly ArithmeticGenerator _arithmetic;
    private readonly GeometryGenerator _geometry;
    private readonly HashSet<string> _used = new();

    public TaskGenerator(GameSettings settings, Random? rng = null, TaskHistory? history = null)
    {
        _rng = rng ?? new Random();
        _arithmetic = new ArithmeticGenerator(_rng, settings);
        _geometry = new GeometryGenerator(_rng, settings);
        History = history ?? new TaskHistory();
    }

    /// <summary>História zobrazených úloh (ukladá sa medzi spusteniami hry).</summary>
    public TaskHistory History { get; }

    /// <summary>Zabudne použité úlohy (volá sa na začiatku kola).</summary>
    public void Reset() => _used.Clear();

    public MathTask Next(GameMode mode)
    {
        MathTask? best = null;
        int bestCount = int.MaxValue;
        for (int attempt = 0; attempt < Candidates; attempt++)
        {
            var task = Create(mode);
            string key = TaskHistory.KeyOf(task);
            if (_used.Contains(key))
            {
                continue;
            }

            if (!History.IsRecent(key))
            {
                best = task;
                break;
            }

            // Všetko nedávne: zapamätáme si najmenej videnú úlohu.
            int count = History.Count(key);
            if (count < bestCount)
            {
                best = task;
                bestCount = count;
            }
        }

        best ??= Create(mode);
        string bestKey = TaskHistory.KeyOf(best);
        _used.Add(bestKey);
        History.Record(bestKey);
        return best;
    }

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
