using System;
using Godot;

namespace MatikaHrou.UI;

/// <summary>Otázka s tlačidlami Áno a Nie, napr. „Chceš naozaj odísť?“ alebo „Chceš si pomôcť nápovedou?“.</summary>
public partial class ConfirmDialog : Control
{
    private string _question = "Chceš naozaj odísť?";
    private Action? _onYes;
    private Action? _onNo;

    public ConfirmDialog Setup(Action onYes, Action onNo, string? question = null)
    {
        _question = question ?? _question;
        _onYes = onYes;
        _onNo = onNo;
        return this;
    }

    public override void _Ready()
    {
        // Zachytí dotyky, aby sa pod oknom nedalo nič stlačiť.
        MouseFilter = MouseFilterEnum.Stop;

        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(dim);
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var panel = UiStyle.MakePanel(0.97f);
        panel.CustomMinimumSize = new Vector2(620, 0);
        center.AddChild(panel);

        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", 32);
        panel.AddChild(column);

        column.AddChild(UiStyle.MakeLabel(_question, 48, UiStyle.Purple, 10, wrap: true));

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 32);
        column.AddChild(buttons);

        var yes = UiStyle.MakeButton("Áno", UiStyle.Coral, 36, new Vector2(200, 90));
        yes.Pressed += () => _onYes?.Invoke();
        buttons.AddChild(yes);

        var no = UiStyle.MakeButton("Nie", UiStyle.Green, 36, new Vector2(200, 90));
        no.Pressed += () => _onNo?.Invoke();
        buttons.AddChild(no);
        no.CallDeferred(Control.MethodName.GrabFocus);

        Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(this, "modulate:a", 1.0f, 0.15);
        UiStyle.Bounce(panel, 1.06f);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey key)
        {
            return;
        }

        // Esc na počítači znamená „Nie“. Ostatné klávesy nepustí k hre pod oknom.
        if (key is { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            _onNo?.Invoke();
        }

        GetViewport().SetInputAsHandled();
    }
}
