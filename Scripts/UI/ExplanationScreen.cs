using System;
using System.Collections.Generic;
using Godot;

namespace MatikaHrou.UI;

/// <summary>
/// Vysvetlenie úlohy krok za krokom, zobrazené nad hrou: zadanie, postup, výsledok a poznámka pre rodičov.
/// Tlačidlo „Zapísať iný postup“ je zatiaľ len ukážka (#25).
/// </summary>
public partial class ExplanationScreen : Control
{
    /// <summary>Poznámka pre rodičov pri každom vysvetlení.</summary>
    public const string ParentNote = "Ak ste sa v škole učili iný postup, povedz to rodičom a zapíšte ho do aplikácie.";

    private string _question = "";
    private IReadOnlyList<string> _steps = Array.Empty<string>();
    private string _answer = "";
    private Action? _onContinue;
    private Label _info = null!;

    public ExplanationScreen Setup(string question, IReadOnlyList<string> steps, string answer, Action onContinue)
    {
        _question = question;
        _steps = steps;
        _answer = answer;
        _onContinue = onContinue;
        return this;
    }

    /// <summary>Zatvorí vysvetlenie a pokračuje ďalšou úlohou (aj tlačidlom Späť).</summary>
    public void Continue() => _onContinue?.Invoke();

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;

        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(dim);
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var panel = UiStyle.MakePanel(0.97f);
        panel.CustomMinimumSize = new Vector2(900, 0);
        center.AddChild(panel);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 14);
        panel.AddChild(column);

        column.AddChild(UiStyle.MakeLabel("Ako na to?", 44, UiStyle.Purple, 10));
        column.AddChild(UiStyle.MakeLabel(_question, 40, UiStyle.Text, 8, wrap: true));

        var steps = new VBoxContainer();
        steps.AddThemeConstantOverride("separation", 6);
        column.AddChild(steps);
        for (int i = 0; i < _steps.Count; i++)
        {
            var step = UiStyle.MakeLabel($"{i + 1}.  {_steps[i]}", 30, UiStyle.Text, wrap: true);
            step.HorizontalAlignment = HorizontalAlignment.Left;
            steps.AddChild(step);
        }

        column.AddChild(UiStyle.MakeLabel($"Výsledok: {_answer}", 36, UiStyle.Green.Darkened(0.25f), 6));

        var note = UiStyle.MakeLabel(ParentNote, 20, UiStyle.TextSoft, wrap: true);
        column.AddChild(note);

        _info = UiStyle.MakeLabel("", 20, UiStyle.Blue, wrap: true);
        _info.Visible = false;
        column.AddChild(_info);

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 24);
        column.AddChild(buttons);

        var other = UiStyle.MakeButton("Zapísať iný postup", UiStyle.Blue, 28, new Vector2(340, 88));
        other.Pressed += () =>
        {
            // Prototyp: zápis postupu zo školy príde neskôr.
            _info.Text = "Čoskoro: tu si s rodičmi zapíšete postup, ktorý ste sa učili v škole.";
            _info.Visible = true;
            UiStyle.Bounce(_info, 1.06f);
        };
        buttons.AddChild(other);

        var next = UiStyle.MakeButton("Rozumiem  →", UiStyle.Green, 32, new Vector2(280, 88));
        next.Pressed += Continue;
        buttons.AddChild(next);

        Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(this, "modulate:a", 1.0f, 0.15);
        UiStyle.Bounce(panel, 1.04f);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        if (key.Keycode is Key.Enter or Key.KpEnter or Key.Space or Key.Escape)
        {
            Continue();
        }

        GetViewport().SetInputAsHandled();
    }
}
