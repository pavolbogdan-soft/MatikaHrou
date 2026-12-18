using System;
using System.Collections.Generic;
using Godot;

namespace MatikaHrou.UI;

/// <summary>
/// Zápisník vedľa úlohy (#53, #56): štvorčekový papier na poznámky a medzisúčty.
/// Dva nástroje: Pero (kreslenie prstom alebo myšou) a 123 (písanie čísel klávesnicou v hre
/// alebo fyzickou klávesnicou, každý znak do vlastného štvorčeka ako v zošite). Späť vráti
/// posledný krok, Vymaž vyčistí všetko. Obsah patrí k aktuálnej úlohe.
/// </summary>
public partial class NotebookPanel : PanelContainer
{
    public const float PanelWidth = 470;
    private static readonly string[] Keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "+", "−", "=", "⌫", "OK" };
    private static readonly Color[] KeyColors = { UiStyle.Coral, UiStyle.Teal, UiStyle.Orange, UiStyle.Purple, UiStyle.Blue };

    private NotebookCanvas _canvas = null!;
    private Button _penButton = null!;
    private Button _numberButton = null!;
    private Button _undoButton = null!;
    private Button _clearButton = null!;
    private GridContainer _keypad = null!;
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
        column.AddThemeConstantOverride("separation", 10);
        AddChild(column);

        var tools = new HBoxContainer();
        tools.AddThemeConstantOverride("separation", 8);
        column.AddChild(tools);

        _penButton = ToolButton("Pero", UiStyle.Blue, () => SetNumberMode(false));
        _numberButton = ToolButton("123", UiStyle.Purple, () => SetNumberMode(true));
        tools.AddChild(_penButton);
        tools.AddChild(_numberButton);

        _undoButton = ToolButton("Späť", UiStyle.Orange, () => _canvas.Undo());
        _clearButton = ToolButton("Vymaž", UiStyle.Coral, () => _canvas.Clear());
        tools.AddChild(_undoButton);
        tools.AddChild(_clearButton);

        var close = UiStyle.MakeButton("×", UiStyle.Grey, 30, new Vector2(64, 76));
        close.Pressed += () => _onClose?.Invoke();
        tools.AddChild(close);

        _canvas = new NotebookCanvas { SizeFlagsVertical = SizeFlags.ExpandFill };
        _canvas.Changed += UpdateButtons;
        column.AddChild(_canvas);

        // Klávesnica na čísla a znamienka, ukáže sa len pri písaní (systémová klávesnica sa nepoužíva).
        _keypad = new GridContainer { Columns = 5, Visible = false };
        _keypad.AddThemeConstantOverride("h_separation", 8);
        _keypad.AddThemeConstantOverride("v_separation", 8);
        column.AddChild(_keypad);
        for (int i = 0; i < Keys.Length; i++)
        {
            string key = Keys[i];
            var color = key switch
            {
                "OK" => UiStyle.Green,
                "⌫" => UiStyle.Coral,
                "+" or "−" or "=" => UiStyle.Grey.Darkened(0.2f),
                _ => KeyColors[i % KeyColors.Length],
            };
            var button = UiStyle.MakeButton(key, color, 30, new Vector2(0, 60));
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.Pressed += () => { PressKey(key); UiStyle.Bounce(button, 1.08f); };
            _keypad.AddChild(button);
        }

        SetNumberMode(false);
    }

    private Button ToolButton(string text, Color color, Action action)
    {
        var button = UiStyle.MakeButton(text, color, 24, new Vector2(0, 76));
        button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        button.Pressed += () => { action(); UiStyle.Bounce(button, 1.06f); };
        return button;
    }

    private void SetNumberMode(bool numbers)
    {
        _canvas.NumberMode = numbers;
        // Zvolený nástroj je plnou farbou, druhý vyblednutý.
        _penButton.Modulate = numbers ? new Color(1, 1, 1, 0.5f) : Colors.White;
        _numberButton.Modulate = numbers ? Colors.White : new Color(1, 1, 1, 0.5f);
        UpdateButtons();
    }

    /// <summary>Kláves z klávesnice v zápisníku alebo z fyzickej klávesnice.</summary>
    public void PressKey(string key)
    {
        switch (key)
        {
            case "OK":
                _canvas.FinishEditing();
                break;
            case "⌫":
                _canvas.Backspace();
                break;
            default:
                _canvas.Type(key);
                break;
        }
    }

    /// <summary>
    /// Fyzická klávesnica v režime 123 (praktické na Windows). Ak dieťa predtým neťuklo na papier,
    /// číslo začne na ďalšom voľnom riadku. Vráti true, ak kláves spracoval zápisník.
    /// </summary>
    public bool HandleKey(InputEventKey key)
    {
        if (!_canvas.NumberMode)
        {
            return false;
        }

        string? text = key.Keycode switch
        {
            >= Key.Key0 and <= Key.Key9 => ((char)('0' + (key.Keycode - Key.Key0))).ToString(),
            >= Key.Kp0 and <= Key.Kp9 => ((char)('0' + (key.Keycode - Key.Kp0))).ToString(),
            Key.Plus or Key.KpAdd => "+",
            Key.Minus or Key.KpSubtract => "−",
            Key.Equal => "=",
            Key.Backspace => "⌫",
            Key.Enter or Key.KpEnter => "OK",
            _ => null,
        };

        // Kým sa nepíše, Enter a Backspace patria hre (napr. Ďalej).
        if (text is null || (!_canvas.IsEditing && text is "OK" or "⌫"))
        {
            return false;
        }

        if (!_canvas.IsEditing)
        {
            _canvas.StartTypingOnNextRow();
        }

        PressKey(text);
        return true;
    }

    /// <summary>Zatvorenie zápisníka ukončí rozpísané číslo.</summary>
    public void FinishEditing() => _canvas?.FinishEditing();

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
        _keypad.Visible = _canvas.IsEditing;
    }
}

/// <summary>
/// Plocha zápisníka. Číta len myš: na Androide Godot dotyk prekladá na myš (emulate_mouse_from_touch),
/// takže prst aj myš idú tou istou cestou a ťah sa nezapíše dvakrát.
/// </summary>
public partial class NotebookCanvas : Control
{
    private static readonly Color Paper = new("#FFFDF5");
    private static readonly Color GridLine = new("#D0E3F5");
    private static readonly Color Ink = new("#1C3FAA");
    private static readonly Color Caret = new("#845EF7");
    private const float Cell = 32;
    private const float InkWidth = 5;
    private const int MaxChars = 12;

    /// <summary>Jeden zápis: ťah perom alebo číslo vpísané do štvorčekov.</summary>
    private sealed class Entry
    {
        public List<Vector2>? Points;
        public Vector2I Cell;
        public string Text = "";
    }

    private readonly List<Entry> _entries = new();
    private Entry? _stroke;
    private Entry? _editing;
    private bool _numberMode;

    public event Action? Changed;

    public bool IsEmpty => _entries.Count == 0;
    public bool IsEditing => _editing is not null;

    /// <summary>Nástroj 123: ťuk na papier začne písať číslo, inak sa kreslí.</summary>
    public bool NumberMode
    {
        get => _numberMode;
        set
        {
            _numberMode = value;
            if (!value)
            {
                FinishEditing();
            }

            MouseDefaultCursorShape = value ? CursorShape.Ibeam : CursorShape.Cross;
        }
    }

    public NotebookCanvas()
    {
        MouseFilter = MouseFilterEnum.Stop;
        ClipContents = true;
        MouseDefaultCursorShape = CursorShape.Cross;
    }

    public void Undo()
    {
        if (_entries.Count == 0)
        {
            return;
        }

        var last = _entries[^1];
        _entries.RemoveAt(_entries.Count - 1);
        if (last == _editing)
        {
            _editing = null;
        }

        _stroke = null;
        Notify();
    }

    public void Clear()
    {
        if (_entries.Count == 0 && _editing is null)
        {
            return;
        }

        _entries.Clear();
        _stroke = null;
        _editing = null;
        Notify();
    }

    public void Type(string text)
    {
        if (_editing is null || _editing.Text.Length >= MaxChars)
        {
            return;
        }

        _editing.Text += text;
        Notify();
    }

    public void Backspace()
    {
        if (_editing is null || _editing.Text.Length == 0)
        {
            return;
        }

        _editing.Text = _editing.Text[..^1];
        Notify();
    }

    /// <summary>Ukončí písanie; prázdne číslo sa zahodí.</summary>
    public void FinishEditing()
    {
        if (_editing is null)
        {
            return;
        }

        if (_editing.Text.Length == 0)
        {
            _entries.Remove(_editing);
        }

        _editing = null;
        Notify();
    }

    /// <summary>Písanie z fyzickej klávesnice bez ťuknutia: nové číslo pod všetkým, čo už je na papieri.</summary>
    public void StartTypingOnNextRow()
    {
        int row = 0;
        foreach (var entry in _entries)
        {
            if (entry.Points is { } points)
            {
                foreach (var point in points)
                {
                    row = Math.Max(row, (int)(point.Y / Cell) + 1);
                }
            }
            else
            {
                row = Math.Max(row, entry.Cell.Y + 1);
            }
        }

        int lastRow = Math.Max(0, (int)(Size.Y / Cell) - 1);
        _editing = new Entry { Cell = new Vector2I(1, Math.Min(Math.Max(row, 1), lastRow)) };
        _entries.Add(_editing);
        Notify();
    }

    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press when _numberMode:
                StartTyping(press.Position);
                AcceptEvent();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press:
                _stroke = new Entry { Points = new List<Vector2> { press.Position } };
                _entries.Add(_stroke);
                Notify();
                AcceptEvent();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }:
                _stroke = null;
                AcceptEvent();
                break;
            case InputEventMouseMotion motion when _stroke?.Points is { } points:
                // Body bližšie ako 2 px nepridávame, ťah ostane plynulý a krátky.
                if (motion.Position.DistanceSquaredTo(points[^1]) >= 4)
                {
                    points.Add(motion.Position);
                    QueueRedraw();
                }

                AcceptEvent();
                break;
        }
    }

    /// <summary>Ťuk na štvorček: pokračuje v čísle, ktoré tam už je, alebo začne nové.</summary>
    private void StartTyping(Vector2 position)
    {
        var cell = new Vector2I((int)(position.X / Cell), (int)(position.Y / Cell));
        FinishEditing();
        foreach (var entry in _entries)
        {
            if (entry.Points is null && entry.Cell.Y == cell.Y && cell.X >= entry.Cell.X && cell.X <= entry.Cell.X + entry.Text.Length)
            {
                _editing = entry;
                Notify();
                return;
            }
        }

        _editing = new Entry { Cell = cell };
        _entries.Add(_editing);
        Notify();
    }

    private void Notify()
    {
        QueueRedraw();
        Changed?.Invoke();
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

        var font = GetThemeDefaultFont();
        foreach (var entry in _entries)
        {
            if (entry.Points is { } points)
            {
                DrawStroke(points);
            }
            else
            {
                DrawNumber(font, entry);
            }
        }

        DrawRect(rect, GridLine.Darkened(0.15f), false, 2);
    }

    private void DrawStroke(List<Vector2> points)
    {
        if (points.Count == 1)
        {
            DrawCircle(points[0], InkWidth / 2, Ink);
            return;
        }

        DrawPolyline(points.ToArray(), Ink, InkWidth, true);
        // Zaoblené konce a spoje, aby písmo nevyzeralo „zubaté“.
        foreach (var point in points)
        {
            DrawCircle(point, InkWidth / 2, Ink);
        }
    }

    /// <summary>Každý znak do vlastného štvorčeka, ako v zošite.</summary>
    private void DrawNumber(Font font, Entry entry)
    {
        var origin = new Vector2(entry.Cell.X * Cell, entry.Cell.Y * Cell);
        if (entry == _editing)
        {
            var box = new Rect2(origin, new Vector2((entry.Text.Length + 1) * Cell, Cell));
            DrawRect(box, new Color(Caret, 0.12f));
            DrawRect(box, Caret, false, 2);
            // Kurzor: čiarka v štvorčeku, kam pôjde ďalší znak.
            DrawRect(new Rect2(origin + new Vector2(entry.Text.Length * Cell + 6, Cell - 7), new Vector2(Cell - 12, 3)), Caret);
        }

        int size = (int)(Cell * 0.9f);
        float baseline = origin.Y + (Cell + font.GetAscent(size) - font.GetDescent(size)) / 2;
        for (int i = 0; i < entry.Text.Length; i++)
        {
            DrawString(font, new Vector2(origin.X + i * Cell, baseline), entry.Text[i].ToString(), HorizontalAlignment.Center, Cell, size, Ink);
        }
    }
}
