using System;
using System.Collections.Generic;
using System.Linq;

namespace MatikaHrou.Logic;

/// <summary>Záznam zobrazených úloh naprieč kolami (aj po reštarte hry), aby sa úlohy príliš neopakovali.
/// Je to jednoduchá štatistika: koľkokrát a ako nedávno sa úloha ukázala. Neskôr ju nahradí databáza.</summary>
public sealed class TaskHistory
{
    /// <summary>Koľko posledných zobrazených úloh si pamätáme.</summary>
    public const int Capacity = 3000;

    private readonly LinkedList<string> _log = new();
    private readonly Dictionary<string, int> _counts = new();
    private readonly Dictionary<string, long> _lastSeen = new();
    private long _shown;

    /// <summary>Úloha je „nedávna“, ak sa ukázala medzi posledným toľkoto úlohami.</summary>
    public int RecentWindow { get; init; } = 200;

    /// <summary>Počet úloh v zázname.</summary>
    public int Total => _log.Count;

    /// <summary>Koľkokrát sa úloha ukázala (v rámci záznamu).</summary>
    public int Count(string key) => _counts.TryGetValue(key, out int count) ? count : 0;

    /// <summary>Ukázala sa úloha nedávno?</summary>
    public bool IsRecent(string key) => _lastSeen.TryGetValue(key, out long last) && _shown - last <= RecentWindow;

    /// <summary>Zapíše zobrazenie úlohy.</summary>
    public void Record(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return;
        }

        key = Clean(key);
        _shown++;
        _log.AddLast(key);
        _counts[key] = Count(key) + 1;
        _lastSeen[key] = _shown;

        while (_log.Count > Capacity)
        {
            string old = _log.First!.Value;
            _log.RemoveFirst();
            if (--_counts[old] == 0)
            {
                _counts.Remove(old);
                _lastSeen.Remove(old);
            }
        }
    }

    /// <summary>Najčastejšie zobrazené úlohy (pre budúce štatistiky).</summary>
    public IEnumerable<(string Key, int Count)> MostShown(int take) =>
        _counts.OrderByDescending(kv => kv.Value).Take(take).Select(kv => (kv.Key, kv.Value));

    /// <summary>Záznam ako riadky textu, od najstaršej po najnovšiu úlohu.</summary>
    public IEnumerable<string> Export() => _log;

    /// <summary>Načíta záznam uložený cez <see cref="Export"/>.</summary>
    public void Import(IEnumerable<string> lines)
    {
        foreach (string line in lines)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                Record(line.Trim());
            }
        }
    }

    /// <summary>Kľúč musí byť jeden riadok.</summary>
    private static string Clean(string key) => key.Replace('\r', ' ').Replace('\n', ' ');

    /// <summary>Kľúč úlohy: rovnaký príklad má rovnaký kľúč aj v inom kole.</summary>
    public static string KeyOf(MathTask task) =>
        Clean($"{task.Category}|{task.Prompt}|{task.Question}|{task.CorrectAnswer}");
}
