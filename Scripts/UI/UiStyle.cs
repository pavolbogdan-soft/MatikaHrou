using Godot;
using MatikaHrou.Logic;

namespace MatikaHrou.UI;

/// <summary>Farby a štýly celej hry na jednom mieste.</summary>
public static class UiStyle
{
    public static readonly Color Coral = new("#FF6B6B");
    public static readonly Color Orange = new("#FF922B");
    public static readonly Color Yellow = new("#FCC419");
    public static readonly Color Green = new("#40C057");
    public static readonly Color Teal = new("#15AABF");
    public static readonly Color Blue = new("#4C6EF5");
    public static readonly Color Purple = new("#845EF7");
    public static readonly Color Pink = new("#F06595");
    public static readonly Color Grey = new("#ADB5BD");

    public static readonly Color Text = new("#2B2D42");
    public static readonly Color TextSoft = new("#5C6178");

    public static readonly Color[] Palette = { Coral, Orange, Yellow, Green, Teal, Blue, Purple, Pink };

    /// <summary>Farba každej úrovne obtiažnosti (Ľahké až Mudrc).</summary>
    public static readonly Color[] LevelColors = { Green, Teal, Orange, Coral, Purple };

    public static Color LevelColor(Difficulty level) => LevelColors[(int)level % LevelColors.Length];

    /// <summary>Farba každého režimu hry (Testovanie, Skúšanie s učením, Učenie).</summary>
    public static readonly Color[] PlayModeColors = { Coral, Blue, Green };

    public static Color PlayModeColor(PlayMode mode) => PlayModeColors[(int)mode % PlayModeColors.Length];

    public static string PlayModeName(PlayMode mode) => mode switch
    {
        PlayMode.Test => "Testovanie",
        PlayMode.Practice => "Skúšanie s učením",
        _ => "Učenie",
    };

    public static string PlayModeDescription(PlayMode mode) => mode switch
    {
        PlayMode.Test => "1 pokus, bez nápovedy",
        PlayMode.Practice => "3 pokusy, nápoveda",
        _ => "Nápoveda a postup vždy",
    };

    /// <summary>Farebný štítok so zvolenou úrovňou, napr. „Úroveň: Stredné“.</summary>
    public static PanelContainer MakeLevelBadge(DifficultyProfile profile, int fontSize = 26) =>
        MakeBadge("Úroveň:", profile.Name, LevelColor(profile.Level), fontSize);

    /// <summary>Farebný štítok so zvoleným režimom, napr. „Režim: Učenie“.</summary>
    public static PanelContainer MakePlayModeBadge(PlayMode mode, int fontSize = 26) =>
        MakeBadge("Režim:", PlayModeName(mode), PlayModeColor(mode), fontSize);

    /// <summary>Farebný štítok „popis: hodnota“; bez popisu len hodnota (úzky panel v hre).</summary>
    public static PanelContainer MakeBadge(string caption, string value, Color color, int fontSize = 26)
    {
        var box = new StyleBoxFlat
        {
            BgColor = color,
            BorderColor = color.Darkened(0.25f),
            BorderWidthBottom = 5,
            ContentMarginLeft = 18,
            ContentMarginRight = 18,
            ContentMarginTop = 6,
            ContentMarginBottom = 6,
            AntiAliasing = true,
        };
        box.SetCornerRadiusAll(24);

        var panel = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", box);

        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        panel.AddChild(row);
        if (caption.Length > 0)
        {
            row.AddChild(MakeLabel(caption, fontSize - 6, Colors.White, 4, color.Darkened(0.45f)));
        }

        row.AddChild(MakeLabel(value, fontSize, Colors.White, 6, color.Darkened(0.45f)));
        return panel;
    }

    public static Theme CreateTheme()
    {
        var theme = new Theme
        {
            DefaultFontSize = 28,
        };
        theme.SetColor("font_color", "Label", Text);
        return theme;
    }

    public static Label MakeLabel(string text, int size, Color? color = null, int outline = 0, Color? outlineColor = null, bool wrap = false)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Text);
        if (outline > 0)
        {
            label.AddThemeConstantOverride("outline_size", outline);
            label.AddThemeColorOverride("font_outline_color", outlineColor ?? Colors.White);
        }

        return label;
    }

    public static Button MakeButton(string text, Color color, int fontSize = 30, Vector2? minSize = null)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = minSize ?? new Vector2(0, 72),
            FocusMode = Control.FocusModeEnum.None,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        StyleButton(button, color, fontSize);
        return button;
    }

    /// <summary>Tlačidlo Nastavenia: ozubené koliesko a nápis.</summary>
    public static Button MakeSettingsButton(Color color, int fontSize = 26, Vector2? minSize = null)
    {
        var button = MakeButton("", color, fontSize, minSize);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(new GearIcon { CustomMinimumSize = new Vector2(fontSize * 1.25f, fontSize * 1.25f), OutlineColor = color.Darkened(0.45f), HoleColor = color });
        row.AddChild(MakeLabel("Nastavenia", fontSize, Colors.White, Mathf.Max(4, fontSize / 6), color.Darkened(0.45f)));
        button.AddChild(row);
        row.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        // Nápis je v deťoch tlačidla, šírku treba nastaviť podľa nich.
        button.CustomMinimumSize = new Vector2(Mathf.Max(button.CustomMinimumSize.X, fontSize * 1.25f + 8 + fontSize * 5.4f + 40), button.CustomMinimumSize.Y);
        return button;
    }

    /// <summary>Farebné "cukríkové" tlačidlo so zaoblenými rohmi a tieňom.</summary>
    public static void StyleButton(Button button, Color color, int fontSize = 30)
    {
        button.AddThemeStyleboxOverride("normal", ButtonBox(color, 8));
        button.AddThemeStyleboxOverride("hover", ButtonBox(color.Lightened(0.12f), 8));
        button.AddThemeStyleboxOverride("pressed", ButtonBox(color.Darkened(0.08f), 3));
        button.AddThemeStyleboxOverride("hover_pressed", ButtonBox(color.Darkened(0.08f), 3));
        button.AddThemeStyleboxOverride("disabled", ButtonBox(color, 8));
        button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());

        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color", "font_disabled_color" })
        {
            button.AddThemeColorOverride(state, Colors.White);
        }

        button.AddThemeFontSizeOverride("font_size", fontSize);
        button.AddThemeConstantOverride("outline_size", Mathf.Max(4, fontSize / 6));
        button.AddThemeColorOverride("font_outline_color", color.Darkened(0.45f));
    }

    private static StyleBoxFlat ButtonBox(Color color, int depth)
    {
        var box = new StyleBoxFlat
        {
            BgColor = color,
            BorderColor = color.Darkened(0.25f),
            BorderWidthBottom = depth,
            ShadowColor = new Color(0, 0, 0, 0.18f),
            ShadowSize = 6,
            ShadowOffset = new Vector2(0, 4),
            ContentMarginLeft = 20,
            ContentMarginRight = 20,
            ContentMarginTop = 10,
            ContentMarginBottom = 10,
            AntiAliasing = true,
        };
        box.SetCornerRadiusAll(26);
        return box;
    }

    public static StyleBoxFlat PanelBox(float alpha = 0.93f, int radius = 36)
    {
        var box = new StyleBoxFlat
        {
            BgColor = new Color(1, 1, 1, alpha),
            ShadowColor = new Color(0, 0, 0, 0.12f),
            ShadowSize = 14,
            ShadowOffset = new Vector2(0, 6),
            ContentMarginLeft = 28,
            ContentMarginRight = 28,
            ContentMarginTop = 22,
            ContentMarginBottom = 22,
            AntiAliasing = true,
        };
        box.SetCornerRadiusAll(radius);
        return box;
    }

    public static PanelContainer MakePanel(float alpha = 0.93f)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", PanelBox(alpha));
        return panel;
    }

    /// <summary>Krátke "poskočenie" prvku.</summary>
    public static void Bounce(Control control, float amount = 1.15f)
    {
        control.PivotOffset = control.Size / 2;
        var tween = control.CreateTween();
        tween.TweenProperty(control, "scale", new Vector2(amount, amount), 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(control, "scale", Vector2.One, 0.35).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
    }

    /// <summary>Zatrasenie pri chybe.</summary>
    public static void Shake(Control control)
    {
        var tween = control.CreateTween();
        foreach (float r in new[] { 0.08f, -0.08f, 0.05f, -0.05f, 0f })
        {
            control.PivotOffset = control.Size / 2;
            tween.TweenProperty(control, "rotation", r, 0.06);
        }
    }
}
