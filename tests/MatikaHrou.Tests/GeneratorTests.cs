using System;
using System.Linq;
using System.Text.RegularExpressions;
using MatikaHrou.Logic;
using Xunit;

namespace MatikaHrou.Tests;

public class GeneratorTests
{
    private const int Samples = 2000;

    private static void AssertValidChoices(MathTask task, int expectedCount)
    {
        // Porovnávanie má vždy len tri znamienka <, > a =.
        bool signs = task.Answers.All(a => a is "<" or ">" or "=");
        Assert.Equal(signs ? 3 : expectedCount, task.Answers.Count);
        Assert.Equal(task.Answers.Count, task.Answers.Distinct().Count());
        Assert.InRange(task.CorrectIndex, 0, task.Answers.Count - 1);
    }

    private static int[] Numbers(string text) =>
        Regex.Matches(text, @"\d+").Select(m => int.Parse(m.Value)).ToArray();

    private static GameSettings Settings(Difficulty level) => new() { Difficulty = level };

    [Theory]
    [InlineData(Difficulty.Easy, 1, 10)]
    [InlineData(Difficulty.Medium, 2, 20)]
    [InlineData(Difficulty.Hard, 10, 100)]
    [InlineData(Difficulty.Expert, 50, 1000)]
    public void SimpleAddSub_StaysWithinLevelRange_AndIsCorrect(Difficulty level, int minOperand, int maxSum)
    {
        var settings = Settings(level);
        var gen = new ArithmeticGenerator(new Random(1), settings);
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.SimpleAddSub();
            AssertValidChoices(task, settings.AnswerCount);

            // Vysvetlenie má tvar "a op b = c"; žiadne príliš ľahké čísla (napr. 1 + 1 na vyššej úrovni).
            var n = Numbers(task.Explanation);
            Assert.Equal(3, n.Length);
            Assert.All(n, x => Assert.InRange(x, minOperand, maxSum));
            bool add = task.Explanation.Contains('+');
            Assert.Equal(n[2], add ? n[0] + n[1] : n[0] - n[1]);
            Assert.All(task.Answers, a => Assert.InRange(int.Parse(a), 0, maxSum));

            int expected = task.Question.Contains("? =") ? n[1] : n[2];
            Assert.Equal(expected.ToString(), task.CorrectAnswer);
        }
    }

    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Medium)]
    [InlineData(Difficulty.Hard)]
    [InlineData(Difficulty.Expert)]
    [InlineData(Difficulty.Sage)]
    public void EveryLevelOffersSeveralKindsOfTasks(Difficulty level)
    {
        // Rozlíšime druh úlohy podľa pokynu a tvaru príkladu (čísla nahradíme #).
        var gen = new TaskGenerator(Settings(level), new Random(21));
        foreach (var mode in new[] { GameMode.AddSub, GameMode.MulDiv, GameMode.Geometry })
        {
            var shapes = Enumerable.Range(0, 300)
                .Select(_ => gen.Next(mode))
                .Select(t => Regex.Replace(t.Prompt + "|" + t.Question, @"\d+", "#"))
                .ToHashSet();
            Assert.True(shapes.Count >= 3, $"{level}/{mode}: len {shapes.Count} druhy úloh.");
        }
    }

    [Theory]
    [InlineData(Difficulty.Medium)]
    [InlineData(Difficulty.Hard)]
    [InlineData(Difficulty.Expert)]
    public void HigherLevels_TableHasNoZeroOrOne(Difficulty level)
    {
        var settings = Settings(level);
        var gen = new ArithmeticGenerator(new Random(22), settings);
        for (int i = 0; i < Samples; i++)
        {
            var n = Numbers(gen.Table().Explanation);
            Assert.All(n.Take(3), x => Assert.True(x >= settings.Profile.MinFactor, $"Číslo {x} je pod hranicou úrovne {level}."));
        }
    }

    [Fact]
    public void Medium_OftenCrossesTen()
    {
        var gen = new ArithmeticGenerator(new Random(12), Settings(Difficulty.Medium));
        int crossing = 0;
        for (int i = 0; i < Samples; i++)
        {
            var n = Numbers(gen.SimpleAddSub().Explanation);
            bool add = n[2] == n[0] + n[1];
            bool crosses = add ? n[0] % 10 + n[1] % 10 >= 10 : n[0] % 10 < n[1] % 10;
            crossing += crosses ? 1 : 0;
        }

        Assert.True(crossing > Samples / 2, $"Prechod cez desiatku len v {crossing} z {Samples} príkladov.");
    }

    [Fact]
    public void Expert_MultiStepIsCorrectAndWithin1000()
    {
        var gen = new ArithmeticGenerator(new Random(13), Settings(Difficulty.Expert));
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.MultiStep();
            AssertValidChoices(task, 5);

            // "a op1 b = s, potom s op2 c = r"
            var n = Numbers(task.Explanation);
            bool plusFirst = task.Question.IndexOf('+') < task.Question.IndexOf('−');
            Assert.Equal(n[2], plusFirst ? n[0] + n[1] : n[0] - n[1]);
            Assert.Equal(n[5], plusFirst ? n[3] - n[4] : n[3] + n[4]);
            Assert.All(n, x => Assert.InRange(x, 0, 1000));
            Assert.Equal(n[5].ToString(), task.CorrectAnswer);
        }
    }

    [Fact]
    public void Sage_OrderOfOperationsRespectsPriority()
    {
        var gen = new ArithmeticGenerator(new Random(14), Settings(Difficulty.Sage));
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.OrderOfOperations();
            AssertValidChoices(task, 5);
            Assert.Equal(Evaluate(task.Question), task.NumericAnswer);
        }
    }

    [Fact]
    public void Sage_WordProblemsHaveCorrectResult()
    {
        var gen = new ArithmeticGenerator(new Random(15), Settings(Difficulty.Sage));
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.WordProblem();
            AssertValidChoices(task, 5);
            var n = Numbers(task.Explanation);
            bool add = task.Explanation.Contains('+');
            Assert.Equal(add ? n[^3] + n[^2] : n[^3] - n[^2], n[^1]);
            Assert.Equal(n[^1], task.NumericAnswer);
            Assert.True(n[^1] >= 1);
        }
    }

    [Fact]
    public void Sage_EquationsHaveCorrectUnknown()
    {
        var gen = new ArithmeticGenerator(new Random(16), Settings(Difficulty.Sage));
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.Equation();
            AssertValidChoices(task, 5);
            int x = task.NumericAnswer!.Value;
            var sides = task.Question.Split('=');
            Assert.Equal(int.Parse(sides[1].Trim()), Evaluate(sides[0].Replace("?", x.ToString())));
        }
    }

    [Theory]
    [InlineData(Difficulty.Easy, 5)]
    [InlineData(Difficulty.Medium, 10)]
    public void MulDiv_UsesFactorsUpToLevelLimit(Difficulty level, int maxFactor)
    {
        var settings = Settings(level);
        var gen = new ArithmeticGenerator(new Random(2), settings);
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.Table();
            AssertValidChoices(task, settings.AnswerCount);
            var n = Numbers(task.Explanation);
            if (task.Explanation.Contains(':'))
            {
                // "dividend : divisor = quotient, ..."
                Assert.InRange(n[1], 1, maxFactor);
                Assert.InRange(n[2], 0, maxFactor);
                Assert.Equal(n[0], n[1] * n[2]);
                Assert.Equal(n[2].ToString(), task.CorrectAnswer);
            }
            else
            {
                Assert.InRange(n[0], 0, maxFactor);
                Assert.InRange(n[1], 0, maxFactor);
                Assert.Equal(n[0] * n[1], n[2]);
            }
        }
    }

    [Fact]
    public void Hard_DivisionWithRemainderIsCorrect()
    {
        var gen = new ArithmeticGenerator(new Random(17), Settings(Difficulty.Hard));
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.DivisionWithRemainder();
            AssertValidChoices(task, 4);
            var n = Numbers(task.Question);
            int dividend = n[0], divisor = n[1];
            Assert.Equal($"{dividend / divisor}, zv. {dividend % divisor}", task.CorrectAnswer);
            Assert.True(dividend % divisor > 0);
            Assert.Null(task.NumericAnswer);
        }
    }

    [Fact]
    public void Expert_TwoDigitTimesOneDigitIsCorrect()
    {
        var gen = new ArithmeticGenerator(new Random(18), Settings(Difficulty.Expert));
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.TwoDigit();
            AssertValidChoices(task, 5);
            var n = Numbers(task.Question);
            Assert.InRange(n[0], 10, 99);
            Assert.InRange(n[1], 2, 9);
            Assert.Equal(Evaluate(task.Question.Split('=')[0]), task.NumericAnswer);
        }
    }

    [Fact]
    public void Sage_MulWordProblemsAndCombinationsAreCorrect()
    {
        var gen = new ArithmeticGenerator(new Random(19), Settings(Difficulty.Sage));
        for (int i = 0; i < Samples; i++)
        {
            foreach (var task in new[] { gen.MulWordProblem(), gen.Combinations() })
            {
                AssertValidChoices(task, 5);
                var n = Numbers(task.Explanation);
                bool divide = task.Explanation.Contains(" : ");
                Assert.Equal(divide ? n[0] / n[1] : n[^3] * n[^2], task.NumericAnswer);
            }
        }
    }

    [Fact]
    public void Geometry_EveryKindProducesValidTaskWithVisual()
    {
        var settings = new GameSettings();
        var gen = new GeometryGenerator(new Random(3), settings);
        foreach (var kind in Enum.GetValues<GeometryKind>())
        {
            for (int i = 0; i < 300; i++)
            {
                var task = gen.Create(kind);
                AssertValidChoices(task, settings.AnswerCount);
                Assert.NotNull(task.Visual);
                Assert.Equal(TaskCategory.Geometry, task.Category);
            }
        }
    }

    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Medium)]
    [InlineData(Difficulty.Hard)]
    [InlineData(Difficulty.Expert)]
    [InlineData(Difficulty.Sage)]
    public void Geometry_UsesOnlyKindsOfLevel(Difficulty level)
    {
        var settings = Settings(level);
        var gen = new GeometryGenerator(new Random(4), settings);
        var prompts = settings.Profile.GeometryKinds
            .SelectMany(k => Enumerable.Range(0, 200).Select(_ => gen.Create(k).Prompt))
            .ToHashSet();
        for (int i = 0; i < 500; i++)
        {
            var task = gen.Next();
            AssertValidChoices(task, settings.AnswerCount);
            Assert.Contains(task.Prompt, prompts);
        }
    }

    [Fact]
    public void Geometry_PerimeterAndAngleAnswersMatchExplanation()
    {
        var gen = new GeometryGenerator(new Random(4), new GameSettings());
        for (int i = 0; i < 500; i++)
        {
            var rect = gen.RectanglePerimeter();
            var rn = Numbers(rect.Explanation);
            Assert.Equal(rn.Take(4).Sum(), rn[4]);
            Assert.Equal($"{rn[4]} cm", rect.CorrectAnswer);
            Assert.InRange(rn[4], 1, 100);

            var tri = gen.TriangleMissingAngle();
            var tn = Numbers(tri.Explanation);
            Assert.Equal(180 - tn[1] - tn[2], tn[3]);
            Assert.Equal($"{tn[3]}°", tri.CorrectAnswer);
        }
    }

    [Fact]
    public void Geometry_AreaAndCompositeShapesAreCorrect()
    {
        var gen = new GeometryGenerator(new Random(7), Settings(Difficulty.Sage));
        for (int i = 0; i < 500; i++)
        {
            var area = gen.RectangleArea();
            Assert.Equal(area.Visual!.Cells.Count, area.NumericAnswer);
            Assert.EndsWith("cm²", area.CorrectAnswer);

            var side = gen.SquareSideFromPerimeter();
            Assert.Equal(Numbers(side.Prompt)[0], 4 * side.NumericAnswer);

            var perimeter = gen.CompositePerimeter();
            var labels = perimeter.Visual!.Labels.Select(l => Numbers(l.Text)[0]).ToArray();
            Assert.Equal(6, labels.Length);
            Assert.Equal(labels.Sum(), perimeter.NumericAnswer);
            Assert.Equal(2 * (labels[4] + labels[5]), perimeter.NumericAnswer);

            var composite = gen.CompositeArea();
            var s = composite.Visual!.Labels.Select(l => Numbers(l.Text)[0]).ToArray();
            Assert.Equal(s[4] * s[5] - s[1] * s[2], composite.NumericAnswer);
        }
    }

    [Fact]
    public void Geometry_CountSquaresIsConnectedAndUnique()
    {
        var gen = new GeometryGenerator(new Random(5), new GameSettings());
        for (int i = 0; i < 500; i++)
        {
            var task = gen.CountSquares();
            var cells = task.Visual!.Cells;
            Assert.Equal(cells.Count, cells.Distinct().Count());
            Assert.Equal(cells.Count.ToString(), task.CorrectAnswer);
        }
    }

    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Medium)]
    [InlineData(Difficulty.Hard)]
    [InlineData(Difficulty.Expert)]
    [InlineData(Difficulty.Sage)]
    public void TaskGenerator_AvoidsRepeatsWithinRound(Difficulty level)
    {
        var settings = Settings(level);
        var gen = new TaskGenerator(settings, new Random(6));
        foreach (GameMode mode in Enum.GetValues<GameMode>())
        {
            gen.Reset();
            var tasks = Enumerable.Range(0, 10).Select(_ => gen.Next(mode)).ToList();
            var keys = tasks.Select(t => t.Prompt + t.Question + t.Explanation).ToList();
            Assert.Equal(keys.Count, keys.Distinct().Count());
            Assert.All(tasks, t => AssertValidChoices(t, settings.AnswerCount));
        }
    }

    [Fact]
    public void Sage_MostTasksCanBeAnsweredByTyping()
    {
        var gen = new TaskGenerator(Settings(Difficulty.Sage), new Random(8));
        var tasks = Enumerable.Range(0, 300).Select(_ => gen.Next(GameMode.Mix)).ToList();
        Assert.All(tasks, t => Assert.NotNull(t.NumericAnswer));
    }

    [Theory]
    [InlineData("12", 12, "")]
    [InlineData("36 cm", 36, " cm")]
    [InlineData("24 cm²", 24, " cm²")]
    [InlineData("60°", 60, "°")]
    [InlineData("4, zv. 3", null, "")]
    [InlineData("štvorec", null, "")]
    public void NumericAnswer_ParsesNumbersWithUnits(string answer, int? expected, string unit)
    {
        var task = new MathTask(TaskCategory.AddSub, "", "", new[] { answer }, 0, "");
        Assert.Equal(expected, task.NumericAnswer);
        Assert.Equal(unit, task.AnswerUnit);
    }

    [Fact]
    public void Profiles_AreOrderedFromEasiestToHardest()
    {
        var all = DifficultyProfile.All;
        Assert.Equal(Enum.GetValues<Difficulty>().Length, all.Count);
        for (int i = 0; i < all.Count; i++)
        {
            Assert.Equal((Difficulty)i, all[i].Level);
            Assert.InRange(all[i].AnswerCount, 2, GameSettings.MaxAnswerCount);
            Assert.NotEmpty(all[i].GeometryKinds);
        }

        Assert.True(all[0].MaxSum < all[1].MaxSum && all[1].MaxSum < all[2].MaxSum && all[2].MaxSum < all[3].MaxSum);
    }

    /// <summary>Jednoduchý vyhodnocovač výrazov s +, −, ×, : a zátvorkami (s prednosťou násobenia).</summary>
    private static int Evaluate(string expression)
    {
        var tokens = Regex.Matches(expression.Replace('−', '-').Replace('×', '*').Replace(':', '/'), @"\d+|[-+*/()]")
            .Select(m => m.Value).ToList();
        int pos = 0;

        int Expr()
        {
            int value = Term();
            while (pos < tokens.Count && tokens[pos] is "+" or "-")
            {
                string op = tokens[pos++];
                int rhs = Term();
                value = op == "+" ? value + rhs : value - rhs;
            }

            return value;
        }

        int Term()
        {
            int value = Factor();
            while (pos < tokens.Count && tokens[pos] is "*" or "/")
            {
                string op = tokens[pos++];
                int rhs = Factor();
                value = op == "*" ? value * rhs : value / rhs;
            }

            return value;
        }

        int Factor()
        {
            string token = tokens[pos++];
            if (token == "(")
            {
                int value = Expr();
                pos++; // ")"
                return value;
            }

            return int.Parse(token);
        }

        return Expr();
    }
}
