using System;
using Godot;
using MatikaHrou.Logic;

namespace MatikaHrou.UI;

/// <summary>
/// Záverečná obrazovka kola: 0 až 3 veľké hviezdy a hviezdičky za úlohy (celá bez pomoci, polovička s pomocou).
/// Testovanie ukáže prehľad všetkých úloh so správnymi odpoveďami, ostatné režimy počty úloh podľa pomoci.
/// </summary>
public partial class ResultScreen : Control
{
    private RoundResult _round = new(PlayMode.Practice, 0);
    private Confetti? _confetti;
    private Action? _onReplay;
    private Action? _onMenu;

    public ResultScreen Setup(RoundResult round, Confetti confetti, Action onReplay, Action onMenu)
    {
        _round = round;
        _confetti = confetti;
        _onReplay = onReplay;
        _onMenu = onMenu;
        return this;
    }

    public override void _Ready()
    {
        bool test = _round.Mode == PlayMode.Test;

        var center = new CenterContainer();
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var panel = UiStyle.MakePanel();
        panel.CustomMinimumSize = new Vector2(test ? 940 : 760, 0);
        center.AddChild(panel);

        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", test ? 10 : 20);
        panel.AddChild(column);

        int rating = _round.Rating;
        string title = rating switch
        {
            3 => "Si šampión!",
            2 => "Výborná práca!",
            1 => "Dobrý začiatok!",
            _ => "Nevzdávaj sa, skús znova!",
        };
        column.AddChild(UiStyle.MakeLabel(title, test ? 52 : 64, UiStyle.Purple, 14, wrap: true));
        column.AddChild(MakeStars(rating, test ? 0.7f : 1f));

        string stars = RoundResult.FormatStars(_round.Stars);
        column.AddChild(UiStyle.MakeLabel(test ? $"Správne: {stars} z {_round.Total}" : $"Hviezdičky: {stars} z {_round.Total}", 34, UiStyle.Text));

        column.AddChild(test ? MakeOverview() : MakeHelpSummary());

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 24);
        column.AddChild(buttons);

        var replay = UiStyle.MakeButton("Hrať znova", UiStyle.Green, 34, new Vector2(260, 84));
        replay.Pressed += () => _onReplay?.Invoke();
        buttons.AddChild(replay);

        var menu = UiStyle.MakeButton("Menu", UiStyle.Blue, 34, new Vector2(200, 84));
        menu.Pressed += () => _onMenu?.Invoke();
        buttons.AddChild(menu);
    }

    private Control MakeStars(int rating, float scale)
    {
        var stars = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        stars.AddThemeConstantOverride("separation", 18);
        for (int i = 0; i < 3; i++)
        {
            float size = (i == 1 ? 150 : 120) * scale;
            var star = new StarIcon
            {
                Filled = i < rating,
                CustomMinimumSize = new Vector2(size, size),
                SizeFlagsVertical = SizeFlags.ShrinkEnd,
                Scale = Vector2.Zero,
            };
            stars.AddChild(star);
            var tween = CreateTween();
            tween.TweenInterval(0.25 + i * 0.3);
            tween.TweenCallback(Callable.From(() => star.PivotOffset = star.Size / 2));
            tween.TweenProperty(star, "scale", Vector2.One, 0.45).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            if (i < rating)
            {
                tween.TweenCallback(Callable.From(() => _confetti?.Burst(star.GlobalPosition + star.Size / 2, 30)));
            }
        }

        return stars;
    }

    /// <summary>Skúšanie s učením a Učenie: koľko úloh sám, s pomocou a s ukázaným riešením.</summary>
    private Control MakeHelpSummary()
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 14);
        row.AddChild(UiStyle.MakeBadge("Sám:", _round.Count(TaskOutcome.Alone).ToString(), UiStyle.Green, 28));
        row.AddChild(UiStyle.MakeBadge("S pomocou:", _round.Count(TaskOutcome.WithHelp).ToString(), UiStyle.Orange, 28));
        row.AddChild(UiStyle.MakeBadge("Ukázané:", _round.Count(TaskOutcome.Revealed).ToString(), UiStyle.Blue, 28));

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        column.AddChild(row);
        column.AddChild(UiStyle.MakeLabel("Celá hviezdička bez pomoci, polovička s nápovedou alebo po chybe.", 20, UiStyle.TextSoft, wrap: true));
        return column;
    }

    /// <summary>Testovanie: všetky úlohy, odpoveď hráča a správna odpoveď. Dá sa posúvať prstom.</summary>
    private Control MakeOverview()
    {
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(0, 250),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };

        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(list);

        for (int i = 0; i < _round.Tasks.Count; i++)
        {
            list.AddChild(MakeOverviewRow(i + 1, _round.Tasks[i]));
        }

        return scroll;
    }

    private static Control MakeOverviewRow(int number, TaskResult result)
    {
        bool correct = result.Outcome != TaskOutcome.Wrong && result.Outcome != TaskOutcome.Revealed;
        var color = correct ? UiStyle.Green : UiStyle.Coral;

        var box = new StyleBoxFlat { BgColor = color.Lerp(Colors.White, 0.85f), ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 4, ContentMarginBottom = 4 };
        box.SetCornerRadiusAll(16);
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Pass };
        panel.AddThemeStyleboxOverride("panel", box);

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 14);
        panel.AddChild(row);

        var mark = UiStyle.MakeLabel(correct ? "✓" : "✗", 28, color.Darkened(0.2f), 4);
        mark.CustomMinimumSize = new Vector2(30, 0);
        row.AddChild(mark);

        var question = UiStyle.MakeLabel($"{number}.  {result.Question}", 24, UiStyle.Text);
        question.HorizontalAlignment = HorizontalAlignment.Left;
        question.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        question.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        question.ClipText = true;
        row.AddChild(question);

        if (!correct)
        {
            row.AddChild(UiStyle.MakeLabel($"Tvoja: {result.Given}", 22, UiStyle.Coral.Darkened(0.3f)));
        }

        row.AddChild(UiStyle.MakeLabel($"Správne: {result.Correct}", 22, UiStyle.Green.Darkened(0.3f)));
        return panel;
    }
}
