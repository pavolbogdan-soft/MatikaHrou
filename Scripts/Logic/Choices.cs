using System;
using System.Collections.Generic;
using System.Linq;

namespace MatikaHrou.Logic;

/// <summary>Pomocník na tvorbu ponúkaných odpovedí.</summary>
public static class Choices
{
    /// <summary>Číselné odpovede: správna + "lákavé" chybné (preferred), doplnené blízkymi číslami.</summary>
    public static (List<string> Answers, int CorrectIndex) Numeric(Random rng, int correct, IEnumerable<int> preferred, int min, int max, int count, string suffix = "")
    {
        var values = new List<int> { correct };

        foreach (var p in preferred.OrderBy(_ => rng.Next()))
        {
            if (values.Count >= count)
            {
                break;
            }

            if (p >= min && p <= max && !values.Contains(p))
            {
                values.Add(p);
            }
        }

        for (int spread = 2, guard = 0; values.Count < count && guard < 200; guard++, spread++)
        {
            int delta = rng.Next(1, spread + 1) * (rng.Next(2) == 0 ? -1 : 1);
            int v = correct + delta;
            if (v >= min && v <= max && !values.Contains(v))
            {
                values.Add(v);
            }
        }

        // Pri veľmi malom rozsahu (napr. delenie do 2) doplníme aj čísla mimo neho.
        for (int v = min; values.Count < count; v++)
        {
            if (!values.Contains(v))
            {
                values.Add(v);
            }
        }

        Shuffle(rng, values);
        return (values.Select(v => v + suffix).ToList(), values.IndexOf(correct));
    }

    /// <summary>Textové odpovede: správna + chybné, náhodne zamiešané.</summary>
    public static (List<string> Answers, int CorrectIndex) FromOptions(Random rng, string correct, IEnumerable<string> wrong, int count)
    {
        var values = new List<string> { correct };
        values.AddRange(wrong.Where(w => w != correct).Distinct().OrderBy(_ => rng.Next()).Take(count - 1));
        Shuffle(rng, values);
        return (values, values.IndexOf(correct));
    }

    public static void Shuffle<T>(Random rng, IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
