using System;
using System.Linq;
using System.Text.RegularExpressions;
using MatikaHrou.Logic;
using Xunit;

namespace MatikaHrou.Tests;

public class ExtraAndHistoryTests
{
    private const int Samples = 2000;

    private static int[] Numbers(string text) =>
        Regex.Matches(text, @"\d+").Select(m => int.Parse(m.Value)).ToArray();

    private static ArithmeticGenerator Gen(Difficulty level, int seed) => new(new Random(seed), new GameSettings { Difficulty = level });

    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Medium)]
    public void Compare_SignMatchesValues(Difficulty level)
    {
        var gen = Gen(level, 1);
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.Compare();
            var sides = task.Question.Split('?');
            int left = Evaluate(sides[0]), right = int.Parse(sides[1].Trim());
            string expected = left < right ? "<" : left > right ? ">" : "=";
            Assert.Equal(expected, task.CorrectAnswer);
            Assert.Equal(3, task.Answers.Count);
        }
    }

    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Medium)]
    [InlineData(Difficulty.Hard)]
    [InlineData(Difficulty.Expert)]
    [InlineData(Difficulty.Sage)]
    public void Sequence_FollowsRuleAndStaysInRange(Difficulty level)
    {
        var gen = Gen(level, 2);
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.Sequence();
            int answer = task.NumericAnswer!.Value;
            var values = task.Question.Split(", ").Select(s => s == "?" ? answer : int.Parse(s)).ToArray();
            Assert.Equal(5, values.Length);
            Assert.All(values, v => Assert.InRange(v, 0, 1000));
            var diffs = values.Zip(values.Skip(1), (a, b) => b - a).ToArray();
            bool constant = diffs.Distinct().Count() == 1 && diffs[0] != 0;
            bool doubling = values.Zip(values.Skip(1), (a, b) => b == 2 * a).All(x => x);
            bool growing = diffs.Zip(diffs.Skip(1), (a, b) => b - a == 1).All(x => x);
            Assert.True(constant || (level == Difficulty.Sage && (doubling || growing)), task.Question);
        }
    }

    [Theory]
    [InlineData(Difficulty.Hard)]
    [InlineData(Difficulty.Expert)]
    public void Rounding_IsCorrect(Difficulty level)
    {
        var gen = Gen(level, 3);
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.Rounding();
            int n = Numbers(task.Question)[0];
            int unit = task.Prompt.Contains("stovky") ? 100 : 10;
            Assert.Equal((n + unit / 2) / unit * unit, task.NumericAnswer);
        }
    }

    [Theory]
    [InlineData(Difficulty.Medium)]
    [InlineData(Difficulty.Expert)]
    public void PlaceValue_IsCorrect(Difficulty level)
    {
        var gen = Gen(level, 4);
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.PlaceValue();
            if (task.Prompt.StartsWith("Aká číslica"))
            {
                int n = int.Parse(task.Question);
                int div = task.Prompt.Contains("stoviek") ? 100 : task.Prompt.Contains("desiatok") ? 10 : 1;
                Assert.Equal(n / div % 10, task.NumericAnswer);
            }
            else
            {
                var digits = Numbers(task.Question);
                int expected = digits.Aggregate(0, (acc, d) => acc * 10 + d);
                Assert.Equal(expected, task.NumericAnswer);
            }
        }
    }

    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Hard)]
    public void DoubleHalf_IsCorrect(Difficulty level)
    {
        var gen = Gen(level, 5);
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.DoubleHalf();
            int n = Numbers(task.Prompt)[0];
            Assert.Equal(task.Prompt.Contains("dvojnásobok") ? 2 * n : n / 2, task.NumericAnswer);
        }
    }

    [Theory]
    [InlineData(Difficulty.Expert)]
    [InlineData(Difficulty.Sage)]
    public void UnitConversion_IsCorrect(Difficulty level)
    {
        var factors = new System.Collections.Generic.Dictionary<string, int>
        {
            ["m>cm"] = 100, ["dm>cm"] = 10, ["cm>mm"] = 10, ["m>dm"] = 10, ["km>m"] = 1000, ["kg>g"] = 1000, ["h>min"] = 60,
        };
        var gen = Gen(level, 6);
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.UnitConversion();
            Assert.NotNull(task.NumericAnswer);
            var m = Regex.Match(task.Question, @"^(\d+) (\w+)(?: (\d+) (\w+))? = \? (\w+)$");
            Assert.True(m.Success, task.Question);
            int n = int.Parse(m.Groups[1].Value);
            string from = m.Groups[2].Value, to = m.Groups[5].Value;
            if (m.Groups[3].Success)
            {
                Assert.Equal(n * factors[$"{from}>{to}"] + int.Parse(m.Groups[3].Value), task.NumericAnswer);
            }
            else if (factors.TryGetValue($"{from}>{to}", out int f))
            {
                Assert.Equal(n * f, task.NumericAnswer);
            }
            else
            {
                Assert.Equal(n / factors[$"{to}>{from}"], task.NumericAnswer);
            }

            Assert.EndsWith(" " + to, task.CorrectAnswer);
        }
    }

    [Fact]
    public void History_CountsAndRecency()
    {
        var history = new TaskHistory { RecentWindow = 3 };
        history.Record("a");
        history.Record("b");
        history.Record("a");
        Assert.Equal(2, history.Count("a"));
        Assert.True(history.IsRecent("b"));
        history.Record("c");
        history.Record("d");
        history.Record("e");
        Assert.False(history.IsRecent("b"));
        Assert.Equal("a", history.MostShown(1).Single().Key);
    }

    [Fact]
    public void History_RoundTripsThroughExport()
    {
        var history = new TaskHistory();
        foreach (var key in new[] { "x|1", "y|2", "x|1" })
        {
            history.Record(key);
        }

        var copy = new TaskHistory();
        copy.Import(history.Export().ToList());
        Assert.Equal(3, copy.Total);
        Assert.Equal(2, copy.Count("x|1"));
        Assert.True(copy.IsRecent("y|2"));
    }

    [Fact]
    public void History_KeepsOnlyCapacity()
    {
        var history = new TaskHistory();
        for (int i = 0; i < TaskHistory.Capacity + 50; i++)
        {
            history.Record($"k{i}");
        }

        Assert.Equal(TaskHistory.Capacity, history.Total);
        Assert.Equal(0, history.Count("k0"));
    }

    [Fact]
    public void Generator_AvoidsTasksSeenInPreviousRounds()
    {
        // Hard má veľa rôznych príkladov: počas 10 kôl sa nesmie úloha zopakovať v rámci okna histórie.
        var gen = new TaskGenerator(new GameSettings { Difficulty = Difficulty.Hard }, new Random(7));
        var keys = new System.Collections.Generic.List<string>();
        for (int round = 0; round < 10; round++)
        {
            gen.Reset();
            for (int i = 0; i < 10; i++)
            {
                keys.Add(TaskHistory.KeyOf(gen.Next(GameMode.AddSub)));
            }
        }

        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.Equal(100, gen.History.Total);
    }

    [Fact]
    public void Generator_PrefersLeastSeenTasksWhenPoolIsSmall()
    {
        // Ľahká geometria má málo rôznych úloh; po mnohých kolách majú byť zobrazené rovnomerne.
        var gen = new TaskGenerator(new GameSettings { Difficulty = Difficulty.Easy }, new Random(8));
        for (int round = 0; round < 60; round++)
        {
            gen.Reset();
            for (int i = 0; i < 10; i++)
            {
                gen.Next(GameMode.Geometry);
            }
        }

        var counts = gen.History.MostShown(1000).Select(x => x.Count).ToArray();
        Assert.True(counts.Max() <= 4 * counts.Average(), $"max {counts.Max()}, priemer {counts.Average():0.0}");
    }

    private static int Evaluate(string expression)
    {
        var tokens = Regex.Matches(expression.Replace('−', '-'), @"\d+|[-+]").Select(m => m.Value).ToArray();
        int value = int.Parse(tokens[0]);
        for (int i = 1; i < tokens.Length; i += 2)
        {
            value = tokens[i] == "+" ? value + int.Parse(tokens[i + 1]) : value - int.Parse(tokens[i + 1]);
        }

        return value;
    }
}
