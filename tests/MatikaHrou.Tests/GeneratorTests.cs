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
        Assert.Equal(expectedCount, task.Answers.Count);
        Assert.Equal(task.Answers.Count, task.Answers.Distinct().Count());
        Assert.InRange(task.CorrectIndex, 0, task.Answers.Count - 1);
    }

    private static int[] Numbers(string text) =>
        Regex.Matches(text, @"\d+").Select(m => int.Parse(m.Value)).ToArray();

    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(100)]
    public void AddSub_StaysWithinLimit_AndIsCorrect(int maxSum)
    {
        var settings = new GameSettings { MaxSum = maxSum };
        var gen = new ArithmeticGenerator(new Random(1), settings);
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.AddSub();
            AssertValidChoices(task, settings.AnswerCount);

            // Vysvetlenie má tvar "a op b = c".
            var n = Numbers(task.Explanation);
            Assert.All(n, x => Assert.InRange(x, 0, maxSum));
            bool add = task.Explanation.Contains('+');
            Assert.Equal(n[2], add ? n[0] + n[1] : n[0] - n[1]);
            Assert.All(task.Answers, a => Assert.InRange(int.Parse(a), 0, maxSum));

            int expected = task.Question.Contains("?  =") || task.Question.Contains("? =") ? n[1] : n[2];
            Assert.Equal(expected.ToString(), task.CorrectAnswer);
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(10)]
    public void MulDiv_UsesFactorsUpToLimit(int maxFactor)
    {
        var settings = new GameSettings { MaxFactor = maxFactor };
        var gen = new ArithmeticGenerator(new Random(2), settings);
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.MulDiv();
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
    public void Geometry_EveryKindProducesValidTaskWithVisual()
    {
        var settings = new GameSettings();
        var gen = new GeometryGenerator(new Random(3), settings);
        for (int kind = 0; kind < gen.KindCount; kind++)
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

    [Fact]
    public void TaskGenerator_AvoidsRepeatsWithinRound()
    {
        var gen = new TaskGenerator(new GameSettings(), new Random(6));
        foreach (GameMode mode in Enum.GetValues<GameMode>())
        {
            gen.Reset();
            var keys = Enumerable.Range(0, 10).Select(_ => gen.Next(mode)).Select(t => t.Question + t.Explanation).ToList();
            Assert.Equal(keys.Count, keys.Distinct().Count());
        }
    }
}
