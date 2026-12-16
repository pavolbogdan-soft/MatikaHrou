using Godot;
using MatikaHrou.Logic;
using MatikaHrou.UI;

namespace MatikaHrou;

/// <summary>Koreň hry: drží nastavenia a prepína obrazovky (menu, hra, výsledky).</summary>
public partial class Main : Control
{
    private readonly GameSettings _settings = new();
    private readonly TaskGenerator _generator;
    private Confetti _confetti = null!;
    private Control? _screen;

    public Main()
    {
        _generator = new TaskGenerator(_settings);
    }

    public override void _Ready()
    {
        Theme = UiStyle.CreateTheme();

        var background = new Background();
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        _confetti = new Confetti();
        AddChild(_confetti);
        _confetti.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        ShowMenu();
    }

    public void ShowMenu() => SetScreen(new MenuScreen().Setup(_settings, StartGame));

    public void StartGame(GameMode mode) =>
        SetScreen(new GameScreen().Setup(mode, _settings, _generator, _confetti, (score, total) => ShowResults(mode, score, total), ShowMenu));

    private void ShowResults(GameMode mode, int score, int total) =>
        SetScreen(new ResultScreen().Setup(score, total, _confetti, () => StartGame(mode), ShowMenu));

    private void SetScreen(Control screen)
    {
        _screen?.QueueFree();
        _screen = screen;
        AddChild(screen);
        screen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MoveChild(_confetti, -1);

        screen.Modulate = new Color(1, 1, 1, 0);
        screen.CreateTween().TweenProperty(screen, "modulate:a", 1.0f, 0.25);
    }
}
