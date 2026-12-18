using System;
using System.Collections.Generic;
using System.Linq;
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
    private const int MaxTypedDigits = 4;

    private GameMode _mode;
    private PlayMode _playMode;
    private GameSettings _settings = new();
    private TaskGenerator _generator = null!;
    private Confetti? _confetti;
    private Action<RoundResult>? _onFinished;
    private Action? _onMenu;
    private Action? _onSettingsChanged;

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
    private Button _notebookButton = null!;
    private NotebookPanel _notebook = null!;
    private readonly List<Button> _keypadKeys = new();
    private VBoxContainer _column = null!;

    /// <summary>Zmenšenie písma a prvkov, aby sa úloha zmestila do okna (dlhá nápoveda, otvorený zápisník, malé okno).</summary>
    private float _fit = 1f;
    private int _questionSize = 104;
    private int _answerSize = 48;
    private const float MinFit = 0.55f;
    private const float FitStep = 0.05f;

    /// <summary>Otvorená otázka alebo vysvetlenie nad hrou; kým je otvorené, hra čaká.</summary>
    private Control? _overlay;
    private Action? _overlayBack;

    private MathTask _task = null!;
    private int _index;
    private RoundResult _round = new(PlayMode.Practice, 0);
    private string _lastGiven = "";
    private bool _recorded;
    private bool _locked;
    private bool _typed;
    private string _entry = "";
    private TaskAttempt _attempt = null!;
    private readonly IdleTimer _idle = new();

    public GameScreen Setup(GameMode mode, GameSettings settings, TaskGenerator generator, Confetti confetti, Action<RoundResult> onFinished, Action onMenu, Action? onSettingsChanged = null)
    {
        _onSettingsChanged = onSettingsChanged;
        _mode = mode;
        _playMode = settings.PlayMode;
        _settings = settings;
        _generator = generator;
        _confetti = confetti;
        _onFinished = onFinished;
        _onMenu = onMenu;
        _round = new RoundResult(_playMode, settings.TasksPerRound);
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
        _column = column;

        column.AddChild(MakeTopBar());

        // Pod lištou je hra a vedľa nej (po otvorení) zápisník, aby zadanie ostalo stále viditeľné.
        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 18);
        column.AddChild(body);

        var game = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        game.AddThemeConstantOverride("separation", 18);
        body.AddChild(game);

        _notebook = new NotebookPanel().Setup(() => SetNotebookOpen(false));
        _notebook.Visible = false;
        body.AddChild(_notebook);

        _card = UiStyle.MakePanel();
        _card.SizeFlagsVertical = SizeFlags.ExpandFill;
        game.AddChild(_card);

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
        game.AddChild(feedbackRow);

        _feedbackLabel = UiStyle.MakeLabel("", 30, UiStyle.Text, 8, wrap: true);
        _feedbackLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        feedbackRow.AddChild(_feedbackLabel);

        // Zápisník je dostupný vo všetkých režimoch, aj v Testovaní (#56).
        _notebookButton = UiStyle.MakeButton("Zápisník", UiStyle.Purple, 30, new Vector2(210, 80));
        _notebookButton.Pressed += () => SetNotebookOpen(true);
        feedbackRow.AddChild(_notebookButton);

        _hintButton = UiStyle.MakeButton("Nápoveda", UiStyle.Yellow.Darkened(0.1f), 30, new Vector2(230, 80));
        _hintButton.Pressed += OnHintPressed;
        feedbackRow.AddChild(_hintButton);

        _nextButton = UiStyle.MakeButton("Ďalej  →", UiStyle.Green, 30, new Vector2(200, 80));
        _nextButton.Pressed += NextTask;
        _nextButton.Visible = false;
        feedbackRow.AddChild(_nextButton);

        _choiceRow = new HBoxContainer();
        _choiceRow.AddThemeConstantOverride("separation", 20);
        game.AddChild(_choiceRow);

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
        game.AddChild(_keypadRow);

        _generator.Reset();
        LoadTask();

        // Pri zmene veľkosti okna sa prispôsobenie začne odznova (môže sa aj zväčšiť).
        Resized += ResetFit;
    }

    private Control MakeTopBar()
    {
        var bar = new HBoxContainer();
        bar.AddThemeConstantOverride("separation", 12);

        var menu = UiStyle.MakeButton("←  Menu", UiStyle.Blue, 26, new Vector2(150, 58));
        menu.Pressed += () => _onMenu?.Invoke();
        bar.AddChild(menu);

        // Zvolená úroveň a režim sú počas celého kola viditeľné (bez popiskov, aby sa lišta zmestila na 1280 px).
        bar.AddChild(UiStyle.MakeBadge("", _settings.Profile.Name, UiStyle.LevelColor(_settings.Difficulty), 22));
        bar.AddChild(UiStyle.MakeBadge("", UiStyle.PlayModeName(_playMode), UiStyle.PlayModeColor(_playMode), 22));

        _attemptsLabel = UiStyle.MakeLabel("", 30, UiStyle.Blue, 4);
        bar.AddChild(_attemptsLabel);

        // Nastavenia nápovedy sa dajú zmeniť aj počas kola.
        var settings = UiStyle.MakeSettingsButton(UiStyle.Purple, 20, new Vector2(0, 58));
        settings.Pressed += OpenSettings;
        bar.AddChild(settings);

        bar.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

        _progressLabel = UiStyle.MakeLabel("", 24, UiStyle.Text, 6);
        bar.AddChild(_progressLabel);

        _progressBar = new ProgressBar
        {
            CustomMinimumSize = new Vector2(100, 30),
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
        _scoreLabel.CustomMinimumSize = new Vector2(64, 0);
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
            _keypadKeys.Add(button);
        }

        return row;
    }

    /// <summary>Okno Nastavenia počas hry: zmena sa hneď uloží a prejaví na ponuke nápovedy.</summary>
    private void OpenSettings()
    {
        if (_overlay is not null)
        {
            return;
        }

        var dialog = new SettingsDialog().Setup(_settings, () =>
        {
            _onSettingsChanged?.Invoke();
            _idle.Enabled = _attempt.Rules.HintOnIdle && _settings.HintPromptEnabled;
            _idle.Interval = _settings.HintPromptSeconds;
            _idle.Restart();
        }, CloseOverlay);
        OpenOverlay(dialog, CloseOverlay);
    }

    /// <summary>Otvorí alebo zavrie zápisník vedľa úlohy.</summary>
    private void SetNotebookOpen(bool open)
    {
        if (!open)
        {
            _notebook.FinishEditing();
        }

        _notebook.Visible = open;
        _notebookButton.Visible = !open;

        // S otvoreným zápisníkom je na hru menej miesta, klávesnica sa zúži (ApplyFit), aby sa zmestila do 1280 px.
        if (open)
        {
            UiStyle.Bounce(_notebook, 1.02f);
        }

        ResetFit();
    }

    /// <summary>Začne s plnou veľkosťou; ak sa obsah nezmestí, _Process ju po krokoch zmenší.</summary>
    private void ResetFit()
    {
        _fit = 1f;
        ApplyFit();
    }

    private void ApplyFit()
    {
        _questionLabel.AddThemeFontSizeOverride("font_size", (int)(_questionSize * _fit));
        _promptLabel.AddThemeFontSizeOverride("font_size", (int)(32 * Mathf.Max(_fit, 0.75f)));
        _hintLabel.AddThemeFontSizeOverride("font_size", (int)(28 * Mathf.Max(_fit, 0.75f)));
        _shapeView.CustomMinimumSize = new Vector2(480, 200) * _fit;
        foreach (var button in _answerButtons)
        {
            button.AddThemeFontSizeOverride("font_size", (int)(_answerSize * _fit));
        }

        bool open = _notebook.Visible;
        foreach (var key in _keypadKeys)
        {
            bool ok = key.Text == "OK";
            float width = open ? (ok ? 96 : 70) : (ok ? 110 : 84);
            key.CustomMinimumSize = new Vector2(Mathf.Max(56, width * _fit), 62);
        }

        _entryPanel.CustomMinimumSize = new Vector2((open ? 150 : 300) * Mathf.Max(_fit, 0.7f), 0);
    }

    /// <summary>Ak je obsah väčší ako okno (napr. po zobrazení nápovedy), zmenší ho o krok. Zalamovaný text sa premeria až v ďalšom snímku, preto po krokoch.</summary>
    private void FitToWindow()
    {
        if (_fit <= MinFit)
        {
            return;
        }

        var need = _column.GetCombinedMinimumSize();
        // Veľkosť obrazovky, nie kontajnera: ten pri pretečení narastie spolu s obsahom.
        var have = Size - new Vector2(52, 52);
        if (need.Y > have.Y + 1 || need.X > have.X + 1)
        {
            _fit = Mathf.Max(MinFit, _fit - FitStep);
            ApplyFit();
        }
    }

    private void LoadTask()
    {
        _task = _generator.Next(_mode);
        _attempt = new TaskAttempt(_task, _playMode);
        _recorded = false;
        _lastGiven = "";
        _locked = false;
        _typed = _settings.Profile.TypedAnswer && _task.NumericAnswer is not null;
        _entry = "";

        _progressLabel.Text = $"Úloha {_index + 1} / {_settings.TasksPerRound}";
        _progressBar.MaxValue = _settings.TasksPerRound;
        _progressBar.Value = _index;

        _promptLabel.Text = _task.Prompt;
        bool hasVisual = _task.Visual is not null;
        _questionLabel.Text = _task.Question;
        _questionSize = hasVisual ? 44 : _task.Question.Length > 18 ? 60 : 104;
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

        _answerSize = signs ? 72 : longAnswers ? 34 : 48;
        ResetFit();

        _feedbackLabel.Text = "";
        _nextButton.Visible = false;

        // Poznámky patria k úlohe: pri ďalšej sa zápisník vyčistí, otvorený ostane.
        _notebook.Clear();

        CloseOverlay();
        _hintLabel.Text = "";
        _hintLabel.Visible = false;
        _idle.Enabled = _attempt.Rules.HintOnIdle && _settings.HintPromptEnabled;
        _idle.Interval = _settings.HintPromptSeconds;
        _idle.Restart();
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
        bool correct = index == _task.CorrectIndex;
        int fontSize = button.GetThemeFontSize("font_size");
        if (_playMode == PlayMode.Test)
        {
            // Testovanie neprezradí, či bola odpoveď správna.
            UiStyle.StyleButton(button, UiStyle.Blue, fontSize);
            UiStyle.Bounce(button, 1.08f);
        }
        else if (correct)
        {
            UiStyle.StyleButton(button, UiStyle.Green, fontSize);
            UiStyle.Bounce(button, 1.12f);
        }
        else
        {
            button.Disabled = true;
            UiStyle.StyleButton(button, UiStyle.Grey, fontSize);
            UiStyle.Shake(button);
        }

        Submit(correct, _task.Answers[index], button);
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

        bool correct = int.Parse(_entry) == _task.NumericAnswer;
        string given = _entry + _task.AnswerUnit;
        if (_playMode == PlayMode.Test)
        {
            UiStyle.Bounce(_entryPanel, 1.08f);
        }
        else if (correct)
        {
            ShowEntry(UiStyle.Green.Darkened(0.15f));
            UiStyle.Bounce(_entryPanel, 1.12f);
        }
        else
        {
            UiStyle.Shake(_entryPanel);
            _entry = "";
            ShowEntry(UiStyle.Text);
        }

        Submit(correct, given, _entryPanel);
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
        bool alone = _attempt.SolvedAlone;
        _confetti?.Burst(source.GlobalPosition + source.Size / 2, alone ? 50 : 20);

        RecordResult();
        if (alone)
        {
            UiStyle.Bounce(_scoreStar, 1.5f);
            SetFeedback($"{Praise[GD.RandRange(0, Praise.Length - 1)]}  {_task.Explanation}", UiStyle.Green.Darkened(0.2f));
        }
        else
        {
            // S pomocou je polovička hviezdičky.
            UiStyle.Bounce(_scoreStar, 1.25f);
            SetFeedback($"Správne! Za úlohu s pomocou máš ½ hviezdičky. {_task.Explanation}", UiStyle.Green.Darkened(0.2f));
        }

        // Učenie ukáže postup vždy, Skúšanie s učením len keď hráč potreboval pomoc.
        if (_attempt.ShowExplanation)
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

    /// <summary>Vyhodnotí odpoveď podľa pravidiel režimu (pokusy počíta <see cref="TaskAttempt"/>).</summary>
    private void Submit(bool correct, string given, Control source)
    {
        _lastGiven = given;
        if (_playMode == PlayMode.Test)
        {
            SubmitTest(correct, given);
            return;
        }

        switch (_attempt.Submit(correct))
        {
            case AttemptResult.Correct:
                OnCorrect(source);
                break;

            case AttemptResult.OfferAnswer:
                // Po tretej chybe sa správna odpoveď ponúkne, ale neukáže sama.
                UpdateAttempts();
                SetFeedback("Nevadí, aj to sa stáva!", UiStyle.Coral.Darkened(0.3f));
                ShowDialog("Chceš vidieť celú správnu odpoveď?", RevealAnswer,
                    () => SetFeedback("Dobre, skús to ešte raz!", UiStyle.Orange.Darkened(0.25f)));
                break;

            default:
                UpdateAttempts();
                string text = _playMode == PlayMode.Learn ? "Ešte raz! Ak si nevieš rady, stlač Nápoveda."
                    : _attempt.Mistakes == 1 ? "Ešte raz! Skús inú odpoveď."
                    : "Ešte raz! Pomôcť ti môže nápoveda.";
                SetFeedback(text, UiStyle.Orange.Darkened(0.25f));
                break;
        }
    }

    /// <summary>Testovanie: odpoveď sa len zapíše, správnosť sa ukáže až vo výsledkoch.</summary>
    private void SubmitTest(bool correct, string given)
    {
        _attempt.Submit(correct);
        _locked = true;
        RecordResult();

        SetFeedback("Zapísané! Ideme ďalej.", UiStyle.TextSoft);
        ScheduleNext(0.9);
    }

    /// <summary>Ukáže správnu odpoveď a postup (po 3. chybe na žiadosť, v Učení na konci nápovedy).</summary>
    private void RevealAnswer()
    {
        _attempt.RevealAnswer();
        _locked = true;
        RecordResult();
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

    /// <summary>Zapíše výsledok úlohy do kola (raz za úlohu) a obnoví počet hviezdičiek.</summary>
    private void RecordResult()
    {
        if (_recorded)
        {
            return;
        }

        _recorded = true;
        string question = _task.Visual is null ? _task.Question : _task.Prompt;
        _round.Add(new TaskResult(question, _lastGiven, _task.CorrectAnswer, TaskResult.OutcomeOf(_attempt)));
        _scoreLabel.Text = RoundResult.FormatStars(_round.Stars);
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
        int max = _attempt.Rules.MaxAttempts ?? 0;
        int left = Math.Max(0, max - _attempt.Mistakes);
        _attemptsLabel.Text = _playMode == PlayMode.Practice ? new string('●', left) + new string('○', max - left) : "";
    }

    private void UpdateHintButton()
    {
        bool learnReveal = _playMode == PlayMode.Learn && !_attempt.CanHint && !_attempt.Finished;
        _hintButton.Visible = !_locked && (_attempt.CanHint || learnReveal);
        _hintButton.Text = learnReveal ? "Ukáž riešenie" : "Nápoveda";
    }

    private void OnHintPressed()
    {
        if (_locked || _overlay is not null)
        {
            return;
        }

        if (_attempt.CanHint)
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
        int level = _attempt.HintsUsed + 1;
        string? hint = _attempt.NextHint();
        if (hint is null)
        {
            return;
        }

        _hintLabel.Text = $"Nápoveda {level}/{_attempt.Hints.Count}:  {hint}";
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
        var screen = new ExplanationScreen().Setup(question, _task.Steps, _task.CorrectAnswer, () => { CloseOverlay(); then(); }, _playMode == PlayMode.Learn);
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
        _idle.Activity();
    }

    /// <summary>Tlačidlo Späť: zavrie otvorenú otázku, vysvetlenie alebo zápisník. Vráti false, ak nič otvorené nie je.</summary>
    public bool HandleBack()
    {
        if (_overlayBack is null)
        {
            if (!_notebook.Visible)
            {
                return false;
            }

            SetNotebookOpen(false);
            return true;
        }

        _overlayBack();
        return true;
    }

    // ---- Nečinnosť -----------------------------------------------------------------------

    public override void _Process(double delta)
    {
        FitToWindow();
        if (_locked || _overlay is not null || !_attempt.CanHint || !_idle.Tick(delta))
        {
            return;
        }

        ShowDialog("Chceš si pomôcť nápovedou?",
            () => { _idle.Accepted(); ShowNextHint(); },
            _idle.Declined);
    }

    /// <summary>Každý dotyk, klik alebo kláves vynuluje čakanie na ponuku nápovedy.</summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventScreenTouch { Pressed: true } or InputEventMouseButton { Pressed: true } or InputEventKey { Pressed: true })
        {
            _idle.Activity();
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
            _onFinished?.Invoke(_round);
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

        // V zápisníku v režime 123 idú čísla z fyzickej klávesnice do zápisníka, nie do odpovede.
        if (_notebook.Visible && _notebook.HandleKey(key))
        {
            GetViewport().SetInputAsHandled();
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
        else if (key.Keycode == Key.Escape && _notebook.Visible)
        {
            SetNotebookOpen(false);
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
