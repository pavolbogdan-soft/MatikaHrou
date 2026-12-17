using MatikaHrou.Logic;
using Xunit;

namespace MatikaHrou.Tests;

public class RoundResultTests
{
    private static MathTask Task() =>
        new(TaskCategory.AddSub, "Vypočítaj:", "8 + 5 = ?", new[] { "12", "13" }, 1, "8 + 2 = 10, potom 10 + 3 = 13");

    [Fact]
    public void SolvedAlone_GivesWholeStar()
    {
        var attempt = new TaskAttempt(Task(), PlayMode.Practice);
        attempt.Submit(true);
        Assert.Equal(TaskOutcome.Alone, TaskResult.OutcomeOf(attempt));
        Assert.Equal(1.0, new TaskResult("q", "13", "13", TaskOutcome.Alone).Stars);
    }

    [Fact]
    public void SolvedAfterMistakeOrHint_GivesHalfStar()
    {
        var mistake = new TaskAttempt(Task(), PlayMode.Practice);
        mistake.Submit(false);
        mistake.Submit(true);
        Assert.Equal(TaskOutcome.WithHelp, TaskResult.OutcomeOf(mistake));

        var hint = new TaskAttempt(Task(), PlayMode.Learn);
        hint.NextHint();
        hint.Submit(true);
        Assert.Equal(TaskOutcome.WithHelp, TaskResult.OutcomeOf(hint));
        Assert.Equal(0.5, new TaskResult("q", "13", "13", TaskOutcome.WithHelp).Stars);
    }

    [Fact]
    public void RevealedOrWrong_GivesNoStar()
    {
        var revealed = new TaskAttempt(Task(), PlayMode.Practice);
        revealed.Submit(false);
        revealed.Submit(false);
        revealed.Submit(false);
        revealed.RevealAnswer();
        Assert.Equal(TaskOutcome.Revealed, TaskResult.OutcomeOf(revealed));

        var test = new TaskAttempt(Task(), PlayMode.Test);
        test.Submit(false);
        Assert.Equal(TaskOutcome.Wrong, TaskResult.OutcomeOf(test));

        Assert.Equal(0.0, new TaskResult("q", "12", "13", TaskOutcome.Revealed).Stars);
        Assert.Equal(0.0, new TaskResult("q", "12", "13", TaskOutcome.Wrong).Stars);
    }

    [Fact]
    public void Round_SumsStarsAndCountsOutcomes()
    {
        var round = new RoundResult(PlayMode.Practice, 4);
        round.Add(new TaskResult("a", "1", "1", TaskOutcome.Alone));
        round.Add(new TaskResult("b", "2", "2", TaskOutcome.Alone));
        round.Add(new TaskResult("c", "3", "3", TaskOutcome.WithHelp));
        round.Add(new TaskResult("d", "5", "4", TaskOutcome.Revealed));

        Assert.Equal(2.5, round.Stars);
        Assert.Equal(2, round.Count(TaskOutcome.Alone));
        Assert.Equal(1, round.Count(TaskOutcome.WithHelp));
        Assert.Equal(1, round.Count(TaskOutcome.Revealed));
        Assert.Equal(2, round.Rating); // 2,5 zo 4 = 62,5 %
    }

    [Theory]
    [InlineData(10, 10, 3)]
    [InlineData(9, 10, 3)]
    [InlineData(8.5, 10, 2)]
    [InlineData(6, 10, 2)]
    [InlineData(5.5, 10, 1)]
    [InlineData(3, 10, 1)]
    [InlineData(2.5, 10, 0)]
    [InlineData(0, 0, 0)]
    public void Rating_DependsOnShareOfStars(double stars, int total, int expected) =>
        Assert.Equal(expected, RoundResult.RatingFor(stars, total));

    [Theory]
    [InlineData(0, "0")]
    [InlineData(0.5, "½")]
    [InlineData(7, "7")]
    [InlineData(7.5, "7½")]
    public void FormatStars_ShowsHalves(double stars, string expected) =>
        Assert.Equal(expected, RoundResult.FormatStars(stars));
}
