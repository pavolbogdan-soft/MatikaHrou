using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MatikaHrou.Logic;

namespace MatikaHrou.UI;

/// <summary>Obrazovka s úlohami: otázka, obrázok, odpovede (výberom alebo písaním) a odmeny.</summary>
public partial class GameScreen : Control
{
    private static readonly Color[] AnswerColors = { UiStyle.Coral, UiStyle.Teal, UiStyle.Orange, UiStyle.Purple, UiStyle.Blue, UiStyle.Pink };
    private static readonly string[] Praise = { "Výborne!", "Super!", "Bravo!", "Paráda!", "Si jednotka!", "Skvelé!", "Presne tak!" };
    private const int MaxAttempts = 2;
    private const int MaxTypedDigits = 4;

    private GameMode _mode;
    private GameSettings _settings = new();
    private TaskGenerator _generator = null!;
    private Confetti? _confetti;
    private Action<int, int>? _onFinished;
    private Action? _onMenu;

    private readonly List<Button> _answerButtons = new();
    private Label _progressLabel = null!;
    private ProgressBar _progressBar = null!;
    private Label _scoreLabel = null!;
    private StarIcon _scoreStar = null!;
    private PanelContainer _card = null!;
    private Label _promptLabel = null!;
    private Label _questionLabel = null!;
    private ShapeView _shapeView = null!;
    private Label _feedbackLabel = null!;
    private Button _nextButton = null!;
    private HBoxContainer _choiceRow = null!;
    private HBoxContainer _keypadRow = null!;
    private PanelContainer _entryPanel = null!;
    private Label _entryLabel = null!;

    private MathTask _task = null!;
    private int _index;
    private int _score;
    private int _attempts;
    private bool _locked;
    private bool _typed;
    private string _entry = "";

    public GameScreen Setup(GameMode mode, GameSettings settings, TaskGenerator generator, Confetti confetti, Action<int, int> onFinished, Action onMenu)
    {
        _mode = mode;
        _settings = settings;
        _generator = generator;
        _confetti = confetti;
        _onFinished = onFinished;
        _onMenu = onMenu;
        return this;
    }

    public override void _Ready()
    {
        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride("margin_" + side, 26);
        }

        AddChild(margin);
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 18);
        margin.AddChild(column);

        column.AddChild(MakeTopBar());

        _card = UiStyle.MakePanel();
        _card.SizeFlagsVertical = SizeFlags.ExpandFill;
        column.AddChild(_card);

        var cardBox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        cardBox.AddThemeConstantOverride("separation", 8);
        _card.AddChild(cardBox);

        _promptLabel = UiStyle.MakeLabel("", 32, UiStyle.TextSoft, wrap: true);
        cardBox.AddChild(_promptLabel);

        _questionLabel = UiStyle.MakeLabel("", 96, UiStyle.Text, 12, wrap: true);
        cardBox.AddChild(_questionLabel);

        _shapeView = new ShapeView { SizeFlagsVertical = SizeFlags.ExpandFill };
        cardBox.AddChild(_shapeView);

        var feedbackRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, CustomMinimumSize = new Vector2(0, 64) };
        feedbackRow.AddThemeConstantOverride("separation", 20);
        column.AddChild(feedbackRow);

        _feedbackLabel = UiStyle.MakeLabel("", 30, UiStyle.Text, 8, wrap: true);
        _feedbackLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        feedbackRow.AddChild(_feedbackLabel);

        _nextButton = UiStyle.MakeButton("Ďalej  →", UiStyle.Green, 30, new Vector2(200, 64));
        _nextButton.Pressed += NextTask;
        _nextButton.Visible = false;
        feedbackRow.AddChild(_nextButton);

        _choiceRow = new HBoxContainer();
        _choiceRow.AddThemeConstantOverride("separation", 20);
        column.AddChild(_choiceRow);

        for (int i = 0; i < GameSettings.MaxAnswerCount; i++)
        {
            int index = i;
            var button = UiStyle.MakeButton("", AnswerColors[i % AnswerColors.Length], 44, new Vector2(0, 116));
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.Pressed += () => OnAnswer(index);
            _choiceRow.AddChild(button);
            _answerButtons.Add(button);
        }

        _keypadRow = MakeKeypad();
        column.AddChild(_keypadRow);

        _generator.Reset();
        LoadTask();
    }

    private Control MakeTopBar()
    {
        var bar = new HBoxContainer();
        bar.AddThemeConstantOverride("separation", 16);

        var menu = UiStyle.MakeButton("←  Menu", UiStyle.Blue, 26, new Vector2(150, 58));
        menu.Pressed += () => _onMenu?.Invoke();
        bar.AddChild(menu);

        bar.AddChild(new Control { CustomMinimumSize = new Vector2(10, 0) });
        // Zvolená úroveň je počas celého kola viditeľná.
        bar.AddChild(UiStyle.MakeLevelBadge(_settings.Profile));

        bar.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

        _progressLabel = UiStyle.MakeLabel("", 28, UiStyle.Text, 6);
        bar.AddChild(_progressLabel);

        _progressBar = new ProgressBar
        {
            CustomMinimumSize = new Vector2(280, 30),
            ShowPercentage = false,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        var bg = new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.8f) };
        bg.SetCornerRadiusAll(15);
        var fill = new StyleBoxFlat { BgColor = UiStyle.Green };
        fill.SetCornerRadiusAll(15);
        _progressBar.AddThemeStyleboxOverride("background", bg);
        _progressBar.AddThemeStyleboxOverride("fill", fill);
        bar.AddChild(_progressBar);

        bar.AddChild(new Control { CustomMinimumSize = new Vector2(20, 0) });

        _scoreStar = new StarIcon { CustomMinimumSize = new Vector2(56, 56) };
        bar.AddChild(_scoreStar);
        _scoreLabel = UiStyle.MakeLabel("0", 40, UiStyle.Text, 8);
        _scoreLabel.CustomMinimumSize = new Vector2(50, 0);
        bar.AddChild(_scoreLabel);

        return bar;
    }

    /// <summary>Číselná klávesnica pre odpoveď písaním (úroveň Mudrc).</summary>
    private HBoxContainer MakeKeypad()
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 24);

        _entryPanel = UiStyle.MakePanel();
        _entryPanel.CustomMinimumSize = new Vector2(300, 0);
        row.AddChild(_entryPanel);
        _entryLabel = UiStyle.MakeLabel("", 56, UiStyle.Text, 8);
        _entryPanel.AddChild(_entryLabel);

        var grid = new GridContainer { Columns = 6 };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        row.AddChild(grid);

        var keys = new[] { "1", "2", "3", "4", "5", "⌫", "6", "7", "8", "9", "0", "OK" };
        for (int i = 0; i < keys.Length; i++)
        {
            string key = keys[i];
            var color = key switch
            {
                "OK" => UiStyle.Green,
                "⌫" => UiStyle.Coral,
                _ => AnswerColors[i % AnswerColors.Length],
            };
            var button = UiStyle.MakeButton(key, color, 34, new Vector2(key == "OK" ? 110 : 84, 62));
            button.Pressed += () =>
            {
                if (key == "OK")
                {
                    SubmitTyped();
                }
                else if (key == "⌫")
                {
                    Backspace();
                }
                else
                {
                    TypeDigit(key[0]);
                }

                UiStyle.Bounce(button, 1.08f);
            };
            grid.AddChild(button);
        }

        return row;
    }

    private void LoadTask()
    {
        _task = _generator.Next(_mode);
        _attempts = 0;
        _locked = false;
        _typed = _settings.Profile.TypedAnswer && _task.NumericAnswer is not null;
        _entry = "";

        _progressLabel.Text = $"Úloha {_index + 1} / {_settings.TasksPerRound}";
        _progressBar.MaxValue = _settings.TasksPerRound;
        _progressBar.Value = _index;

        _promptLabel.Text = _task.Prompt;
        bool hasVisual = _task.Visual is not null;
        _questionLabel.Text = _task.Question;
        int questionSize = hasVisual ? 44 : _task.Question.Length > 18 ? 60 : 104;
        _questionLabel.AddThemeFontSizeOverride("font_size", questionSize);
        _shapeView.Visible = hasVisual;
        _shapeView.Visual = _task.Visual;

        _choiceRow.Visible = !_typed;
        _keypadRow.Visible = _typed;
        if (_typed)
        {
            ShowEntry(UiStyle.Text);
        }

        // Znamienka <, > a = sú malé, preto ich zobrazíme väčším písmom.
        bool signs = _task.Answers.Count > 0 && _task.Answers.All(a => a is "<" or ">" or "=");
        bool longAnswers = false;
        foreach (var a in _task.Answers)
        {
            longAnswers |= a.Length > 6;
        }

        for (int i = 0; i < _answerButtons.Count; i++)
        {
            var button = _answerButtons[i];
            bool used = i < _task.Answers.Count;
            button.Visible = used;
            button.Text = used ? _task.Answers[i] : "";
            button.Disabled = false;
            button.Modulate = Colors.White;
            button.Rotation = 0;
            UiStyle.StyleButton(button, AnswerColors[i % AnswerColors.Length], signs ? 72 : longAnswers ? 34 : 48);
        }

        _feedbackLabel.Text = "";
        _nextButton.Visible = false;

        // Karta s úlohou sa jemne "objaví".
        _card.Modulate = new Color(1, 1, 1, 0);
        var tween = CreateTween();
        tween.TweenProperty(_card, "modulate:a", 1.0f, 0.25);
    }

    // ---- Odpoveď výberom ----------------------------------------------------

    private void OnAnswer(int index)
    {
        if (_locked || _typed || index >= _task.Answers.Count || _answerButtons[index].Disabled)
        {
            return;
        }

        var button = _answerButtons[index];
        if (index == _task.CorrectIndex)
        {
            UiStyle.StyleButton(button, UiStyle.Green, button.GetThemeFontSize("font_size"));
            UiStyle.Bounce(button, 1.12f);
            OnCorrect(button);
            return;
        }

        button.Disabled = true;
        UiStyle.StyleButton(button, UiStyle.Grey, button.GetThemeFontSize("font_size"));
        UiStyle.Shake(button);
        if (OnWrong())
        {
            var correct = _answerButtons[_task.CorrectIndex];
            UiStyle.StyleButton(correct, UiStyle.Green, correct.GetThemeFontSize("font_size"));
            UiStyle.Bounce(correct, 1.1f);
        }
    }

    // ---- Odpoveď písaním ----------------------------------------------------

    private void TypeDigit(char digit)
    {
        if (_locked || !_typed || _entry.Length >= MaxTypedDigits || (_entry == "0"))
        {
            return;
        }

        _entry += digit;
        ShowEntry(UiStyle.Text);
    }

    private void Backspace()
    {
        if (_locked || !_typed || _entry.Length == 0)
        {
            return;
        }

        _entry = _entry[..^1];
        ShowEntry(UiStyle.Text);
    }

    private void SubmitTyped()
    {
        if (_locked || !_typed)
        {
            return;
        }

        if (_entry.Length == 0)
        {
            SetFeedback("Najprv napíš číslo.", UiStyle.Orange.Darkened(0.25f));
            return;
        }

        if (int.Parse(_entry) == _task.NumericAnswer)
        {
            ShowEntry(UiStyle.Green.Darkened(0.15f));
            UiStyle.Bounce(_entryPanel, 1.12f);
            OnCorrect(_entryPanel);
            return;
        }

        UiStyle.Shake(_entryPanel);
        _entry = "";
        if (OnWrong())
        {
            _entry = _task.NumericAnswer!.Value.ToString();
            ShowEntry(UiStyle.Green.Darkened(0.15f));
        }
        else
        {
            ShowEntry(UiStyle.Text);
        }
    }

    private void ShowEntry(Color color)
    {
        _entryLabel.Text = (_entry.Length == 0 ? "?" : _entry) + _task.AnswerUnit;
        _entryLabel.AddThemeColorOverride("font_color", color);
    }

    // ---- Spoločné vyhodnotenie ------------------------------------------------

    private async void OnCorrect(Control source)
    {
        _locked = true;
        bool firstTry = _attempts == 0;
        _confetti?.Burst(source.GlobalPosition + source.Size / 2, firstTry ? 50 : 20);

        if (firstTry)
        {
            _score++;
            _scoreLabel.Text = _score.ToString();
            UiStyle.Bounce(_scoreStar, 1.5f);
            SetFeedback($"{Praise[GD.RandRange(0, Praise.Length - 1)]}  {_task.Explanation}", UiStyle.Green.Darkened(0.2f));
        }
        else
        {
            SetFeedback($"Správne! {_task.Explanation}", UiStyle.Green.Darkened(0.2f));
        }

        // Dlhšie vysvetlenie (viac krokov) necháme na obrazovke dlhšie.
        double wait = (firstTry ? 1.6 : 2.2) + Math.Min(2.0, _task.Explanation.Length / 40.0);
        int taskIndex = _index;
        await ToSignal(GetTree().CreateTimer(wait), SceneTreeTimer.SignalName.Timeout);
        if (IsInstanceValid(this) && IsInsideTree() && _index == taskIndex)
        {
            NextTask();
        }
    }

    /// <summary>Spracuje nesprávnu odpoveď. Vráti true, ak sa už pokusy minuli a treba ukázať správnu odpoveď.</summary>
    private bool OnWrong()
    {
        _attempts++;
        if (_attempts < MaxAttempts)
        {
            SetFeedback("Ešte raz! Skús inú odpoveď.", UiStyle.Orange.Darkened(0.25f));
            return false;
        }

        _locked = true;
        SetFeedback($"Nevadí! Správne je {_task.CorrectAnswer}.  {_task.Explanation}", UiStyle.Coral.Darkened(0.3f));
        _nextButton.Visible = true;
        return true;
    }

    private void SetFeedback(string text, Color color)
    {
        _feedbackLabel.Text = text;
        _feedbackLabel.AddThemeColorOverride("font_color", color);
        UiStyle.Bounce(_feedbackLabel, 1.08f);
    }

    private void NextTask()
    {
        _index++;
        if (_index >= _settings.TasksPerRound)
        {
            _onFinished?.Invoke(_score, _settings.TasksPerRound);
            return;
        }

        LoadTask();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        int number = key.Keycode switch
        {
            Key.Key0 or Key.Kp0 => 0,
            Key.Key1 or Key.Kp1 => 1,
            Key.Key2 or Key.Kp2 => 2,
            Key.Key3 or Key.Kp3 => 3,
            Key.Key4 or Key.Kp4 => 4,
            Key.Key5 or Key.Kp5 => 5,
            Key.Key6 or Key.Kp6 => 6,
            Key.Key7 or Key.Kp7 => 7,
            Key.Key8 or Key.Kp8 => 8,
            Key.Key9 or Key.Kp9 => 9,
            _ => -1,
        };

        bool enter = key.Keycode is Key.Enter or Key.KpEnter or Key.Space;
        if (enter && _nextButton.Visible)
        {
            NextTask();
        }
        else if (_typed && number >= 0)
        {
            TypeDigit((char)('0' + number));
        }
        else if (_typed && key.Keycode == Key.Backspace)
        {
            Backspace();
        }
        else if (_typed && enter)
        {
            SubmitTyped();
        }
        else if (!_typed && number >= 1)
        {
            OnAnswer(number - 1);
        }
        else if (key.Keycode == Key.Escape)
        {
            _onMenu?.Invoke();
        }
        else
        {
            return;
        }

        GetViewport().SetInputAsHandled();
    }
}
