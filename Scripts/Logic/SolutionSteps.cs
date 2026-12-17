using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace MatikaHrou.Logic;

/// <summary>Postup riešenia krok za krokom.</summary>
public static class SolutionSteps
{
    // Vysvetlenia úloh spájajú kroky slovami „potom“, „preto“ a „lebo“, napr. „8 + 2 = 10, potom 10 + 3 = 13“.
    private static readonly Regex StepSeparator = new(@",\s+(?=(?:potom|preto|lebo)\s)", RegexOptions.CultureInvariant);

    /// <summary>Rozdelí vysvetlenie úlohy na samostatné kroky, každý začína veľkým písmenom.</summary>
    public static IReadOnlyList<string> Split(string explanation)
    {
        var steps = new List<string>();
        foreach (string part in StepSeparator.Split(explanation))
        {
            string step = part.Trim();
            if (step.Length == 0)
            {
                continue;
            }

            steps.Add(Capitalize(step));
        }

        return steps;
    }

    /// <summary>Sčítanie cez desiatku po krokoch: 8 + 5 → 8 + 2 = 10, 10 + 3 = 13.</summary>
    public static IReadOnlyList<string> AddCrossingTen(int a, int b)
    {
        int toTen = 10 - a % 10;
        int ten = a + toTen;
        int rest = b - toTen;
        return new[]
        {
            $"Číslo {b} rozlož na {toTen} a {rest}. Najprv doplň {a} do {ten}.",
            $"{a} + {toTen} = {ten}",
            $"{ten} + {rest} = {a + b}",
        };
    }

    /// <summary>Odčítanie cez desiatku po krokoch: 13 − 5 → 13 − 3 = 10, 10 − 2 = 8.</summary>
    public static IReadOnlyList<string> SubtractCrossingTen(int a, int b)
    {
        int toTen = a % 10;
        int ten = a - toTen;
        int rest = b - toTen;
        return new[]
        {
            $"Číslo {b} rozlož na {toTen} a {rest}. Najprv odčítaj {toTen}, budeš na {ten}.",
            $"{a} − {toTen} = {ten}",
            $"{ten} − {rest} = {a - b}",
        };
    }

    /// <summary>Násobilka po krokoch: od suseda, ktorého poznáš (6 × 4 → 5 × 4 = 20, 20 + 4 = 24).</summary>
    public static IReadOnlyList<string> Multiply(int a, int b)
    {
        if (a <= 1 || b <= 1)
        {
            string rule = a == 0 || b == 0 ? "Čokoľvek krát 0 je 0." : "Čokoľvek krát 1 je to isté číslo.";
            return new[] { rule, $"{a} × {b} = {a * b}" };
        }

        if (a <= 3)
        {
            // Malý počet sčítancov: 3 × 7 = 7 + 7 + 7.
            string sum = string.Join(" + ", Repeat(b, a));
            return new[] { $"{a} × {b} je {a}-krát číslo {b}.", $"{sum} = {a * b}" };
        }

        int known = a - 1;
        return new[]
        {
            $"{a} × {b} je o jedno {b} viac ako {known} × {b}.",
            $"{known} × {b} = {known * b}",
            $"{known * b} + {b} = {a * b}",
        };
    }

    private static IEnumerable<int> Repeat(int value, int count)
    {
        for (int i = 0; i < count; i++)
        {
            yield return value;
        }
    }

    private static string Capitalize(string text) =>
        text.Length == 0 ? text : char.ToUpper(text[0]) + text[1..];
}
