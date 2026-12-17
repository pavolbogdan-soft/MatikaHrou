using System;
using System.Collections.Generic;

namespace MatikaHrou.Logic;

/// <summary>Generuje príklady na sčítanie, odčítanie, násobenie a delenie podľa úrovne obtiažnosti.</summary>
public sealed partial class ArithmeticGenerator
{
    private const string Minus = "−";
    private const string Times = "×";
    private const string Divide = ":";

    private static readonly (string Name, bool Girl)[] Kids =
    {
        ("Janko", false), ("Zuzka", true), ("Peťo", false), ("Ema", true), ("Miško", false), ("Lucka", true), ("Tomáš", false), ("Sofia", true),
    };

    /// <summary>Predmety v 2. páde množného čísla (platí pre počty 5 a viac).</summary>
    private static readonly string[] Items = { "jabĺk", "cukríkov", "pasteliek", "nálepiek", "guličiek", "orieškov", "kartičiek" };

    private readonly Random _rng;
    private readonly GameSettings _settings;

    public ArithmeticGenerator(Random rng, GameSettings settings)
    {
        _rng = rng;
        _settings = settings;
    }

    private DifficultyProfile Profile => _settings.Profile;

    private int Count => _settings.AnswerCount;

    // ======================================================================
    // Sčítanie a odčítanie
    // ======================================================================

    public MathTask AddSub()
    {
        var p = Profile;
        if (_settings.Parentheses && _rng.NextDouble() < ParenthesesShare)
        {
            return Parentheses();
        }

        if (p.AddSubExtras.Count > 0 && _rng.NextDouble() < p.ExtraShare)
        {
            return Extra(p.AddSubExtras[_rng.Next(p.AddSubExtras.Count)]);
        }

        if (p.WordAndOrderTasks)
        {
            return _rng.Next(2) == 0 ? WordProblem() : OrderOfOperations();
        }

        if (_rng.NextDouble() < p.MultiStepShare)
        {
            return MultiStep();
        }

        return SimpleAddSub();
    }

    public MathTask SimpleAddSub()
    {
        var p = Profile;
        int max = Math.Max(5, p.MaxSum);
        bool add = _rng.Next(2) == 0;
        bool missing = _rng.NextDouble() < p.MissingShare;
        bool crossTen = max >= 20 && _rng.NextDouble() < p.CrossTenShare;
        int min = Math.Clamp(p.MinOperand, 1, max / 4);

        int a, b, result;
        if (crossTen && add)
        {
            // 8 + 5: súčet jednotiek prejde cez desiatku.
            a = _rng.Next(2, 10);
            b = _rng.Next(11 - a, 10);
            result = a + b;
        }
        else if (crossTen)
        {
            // 13 − 5: treba si "požičať" desiatku.
            a = _rng.Next(11, 19);
            b = _rng.Next(a % 10 + 1, 10);
            result = a - b;
        }
        else if (add)
        {
            // Obe čísla aspoň MinOperand, napr. na úrovni Ťažké dvojciferné.
            a = _rng.Next(min, max - min + 1);
            b = _rng.Next(min, max - a + 1);
            result = a + b;
        }
        else
        {
            // Odčítanec aj výsledok aspoň MinOperand.
            a = _rng.Next(2 * min, max + 1);
            b = _rng.Next(min, a - min + 1);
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

        int big = max >= 1000 ? 100 : 10;
        var preferred = new[] { correct + big, correct - big, correct + 1, correct - 1, correct + 2, correct - 2, correct + 10, correct - 10 };
        var (answers, index) = Choices.Numeric(_rng, correct, preferred, 0, max, Count);
        string prompt = missing ? "Ktoré číslo chýba?" : "Vypočítaj:";
        var steps = !crossTen ? null : add ? SolutionSteps.AddCrossingTen(a, b) : SolutionSteps.SubtractCrossingTen(a, b);
        return new MathTask(TaskCategory.AddSub, prompt, question, answers, index, $"{a} {op} {b} = {result}", steps: steps);
    }

    /// <summary>Príklad s dvoma krokmi: a + b − c alebo a − b + c.</summary>
    public MathTask MultiStep()
    {
        int max = Profile.MaxSum;
        int lo = Math.Clamp(Profile.MinOperand, 2, max / 8);
        int a, b, c, step, result;
        bool plusFirst = _rng.Next(2) == 0;
        if (plusFirst)
        {
            a = _rng.Next(lo, max / 2 + 1);
            b = _rng.Next(lo, max / 2 + 1);
            step = a + b;
            c = _rng.Next(lo, step - lo + 1);
            result = step - c;
        }
        else
        {
            a = _rng.Next(3 * lo, max + 1);
            b = _rng.Next(lo, a - lo + 1);
            step = a - b;
            c = _rng.Next(lo, max - step + 1);
            result = step + c;
        }

        string op1 = plusFirst ? "+" : Minus;
        string op2 = plusFirst ? Minus : "+";
        string question = $"{a} {op1} {b} {op2} {c} = ?";
        string explanation = $"{a} {op1} {b} = {step}, potom {step} {op2} {c} = {result}";

        // Typické chyby: všetko sčítať, zameniť znamienko, pomýliť sa o desiatku či stovku.
        int allPlus = a + b + c;
        int swapped = plusFirst ? a - b + c : a + b - c;
        var preferred = new[] { allPlus, swapped, result + 10, result - 10, result + 100, result - 100, result + 1, result - 1 };
        var (answers, index) = Choices.Numeric(_rng, result, preferred, 0, Math.Max(max, allPlus), Count);
        return new MathTask(TaskCategory.AddSub, "Vypočítaj postupne zľava:", question, answers, index, explanation);
    }

    /// <summary>Zátvorky a poradie operácií (násobenie má prednosť).</summary>
    public MathTask OrderOfOperations()
    {
        int a, b, c, step, result, trap;
        string question, explanation;
        switch (_rng.Next(4))
        {
            case 0:
                a = _rng.Next(10, 51);
                b = _rng.Next(2, 10);
                c = _rng.Next(2, 10);
                step = b * c;
                result = a + step;
                trap = (a + b) * c;
                question = $"{a} + {b} {Times} {c} = ?";
                explanation = $"Najprv násobíme: {b} {Times} {c} = {step}, potom {a} + {step} = {result}";
                break;
            case 1:
                a = _rng.Next(2, 13);
                b = _rng.Next(2, 21 - a);
                c = _rng.Next(2, 10);
                step = a + b;
                result = step * c;
                trap = a + b * c;
                question = $"({a} + {b}) {Times} {c} = ?";
                explanation = $"Najprv zátvorka: {a} + {b} = {step}, potom {step} {Times} {c} = {result}";
                break;
            case 2:
                a = _rng.Next(20, 101);
                b = _rng.Next(1, a / 2);
                c = _rng.Next(1, a - b);
                step = b + c;
                result = a - step;
                trap = a - b + c;
                question = $"{a} {Minus} ({b} + {c}) = ?";
                explanation = $"Najprv zátvorka: {b} + {c} = {step}, potom {a} {Minus} {step} = {result}";
                break;
            default:
                a = _rng.Next(2, 10);
                b = _rng.Next(2, 10);
                step = a * b;
                c = _rng.Next(1, step);
                result = step - c;
                trap = a * (b - c) > 0 ? a * (b - c) : step + c;
                question = $"{a} {Times} {b} {Minus} {c} = ?";
                explanation = $"Najprv násobíme: {a} {Times} {b} = {step}, potom {step} {Minus} {c} = {result}";
                break;
        }

        var preferred = new[] { trap, result + 10, result - 10, result + 1, result - 1, step };
        var (answers, index) = Choices.Numeric(_rng, result, preferred, 0, 1000, Count);
        return new MathTask(TaskCategory.AddSub, "Pozor na poradie! Vypočítaj:", question, answers, index, explanation);
    }

    /// <summary>Krátka slovná úloha na sčítanie alebo odčítanie.</summary>
    public MathTask WordProblem()
    {
        var (name, girl) = Kids[_rng.Next(Kids.Length)];
        var (name2, _) = OtherKid(name);
        string item = Items[_rng.Next(Items.Length)];
        string la = girl ? "la" : "l";

        int a, b, result;
        string story, question, explanation;
        switch (_rng.Next(5))
        {
            case 0:
                a = _rng.Next(5, 61);
                b = _rng.Next(5, 101 - a);
                result = a + b;
                story = $"{name} ma{la} {a} {item}. Potom dosta{la} ešte {b}.";
                question = $"Koľko {item} má teraz?";
                explanation = $"{a} + {b} = {result}";
                break;
            case 1:
                a = _rng.Next(15, 101);
                b = _rng.Next(5, a - 4);
                result = a - b;
                story = $"{name} ma{la} {a} {item}. {b} z nich rozda{la} kamarátom.";
                question = $"Koľko {item} {(girl ? "jej" : "mu")} zostalo?";
                explanation = $"{a} {Minus} {b} = {result}";
                break;
            case 2:
                a = _rng.Next(5, 61);
                b = _rng.Next(5, 101 - a);
                result = a + b;
                story = $"{name} má {a} {item}. {name2} má o {b} viac.";
                question = $"Koľko {item} má {name2}?";
                explanation = $"O {b} viac znamená sčítať: {a} + {b} = {result}";
                break;
            case 3:
                a = _rng.Next(15, 101);
                b = _rng.Next(5, a - 4);
                result = a - b;
                story = $"{name} má {a} {item}. {name2} má o {b} menej.";
                question = $"Koľko {item} má {name2}?";
                explanation = $"O {b} menej znamená odčítať: {a} {Minus} {b} = {result}";
                break;
            default:
                b = _rng.Next(5, 50);
                a = _rng.Next(b + 1, 101);
                result = a - b;
                story = $"{name} má {a} {item} a {name2} má {b} {item}.";
                question = $"O koľko má {name} viac?";
                explanation = $"Rozdiel zistíme odčítaním: {a} {Minus} {b} = {result}";
                break;
        }

        var preferred = new[] { a + b, Math.Abs(a - b), result + 10, result - 10, result + 1, result - 1 };
        var (answers, index) = Choices.Numeric(_rng, result, preferred, 0, 200, Count);
        return new MathTask(TaskCategory.AddSub, story, question, answers, index, explanation);
    }

    // ======================================================================
    // Násobenie a delenie
    // ======================================================================

    public MathTask MulDiv()
    {
        var p = Profile;
        if (p.MulDivExtras.Count > 0 && _rng.NextDouble() < p.ExtraShare)
        {
            return Extra(p.MulDivExtras[_rng.Next(p.MulDivExtras.Count)]);
        }

        if (p.Equations)
        {
            double roll = _rng.NextDouble();
            return roll < 0.5 ? Equation() : roll < 0.7 ? Combinations() : MulWordProblem();
        }

        if (p.TwoDigitTimesOneDigit && _rng.Next(2) == 0)
        {
            return TwoDigit();
        }

        if (_rng.NextDouble() < p.RemainderShare)
        {
            return DivisionWithRemainder();
        }

        return Table();
    }

    /// <summary>Malá násobilka a delenie bez zvyšku.</summary>
    public MathTask Table()
    {
        var p = Profile;
        int f = Math.Max(1, p.MaxFactor);
        bool mul = _rng.Next(2) == 0;
        bool missing = _rng.NextDouble() < p.MissingShare;

        if (mul)
        {
            int a = Factor(f, allowZero: !missing);
            int b = Factor(f, allowZero: !missing);

            int product = a * b;
            string question = missing ? $"{a} {Times} ? = {product}" : $"{a} {Times} {b} = ?";
            int correct = missing ? b : product;
            int max = missing ? f : f * f;
            var preferred = missing
                ? new[] { b + 1, b - 1, product, a }
                : new[] { a + b, product + a, product - a, product + b, product - b, product + 1 };
            var (answers, index) = Choices.Numeric(_rng, correct, preferred, 0, max, Count);
            return new MathTask(TaskCategory.MulDiv, missing ? "Ktoré číslo chýba?" : "Vypočítaj:", question, answers, index, $"{a} {Times} {b} = {product}", steps: missing ? null : SolutionSteps.Multiply(a, b));
        }
        else
        {
            int divisor = Factor(f, allowZero: false);
            int quotient = Factor(f, allowZero: true);
            int dividend = divisor * quotient;
            string question = $"{dividend} {Divide} {divisor} = ?";
            var preferred = new[] { quotient + 1, quotient - 1, divisor, dividend - divisor };
            var (answers, index) = Choices.Numeric(_rng, quotient, preferred, 0, Math.Max(f, dividend), Count);
            return new MathTask(TaskCategory.MulDiv, "Vypočítaj:", question, answers, index, $"{dividend} {Divide} {divisor} = {quotient}, lebo {quotient} {Times} {divisor} = {dividend}");
        }
    }

    /// <summary>Delenie so zvyškom, napr. 23 : 5 = 4, zv. 3.</summary>
    public MathTask DivisionWithRemainder()
    {
        int f = Math.Max(3, Profile.MaxFactor);
        int divisor = _rng.Next(Math.Clamp(Profile.MinFactor, 2, 6), Math.Min(9, f) + 1);
        int quotient = Factor(f, allowZero: false);
        int remainder = _rng.Next(1, divisor);
        int dividend = divisor * quotient + remainder;

        string correct = RemainderText(quotient, remainder);
        var wrong = new List<string>
        {
            RemainderText(quotient + 1, remainder),
            RemainderText(quotient + 2, remainder),
            (quotient + 1).ToString(),
            quotient.ToString(),
        };
        if (quotient >= 2)
        {
            wrong.Add(RemainderText(quotient - 1, remainder));
        }

        if (remainder + 1 < divisor)
        {
            wrong.Add(RemainderText(quotient, remainder + 1));
        }

        if (remainder >= 2)
        {
            wrong.Add(RemainderText(quotient, remainder - 1));
        }

        var (answers, index) = Choices.FromOptions(_rng, correct, wrong, Count);
        int whole = divisor * quotient;
        string explanation = $"{dividend} {Divide} {divisor} = {quotient}, zvyšok {remainder}, lebo {quotient} {Times} {divisor} = {whole} a {whole} + {remainder} = {dividend}";
        return new MathTask(TaskCategory.MulDiv, "Vydeľ so zvyškom:", $"{dividend} {Divide} {divisor} = ?", answers, index, explanation);
    }

    private static string RemainderText(int quotient, int remainder) => $"{quotient}, zv. {remainder}";

    /// <summary>Dvojciferné číslo krát (alebo deleno) jednociferné.</summary>
    public MathTask TwoDigit()
    {
        if (_rng.Next(2) == 0)
        {
            int tens = _rng.Next(1, 10);
            int units = _rng.Next(1, 10);
            int a = tens * 10 + units;
            int b = _rng.Next(2, 10);
            int product = a * b;
            int tensPart = tens * 10 * b;
            int unitsPart = units * b;
            var preferred = new[] { tensPart + units, product + 10, product - 10, product + b, product - b, product + 1 };
            var (answers, index) = Choices.Numeric(_rng, product, preferred, 0, 1000, Count);
            string explanation = $"{a} {Times} {b} = {tens * 10} {Times} {b} + {units} {Times} {b} = {tensPart} + {unitsPart} = {product}";
            return new MathTask(TaskCategory.MulDiv, "Vypočítaj:", $"{a} {Times} {b} = ?", answers, index, explanation);
        }
        else
        {
            int divisor = _rng.Next(2, 10);
            int quotient = _rng.Next(11, 99 / divisor + 1);
            int dividend = divisor * quotient;
            var preferred = new[] { quotient + 1, quotient - 1, quotient + 10, quotient - 10, quotient + 2 };
            var (answers, index) = Choices.Numeric(_rng, quotient, preferred, 1, 99, Count);
            return new MathTask(TaskCategory.MulDiv, "Vypočítaj:", $"{dividend} {Divide} {divisor} = ?", answers, index, $"{dividend} {Divide} {divisor} = {quotient}, lebo {quotient} {Times} {divisor} = {dividend}");
        }
    }

    /// <summary>Rovnica s neznámou, napr. 3 × ? + 4 = 19.</summary>
    public MathTask Equation()
    {
        int x, result;
        string question, explanation;
        switch (_rng.Next(3))
        {
            case 0:
            {
                int a = _rng.Next(2, 10);
                x = _rng.Next(2, 11);
                int c = _rng.Next(1, 21);
                result = a * x + c;
                question = $"{a} {Times} ? + {c} = {result}";
                explanation = $"Odzadu: {result} {Minus} {c} = {a * x}, potom {a * x} {Divide} {a} = {x}";
                break;
            }

            case 1:
            {
                int a = _rng.Next(2, 10);
                int q = _rng.Next(2, 11);
                x = a * q;
                int c = _rng.Next(1, q);
                result = q - c;
                question = $"? {Divide} {a} {Minus} {c} = {result}";
                explanation = $"Odzadu: {result} + {c} = {q}, potom {q} {Times} {a} = {x}";
                break;
            }

            default:
            {
                x = _rng.Next(2, 16);
                int b = _rng.Next(2, 11);
                int c = _rng.Next(2, 6);
                result = (x + b) * c;
                question = $"(? + {b}) {Times} {c} = {result}";
                explanation = $"Odzadu: {result} {Divide} {c} = {x + b}, potom {x + b} {Minus} {b} = {x}";
                break;
            }
        }

        var preferred = new[] { x + 1, x - 1, x + 2, x - 2, x + 10, result };
        var (answers, index) = Choices.Numeric(_rng, x, preferred, 0, 200, Count);
        return new MathTask(TaskCategory.MulDiv, "Ktoré číslo chýba?", question, answers, index, explanation);
    }

    /// <summary>Jednoduché kombinácie: koľko dvojíc sa dá vytvoriť.</summary>
    public MathTask Combinations()
    {
        int a = _rng.Next(2, 7);
        int b = _rng.Next(2, 7);
        int result = a * b;
        string story, explanation;
        if (_rng.Next(2) == 0)
        {
            story = $"V cukrárni majú {a} {Plural(a, "druhy", "druhov")} zmrzliny a {b} {Plural(b, "druhy", "druhov")} kornútkov. Vyberieš si 1 zmrzlinu a 1 kornútok.";
            explanation = $"Ku každej zmrzline sa hodí {b} {Plural(b, "kornútky", "kornútkov")}: {a} {Times} {b} = {result}";
        }
        else
        {
            string name = Kids[_rng.Next(Kids.Length)].Name;
            story = $"{name} má {a} {Plural(a, "tričká", "tričiek")} a {b} {Plural(b, "šiltovky", "šiltoviek")}. Obliecť si chce 1 tričko a 1 šiltovku.";
            explanation = $"Ku každému tričku sa hodí {b} {Plural(b, "šiltovky", "šiltoviek")}: {a} {Times} {b} = {result}";
        }

        var preferred = new[] { a + b, result + 1, result - 1, result + a, result - b, result + 2 };
        var (answers, index) = Choices.Numeric(_rng, result, preferred, 1, 100, Count);
        return new MathTask(TaskCategory.MulDiv, story, "Koľko je možností?", answers, index, explanation);
    }

    /// <summary>Slovná úloha na násobenie alebo delenie.</summary>
    public MathTask MulWordProblem()
    {
        string item = Items[_rng.Next(Items.Length)];
        if (_rng.Next(2) == 0)
        {
            int plates = _rng.Next(2, 10);
            int each = _rng.Next(5, 11);
            int result = plates * each;
            var preferred = new[] { plates + each, result + each, result - each, result + 10, result - 10, result + 1 };
            var (answers, index) = Choices.Numeric(_rng, result, preferred, 1, 200, Count);
            return new MathTask(TaskCategory.MulDiv, $"Na stole {Plural(plates, "sú", "je")} {plates} {Plural(plates, "taniere", "tanierov")}. Na každom je {each} {item}.", $"Koľko {item} je spolu?", answers, index, $"{plates} {Times} {each} = {result}");
        }
        else
        {
            var (name, girl) = Kids[_rng.Next(Kids.Length)];
            int friends = _rng.Next(2, 10);
            int each = _rng.Next(5, 11);
            int total = friends * each;
            var preferred = new[] { each + 1, each - 1, friends, total - friends, each + 2, each + 10 };
            var (answers, index) = Choices.Numeric(_rng, each, preferred, 1, 200, Count);
            string verb = girl ? "rozdelila" : "rozdelil";
            return new MathTask(TaskCategory.MulDiv, $"{name} {verb} {total} {item} rovnako medzi {friends} kamarátov.", $"Koľko {item} dostal každý?", answers, index, $"{total} {Divide} {friends} = {each}, lebo {each} {Times} {friends} = {total}");
        }
    }

    // ======================================================================
    // Pomocné
    // ======================================================================

    /// <summary>Náhodný činiteľ 0..max; nula len zriedka, aby úlohy neboli príliš ľahké.</summary>
    private int Factor(int max, bool allowZero)
    {
        int min = Profile.MinFactor;
        if (min <= 0 && allowZero && _rng.NextDouble() < 0.08)
        {
            return 0;
        }

        return _rng.Next(Math.Clamp(min, 1, max), max + 1);
    }

    private (string Name, bool Girl) OtherKid(string name)
    {
        (string Name, bool Girl) other;
        do
        {
            other = Kids[_rng.Next(Kids.Length)];
        }
        while (other.Name == name);

        return other;
    }

    /// <summary>Tvar slova podľa počtu: 2 až 4 (few), 5 a viac (many).</summary>
    private static string Plural(int n, string few, string many) => n is >= 2 and <= 4 ? few : many;
}
