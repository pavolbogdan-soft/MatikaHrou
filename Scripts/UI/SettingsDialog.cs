using System;
using Godot;
using MatikaHrou.Logic;

namespace MatikaHrou.UI;

/// <summary>Okno Nastavenia: či sa hra po chvíli nečinnosti ponúkne s nápovedou a po koľkých sekundách (3 až 60).</summary>
public partial class SettingsDialog : Control
{
    private static readonly int[] Steps = { -5, -1, 1, 5 };

    private GameSettings _settings = new();
    private Action? _onChanged;
    private Action? _onClose;

    private Button _toggle = null!;
    private Label _seconds = null!;
    private Control _intervalRow = null!;
    private readonly Button[] _stepButtons = new Button[Steps.Length];

    public SettingsDialog Setup(GameSettings settings, Action onChanged, Action onClose)
    {
        _settings = settings;
        _onChanged = onChanged;
        _onClose = onClose;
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
        panel.CustomMinimumSize = new Vector2(760, 0);
        center.AddChild(panel);

        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", 22);
        panel.AddChild(column);

        column.AddChild(UiStyle.MakeLabel("Nastavenia", 48, UiStyle.Purple, 10));

        var info = UiStyle.MakeLabel("Keď chvíľu nič nestlačíš, hra sa spýta, či chceš nápovedu.", 22, UiStyle.TextSoft, wrap: true);
        info.CustomMinimumSize = new Vector2(680, 0);
        column.AddChild(info);

        // Zapnúť / vypnúť ponuku nápovedy.
        var toggleRow = MakeRow();
        toggleRow.AddChild(UiStyle.MakeLabel("Ponúkať nápovedu:", 28, UiStyle.Text));
        _toggle = UiStyle.MakeButton("", UiStyle.Grey, 28, new Vector2(170, 84));
        _toggle.Pressed += () =>
        {
            _settings.HintPromptEnabled = !_settings.HintPromptEnabled;
            UiStyle.Bounce(_toggle);
            Changed();
        };
        toggleRow.AddChild(_toggle);
        column.AddChild(toggleRow);

        // Interval v sekundách: dotykové tlačidlá −5, −1, +1, +5.
        var intervalColumn = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        intervalColumn.AddThemeConstantOverride("separation", 10);
        intervalColumn.AddChild(UiStyle.MakeLabel($"Spýtať sa po (od {IdleTimer.MinSeconds} do {IdleTimer.MaxSeconds} sekúnd):", 24, UiStyle.TextSoft));

        var intervalRow = MakeRow();
        for (int i = 0; i < Steps.Length; i++)
        {
            int step = Steps[i];
            var button = UiStyle.MakeButton(step < 0 ? $"−{-step}" : $"+{step}", UiStyle.Blue, 30, new Vector2(96, 84));
            button.Pressed += () =>
            {
                _settings.HintPromptSeconds += step;
                UiStyle.Bounce(_seconds);
                Changed();
            };
            _stepButtons[i] = button;

            if (i == Steps.Length / 2)
            {
                _seconds = UiStyle.MakeLabel("", 40, UiStyle.Purple, 8);
                _seconds.CustomMinimumSize = new Vector2(150, 0);
                intervalRow.AddChild(_seconds);
            }

            intervalRow.AddChild(button);
        }

        intervalColumn.AddChild(intervalRow);
        _intervalRow = intervalColumn;
        column.AddChild(intervalColumn);

        var done = UiStyle.MakeButton("Hotovo", UiStyle.Green, 36, new Vector2(240, 90));
        done.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        done.Pressed += Close;
        column.AddChild(done);
        done.CallDeferred(Control.MethodName.GrabFocus);

        Refresh();

        Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(this, "modulate:a", 1.0f, 0.15);
        UiStyle.Bounce(panel, 1.06f);
    }

    /// <summary>Zatvorí okno (tlačidlo Hotovo, Esc alebo Späť).</summary>
    public void Close() => _onClose?.Invoke();

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey key)
        {
            return;
        }

        if (key is { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            Close();
        }

        GetViewport().SetInputAsHandled();
    }

    private void Changed()
    {
        Refresh();
        _onChanged?.Invoke();
    }

    private void Refresh()
    {
        bool enabled = _settings.HintPromptEnabled;
        _toggle.Text = enabled ? "✓ Áno" : "Nie";
        UiStyle.StyleButton(_toggle, enabled ? UiStyle.Green : UiStyle.Grey, 28);

        int seconds = _settings.HintPromptSeconds;
        _seconds.Text = $"{seconds} s";

        // Pri vypnutej ponuke je interval len pre informáciu, nedá sa meniť.
        _intervalRow.Modulate = enabled ? Colors.White : new Color(1, 1, 1, 0.4f);
        for (int i = 0; i < Steps.Length; i++)
        {
            bool atLimit = Steps[i] < 0 ? seconds <= IdleTimer.MinSeconds : seconds >= IdleTimer.MaxSeconds;
            _stepButtons[i].Disabled = !enabled || atLimit;
        }
    }

    private static HBoxContainer MakeRow()
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 14);
        return row;
    }
}
