using System;
using System.Linq;
using System.Text.RegularExpressions;
using MatikaHrou.Logic;
using Xunit;

namespace MatikaHrou.Tests;

public class ParenthesesTests
{
    private const int Samples = 3000;

    [Theory]
    [InlineData(Difficulty.Easy, 1, 10)]
    [InlineData(Difficulty.Medium, 1, 20)]
    [InlineData(Difficulty.Hard, 1, 100)]
    [InlineData(Difficulty.Expert, 1, 1000)]
    [InlineData(Difficulty.Sage, 1, 100)]
    public void Parentheses_AreCorrectAndFitLevel(Difficulty level, int minNumber, int maxNumber)
    {
        var settings = new GameSettings { Difficulty = level };
        var gen = new ArithmeticGenerator(new Random(31), settings);
        for (int i = 0; i < Samples; i++)
        {
            var task = gen.Parentheses();
            Assert.Contains("(", task.Question);
            Assert.Equal(settings.AnswerCount, task.Answers.Count);
            Assert.Equal(Evaluate(task.Question.Split('=')[0]), task.NumericAnswer);
            var numbers = Regex.Matches(task.Question, @"\d+").Select(m => int.Parse(m.Value)).ToArray();
            Assert.All(numbers, n => Assert.InRange(n, minNumber, maxNumber));
            Assert.InRange(task.NumericAnswer!.Value, 0, maxNumber);
            if (level == Difficulty.Easy)
            {
                Assert.DoesNotContain("×", task.Question);
            }
        }
    }

    [Fact]
    public void Parentheses_AppearOnlyWhenEnabled()
    {
        foreach (bool enabled in new[] { false, true })
        {
            var settings = new GameSettings { Difficulty = Difficulty.Easy, Parentheses = enabled };
            var gen = new ArithmeticGenerator(new Random(32), settings);
            int count = Enumerable.Range(0, 1000).Count(_ => gen.AddSub().Question.Contains('('));
            if (enabled)
            {
                Assert.InRange(count, 250, 550);
            }
            else
            {
                Assert.Equal(0, count);
            }
        }
    }

    /// <summary>Vyhodnotí výraz s +, −, × a zátvorkami.</summary>
    private static int Evaluate(string expression)
    {
        var tokens = Regex.Matches(expression.Replace('−', '-').Replace('×', '*'), @"\d+|[-+*()]").Select(m => m.Value).ToList();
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
            while (pos < tokens.Count && tokens[pos] == "*")
            {
                pos++;
                value *= Factor();
            }

            return value;
        }

        int Factor()
        {
            string token = tokens[pos++];
            if (token == "(")
            {
                int value = Expr();
                pos++;
                return value;
            }

            return int.Parse(token);
        }

        return Expr();
    }
}
