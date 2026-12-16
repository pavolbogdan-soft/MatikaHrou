using System;
using System.Linq;
using Godot;
using MatikaHrou.Logic;

namespace MatikaHrou.UI;

/// <summary>Hlavné menu: výber režimu a jednoduché nastavenia obtiažnosti.</summary>
public partial class MenuScreen : Control
{
    private static readonly int[] RoundSizes = { 5, 10, 15, 20 };

    private GameSettings _settings = new();
    private Action<GameMode>? _onStart;

    public MenuScreen Setup(GameSettings settings, Action<GameMode> onStart)
    {
        _settings = settings;
        _onStart = onStart;
        return this;
    }

    public override void _Ready()
    {
        var center = new CenterContainer();
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", 22);
        center.AddChild(column);

        column.AddChild(MakeTitle());
        column.AddChild(UiStyle.MakeLabel("Vyber si, čo chceš trénovať:", 32, UiStyle.TextSoft));

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 26);
        grid.AddThemeConstantOverride("v_separation", 26);
        grid.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        column.AddChild(grid);

        grid.AddChild(ModeCard(GameMode.AddSub, "+   −", "Sčítanie a odčítanie", UiStyle.Coral));
        grid.AddChild(ModeCard(GameMode.MulDiv, "×   :", "Násobenie a delenie", UiStyle.Teal));
        grid.AddChild(ModeCard(GameMode.Geometry, null, "Geometria", UiStyle.Orange));
        grid.AddChild(ModeCard(GameMode.Mix, "+ − × :", "Mix všetkého", UiStyle.Purple));

        column.AddChild(MakeSettings());
    }

    private Control MakeTitle()
    {
        var title = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.Off,
            CustomMinimumSize = new Vector2(900, 0),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        title.AddThemeFontSizeOverride("normal_font_size", 104);
        title.AddThemeConstantOverride("outline_size", 18);
        title.AddThemeColorOverride("font_outline_color", Colors.White);

        var colors = new[] { UiStyle.Coral, UiStyle.Orange, UiStyle.Yellow, UiStyle.Green, UiStyle.Teal, UiStyle.Blue, UiStyle.Purple, UiStyle.Pink };
        int i = 0;
        var letters = "Matika hrou".Select(ch => ch == ' ' ? " " : $"[color=#{colors[i++ % colors.Length].ToHtml(false)}]{ch}[/color]");
        title.Text = "[center][wave amp=40.0 freq=3.0]" + string.Concat(letters) + "[/wave][/center]";
        return title;
    }

    private Button ModeCard(GameMode mode, string? symbol, string caption, Color color)
    {
        var button = UiStyle.MakeButton("", color, 30, new Vector2(400, 160));

        var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 6);
        button.AddChild(box);
        box.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        if (symbol is null)
        {
            var icon = new GeometryIcon { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
            box.AddChild(icon);
        }
        else
        {
            box.AddChild(UiStyle.MakeLabel(symbol, 58, Colors.White, 10, color.Darkened(0.45f)));
        }

        box.AddChild(UiStyle.MakeLabel(caption, 30, Colors.White, 7, color.Darkened(0.45f)));

        button.Pressed += () => _onStart?.Invoke(mode);
        button.MouseEntered += () => UiStyle.Bounce(button, 1.05f);
        return button;
    }

    private Control MakeSettings()
    {
        var panel = UiStyle.MakePanel(0.8f);
        panel.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 14);
        panel.AddChild(row);

        // Počty do 10 / 20 / 50 / 100
        row.AddChild(UiStyle.MakeLabel("Počty do:", 26, UiStyle.TextSoft));
        var sumButton = UiStyle.MakeButton(_settings.MaxSum.ToString(), UiStyle.Coral, 26, new Vector2(90, 56));
        sumButton.Pressed += () =>
        {
            var options = GameSettings.MaxSumOptions;
            int idx = Array.IndexOf(options, _settings.MaxSum);
            _settings.MaxSum = options[(idx + 1) % options.Length];
            sumButton.Text = _settings.MaxSum.ToString();
            UiStyle.Bounce(sumButton);
        };
        row.AddChild(sumButton);

        row.AddChild(Spacer());

        // Násobenie do 2..10
        row.AddChild(UiStyle.MakeLabel("Násobenie do:", 26, UiStyle.TextSoft));
        var factorLabel = UiStyle.MakeLabel(_settings.MaxFactor.ToString(), 32, UiStyle.Text);
        factorLabel.CustomMinimumSize = new Vector2(48, 0);
        var minus = UiStyle.MakeButton("−", UiStyle.Teal, 28, new Vector2(56, 56));
        var plus = UiStyle.MakeButton("+", UiStyle.Teal, 28, new Vector2(56, 56));
        minus.Pressed += () => ChangeFactor(-1, factorLabel);
        plus.Pressed += () => ChangeFactor(+1, factorLabel);
        row.AddChild(minus);
        row.AddChild(factorLabel);
        row.AddChild(plus);

        row.AddChild(Spacer());

        // Počet úloh v kole
        row.AddChild(UiStyle.MakeLabel("Úloh:", 26, UiStyle.TextSoft));
        var roundButton = UiStyle.MakeButton(_settings.TasksPerRound.ToString(), UiStyle.Blue, 26, new Vector2(80, 56));
        roundButton.Pressed += () =>
        {
            int idx = Array.IndexOf(RoundSizes, _settings.TasksPerRound);
            _settings.TasksPerRound = RoundSizes[(idx + 1) % RoundSizes.Length];
            roundButton.Text = _settings.TasksPerRound.ToString();
            UiStyle.Bounce(roundButton);
        };
        row.AddChild(roundButton);

        return panel;
    }

    private void ChangeFactor(int delta, Label label)
    {
        _settings.MaxFactor = Mathf.Clamp(_settings.MaxFactor + delta, GameSettings.MinFactor, GameSettings.MaxFactorLimit);
        label.Text = _settings.MaxFactor.ToString();
        UiStyle.Bounce(label, 1.3f);
    }

    private static Control Spacer() => new Control { CustomMinimumSize = new Vector2(18, 0) };
}
