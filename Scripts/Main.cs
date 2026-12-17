using System;
using System.Collections.Generic;
using Godot;
using MatikaHrou.Logic;
using MatikaHrou.UI;

namespace MatikaHrou;

/// <summary>Koreň hry: drží nastavenia a prepína obrazovky (menu, hra, výsledky).</summary>
public partial class Main : Control
{
    private const string SettingsPath = "user://settings.cfg";
    private const string HistoryPath = "user://task_history.txt";

    private readonly GameSettings _settings = new();
    private readonly TaskGenerator _generator;
    private Confetti _confetti = null!;
    private Control? _screen;
    private ConfirmDialog? _quitDialog;
    private TitleBar? _titleBar;
    private WindowFrame? _windowFrame;

    public Main()
    {
        _generator = new TaskGenerator(_settings);
    }

    public override void _Ready()
    {
        Theme = UiStyle.CreateTheme();
        // Späť (Android) aj zatvorenie okna (Windows) rieši hra sama, aby sa vždy opýtala, či naozaj odísť.
        GetTree().QuitOnGoBack = false;
        GetTree().AutoAcceptQuit = false;
        LoadSettings();
        LoadHistory();

        var background = new Background();
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        _confetti = new Confetti();
        AddChild(_confetti);
        _confetti.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        // Na počítači je okno bez systémového rámu: vlastná lišta a okraje na zmenu veľkosti.
        if (TitleBar.IsNeeded)
        {
            _titleBar = new TitleBar().Setup(AskQuit);
            AddChild(_titleBar);
            _titleBar.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
            _titleBar.OffsetBottom = TitleBar.BarHeight;

            _windowFrame = new WindowFrame();
            AddChild(_windowFrame);
            _windowFrame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }

        ShowMenu();
    }

    public void ShowMenu()
    {
        SaveHistory();
        SetScreen(new MenuScreen().Setup(_settings, StartGame, SaveSettings));
    }

    public void StartGame(GameMode mode) =>
        SetScreen(new GameScreen().Setup(mode, _settings, _generator, _confetti, (score, total, mistakes) => ShowResults(mode, score, total, mistakes), ShowMenu));

    private void ShowResults(GameMode mode, int score, int total, IReadOnlyList<string> mistakes)
    {
        SaveHistory();
        SetScreen(new ResultScreen().Setup(score, total, mistakes, _confetti, () => StartGame(mode), ShowMenu));
    }

    public override void _Notification(int what)
    {
        // Na Androide sa okno nezatvára: aplikácia sa pozastaví a systém ju môže kedykoľvek ukončiť.
        if (what == NotificationApplicationPaused || what == NotificationApplicationFocusOut)
        {
            SaveHistory();
        }
        else if (what == NotificationWMCloseRequest)
        {
            // Zatvorenie okna (Windows): najprv sa opýta, či naozaj odísť.
            SaveHistory();
            AskQuit();
        }
        else if (what == NotificationWMGoBackRequest)
        {
            OnGoBack();
        }
    }

    /// <summary>Tlačidlo Späť (Android): zatvorí otázku, v menu otvorené Nastavenia, v hre najprv otvorené okno, z hry a výsledkov vráti do menu, z menu sa opýta na odchod.</summary>
    private void OnGoBack()
    {
        if (_quitDialog is not null)
        {
            CloseQuitDialog();
        }
        else if (_screen is MenuScreen menu)
        {
            if (!menu.HandleBack())
            {
                AskQuit();
            }
        }
        else if (_screen is GameScreen game && game.HandleBack())
        {
            // Zavrela sa otázka alebo vysvetlenie nad hrou; hra pokračuje.
        }
        else
        {
            ShowMenu();
        }
    }

    private void AskQuit()
    {
        if (_quitDialog is not null)
        {
            return;
        }

        _quitDialog = new ConfirmDialog().Setup(Quit, CloseQuitDialog);
        AddChild(_quitDialog);
        _quitDialog.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    private void CloseQuitDialog()
    {
        _quitDialog?.QueueFree();
        _quitDialog = null;
    }

    private void Quit()
    {
        SaveHistory();
        GetTree().Quit();
    }
    /// <summary>Načíta históriu zobrazených úloh, aby sa ani po reštarte hry úlohy príliš neopakovali.</summary>
    private void LoadHistory()
    {
        if (!FileAccess.FileExists(HistoryPath))
        {
            return;
        }

        using var file = FileAccess.Open(HistoryPath, FileAccess.ModeFlags.Read);
        if (file is not null)
        {
            _generator.History.Import(file.GetAsText().Split('\n'));
        }
    }

    private void SaveHistory()
    {
        using var file = FileAccess.Open(HistoryPath, FileAccess.ModeFlags.Write);
        file?.StoreString(string.Join("\n", _generator.History.Export()));
    }

    private void BringToFront(Control? control)
    {
        if (control is not null)
        {
            MoveChild(control, -1);
        }
    }

    private void SetScreen(Control screen)
    {
        _screen?.QueueFree();
        _screen = screen;
        AddChild(screen);
        screen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // Pod vlastnou lištou okna (len na počítači).
        screen.OffsetTop = _titleBar is null ? 0 : TitleBar.BarHeight;
        MoveChild(_confetti, -1);
        BringToFront(_titleBar);
        BringToFront(_windowFrame);
        BringToFront(_quitDialog);

        screen.Modulate = new Color(1, 1, 1, 0);
        screen.CreateTween().TweenProperty(screen, "modulate:a", 1.0f, 0.25);
    }

    /// <summary>Načíta naposledy zvolenú úroveň a počet úloh (zatiaľ jednoduchý súbor, neskôr databáza).</summary>
    private void LoadSettings()
    {
        var config = new ConfigFile();
        if (config.Load(SettingsPath) != Error.Ok)
        {
            return;
        }

        string level = (string)config.GetValue("game", "difficulty", _settings.Difficulty.ToString());
        if (Enum.TryParse(level, out Difficulty difficulty) && Enum.IsDefined(difficulty))
        {
            _settings.Difficulty = difficulty;
        }

        _settings.Parentheses = (bool)config.GetValue("game", "parentheses", false);

        string type = (string)config.GetValue("game", "task_type", _settings.TaskType.ToString());
        if (Enum.TryParse(type, out GameMode taskType) && Enum.IsDefined(taskType))
        {
            _settings.TaskType = taskType;
        }

        string playMode = (string)config.GetValue("game", "play_mode", _settings.PlayMode.ToString());
        if (Enum.TryParse(playMode, out PlayMode mode) && Enum.IsDefined(mode))
        {
            _settings.PlayMode = mode;
        }

        _settings.HintPromptEnabled = (bool)config.GetValue("hints", "prompt", _settings.HintPromptEnabled);
        _settings.HintPromptSeconds = (int)config.GetValue("hints", "prompt_seconds", _settings.HintPromptSeconds);

        int tasks = (int)config.GetValue("game", "tasks_per_round", _settings.TasksPerRound);
        if (Array.IndexOf(GameSettings.RoundSizes, tasks) >= 0)
        {
            _settings.TasksPerRound = tasks;
        }
    }

    private void SaveSettings()
    {
        var config = new ConfigFile();
        config.SetValue("game", "difficulty", _settings.Difficulty.ToString());
        config.SetValue("game", "tasks_per_round", _settings.TasksPerRound);
        config.SetValue("game", "parentheses", _settings.Parentheses);
        config.SetValue("game", "task_type", _settings.TaskType.ToString());
        config.SetValue("game", "play_mode", _settings.PlayMode.ToString());
        config.SetValue("hints", "prompt", _settings.HintPromptEnabled);
        config.SetValue("hints", "prompt_seconds", _settings.HintPromptSeconds);
        config.Save(SettingsPath);
    }
}
