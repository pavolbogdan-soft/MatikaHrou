using System;

namespace MatikaHrou.Logic;

/// <summary>Úlohy so zátvorkami s číslami podľa úrovne (voľba „Zátvorky“ v menu).</summary>
public sealed partial class ArithmeticGenerator
{
    /// <summary>Podiel úloh so zátvorkami, keď je voľba zapnutá.</summary>
    public const double ParenthesesShare = 0.4;

    /// <summary>Príklad so zátvorkou, napr. 7 − (2 + 3) na Ľahkom alebo (24 + 16) − 18 na Ťažkom.</summary>
    public MathTask Parentheses()
    {
        var p = Profile;
        int max = Math.Max(10, p.MaxSum);
        int min = Math.Clamp(p.MinOperand, 1, max / 8);
        bool canMultiply = p.Level >= Difficulty.Medium;

        int a, b, c, step, result, trap;
        string question, explanation;
        switch (_rng.Next(canMultiply ? 5 : 4))
        {
            case 0:
                // (a + b) − c
                a = _rng.Next(min, max - min + 1);
                b = _rng.Next(min, max - a + 1);
                step = a + b;
                c = _rng.Next(min, step + 1);
                result = step - c;
                trap = a + b + c;
                question = $"({a} + {b}) {Minus} {c} = ?";
                explanation = $"Najprv zátvorka: {a} + {b} = {step}, potom {step} {Minus} {c} = {result}";
                break;
            case 1:
                // a − (b + c)
                a = _rng.Next(3 * min, max + 1);
                b = _rng.Next(min, a - 2 * min + 1);
                c = _rng.Next(min, a - b - min + 1);
                step = b + c;
                result = a - step;
                trap = a - b + c;
                question = $"{a} {Minus} ({b} + {c}) = ?";
                explanation = $"Najprv zátvorka: {b} + {c} = {step}, potom {a} {Minus} {step} = {result}";
                break;
            case 2:
                // a − (b − c): zátvorka mení výsledok oproti počítaniu zľava.
                a = _rng.Next(3 * min, max + 1);
                b = _rng.Next(2 * min, a + 1);
                c = _rng.Next(min, b - min + 1);
                step = b - c;
                result = a - step;
                trap = a - b - c >= 0 ? a - b - c : result + 2 * c;
                question = $"{a} {Minus} ({b} {Minus} {c}) = ?";
                explanation = $"Najprv zátvorka: {b} {Minus} {c} = {step}, potom {a} {Minus} {step} = {result}";
                break;
            case 3:
                // (a − b) + c
                a = _rng.Next(2 * min, max + 1);
                b = _rng.Next(min, a - min + 1);
                step = a - b;
                c = _rng.Next(min, Math.Max(min, max - step) + 1);
                result = step + c;
                trap = a - (b + c) >= 0 ? a - (b + c) : result + 2;
                question = $"({a} {Minus} {b}) + {c} = ?";
                explanation = $"Najprv zátvorka: {a} {Minus} {b} = {step}, potom {step} + {c} = {result}";
                break;
            default:
            {
                // (a + b) × c, súčin primeraný úrovni.
                int limit = Math.Min(p.MaxFactor, 10);
                c = _rng.Next(2, Math.Min(limit, 5) + 1);
                int sumMax = Math.Max(3, Math.Min(limit, max / c));
                a = _rng.Next(1, sumMax);
                b = _rng.Next(1, sumMax - a + 1);
                step = a + b;
                result = step * c;
                trap = a + b * c;
                question = $"({a} + {b}) {Times} {c} = ?";
                explanation = $"Najprv zátvorka: {a} + {b} = {step}, potom {step} {Times} {c} = {result}";
                break;
            }
        }

        var preferred = new[] { trap, result + 1, result - 1, result + 2, result + 10, result - 10, step };
        var (answers, index) = Choices.Numeric(_rng, result, preferred, 0, Math.Max(max, result + 20), Count);
        return new MathTask(TaskCategory.AddSub, "Najprv vypočítaj zátvorku:", question, answers, index, explanation);
    }
}
