using System;
using System.Linq;
using System.Text.RegularExpressions;
using MatikaHrou.Logic;
using Xunit;

namespace MatikaHrou.Tests;

public class PlayModeTests
{
    private static MathTask Sample(string explanation = "8 + 2 = 10, potom 10 + 3 = 13") =>
        new(TaskCategory.AddSub, "Vypočítaj:", "8 + 5 = ?", new[] { "12", "13", "14" }, 1, explanation);

    // ---------------------------------------------------------------- pravidlá režimov

    [Fact]
    public void Rules_MatchEpicTable()
    {
        var test = PlayModeRules.For(PlayMode.Test);
        Assert.Equal(1, test.MaxAttempts);
        Assert.False(test.HintsAllowed);
        Assert.False(test.HintOnIdle);

        var practice = PlayModeRules.For(PlayMode.Practice);
        Assert.Equal(3, practice.MaxAttempts);
        Assert.True(practice.HintsAllowed);
        Assert.True(practice.HintOnIdle);
        Assert.True(practice.AnswerOnRequest);

        var learn = PlayModeRules.For(PlayMode.Learn);
        Assert.Null(learn.MaxAttempts);
        Assert.True(learn.HintsAllowed);
        Assert.True(learn.ExplainEveryTask);
    }

    // ---------------------------------------------------------------- pokusy

    [Fact]
    public void Test_OneWrongAnswerEndsTask()
    {
        var attempt = new TaskAttempt(Sample(), PlayMode.Test);
        Assert.Equal(AttemptResult.Failed, attempt.Submit(0));
        Assert.True(attempt.Finished);
        Assert.False(attempt.Solved);
        Assert.Throws<InvalidOperationException>(() => attempt.Submit(1));
    }

    [Fact]
    public void Test_HasNoHintsAndNoAnswerDuringRound()
    {
        var attempt = new TaskAttempt(Sample(), PlayMode.Test);
        Assert.False(attempt.CanHint);
        Assert.Null(attempt.NextHint());
        Assert.Throws<InvalidOperationException>(() => attempt.RevealAnswer());
    }

    [Fact]
    public void Test_CorrectFirstTryIsSolvedAlone()
    {
        var attempt = new TaskAttempt(Sample(), PlayMode.Test);
        Assert.Equal(AttemptResult.Correct, attempt.Submit(1));
        Assert.True(attempt.SolvedAlone);
        Assert.False(attempt.ShowExplanation);
    }

    [Fact]
    public void Practice_OffersAnswerAfterThirdMistake()
    {
        var attempt = new TaskAttempt(Sample(), PlayMode.Practice);
        Assert.Equal(AttemptResult.TryAgain, attempt.Submit(0));
        Assert.Throws<InvalidOperationException>(() => attempt.RevealAnswer());
        Assert.Equal(AttemptResult.TryAgain, attempt.Submit(2));
        Assert.Equal(AttemptResult.OfferAnswer, attempt.Submit(0));
        Assert.False(attempt.Finished);

        // Hráč odpoveď odmietol a skúša ďalej; každá ďalšia chyba ponuku zopakuje.
        Assert.Equal(AttemptResult.OfferAnswer, attempt.Submit(2));

        Assert.Equal("13", attempt.RevealAnswer());
        Assert.True(attempt.Finished);
        Assert.True(attempt.ShowExplanation);
    }

    [Fact]
    public void Practice_SolvedWithHintShowsExplanation()
    {
        var attempt = new TaskAttempt(Sample(), PlayMode.Practice);
        Assert.NotNull(attempt.NextHint());
        Assert.Equal(AttemptResult.Correct, attempt.Submit(1));
        Assert.True(attempt.SolvedWithHelp);
        Assert.True(attempt.ShowExplanation);
    }

    [Fact]
    public void Practice_SolvedAloneSkipsExplanation()
    {
        var attempt = new TaskAttempt(Sample(), PlayMode.Practice);
        attempt.Submit(1);
        Assert.False(attempt.ShowExplanation);
    }

    [Fact]
    public void Learn_HasUnlimitedAttemptsAndAlwaysExplains()
    {
        var attempt = new TaskAttempt(Sample(), PlayMode.Learn);
        for (int i = 0; i < 20; i++)
        {
            Assert.Equal(AttemptResult.TryAgain, attempt.Submit(0));
        }

        Assert.Equal(AttemptResult.Correct, attempt.Submit(1));
        Assert.True(attempt.ShowExplanation);
    }

    [Fact]
    public void Hints_StopAfterLastLevel()
    {
        var attempt = new TaskAttempt(Sample(), PlayMode.Learn);
        for (int level = 1; level <= HintLadder.Levels; level++)
        {
            Assert.NotNull(attempt.NextHint());
            Assert.Equal(level, attempt.HintsUsed);
        }

        Assert.False(attempt.CanHint);
        Assert.Null(attempt.NextHint());
    }

    // ---------------------------------------------------------------- časovač nečinnosti

    [Fact]
    public void IdleTimer_DefaultOffersHintAfterFifteenSeconds()
    {
        var timer = new IdleTimer();
        Assert.Equal(15, IdleTimer.DefaultSeconds);
        Assert.False(timer.Tick(14.9));
        Assert.True(timer.Tick(0.2));
        Assert.True(timer.Waiting);
        // Kým je otázka otvorená, znova sa nespýta.
        Assert.False(timer.Tick(100));
    }

    [Fact]
    public void IdleTimer_AsksAgainAfterSameIntervalWhenDeclined()
    {
        var timer = new IdleTimer { Interval = 10 };
        Assert.True(timer.Tick(10));
        timer.Declined();
        Assert.False(timer.Tick(9.9));
        Assert.True(timer.Tick(0.2));
    }

    [Fact]
    public void IdleTimer_ActivityResetsCountdown()
    {
        var timer = new IdleTimer { Interval = 7 };
        Assert.False(timer.Tick(6));
        timer.Activity();
        Assert.False(timer.Tick(6));
        Assert.True(timer.Tick(1));
    }

    [Fact]
    public void IdleTimer_AcceptAndNewTaskStartOver()
    {
        var timer = new IdleTimer { Interval = 5 };
        Assert.True(timer.Tick(5));
        timer.Accepted();
        Assert.False(timer.Waiting);
        Assert.False(timer.Tick(4));

        timer.Restart();
        Assert.False(timer.Tick(4.9));
        Assert.True(timer.Tick(0.1));
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(2, 3)]
    [InlineData(3, 3)]
    [InlineData(30, 30)]
    [InlineData(60, 60)]
    [InlineData(61, 60)]
    [InlineData(500, 60)]
    public void IdleTimer_IntervalStaysBetweenThreeAndSixtySeconds(int requested, int expected)
    {
        var timer = new IdleTimer { Interval = requested };
        Assert.Equal(expected, timer.Interval);
        Assert.Equal(expected, timer.Delay);

        var settings = new GameSettings { HintPromptSeconds = requested };
        Assert.Equal(expected, settings.HintPromptSeconds);
    }

    [Fact]
    public void IdleTimer_DisabledNeverFires()
    {
        var timer = new IdleTimer { Enabled = false };
        Assert.False(timer.Tick(100));
    }

    [Fact]
    public void Settings_HintPromptIsOnWithFifteenSecondsByDefault()
    {
        var settings = new GameSettings();
        Assert.True(settings.HintPromptEnabled);
        Assert.Equal(IdleTimer.DefaultSeconds, settings.HintPromptSeconds);
    }

    // ---------------------------------------------------------------- postup a nápoveda

    [Fact]
    public void Steps_SplitExplanationOnPotomLeboPreto()
    {
        var steps = SolutionSteps.Split("Najprv zátvorka: 3 + 4 = 7, potom 7 − 2 = 5");
        Assert.Equal(new[] { "Najprv zátvorka: 3 + 4 = 7", "Potom 7 − 2 = 5" }, steps);

        Assert.Equal(2, SolutionSteps.Split("12 : 3 = 4, lebo 4 × 3 = 12").Count);
        Assert.Single(SolutionSteps.Split("Je to trojuholník."));
    }

    [Theory]
    [InlineData(8, 5)]
    [InlineData(9, 9)]
    [InlineData(2, 9)]
    public void Steps_AddCrossingTenEndsWithResult(int a, int b)
    {
        var steps = SolutionSteps.AddCrossingTen(a, b);
        Assert.Equal($"{a} + {10 - a} = 10", steps[1]);
        Assert.EndsWith($"= {a + b}", steps[^1]);
    }

    [Theory]
    [InlineData(13, 5)]
    [InlineData(11, 9)]
    [InlineData(18, 9)]
    public void Steps_SubtractCrossingTenEndsWithResult(int a, int b)
    {
        var steps = SolutionSteps.SubtractCrossingTen(a, b);
        Assert.Equal($"{a} − {a % 10} = 10", steps[1]);
        Assert.EndsWith($"= {a - b}", steps[^1]);
    }

    [Theory]
    [InlineData(0, 7)]
    [InlineData(1, 7)]
    [InlineData(3, 7)]
    [InlineData(6, 4)]
    [InlineData(10, 10)]
    public void Steps_MultiplyEndsWithProduct(int a, int b)
    {
        Assert.EndsWith($"= {a * b}", SolutionSteps.Multiply(a, b)[^1]);
    }

    [Fact]
    public void Hints_GoFromTipToFullStepsWithoutAnswer()
    {
        var task = Sample();
        var hints = HintLadder.All(task);
        Assert.Equal(HintLadder.Levels, hints.Count);
        Assert.Equal("Rieš to po krokoch, jeden za druhým.", hints[0]);
        Assert.Equal("8 + 2 = 10", hints[1]);
        Assert.Equal("8 + 2 = 10\nPotom 10 + 3 = ?", hints[2]);
    }

    [Fact]
    public void Hints_SingleStepHasTwoLevels()
    {
        var task = new MathTask(TaskCategory.AddSub, "Vypočítaj:", "4 + 3 = ?", new[] { "6", "7" }, 1, "4 + 3 = 7");
        Assert.Equal(new[] { "Pomôž si prstami alebo si nakresli bodky.", "4 + 3 = ?" }, HintLadder.All(task));
    }

    [Fact]
    public void Hints_KeepGivenNumberAndHideOnlyResult()
    {
        var task = new MathTask(TaskCategory.MulDiv, "Vypočítaj:", "1 × 2 = ?", new[] { "2", "3" }, 0, "1 × 2 = 2");
        Assert.Equal("1 × 2 = ?", HintLadder.Mask(task, "1 × 2 = 2"));
    }

    [Fact]
    public void Hints_HideBothPartsOfRemainderAnswer()
    {
        var task = new MathTask(TaskCategory.MulDiv, "Vydeľ so zvyškom:", "22 : 4 = ?", new[] { "5, zv. 2", "4, zv. 6" }, 0,
            "22 : 4 = 5, zvyšok 2, lebo 5 × 4 = 20 a 20 + 2 = 22");
        Assert.Equal("22 : 4 = ?, zvyšok ?\nLebo ? × 4 = 20 a 20 + ? = 22", HintLadder.All(task)[^1]);
    }

    [Fact]
    public void Hints_MaskOnlyWholeAnswer()
    {
        var task = new MathTask(TaskCategory.AddSub, "Ktoré číslo chýba?", "10 + ? = 13", new[] { "2", "3" }, 1, "10 + 3 = 13");
        Assert.Equal("10 + ? = 13", HintLadder.Mask(task, task.Steps[0]));
    }

    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Medium)]
    [InlineData(Difficulty.Hard)]
    [InlineData(Difficulty.Expert)]
    [InlineData(Difficulty.Sage)]
    public void GeneratedTasks_HaveStepsAndHintsNeverRevealAnswer(Difficulty level)
    {
        var settings = new GameSettings { Difficulty = level, Parentheses = true };
        var generator = new TaskGenerator(settings, new Random(7));
        foreach (GameMode mode in Enum.GetValues<GameMode>())
        {
            for (int i = 0; i < 400; i++)
            {
                var task = generator.Next(mode);
                Assert.NotEmpty(task.Steps);
                Assert.All(task.Steps, step => Assert.False(string.IsNullOrWhiteSpace(step)));

                var hints = HintLadder.All(task);
                Assert.InRange(hints.Count, 2, HintLadder.Levels);
                foreach (string token in HintLadder.AnswerTokens(task))
                {
                    string escaped = Regex.Escape(token);
                    bool given = Regex.IsMatch(task.Question, $@"(?<!\w){escaped}(?!\w)");
                    var reveal = new Regex(given ? $@"=\s*{escaped}(?!\w)" : $@"(?<!\w){escaped}(?!\w)");
                    Assert.All(hints, hint => Assert.False(reveal.IsMatch(hint), $"Nápoveda prezradila {token}: {hint} ({task.Question})"));
                }
            }
        }
    }

    [Fact]
    public void ComparisonHints_DoNotRevealRelation()
    {
        var generator = new ArithmeticGenerator(new Random(5), new GameSettings { Difficulty = Difficulty.Medium });
        for (int i = 0; i < 500; i++)
        {
            var task = generator.Extra(ExtraKind.Compare);
            Assert.EndsWith(task.CorrectAnswer, task.Steps[^1].Split(' ')[^2]);
            foreach (string hint in HintLadder.All(task))
            {
                Assert.DoesNotContain(" je ", hint);
                Assert.DoesNotContain("rovná", hint);
            }
        }
    }

    [Fact]
    public void GeneratedCrossTenAddition_UsesDecompositionSteps()
    {
        var settings = new GameSettings { Difficulty = Difficulty.Medium };
        var generator = new ArithmeticGenerator(new Random(3), settings);
        var crossing = Enumerable.Range(0, 2000)
            .Select(_ => generator.SimpleAddSub())
            .Where(t => t.Steps.Count == 3)
            .ToList();
        Assert.NotEmpty(crossing);
        Assert.All(crossing, t => Assert.StartsWith("Číslo", t.Steps[0]));
    }
}
