using System;

namespace MatikaHrou.Logic;

/// <summary>Generuje príklady na sčítanie, odčítanie, násobenie a delenie.</summary>
public sealed class ArithmeticGenerator
{
    private const string Minus = "−";
    private const string Times = "×";
    private const string Divide = ":";

    private readonly Random _rng;
    private readonly GameSettings _settings;

    public ArithmeticGenerator(Random rng, GameSettings settings)
    {
        _rng = rng;
        _settings = settings;
    }

    public MathTask AddSub()
    {
        int max = Math.Max(5, _settings.MaxSum);
        bool add = _rng.Next(2) == 0;
        bool missing = _rng.NextDouble() < 0.2;

        int a, b, result;
        if (add)
        {
            result = _rng.Next(2, max + 1);
            a = _rng.Next(1, result);
            b = result - a;
        }
        else
        {
            a = _rng.Next(2, max + 1);
            b = _rng.Next(1, a + 1);
            result = a - b;
        }

        string op = add ? "+" : Minus;
        string question;
        int correct;
        if (missing)
        {
            question = $"{a} {op} ? = {result}";
            correct = b;
        }
        else
        {
            question = $"{a} {op} {b} = ?";
            correct = result;
        }

        var preferred = new[] { correct + 10, correct - 10, correct + 1, correct - 1, correct + 2, correct - 2 };
        var (answers, index) = Choices.Numeric(_rng, correct, preferred, 0, max, _settings.AnswerCount);
        string prompt = missing ? "Ktoré číslo chýba?" : "Vypočítaj:";
        return new MathTask(TaskCategory.AddSub, prompt, question, answers, index, $"{a} {op} {b} = {result}");
    }

    public MathTask MulDiv()
    {
        int f = Math.Max(1, _settings.MaxFactor);
        bool mul = _rng.Next(2) == 0;
        bool missing = _rng.NextDouble() < 0.2;

        if (mul)
        {
            int a = Factor(f, allowZero: !missing);
            int b = Factor(f, allowZero: !missing);
            if (missing)
            {
                a = Math.Max(1, a);
            }

            int product = a * b;
            string question = missing ? $"{a} {Times} ? = {product}" : $"{a} {Times} {b} = ?";
            int correct = missing ? b : product;
            int max = missing ? f : f * f;
            var preferred = missing
                ? new[] { b + 1, b - 1, product, a }
                : new[] { a + b, product + a, product - a, product + b, product - b, product + 1 };
            var (answers, index) = Choices.Numeric(_rng, correct, preferred, 0, max, _settings.AnswerCount);
            return new MathTask(TaskCategory.MulDiv, missing ? "Ktoré číslo chýba?" : "Vypočítaj:", question, answers, index, $"{a} {Times} {b} = {product}");
        }
        else
        {
            int divisor = _rng.Next(1, f + 1);
            int quotient = Factor(f, allowZero: true);
            int dividend = divisor * quotient;
            string question = $"{dividend} {Divide} {divisor} = ?";
            var preferred = new[] { quotient + 1, quotient - 1, divisor, dividend - divisor };
            var (answers, index) = Choices.Numeric(_rng, quotient, preferred, 0, Math.Max(f, dividend), _settings.AnswerCount);
            return new MathTask(TaskCategory.MulDiv, "Vypočítaj:", question, answers, index, $"{dividend} {Divide} {divisor} = {quotient}, lebo {quotient} {Times} {divisor} = {dividend}");
        }
    }

    /// <summary>Náhodný činiteľ 0..max; nula len zriedka, aby úlohy neboli príliš ľahké.</summary>
    private int Factor(int max, bool allowZero)
    {
        if (allowZero && _rng.NextDouble() < 0.08)
        {
            return 0;
        }

        return _rng.Next(1, max + 1);
    }
}
