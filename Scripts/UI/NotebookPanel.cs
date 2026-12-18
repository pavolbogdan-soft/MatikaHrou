using System;
using System.Collections.Generic;
using Godot;

namespace MatikaHrou.UI;

/// <summary>
/// Zápisník vedľa úlohy (#53, #56): štvorčekový papier, kam si dieťa prstom alebo myšou
/// píše poznámky a medzisúčty. Tlačidlá Späť (posledný ťah) a Vymazať, obsah patrí k aktuálnej úlohe.
/// </summary>
public partial class NotebookPanel : PanelContainer
{
    public const float PanelWidth = 470;

    private NotebookCanvas _canvas = null!;
    private Button _undoButton = null!;
    private Button _clearButton = null!;
    private Action? _onClose;

    public NotebookPanel Setup(Action onClose)
    {
        _onClose = onClose;
        return this;
    }

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(PanelWidth, 0);
        var box = UiStyle.PanelBox(0.97f, 30);
        box.ContentMarginLeft = box.ContentMarginRight = 16;
        box.ContentMarginTop = box.ContentMarginBottom = 14;
        AddThemeStyleboxOverride("panel", box);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 12);
        AddChild(column);

        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 10);
        column.AddChild(header);

        var title = UiStyle.MakeLabel("Zápisník", 30, UiStyle.Purple, 6);
        title.HorizontalAlignment = HorizontalAlignment.Left;
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(title);

        _undoButton = UiStyle.MakeButton("Späť", UiStyle.Orange, 26, new Vector2(0, 80));
        _undoButton.Pressed += () => { _canvas.Undo(); UiStyle.Bounce(_undoButton, 1.06f); };
        header.AddChild(_undoButton);

        _clearButton = UiStyle.MakeButton("Vymazať", UiStyle.Coral, 26, new Vector2(0, 80));
        _clearButton.Pressed += () => { _canvas.Clear(); UiStyle.Bounce(_clearButton, 1.06f); };
        header.AddChild(_clearButton);

        var close = UiStyle.MakeButton("×", UiStyle.Grey, 30, new Vector2(80, 80));
        close.Pressed += () => _onClose?.Invoke();
        header.AddChild(close);

        _canvas = new NotebookCanvas { SizeFlagsVertical = SizeFlags.ExpandFill };
        _canvas.Changed += UpdateButtons;
        column.AddChild(_canvas);

        UpdateButtons();
    }

    /// <summary>Nová úloha: zápisník sa vyčistí.</summary>
    public void Clear()
    {
        _canvas?.Clear();
    }

    private void UpdateButtons()
    {
        bool empty = _canvas.IsEmpty;
        _undoButton.Disabled = _clearButton.Disabled = empty;
        _undoButton.Modulate = _clearButton.Modulate = empty ? new Color(1, 1, 1, 0.45f) : Colors.White;
    }
}

/// <summary>
/// Plocha na kreslenie. Číta len myš: na Androide Godot dotyk prekladá na myš (emulate_mouse_from_touch),
/// takže prst aj myš idú tou istou cestou a ťah sa nezapíše dvakrát.
/// </summary>
public partial class NotebookCanvas : Control
{
    private static readonly Color Paper = new("#FFFDF5");
    private static readonly Color GridLine = new("#D0E3F5");
    private static readonly Color Ink = new("#1C3FAA");
    private const float Cell = 32;
    private const float InkWidth = 5;

    private readonly List<List<Vector2>> _strokes = new();
    private List<Vector2>? _current;

    public event Action? Changed;

    public bool IsEmpty => _strokes.Count == 0;

    public NotebookCanvas()
    {
        MouseFilter = MouseFilterEnum.Stop;
        ClipContents = true;
        MouseDefaultCursorShape = CursorShape.Cross;
    }

    public void Undo()
    {
        if (_strokes.Count == 0)
        {
            return;
        }

        _strokes.RemoveAt(_strokes.Count - 1);
        _current = null;
        QueueRedraw();
        Changed?.Invoke();
    }

    public void Clear()
    {
        if (_strokes.Count == 0 && _current is null)
        {
            return;
        }

        _strokes.Clear();
        _current = null;
        QueueRedraw();
        Changed?.Invoke();
    }

    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press:
                _current = new List<Vector2> { press.Position };
                _strokes.Add(_current);
                Changed?.Invoke();
                QueueRedraw();
                AcceptEvent();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }:
                _current = null;
                AcceptEvent();
                break;
            case InputEventMouseMotion motion when _current is not null:
                // Body bližšie ako 2 px nepridávame, ťah ostane plynulý a krátky.
                if (motion.Position.DistanceSquaredTo(_current[^1]) >= 4)
                {
                    _current.Add(motion.Position);
                    QueueRedraw();
                }

                AcceptEvent();
                break;
        }
    }

    public override void _Draw()
    {
        var rect = new Rect2(Vector2.Zero, Size);
        DrawRect(rect, Paper);
        for (float x = Cell; x < Size.X; x += Cell)
        {
            DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), GridLine, 1);
        }

        for (float y = Cell; y < Size.Y; y += Cell)
        {
            DrawLine(new Vector2(0, y), new Vector2(Size.X, y), GridLine, 1);
        }

        foreach (var stroke in _strokes)
        {
            if (stroke.Count == 1)
            {
                DrawCircle(stroke[0], InkWidth / 2, Ink);
            }
            else
            {
                DrawPolyline(stroke.ToArray(), Ink, InkWidth, true);
                // Zaoblené konce a spoje, aby písmo nevyzeralo „zubaté“.
                foreach (var point in stroke)
                {
                    DrawCircle(point, InkWidth / 2, Ink);
                }
            }
        }

        DrawRect(rect, GridLine.Darkened(0.15f), false, 2);
    }
}
