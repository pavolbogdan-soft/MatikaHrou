using System;
using Godot;

namespace MatikaHrou.UI;

/// <summary>
/// Vlastná horná lišta okna na počítači (okno je bez systémového rámu): názov hry a tlačidlá
/// minimalizovať, maximalizovať/obnoviť a zavrieť. Ťahaním lišty sa okno presúva, dvojklik ho maximalizuje.
/// </summary>
public partial class TitleBar : PanelContainer
{
    /// <summary>Výška lišty v návrhových pixeloch.</summary>
    public const float BarHeight = 48;

    private Action? _onClose;
    private WindowButton _maximize = null!;
    private DisplayServer.WindowMode _lastMode;

    /// <summary>Lišta sa zobrazí len na počítači, keď je okno bez systémového rámu (na Androide nikdy).</summary>
    public static bool IsNeeded =>
        OS.HasFeature("pc") && DisplayServer.WindowGetFlag(DisplayServer.WindowFlags.Borderless);

    public TitleBar Setup(Action onClose)
    {
        _onClose = onClose;
        return this;
    }

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(0, BarHeight);
        MouseFilter = MouseFilterEnum.Stop;

        var box = new StyleBoxFlat
        {
            BgColor = new Color(1, 1, 1, 0.72f),
            ShadowColor = new Color(0, 0, 0, 0.08f),
            ShadowSize = 8,
            ShadowOffset = new Vector2(0, 2),
            ContentMarginLeft = 18,
            ContentMarginRight = 8,
        };
        AddThemeStyleboxOverride("panel", box);

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        AddChild(row);

        row.AddChild(MakeTitle());
        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });

        var minimize = new WindowButton(WindowButton.Kind.Minimize, UiStyle.Teal);
        minimize.Pressed += () => DisplayServer.WindowSetMode(DisplayServer.WindowMode.Minimized);
        row.AddChild(minimize);

        _maximize = new WindowButton(WindowButton.Kind.Maximize, UiStyle.Blue);
        _maximize.Pressed += ToggleMaximize;
        row.AddChild(_maximize);

        var close = new WindowButton(WindowButton.Kind.Close, UiStyle.Coral);
        close.Pressed += () => _onClose?.Invoke();
        row.AddChild(close);
    }

    public override void _Process(double delta)
    {
        // Okno sa dá maximalizovať aj inak (Win + šípka), ikona preto sleduje skutočný stav.
        var mode = DisplayServer.WindowGetMode();
        if (mode != _lastMode)
        {
            _lastMode = mode;
            _maximize.Restore = IsMaximized(mode);
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
        {
            return;
        }

        if (click.DoubleClick)
        {
            ToggleMaximize();
        }
        else
        {
            DisplayServer.WindowStartDrag();
        }

        AcceptEvent();
    }

    public static bool IsMaximized(DisplayServer.WindowMode mode) =>
        mode is DisplayServer.WindowMode.Maximized or DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;

    private static void ToggleMaximize()
    {
        var mode = IsMaximized(DisplayServer.WindowGetMode()) ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Maximized;
        DisplayServer.WindowSetMode(mode);
    }

    private static Control MakeTitle()
    {
        var title = UiStyle.MakeLabel("Matika hrou", 24, UiStyle.Purple, 6, Colors.White);
        title.HorizontalAlignment = HorizontalAlignment.Left;
        title.SizeFlagsVertical = SizeFlags.ShrinkCenter;

        // Tučnejší a trochu roztiahnutý predvolený font hry, aby názov pôsobil ako logo.
        var font = new FontVariation
        {
            BaseFont = ThemeDB.FallbackFont,
            VariationEmbolden = 0.6f,
            SpacingGlyph = 1,
        };
        title.AddThemeFontOverride("font", font);
        return title;
    }

    /// <summary>Tlačidlo lišty s ikonou nakreslenou čiarami (nezávisí od znakov vo fonte).</summary>
    private sealed partial class WindowButton : Button
    {
        public enum Kind { Minimize, Maximize, Close }

        private readonly Kind _kind;
        private bool _restore;

        /// <summary>Okno je maximalizované: ikona ukáže „obnoviť“ (dva štvorčeky).</summary>
        public bool Restore
        {
            get => _restore;
            set { _restore = value; QueueRedraw(); }
        }

        public WindowButton() : this(Kind.Close, UiStyle.Coral) { }

        public WindowButton(Kind kind, Color color)
        {
            _kind = kind;
            CustomMinimumSize = new Vector2(52, 38);
            SizeFlagsVertical = SizeFlags.ShrinkCenter;
            FocusMode = FocusModeEnum.None;
            MouseDefaultCursorShape = CursorShape.PointingHand;

            // Rovnaké farebné tlačidlá ako v hre, len menšie.
            AddThemeStyleboxOverride("normal", Box(color, 4));
            AddThemeStyleboxOverride("hover", Box(color.Lightened(0.12f), 4));
            AddThemeStyleboxOverride("pressed", Box(color.Darkened(0.08f), 1));
            AddThemeStyleboxOverride("hover_pressed", Box(color.Darkened(0.08f), 1));
            AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        }

        public override void _Draw()
        {
            var color = Colors.White;
            // Stlačené tlačidlo je nižšie, ikona sa posunie s ním.
            var c = Size / 2 + new Vector2(0, IsPressed() ? 0 : -1.5f);
            const float r = 7;
            const float w = 3f;

            switch (_kind)
            {
                case Kind.Minimize:
                    DrawLine(c + new Vector2(-r, 0), c + new Vector2(r, 0), color, w, true);
                    break;
                case Kind.Maximize when _restore:
                    DrawRect(new Rect2(c + new Vector2(-r + 3, -r), new Vector2(2 * r - 3, 2 * r - 3)), color, false, w, true);
                    DrawRect(new Rect2(c + new Vector2(-r, -r + 3), new Vector2(2 * r - 3, 2 * r - 3)), color, false, w, true);
                    break;
                case Kind.Maximize:
                    DrawRect(new Rect2(c - new Vector2(r, r), new Vector2(2 * r, 2 * r)), color, false, w, true);
                    break;
                case Kind.Close:
                    DrawLine(c + new Vector2(-r, -r), c + new Vector2(r, r), color, w, true);
                    DrawLine(c + new Vector2(-r, r), c + new Vector2(r, -r), color, w, true);
                    break;
            }
        }

        private static StyleBoxFlat Box(Color color, int depth)
        {
            var box = new StyleBoxFlat
            {
                BgColor = color,
                BorderColor = color.Darkened(0.25f),
                BorderWidthBottom = depth,
                ShadowColor = new Color(0, 0, 0, 0.15f),
                ShadowSize = 3,
                ShadowOffset = new Vector2(0, 2),
                AntiAliasing = true,
            };
            box.SetCornerRadiusAll(14);
            return box;
        }
    }
}
