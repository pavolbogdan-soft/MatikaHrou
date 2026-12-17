using System;
using System.Linq;
using System.Text.RegularExpressions;
using MatikaHrou.Logic;
using Xunit;

namespace MatikaHrou.Tests;

public class MoneyTimeTests
{
    private const int Samples = 2000;

    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Medium)]
    [InlineData(Difficulty.Hard)]
    [InlineData(Difficulty.Expert)]
    [InlineData(Difficulty.Sage)]
    public void Money_HasValidAnswersAndUnits(Difficulty level)
    {
        var settings = new GameSettings { Difficulty = level };
        var gen = new ArithmeticGenerator(new Random(41), settings);
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.Money();
            Assert.Equal(settings.AnswerCount, task.Answers.Count);
            Assert.Equal(task.Answers.Count, task.Answers.Distinct().Count());
            Assert.NotNull(task.NumericAnswer);
            Assert.True(task.NumericAnswer > 0, task.Question);
            Assert.Contains(task.AnswerUnit, new[] { " €", " c" });
            if (level == Difficulty.Easy)
            {
                Assert.InRange(task.NumericAnswer!.Value, 2, 10);
            }
        }
    }

    [Fact]
    public void Money_EasyCoinsSumIsCorrect()
    {
        var gen = new ArithmeticGenerator(new Random(42), new GameSettings { Difficulty = Difficulty.Easy });
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.Money();
            int sum = Regex.Matches(task.Prompt, @"(\d+) €").Sum(m => int.Parse(m.Groups[1].Value));
            Assert.Equal(sum, task.NumericAnswer);
        }
    }

    [Fact]
    public void Elapsed_MatchesClockTimes()
    {
        var gen = new ArithmeticGenerator(new Random(43), new GameSettings { Difficulty = Difficulty.Expert });
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.Elapsed();
            var times = Regex.Matches(task.Prompt, @"(\d+):(\d\d)").Select(m => int.Parse(m.Groups[1].Value) * 60 + int.Parse(m.Groups[2].Value)).ToArray();
            Assert.Equal(2, times.Length);
            Assert.Equal(times[1] - times[0], task.NumericAnswer);
            Assert.Equal(" min", task.AnswerUnit);
            Assert.Equal(task.Answers.Count, task.Answers.Distinct().Count());
        }
    }

    [Theory]
    [InlineData(Difficulty.Easy, 60)]
    [InlineData(Difficulty.Medium, 15)]
    [InlineData(Difficulty.Hard, 5)]
    public void Clock_ShowsTimeMatchingAnswer(Difficulty level, int step)
    {
        var settings = new GameSettings { Difficulty = level };
        var gen = new GeometryGenerator(new Random(44), settings);
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.Create(GeometryKind.Clock);
            var v = Assert.IsType<ShapeVisual>(task.Visual);
            Assert.Equal(VisualKind.Clock, v.Kind);
            Assert.InRange(v.ClockHour, 1, 12);
            Assert.Equal(0, v.ClockMinute % step);
            Assert.Equal($"{v.ClockHour}:{v.ClockMinute:00}", task.CorrectAnswer);
            Assert.Equal(settings.AnswerCount, task.Answers.Count);
            Assert.Equal(task.Answers.Count, task.Answers.Distinct().Count());
            Assert.All(task.Answers, a => Assert.Matches(@"^(1[0-2]|[1-9]):[0-5]\d$", a));
        }
    }

    [Fact]
    public void MoneyAndTime_AreOfferedOnTheirLevels()
    {
        Assert.All(DifficultyProfile.All, p => Assert.Contains(ExtraKind.Money, p.AddSubExtras));
        Assert.Contains(ExtraKind.Elapsed, DifficultyProfile.For(Difficulty.Expert).AddSubExtras);
        Assert.Contains(GeometryKind.Clock, DifficultyProfile.For(Difficulty.Easy).GeometryKinds);
    }
}
