using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MatikaHrou.Logic;

namespace MatikaHrou.UI;

/// <summary>Hlavné menu: výber úrovne obtiažnosti, typu úloh a počtu úloh v kole.</summary>
public partial class MenuScreen : Control
{
    private static readonly Color[] LevelColors = UiStyle.LevelColors;

    private GameSettings _settings = new();
    private Action<GameMode>? _onStart;
    private Action? _onSettingsChanged;
    private readonly List<Button> _levelButtons = new();
    private readonly List<Control> _levelChecks = new();

    public MenuScreen Setup(GameSettings settings, Action<GameMode> onStart, Action onSettingsChanged)
    {
        _settings = settings;
        _onStart = onStart;
        _onSettingsChanged = onSettingsChanged;
        return this;
    }

    public override void _Ready()
    {
        var center = new CenterContainer();
        AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", 16);
        center.AddChild(column);

        column.AddChild(MakeTitle());

        column.AddChild(UiStyle.MakeLabel("Aká ťažká má byť hra?", 28, UiStyle.TextSoft));
        column.AddChild(MakeLevels());

        column.AddChild(UiStyle.MakeLabel("Vyber si, čo chceš trénovať:", 28, UiStyle.TextSoft));

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 22);
        grid.AddThemeConstantOverride("v_separation", 18);
        grid.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        column.AddChild(grid);

        grid.AddChild(ModeCard(GameMode.AddSub, "+   −", "Sčítanie a odčítanie", UiStyle.Coral));
        grid.AddChild(ModeCard(GameMode.MulDiv, "×   :", "Násobenie a delenie", UiStyle.Teal));
        grid.AddChild(ModeCard(GameMode.Geometry, null, "Geometria", UiStyle.Orange));
        grid.AddChild(ModeCard(GameMode.Mix, "+ − × :", "Mix všetkého", UiStyle.Purple));

        column.AddChild(MakeRoundSize());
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
        title.AddThemeFontSizeOverride("normal_font_size", 88);
        title.AddThemeConstantOverride("outline_size", 16);
        title.AddThemeColorOverride("font_outline_color", Colors.White);

        var colors = new[] { UiStyle.Coral, UiStyle.Orange, UiStyle.Yellow, UiStyle.Green, UiStyle.Teal, UiStyle.Blue, UiStyle.Purple, UiStyle.Pink };
        int i = 0;
        var letters = "Matika hrou".Select(ch => ch == ' ' ? " " : $"[color=#{colors[i++ % colors.Length].ToHtml(false)}]{ch}[/color]");
        title.Text = "[center][wave amp=40.0 freq=3.0]" + string.Concat(letters) + "[/wave][/center]";
        return title;
    }

    // ---- Úroveň obtiažnosti -------------------------------------------------

    private Control MakeLevels()
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 14);

        foreach (var profile in DifficultyProfile.All)
        {
            var level = profile.Level;
            var button = UiStyle.MakeButton("", LevelColors[(int)level], 26, new Vector2(226, 100));

            var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
            box.AddThemeConstantOverride("separation", 2);
            button.AddChild(box);
            box.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

            var color = LevelColors[(int)level];
            box.AddChild(UiStyle.MakeLabel(profile.Name, 32, Colors.White, 7, color.Darkened(0.45f)));
            var description = UiStyle.MakeLabel(profile.Description, 17, Colors.White, 4, color.Darkened(0.45f), wrap: true);
            description.CustomMinimumSize = new Vector2(200, 0);
            box.AddChild(description);

            // Fajka v rohu zvolenej úrovne.
            var check = MakeCheck();
            button.AddChild(check);
            _levelChecks.Add(check);

            button.TooltipText = profile.Description;
            button.Pressed += () => SelectLevel(level);
            row.AddChild(button);
            _levelButtons.Add(button);
        }

        HighlightLevel();
        return row;
    }

    private void SelectLevel(Difficulty level)
    {
        _settings.Difficulty = level;
        HighlightLevel();
        UiStyle.Bounce(_levelButtons[(int)level], 1.1f);
        _onSettingsChanged?.Invoke();
    }

    /// <summary>Zvolená úroveň je sýto farebná, má biely rámik a fajku; ostatné sú bledšie.</summary>
    private void HighlightLevel()
    {
        for (int i = 0; i < _levelButtons.Count; i++)
        {
            bool selected = i == (int)_settings.Difficulty;
            var button = _levelButtons[i];
            var color = selected ? LevelColors[i] : LevelColors[i].Lerp(UiStyle.Grey, 0.6f);
            UiStyle.StyleButton(button, color, 26);
            if (selected)
            {
                foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed" })
                {
                    if (button.GetThemeStylebox(state) is StyleBoxFlat box)
                    {
                        var framed = (StyleBoxFlat)box.Duplicate();
                        framed.BorderColor = Colors.White;
                        framed.BorderWidthLeft = framed.BorderWidthTop = framed.BorderWidthRight = 6;
                        framed.BorderWidthBottom = Mathf.Max(framed.BorderWidthBottom, 6);
                        button.AddThemeStyleboxOverride(state, framed);
                    }
                }
            }

            button.Modulate = selected ? Colors.White : new Color(1, 1, 1, 0.75f);
            _levelChecks[i].Visible = selected;
        }
    }

    private void UpdateParenButton(Button button)
    {
        button.Text = _settings.Parentheses ? "✓ Áno" : "Nie";
        UiStyle.StyleButton(button, _settings.Parentheses ? UiStyle.Green : UiStyle.Grey, 24);
    }

    /// <summary>Zelený krúžok s fajkou v pravom hornom rohu tlačidla.</summary>
    private static Control MakeCheck()
    {
        var box = new StyleBoxFlat
        {
            BgColor = UiStyle.Green,
            BorderColor = Colors.White,
            ShadowColor = new Color(0, 0, 0, 0.2f),
            ShadowSize = 4,
            AntiAliasing = true,
        };
        box.SetBorderWidthAll(4);
        box.SetCornerRadiusAll(24);

        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", box);
        panel.SetAnchorsPreset(LayoutPreset.TopRight);
        panel.OffsetLeft = -30;
        panel.OffsetTop = -16;
        panel.OffsetRight = 16;
        panel.OffsetBottom = 30;

        var mark = UiStyle.MakeLabel("✓", 28, Colors.White, 4, UiStyle.Green.Darkened(0.4f));
        mark.HorizontalAlignment = HorizontalAlignment.Center;
        mark.VerticalAlignment = VerticalAlignment.Center;
        panel.AddChild(mark);
        return panel;
    }

    // ---- Typ úloh -----------------------------------------------------------

    private Button ModeCard(GameMode mode, string? symbol, string caption, Color color)
    {
        var button = UiStyle.MakeButton("", color, 30, new Vector2(400, 132));

        var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 4);
        button.AddChild(box);
        box.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        if (symbol is null)
        {
            var icon = new GeometryIcon { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
            box.AddChild(icon);
        }
        else
        {
            box.AddChild(UiStyle.MakeLabel(symbol, 50, Colors.White, 10, color.Darkened(0.45f)));
        }

        box.AddChild(UiStyle.MakeLabel(caption, 28, Colors.White, 7, color.Darkened(0.45f)));

        button.Pressed += () => _onStart?.Invoke(mode);
        button.MouseEntered += () => UiStyle.Bounce(button, 1.05f);
        return button;
    }

    // ---- Počet úloh -----------------------------------------------------------

    private Control MakeRoundSize()
    {
        var panel = UiStyle.MakePanel(0.8f);
        panel.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 14);
        panel.AddChild(row);

        row.AddChild(UiStyle.MakeLabel("Počet úloh v kole:", 26, UiStyle.TextSoft));
        var roundButton = UiStyle.MakeButton(_settings.TasksPerRound.ToString(), UiStyle.Blue, 26, new Vector2(80, 52));
        roundButton.Pressed += () =>
        {
            var sizes = GameSettings.RoundSizes;
            int idx = Array.IndexOf(sizes, _settings.TasksPerRound);
            _settings.TasksPerRound = sizes[(idx + 1) % sizes.Length];
            roundButton.Text = _settings.TasksPerRound.ToString();
            UiStyle.Bounce(roundButton);
            _onSettingsChanged?.Invoke();
        };
        row.AddChild(roundButton);

        row.AddChild(new Control { CustomMinimumSize = new Vector2(24, 0) });

        // Precvičovanie zátvoriek na akejkoľvek úrovni.
        row.AddChild(UiStyle.MakeLabel("Zátvorky ( ):", 26, UiStyle.TextSoft));
        var parenButton = UiStyle.MakeButton("", UiStyle.Grey, 24, new Vector2(110, 52));
        parenButton.TooltipText = "Pridá úlohy so zátvorkami s číslami podľa zvolenej úrovne.";
        UpdateParenButton(parenButton);
        parenButton.Pressed += () =>
        {
            _settings.Parentheses = !_settings.Parentheses;
            UpdateParenButton(parenButton);
            UiStyle.Bounce(parenButton);
            _onSettingsChanged?.Invoke();
        };
        row.AddChild(parenButton);

        return panel;
    }
}
