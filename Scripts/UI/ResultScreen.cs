using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MatikaHrou.UI;

/// <summary>Záverečná obrazovka kola s hviezdičkami.</summary>
public partial class ResultScreen : Control
{
    private int _score;
    private int _total;
    private IReadOnlyList<string> _mistakes = Array.Empty<string>();
    private Confetti? _confetti;
    private Action? _onReplay;
    private Action? _onMenu;

    public ResultScreen Setup(int score, int total, IReadOnlyList<string> mistakes, Confetti confetti, Action onReplay, Action onMenu)
    {
        _score = score;
        _total = total;
        _mistakes = mistakes;
        _confetti = confetti;
        _onReplay = onReplay;
        _onMenu = onMenu;
        return this;
    }

    /// <summary>0 až 3 veľké hviezdy podľa úspešnosti.</summary>
    public static int Rating(int score, int total)
    {
        if (total <= 0)
        {
            return 0;
        }

        double ratio = (double)score / total;
        return ratio >= 0.9 ? 3 : ratio >= 0.6 ? 2 : ratio >= 0.3 ? 1 : 0;
    }

    public override void _Ready()
    {
        var center = new CenterContainer();
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var panel = UiStyle.MakePanel();
        panel.CustomMinimumSize = new Vector2(720, 0);
        center.AddChild(panel);

        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", _mistakes.Count > 0 ? 12 : 24);
        panel.AddChild(column);

        int rating = Rating(_score, _total);
        string title = rating switch
        {
            3 => "Si šampión!",
            2 => "Výborná práca!",
            1 => "Dobrý začiatok!",
            _ => "Nevzdávaj sa, skús znova!",
        };
        column.AddChild(UiStyle.MakeLabel(title, 64, UiStyle.Purple, 14, wrap: true));

        var stars = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        stars.AddThemeConstantOverride("separation", 18);
        column.AddChild(stars);
        for (int i = 0; i < 3; i++)
        {
            var star = new StarIcon
            {
                Filled = i < rating,
                CustomMinimumSize = i == 1 ? new Vector2(150, 150) : new Vector2(120, 120),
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

        column.AddChild(UiStyle.MakeLabel($"Hviezdičky: {_score} z {_total}", 36, UiStyle.Text));

        // Testovanie: správne odpovede sa ukážu až tu.
        if (_mistakes.Count > 0)
        {
            column.AddChild(UiStyle.MakeLabel("Na tieto sa ešte pozri:", 26, UiStyle.TextSoft));
            const int shown = 4;
            foreach (string mistake in _mistakes.Take(shown))
            {
                column.AddChild(UiStyle.MakeLabel(mistake, 22, UiStyle.Coral.Darkened(0.3f), wrap: true));
            }

            if (_mistakes.Count > shown)
            {
                column.AddChild(UiStyle.MakeLabel($"… a ešte {_mistakes.Count - shown}", 22, UiStyle.TextSoft));
            }
        }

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
}
