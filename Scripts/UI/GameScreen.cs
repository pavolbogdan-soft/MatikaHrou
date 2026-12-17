using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;
using MatikaHrou.Logic;

namespace MatikaHrou.UI;

/// <summary>
/// Obrazovka s úlohami: otázka, obrázok, odpovede (výberom alebo písaním) a odmeny.
/// Správanie sa riadi režimom hry: Testovanie (1 pokus, bez nápovedy), Skúšanie s učením (3 pokusy,
/// nápoveda, otázka po nečinnosti) a Učenie (neobmedzene pokusov, postup po každej úlohe).
/// </summary>
public partial class GameScreen : Control
{
    private static readonly Color[] AnswerColors = { UiStyle.Coral, UiStyle.Teal, UiStyle.Orange, UiStyle.Purple, UiStyle.Blue, UiStyle.Pink };
    private static readonly string[] Praise = { "Výborne!", "Super!", "Bravo!", "Paráda!", "Si jednotka!", "Skvelé!", "Presne tak!" };
    private const int PracticeAttempts = 3;
    private const int MaxTypedDigits = 4;

    /// <summary>Prvá ponuka nápovedy po nečinnosti a ďalšia po odmietnutí (sekundy).</summary>
    private const double IdleFirstDelay = 7.0;
    private const double IdleRepeatDelay = 5.0;

    private GameMode _mode;
    private PlayMode _playMode;
    private GameSettings _settings = new();
    private TaskGenerator _generator = null!;
    private Confetti? _confetti;
    private Action<int, int, IReadOnlyList<string>>? _onFinished;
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
    private Label _attemptsLabel = null!;
    private Label _hintLabel = null!;
    private Button _hintButton = null!;

    /// <summary>Otvorená otázka alebo vysvetlenie nad hrou; kým je otvorené, hra čaká.</summary>
    private Control? _overlay;
    private Action? _overlayBack;

    private MathTask _task = null!;
    private int _index;
    private int _score;
    private int _attempts;
    private bool _locked;
    private bool _typed;
    private string _entry = "";
    private int _hintsUsed;
    private List<string> _steps = new();
    private List<string> _hints = new();
    private double _idle;
    private double _idleDelay = IdleFirstDelay;
    private readonly List<string> _mistakes = new();

    public GameScreen Setup(GameMode mode, GameSettings settings, TaskGenerator generator, Confetti confetti, Action<int, int, IReadOnlyList<string>> onFinished, Action onMenu)
    {
        _mode = mode;
        _playMode = settings.PlayMode;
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

        _hintLabel = UiStyle.MakeLabel("", 28, UiStyle.Blue.Darkened(0.2f), 6, wrap: true);
        _hintLabel.Visible = false;
        cardBox.AddChild(_hintLabel);

        _shapeView = new ShapeView { SizeFlagsVertical = SizeFlags.ExpandFill };
        cardBox.AddChild(_shapeView);

        var feedbackRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, CustomMinimumSize = new Vector2(0, 64) };
        feedbackRow.AddThemeConstantOverride("separation", 20);
        column.AddChild(feedbackRow);

        _feedbackLabel = UiStyle.MakeLabel("", 30, UiStyle.Text, 8, wrap: true);
        _feedbackLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        feedbackRow.AddChild(_feedbackLabel);

        _hintButton = UiStyle.MakeButton("Nápoveda", UiStyle.Yellow.Darkened(0.1f), 30, new Vector2(230, 80));
        _hintButton.Pressed += OnHintPressed;
        feedbackRow.AddChild(_hintButton);

        _nextButton = UiStyle.MakeButton("Ďalej  →", UiStyle.Green, 30, new Vector2(200, 80));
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

        // Zvolená úroveň a režim sú počas celého kola viditeľné (bez popiskov, aby sa lišta zmestila na 1280 px).
        bar.AddChild(UiStyle.MakeBadge("", _settings.Profile.Name, UiStyle.LevelColor(_settings.Difficulty), 22));
        bar.AddChild(UiStyle.MakeBadge("", UiStyle.PlayModeName(_playMode), UiStyle.PlayModeColor(_playMode), 22));

        _attemptsLabel = UiStyle.MakeLabel("", 30, UiStyle.Blue, 4);
        bar.AddChild(_attemptsLabel);

        bar.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

        _progressLabel = UiStyle.MakeLabel("", 24, UiStyle.Text, 6);
        bar.AddChild(_progressLabel);

        _progressBar = new ProgressBar
        {
            CustomMinimumSize = new Vector2(130, 30),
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

        _scoreStar = new StarIcon { CustomMinimumSize = new Vector2(56, 56) };
        bar.AddChild(_scoreStar);
        _scoreLabel = UiStyle.MakeLabel("0", 40, UiStyle.Text, 8);
        _scoreLabel.CustomMinimumSize = new Vector2(50, 0);
        bar.AddChild(_scoreLabel);

        // V Testovaní sa počas kola neprezrádza, čo bolo správne; hviezdičky až vo výsledkoch.
        _scoreStar.Visible = _scoreLabel.Visible = _playMode != PlayMode.Test;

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

        CloseOverlay();
        _hintsUsed = 0;
        _hintLabel.Text = "";
        _hintLabel.Visible = false;
        _idle = 0;
        _idleDelay = IdleFirstDelay;
        BuildHints();
        UpdateAttempts();
        UpdateHintButton();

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
        if (_playMode == PlayMode.Test)
        {
            UiStyle.StyleButton(button, UiStyle.Blue, button.GetThemeFontSize("font_size"));
            UiStyle.Bounce(button, 1.08f);
            SubmitTest(index == _task.CorrectIndex, _task.Answers[index]);
            return;
        }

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
        OnWrong();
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

        if (_playMode == PlayMode.Test)
        {
            UiStyle.Bounce(_entryPanel, 1.08f);
            SubmitTest(int.Parse(_entry) == _task.NumericAnswer, _entry + _task.AnswerUnit);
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
        ShowEntry(UiStyle.Text);
        OnWrong();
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
        UpdateHintButton();
        bool alone = _attempts == 0 && _hintsUsed == 0;
        _confetti?.Burst(source.GlobalPosition + source.Size / 2, alone ? 50 : 20);

        if (alone)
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

        // Učenie ukáže postup vždy, Skúšanie s učením len keď hráč potreboval pomoc.
        bool explain = _playMode == PlayMode.Learn || (_playMode == PlayMode.Practice && !alone);
        if (explain)
        {
            int index = _index;
            await ToSignal(GetTree().CreateTimer(0.9), SceneTreeTimer.SignalName.Timeout);
            if (IsInstanceValid(this) && IsInsideTree() && _index == index)
            {
                ShowExplanation(NextTask);
            }

            return;
        }

        // Dlhšie vysvetlenie (viac krokov) necháme na obrazovke dlhšie.
        ScheduleNext((alone ? 1.6 : 2.2) + Math.Min(2.0, _task.Explanation.Length / 40.0));
    }

    /// <summary>Nesprávna odpoveď v režimoch Skúšanie s učením a Učenie.</summary>
    private void OnWrong()
    {
        _attempts++;
        UpdateAttempts();

        if (_playMode == PlayMode.Learn)
        {
            SetFeedback("Ešte raz! Ak si nevieš rady, stlač Nápoveda.", UiStyle.Orange.Darkened(0.25f));
            return;
        }

        if (_attempts < PracticeAttempts)
        {
            string text = _attempts == 1 ? "Ešte raz! Skús inú odpoveď." : "Ešte raz! Pomôcť ti môže nápoveda.";
            SetFeedback(text, UiStyle.Orange.Darkened(0.25f));
            return;
        }

        // Po tretej chybe sa správna odpoveď ponúkne, ale neukáže sama.
        SetFeedback("Nevadí, aj to sa stáva!", UiStyle.Coral.Darkened(0.3f));
        ShowDialog("Chceš vidieť celú správnu odpoveď?", RevealAnswer,
            () => SetFeedback("Dobre, skús to ešte raz!", UiStyle.Orange.Darkened(0.25f)));
    }

    /// <summary>Testovanie: odpoveď sa len zapíše, správnosť sa ukáže až vo výsledkoch.</summary>
    private void SubmitTest(bool correct, string given)
    {
        _locked = true;
        if (correct)
        {
            _score++;
        }
        else
        {
            string question = _task.Visual is null ? _task.Question : _task.Prompt;
            _mistakes.Add($"{question}   Tvoja odpoveď: {given}   Správne: {_task.CorrectAnswer}");
        }

        SetFeedback("Zapísané! Ideme ďalej.", UiStyle.TextSoft);
        ScheduleNext(0.9);
    }

    /// <summary>Ukáže správnu odpoveď a postup (po 3. chybe na žiadosť, v Učení na konci nápovedy).</summary>
    private void RevealAnswer()
    {
        _locked = true;
        UpdateHintButton();
        if (_typed)
        {
            _entry = _task.NumericAnswer!.Value.ToString();
            ShowEntry(UiStyle.Green.Darkened(0.15f));
        }
        else
        {
            var correct = _answerButtons[_task.CorrectIndex];
            UiStyle.StyleButton(correct, UiStyle.Green, correct.GetThemeFontSize("font_size"));
            UiStyle.Bounce(correct, 1.1f);
        }

        SetFeedback($"Správne je {_task.CorrectAnswer}.", UiStyle.Green.Darkened(0.2f));
        ShowExplanation(NextTask);
    }

    private async void ScheduleNext(double wait)
    {
        int taskIndex = _index;
        await ToSignal(GetTree().CreateTimer(wait), SceneTreeTimer.SignalName.Timeout);
        if (IsInstanceValid(this) && IsInsideTree() && _index == taskIndex)
        {
            NextTask();
        }
    }

    // ---- Pokusy a nápoveda ---------------------------------------------------------------

    private void UpdateAttempts()
    {
        _attemptsLabel.Text = _playMode switch
        {
            PlayMode.Test => "",
            PlayMode.Practice => new string('●', Math.Max(0, PracticeAttempts - _attempts)) + new string('○', Math.Min(PracticeAttempts, _attempts)),
            _ => "",
        };
    }

    /// <summary>
    /// Prototyp nápovedy z vysvetlenia úlohy: 1. tip, 2. prvý krok, 3. celý postup s „?“ namiesto výsledku.
    /// Presnejšia logika (HintLadder, SolutionSteps) príde z odloženej vetvy.
    /// </summary>
    private void BuildHints()
    {
        _steps = Regex.Split(_task.Explanation, @",\s+(?=(?:potom|preto|lebo)\s)")
            .Select(step => step.Trim())
            .Where(step => step.Length > 0)
            .Select(step => char.ToUpper(step[0]) + step[1..])
            .ToList();
        if (_steps.Count == 0)
        {
            _steps.Add(_task.Explanation);
        }

        // Porovnávanie: vysvetlenie končí vzťahom („4 je menej ako 6“), ktorý by prezradil znamienko.
        bool signs = _task.Answers.All(a => a is "<" or ">" or "=");
        var hintSteps = signs
            ? _steps.Select(step => step.Contains(", ") ? step[..step.LastIndexOf(", ")] : "Vypočítaj obe strany.").ToList()
            : _steps;

        string tip = _task.Question.Contains('(') ? "Najprv vypočítaj to, čo je v zátvorke."
            : _task.Visual is not null ? "Pozorne si prezri obrázok a prečítaj si zadanie."
            : _steps.Count > 1 ? "Rieš to po krokoch, jeden za druhým."
            : _task.Question.Contains('×') ? "Násobenie je opakované sčítanie. Pomôž si príkladom, ktorý už poznáš."
            : _task.Question.Contains(':') ? "Delenie je opak násobenia."
            : "Pomôž si rozkladom čísel na desiatky a jednotky.";

        if (signs)
        {
            tip = "Najprv vypočítaj ľavú stranu, potom ju porovnaj s pravou.";
        }

        _hints = new List<string> { tip, Mask(hintSteps[0]), string.Join("\n", hintSteps.Select(Mask)) }.Distinct().ToList();
    }

    /// <summary>
    /// Skryje v nápovede správnu odpoveď. Číslo, ktoré je aj v zadaní (2 v príklade 1 × 2), sa skryje len
    /// ako výsledok za „=“, inak všade (aj „lebo 23 × 2 = 46“ pri odpovedi 23).
    /// </summary>
    private string Mask(string text)
    {
        var tokens = Regex.IsMatch(_task.CorrectAnswer, @"^\d+:\d+$") || !Regex.IsMatch(_task.CorrectAnswer, @"\d")
            ? new[] { _task.CorrectAnswer }
            : Regex.Matches(_task.CorrectAnswer, @"\d+").Select(m => m.Value).ToArray();
        foreach (string token in tokens)
        {
            string whole = $@"(?<!\w){Regex.Escape(token)}(?!\w)";
            text = Regex.IsMatch(_task.Question, whole)
                ? Regex.Replace(text, $@"=\s*{Regex.Escape(token)}(?!\w)", "= ?")
                : Regex.Replace(text, whole, "?");
        }

        return text;
    }

    private bool HintAvailable => _hintsUsed < _hints.Count;

    private void UpdateHintButton()
    {
        bool learnReveal = _playMode == PlayMode.Learn && !HintAvailable;
        _hintButton.Visible = _playMode != PlayMode.Test && !_locked && (HintAvailable || learnReveal);
        _hintButton.Text = learnReveal ? "Ukáž riešenie" : "Nápoveda";
    }

    private void OnHintPressed()
    {
        if (_locked || _overlay is not null)
        {
            return;
        }

        if (HintAvailable)
        {
            ShowNextHint();
        }
        else if (_playMode == PlayMode.Learn)
        {
            RevealAnswer();
        }
    }

    private void ShowNextHint()
    {
        if (!HintAvailable)
        {
            return;
        }

        _hintLabel.Text = $"Nápoveda {_hintsUsed + 1}/{_hints.Count}:  {_hints[_hintsUsed]}";
        _hintsUsed++;
        _hintLabel.Visible = true;
        UiStyle.Bounce(_hintLabel, 1.06f);
        UpdateHintButton();
    }

    // ---- Otázky a vysvetlenie nad hrou ---------------------------------------------------

    private void ShowDialog(string question, Action onYes, Action onNo)
    {
        CloseOverlay();
        var dialog = new ConfirmDialog().Setup(() => { CloseOverlay(); onYes(); }, () => { CloseOverlay(); onNo(); }, question);
        OpenOverlay(dialog, () => { CloseOverlay(); onNo(); });
    }

    private void ShowExplanation(Action then)
    {
        CloseOverlay();
        string question = _task.Visual is null ? _task.Question : _task.Prompt;
        var screen = new ExplanationScreen().Setup(question, _steps, _task.CorrectAnswer, () => { CloseOverlay(); then(); });
        OpenOverlay(screen, screen.Continue);
    }

    private void OpenOverlay(Control overlay, Action onBack)
    {
        _overlay = overlay;
        _overlayBack = onBack;
        AddChild(overlay);
        overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    private void CloseOverlay()
    {
        _overlay?.QueueFree();
        _overlay = null;
        _overlayBack = null;
        _idle = 0;
    }

    /// <summary>Tlačidlo Späť: zavrie otvorenú otázku alebo vysvetlenie. Vráti false, ak nič otvorené nie je.</summary>
    public bool HandleBack()
    {
        if (_overlayBack is null)
        {
            return false;
        }

        _overlayBack();
        return true;
    }

    // ---- Nečinnosť (Skúšanie s učením) ---------------------------------------------------

    public override void _Process(double delta)
    {
        if (_playMode != PlayMode.Practice || _locked || _overlay is not null || !HintAvailable)
        {
            return;
        }

        _idle += delta;
        if (_idle < _idleDelay)
        {
            return;
        }

        _idle = 0;
        ShowDialog("Chceš si pomôcť nápovedou?",
            () => { _idleDelay = IdleFirstDelay; ShowNextHint(); },
            () => _idleDelay = IdleRepeatDelay);
    }

    /// <summary>Každý dotyk, klik alebo kláves vynuluje čakanie na ponuku nápovedy.</summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventScreenTouch { Pressed: true } or InputEventMouseButton { Pressed: true } or InputEventKey { Pressed: true })
        {
            _idle = 0;
        }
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
            _onFinished?.Invoke(_score, _settings.TasksPerRound, _mistakes);
            return;
        }

        LoadTask();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_overlay is not null || @event is not InputEventKey { Pressed: true, Echo: false } key)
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
