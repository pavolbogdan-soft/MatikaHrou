using System;
using System.Linq;

namespace MatikaHrou.Logic;

/// <summary>Ďalšie druhy číselných úloh: porovnávanie, rady, zaokrúhľovanie, rády, dvojnásobok a jednotky.</summary>
public sealed partial class ArithmeticGenerator
{
    private static readonly string[] CompareSigns = { "<", ">", "=" };

    public MathTask Extra(ExtraKind kind) => kind switch
    {
        ExtraKind.Compare => Compare(),
        ExtraKind.Sequence => Sequence(),
        ExtraKind.Rounding => Rounding(),
        ExtraKind.PlaceValue => PlaceValue(),
        ExtraKind.DoubleHalf => DoubleHalf(),
        ExtraKind.Money => Money(),
        ExtraKind.Elapsed => Elapsed(),
        _ => UnitConversion(),
    };

    // ---- Porovnávanie -------------------------------------------------------

    /// <summary>Doplň znamienko: 7 ? 5, na Strednom aj 3 + 9 ? 11.</summary>
    public MathTask Compare()
    {
        int max = Math.Max(10, Profile.MaxSum);
        bool expression = Profile.Level >= Difficulty.Medium && _rng.Next(2) == 0;
        bool equal = _rng.NextDouble() < 0.25;

        int left, right;
        string leftText, explanation;
        string[] steps;
        if (expression)
        {
            bool add = _rng.Next(2) == 0;
            int a, b;
            if (add)
            {
                a = _rng.Next(2, max - 1);
                b = _rng.Next(1, max - a + 1);
                left = a + b;
            }
            else
            {
                a = _rng.Next(3, max + 1);
                b = _rng.Next(1, a);
                left = a - b;
            }

            right = equal ? left : Other(left, max);
            leftText = $"{a} {(add ? "+" : Minus)} {b}";
            explanation = $"{leftText} = {left}, {Relation(left, right)}";
            steps = new[] { $"{leftText} = {left}", $"Porovnaj čísla {left} a {right}.", Capitalize(Relation(left, right)) };
        }
        else
        {
            left = _rng.Next(0, max + 1);
            right = equal ? left : Other(left, max);
            leftText = left.ToString();
            explanation = Relation(left, right);
            steps = new[] { $"Porovnaj čísla {left} a {right}.", Capitalize(Relation(left, right)) };
        }

        string correct = left < right ? "<" : left > right ? ">" : "=";
        var (answers, index) = Choices.FromOptions(_rng, correct, CompareSigns, CompareSigns.Length);
        return new MathTask(TaskCategory.AddSub, "Doplň znamienko <, > alebo =", $"{leftText}   ?   {right}", answers, index, explanation, steps: steps);
    }

    private int Other(int value, int max)
    {
        int other;
        do
        {
            other = Math.Clamp(value + _rng.Next(-4, 5), 0, max);
        }
        while (other == value);

        return other;
    }

    private static string Relation(int left, int right) =>
        left == right ? $"{left} sa rovná {right}, preto {left} = {right}"
        : left > right ? $"{left} je viac ako {right}, preto {left} > {right}"
        : $"{left} je menej ako {right}, preto {left} < {right}";

    // ---- Číselné rady -------------------------------------------------------

    /// <summary>Číselný rad s jedným chýbajúcim číslom, napr. 4, 7, 10, 13, ?.</summary>
    public MathTask Sequence()
    {
        var level = Profile.Level;
        int max = Profile.MaxSum;
        int[] values = new int[5];
        int stepForWrong;
        string rule;

        if (level == Difficulty.Sage)
        {
            if (_rng.Next(2) == 0)
            {
                values[0] = _rng.Next(1, 7);
                for (int i = 1; i < values.Length; i++)
                {
                    values[i] = values[i - 1] * 2;
                }

                rule = "Každé ďalšie číslo je dvojnásobok predchádzajúceho.";
                stepForWrong = values[3];
            }
            else
            {
                int d = _rng.Next(1, 6);
                values[0] = _rng.Next(1, 21);
                for (int i = 1; i < values.Length; i++)
                {
                    values[i] = values[i - 1] + d + i - 1;
                }

                rule = $"Rozdiely sa zväčšujú o 1: +{d}, +{d + 1}, +{d + 2}, +{d + 3}.";
                stepForWrong = 1;
            }
        }
        else
        {
            int step = level switch
            {
                Difficulty.Easy => _rng.Next(1, 3),
                Difficulty.Medium => _rng.Next(2, 6),
                Difficulty.Hard => new[] { 3, 4, 5, 6, 7, 8, 9, 10, 15, 20, 25 }[_rng.Next(11)],
                _ => new[] { 25, 50, 75, 100, 125, 150, 200, 250 }[_rng.Next(8)],
            };
            bool up = level == Difficulty.Easy ? _rng.NextDouble() < 0.7 : _rng.Next(2) == 0;
            int start = _rng.Next(0, max - 4 * step + 1);
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = up ? start + i * step : max - start - i * step;
            }

            rule = $"Každé ďalšie číslo je o {step} {(up ? "väčšie" : "menšie")}.";
            stepForWrong = step;
        }

        // Na vyšších úrovniach môže chýbať aj číslo v strede radu.
        int hide = level >= Difficulty.Hard && _rng.NextDouble() < 0.4 ? _rng.Next(1, 4) : values.Length - 1;
        int correct = values[hide];
        string question = string.Join(", ", values.Select((v, i) => i == hide ? "?" : v.ToString()));

        var preferred = new[] { correct + stepForWrong, correct - stepForWrong, correct + 1, correct - 1, correct + 2, correct + 10 };
        var (answers, index) = Choices.Numeric(_rng, correct, preferred, 0, 2000, Count);
        string prompt = hide == values.Length - 1 ? "Ktoré číslo pokračuje v rade?" : "Ktoré číslo v rade chýba?";
        return new MathTask(TaskCategory.AddSub, prompt, question, answers, index, $"{rule} Chýba {correct}.");
    }

    // ---- Zaokrúhľovanie -----------------------------------------------------

    /// <summary>Zaokrúhli na desiatky (Ťažké) alebo aj na stovky (Expert).</summary>
    public MathTask Rounding()
    {
        bool hundreds = Profile.Level >= Difficulty.Expert && _rng.Next(2) == 0;
        int unit = hundreds ? 100 : 10;
        int n;
        do
        {
            n = Profile.Level >= Difficulty.Expert ? _rng.Next(101, 1000) : _rng.Next(11, 100);
        }
        while (n % unit == 0);

        int digit = n / (unit / 10) % 10;
        int down = n / unit * unit;
        int up = down + unit;
        int rounded = digit >= 5 ? up : down;
        string place = hundreds ? "desiatok" : "jednotiek";
        string direction = digit >= 5 ? "5 alebo viac, zaokrúhlime nahor" : "menej ako 5, zaokrúhlime nadol";
        string explanation = $"Na mieste {place} je {digit}, to je {direction}: {n} ≈ {rounded}";

        var preferred = new[] { digit >= 5 ? down : up, rounded + unit, rounded - unit, n, rounded + unit / 10 };
        var (answers, index) = Choices.Numeric(_rng, rounded, preferred, 0, 1000, Count);
        return new MathTask(TaskCategory.AddSub, hundreds ? "Zaokrúhli na stovky:" : "Zaokrúhli na desiatky:", $"{n} ≈ ?", answers, index, explanation);
    }

    // ---- Stovky, desiatky a jednotky ----------------------------------------

    public MathTask PlaceValue()
    {
        bool threeDigits = Profile.Level >= Difficulty.Expert;
        int h = threeDigits ? _rng.Next(1, 10) : 0;
        int t = _rng.Next(1, 10);
        int u = _rng.Next(1, 10);
        int n = h * 100 + t * 10 + u;
        string parts = threeDigits ? $"{h * 100} + {t * 10} + {u}" : $"{t * 10} + {u}";

        if (_rng.Next(2) == 0)
        {
            // Aká číslica je na danom mieste?
            int place = _rng.Next(threeDigits ? 3 : 2);
            var (name, digit) = place switch
            {
                0 => ("jednotiek", u),
                1 => ("desiatok", t),
                _ => ("stoviek", h),
            };
            var preferred = new[] { u, t, h, digit + 1, digit - 1, digit + 2 };
            var (answers, index) = Choices.Numeric(_rng, digit, preferred, 0, 9, Count);
            return new MathTask(TaskCategory.AddSub, $"Aká číslica je na mieste {name}?", n.ToString(), answers, index, $"{n} = {parts}, na mieste {name} je {digit}");
        }
        else
        {
            // Zlož číslo z rádov.
            string text = threeDigits
                ? $"{CountWord(h, "stovka", "stovky", "stoviek")}, {CountWord(t, "desiatka", "desiatky", "desiatok")} a {CountWord(u, "jednotka", "jednotky", "jednotiek")}"
                : $"{CountWord(t, "desiatka", "desiatky", "desiatok")} a {CountWord(u, "jednotka", "jednotky", "jednotiek")}";
            int reversed = threeDigits ? u * 100 + t * 10 + h : u * 10 + t;
            var preferred = new[] { reversed, n + 10, n - 10, n + 1, h + t + u, threeDigits ? t * 100 + h * 10 + u : t + u };
            var (answers, index) = Choices.Numeric(_rng, n, preferred, 0, 1000, Count);
            return new MathTask(TaskCategory.AddSub, "Aké číslo to je?", text, answers, index, $"{parts} = {n}");
        }
    }

    private static string CountWord(int n, string one, string few, string many) =>
        $"{n} {(n == 1 ? one : n is >= 2 and <= 4 ? few : many)}";

    // ---- Dvojnásobok a polovica ---------------------------------------------

    public MathTask DoubleHalf()
    {
        var (lo, hi) = Profile.Level switch
        {
            Difficulty.Easy => (1, 5),
            Difficulty.Medium => (2, 10),
            _ => (11, 50),
        };

        if (_rng.Next(2) == 0)
        {
            int n = _rng.Next(lo, hi + 1);
            int result = 2 * n;
            var preferred = new[] { n + 2, result + 1, result - 1, result + 2, 3 * n, result + 10 };
            var (answers, index) = Choices.Numeric(_rng, result, preferred, 0, 200, Count);
            return new MathTask(TaskCategory.MulDiv, $"Aký je dvojnásobok čísla {n}?", "Dvojnásobok = ?", answers, index, $"Dvojnásobok je dvakrát toľko: {n} + {n} = {result}");
        }
        else
        {
            int half = _rng.Next(lo, hi + 1);
            int n = 2 * half;
            var preferred = new[] { half + 1, half - 1, half + 2, n - 2, n, half + 10 };
            var (answers, index) = Choices.Numeric(_rng, half, preferred, 0, 200, Count);
            return new MathTask(TaskCategory.MulDiv, $"Aká je polovica z čísla {n}?", "Polovica = ?", answers, index, $"Polovica je jedna z dvoch rovnakých častí: {half} + {half} = {n}");
        }
    }

    // ---- Premena jednotiek --------------------------------------------------

    private static readonly (string Big, string Small, int Factor)[] Units =
    {
        ("m", "cm", 100), ("dm", "cm", 10), ("cm", "mm", 10), ("m", "dm", 10), ("km", "m", 1000), ("kg", "g", 1000), ("h", "min", 60),
    };

    /// <summary>Premena jednotiek (Expert), na úrovni Mudrc aj zložené (3 m 25 cm = ? cm).</summary>
    public MathTask UnitConversion()
    {
        var (big, small, factor) = Units[_rng.Next(Units.Length)];
        int n = _rng.Next(2, factor >= 1000 ? 6 : 10);
        int converted = n * factor;
        int correct;
        string question, explanation, unit;
        int[] preferred;

        if (Profile.Level >= Difficulty.Sage)
        {
            int rest = factor switch
            {
                10 => _rng.Next(1, 10),
                60 => _rng.Next(1, 12) * 5,
                _ => _rng.Next(1, 20) * 5 * (factor / 100),
            };
            correct = converted + rest;
            unit = small;
            question = $"{n} {big} {rest} {small} = ? {small}";
            explanation = $"{n} {big} = {converted} {small}, potom {converted} + {rest} = {correct} {small}";
            preferred = new[] { n + rest, converted, correct + factor, correct - factor, correct + 10, n * 10 + rest };
        }
        else if (_rng.Next(3) > 0)
        {
            correct = converted;
            unit = small;
            question = $"{n} {big} = ? {small}";
            explanation = $"1 {big} = {factor} {small}, preto {n} {big} = {n} {Times} {factor} = {converted} {small}";
            preferred = new[] { n * 10, n * 100, n * 1000, converted + factor, converted - factor, n + factor };
        }
        else
        {
            correct = n;
            unit = big;
            question = $"{converted} {small} = ? {big}";
            explanation = $"1 {big} = {factor} {small}, preto {converted} {Divide} {factor} = {n} {big}";
            preferred = new[] { n + 1, n - 1, n * 10, converted / 10, n + 2, converted };
        }

        var (answers, index) = Choices.Numeric(_rng, correct, preferred.Where(v => v != correct && v > 0), 1, 100000, Count, " " + unit);
        return new MathTask(TaskCategory.MulDiv, "Premeň jednotky:", question, answers, index, explanation);
    }

    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpper(text[0]) + text[1..];
}
