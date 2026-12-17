using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MatikaHrou.Logic;

namespace MatikaHrou.UI;

/// <summary>Hlavné menu v poradí: typ úloh, úroveň, režim hry a Štart. Dole počet úloh a zátvorky.</summary>
public partial class MenuScreen : Control
{
    private static readonly GameMode[] TaskTypes = { GameMode.AddSub, GameMode.MulDiv, GameMode.Geometry, GameMode.Mix };
    private static readonly Color[] TypeColors = { UiStyle.Coral, UiStyle.Teal, UiStyle.Orange, UiStyle.Purple };
    private static readonly PlayMode[] PlayModes = { PlayMode.Test, PlayMode.Practice, PlayMode.Learn };

    private GameSettings _settings = new();
    private Action<GameMode>? _onStart;
    private Action? _onSettingsChanged;

    private readonly ChoiceGroup _types = new();
    private readonly ChoiceGroup _levels = new();
    private readonly ChoiceGroup _playModes = new();
    private SettingsDialog? _settingsDialog;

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
        column.AddThemeConstantOverride("separation", 8);
        center.AddChild(column);

        column.AddChild(MakeTitle());

        column.AddChild(UiStyle.MakeLabel("1. Čo chceš trénovať?", 24, UiStyle.TextSoft));
        column.AddChild(MakeTaskTypes());

        column.AddChild(UiStyle.MakeLabel("2. Aká ťažká má byť hra?", 24, UiStyle.TextSoft));
        column.AddChild(MakeLevels());

        column.AddChild(UiStyle.MakeLabel("3. Ako chceš hrať?", 24, UiStyle.TextSoft));
        column.AddChild(MakePlayModes());

        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });
        column.AddChild(MakeBottomRow());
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
        title.AddThemeFontSizeOverride("normal_font_size", 64);
        title.AddThemeConstantOverride("outline_size", 14);
        title.AddThemeColorOverride("font_outline_color", Colors.White);

        var colors = new[] { UiStyle.Coral, UiStyle.Orange, UiStyle.Yellow, UiStyle.Green, UiStyle.Teal, UiStyle.Blue, UiStyle.Purple, UiStyle.Pink };
        int i = 0;
        var letters = "Matika hrou".Select(ch => ch == ' ' ? " " : $"[color=#{colors[i++ % colors.Length].ToHtml(false)}]{ch}[/color]");
        title.Text = "[center][wave amp=30.0 freq=3.0]" + string.Concat(letters) + "[/wave][/center]";
        return title;
    }

    // ---- 1. Typ úloh ----------------------------------------------------------

    private Control MakeTaskTypes()
    {
        var row = MakeRow();
        string?[] symbols = { "+   −", "×   :", null, "+ − × :" };
        string[] captions = { "Sčítanie a odčítanie", "Násobenie a delenie", "Geometria", "Mix všetkého" };

        for (int i = 0; i < TaskTypes.Length; i++)
        {
            var type = TaskTypes[i];
            var color = TypeColors[i];
            var button = UiStyle.MakeButton("", color, 24, new Vector2(272, 104));
            var box = MakeButtonBox(button);

            if (symbols[i] is string symbol)
            {
                box.AddChild(UiStyle.MakeLabel(symbol, 38, Colors.White, 8, color.Darkened(0.45f)));
            }
            else
            {
                var icon = new GeometryIcon { SizeFlagsHorizontal = SizeFlags.ShrinkCenter, Scale = new Vector2(0.75f, 0.75f) };
                box.AddChild(icon);
            }

            box.AddChild(UiStyle.MakeLabel(captions[i], 22, Colors.White, 6, color.Darkened(0.45f)));
            button.Pressed += () =>
            {
                _settings.TaskType = type;
                _types.Select(Array.IndexOf(TaskTypes, type));
                _onSettingsChanged?.Invoke();
            };

            _types.Add(button, color);
            row.AddChild(button);
        }

        _types.Highlight(Array.IndexOf(TaskTypes, _settings.TaskType));
        return row;
    }

    // ---- 2. Úroveň obtiažnosti -------------------------------------------------

    private Control MakeLevels()
    {
        var row = MakeRow();
        foreach (var profile in DifficultyProfile.All)
        {
            var level = profile.Level;
            var color = UiStyle.LevelColor(level);
            var button = UiStyle.MakeButton("", color, 26, new Vector2(214, 96));
            var box = MakeButtonBox(button);

            box.AddChild(UiStyle.MakeLabel(profile.Name, 30, Colors.White, 7, color.Darkened(0.45f)));
            var description = UiStyle.MakeLabel(profile.Description, 16, Colors.White, 4, color.Darkened(0.45f), wrap: true);
            description.CustomMinimumSize = new Vector2(190, 0);
            box.AddChild(description);

            button.Pressed += () =>
            {
                _settings.Difficulty = level;
                _levels.Select((int)level);
                _onSettingsChanged?.Invoke();
            };

            _levels.Add(button, color);
            row.AddChild(button);
        }

        _levels.Highlight((int)_settings.Difficulty);
        return row;
    }

    // ---- 3. Režim hry -----------------------------------------------------------

    private Control MakePlayModes()
    {
        var row = MakeRow();
        foreach (var mode in PlayModes)
        {
            var color = UiStyle.PlayModeColor(mode);
            var button = UiStyle.MakeButton("", color, 26, new Vector2(372, 92));
            var box = MakeButtonBox(button);

            box.AddChild(UiStyle.MakeLabel(UiStyle.PlayModeName(mode), 30, Colors.White, 7, color.Darkened(0.45f)));
            box.AddChild(UiStyle.MakeLabel(UiStyle.PlayModeDescription(mode), 18, Colors.White, 4, color.Darkened(0.45f)));

            button.Pressed += () =>
            {
                _settings.PlayMode = mode;
                _playModes.Select(Array.IndexOf(PlayModes, mode));
                _onSettingsChanged?.Invoke();
            };

            _playModes.Add(button, color);
            row.AddChild(button);
        }

        _playModes.Highlight(Array.IndexOf(PlayModes, _settings.PlayMode));
        return row;
    }

    // ---- Počet úloh, zátvorky a Štart -----------------------------------------------

    private Control MakeBottomRow()
    {
        var row = MakeRow();

        var panel = UiStyle.MakePanel(0.8f);
        panel.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(panel);

        var options = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        options.AddThemeConstantOverride("separation", 12);
        panel.AddChild(options);

        options.AddChild(UiStyle.MakeLabel("Úloh:", 24, UiStyle.TextSoft));
        var roundButton = UiStyle.MakeButton(_settings.TasksPerRound.ToString(), UiStyle.Blue, 26, new Vector2(84, 64));
        roundButton.Pressed += () =>
        {
            var sizes = GameSettings.RoundSizes;
            int idx = Array.IndexOf(sizes, _settings.TasksPerRound);
            _settings.TasksPerRound = sizes[(idx + 1) % sizes.Length];
            roundButton.Text = _settings.TasksPerRound.ToString();
            UiStyle.Bounce(roundButton);
            _onSettingsChanged?.Invoke();
        };
        options.AddChild(roundButton);

        options.AddChild(new Control { CustomMinimumSize = new Vector2(12, 0) });

        // Precvičovanie zátvoriek na akejkoľvek úrovni.
        options.AddChild(UiStyle.MakeLabel("Zátvorky ( ):", 24, UiStyle.TextSoft));
        var parenButton = UiStyle.MakeButton("", UiStyle.Grey, 24, new Vector2(110, 64));
        UpdateParenButton(parenButton);
        parenButton.Pressed += () =>
        {
            _settings.Parentheses = !_settings.Parentheses;
            UpdateParenButton(parenButton);
            UiStyle.Bounce(parenButton);
            _onSettingsChanged?.Invoke();
        };
        options.AddChild(parenButton);

        var settingsButton = UiStyle.MakeButton("Nastavenia", UiStyle.Purple, 26, new Vector2(200, 80));
        settingsButton.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        settingsButton.Pressed += OpenSettings;
        row.AddChild(settingsButton);

        row.AddChild(new Control { CustomMinimumSize = new Vector2(10, 0) });

        var start = UiStyle.MakeButton("Štart  ▶", UiStyle.Green, 44, new Vector2(300, 96));
        start.Pressed += () => _onStart?.Invoke(_settings.TaskType);
        start.CallDeferred(Control.MethodName.GrabFocus);
        row.AddChild(start);

        return row;
    }

    // ---- Nastavenia -----------------------------------------------------------------

    private void OpenSettings()
    {
        if (_settingsDialog is not null)
        {
            return;
        }

        _settingsDialog = new SettingsDialog().Setup(_settings, () => _onSettingsChanged?.Invoke(), CloseSettings);
        AddChild(_settingsDialog);
        _settingsDialog.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    private void CloseSettings()
    {
        _settingsDialog?.QueueFree();
        _settingsDialog = null;
    }

    /// <summary>Tlačidlo Späť: zatvorí otvorené Nastavenia. Vráti false, ak nebolo čo zatvoriť.</summary>
    public bool HandleBack()
    {
        if (_settingsDialog is null)
        {
            return false;
        }

        CloseSettings();
        return true;
    }

    private void UpdateParenButton(Button button)
    {
        button.Text = _settings.Parentheses ? "✓ Áno" : "Nie";
        UiStyle.StyleButton(button, _settings.Parentheses ? UiStyle.Green : UiStyle.Grey, 24);
    }

    // ---- Pomocné --------------------------------------------------------------------

    private static HBoxContainer MakeRow()
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 14);
        return row;
    }

    private static VBoxContainer MakeButtonBox(Button button)
    {
        var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 2);
        button.AddChild(box);
        box.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        return box;
    }

    /// <summary>Skupina tlačidiel, z ktorých je zvolené práve jedno: sýta farba, biely rámik a fajka; ostatné sú bledšie.</summary>
    private sealed class ChoiceGroup
    {
        private readonly List<Button> _buttons = new();
        private readonly List<Color> _colors = new();
        private readonly List<Control> _checks = new();

        public void Add(Button button, Color color)
        {
            var check = MakeCheck();
            button.AddChild(check);
            _buttons.Add(button);
            _colors.Add(color);
            _checks.Add(check);
        }

        public void Select(int index)
        {
            Highlight(index);
            UiStyle.Bounce(_buttons[index], 1.1f);
        }

        public void Highlight(int selectedIndex)
        {
            for (int i = 0; i < _buttons.Count; i++)
            {
                bool selected = i == selectedIndex;
                var button = _buttons[i];
                var color = selected ? _colors[i] : _colors[i].Lerp(UiStyle.Grey, 0.6f);
                int fontSize = button.GetThemeFontSize("font_size");
                UiStyle.StyleButton(button, color, fontSize);
                if (selected)
                {
                    foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" })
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
                _checks[i].Visible = selected;
            }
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
    }
}
