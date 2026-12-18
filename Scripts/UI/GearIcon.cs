using Godot;

namespace MatikaHrou.UI;

/// <summary>Kreslené ozubené koliesko pre tlačidlo Nastavenia (nezávislé od fontu, rovnaké na Windows aj Androide).</summary>
public partial class GearIcon : Control
{
    private const int Teeth = 8;

    public Color FillColor { get; set; } = Colors.White;
    public Color OutlineColor { get; set; } = new(0, 0, 0, 0.35f);

    /// <summary>Farba stredového otvoru (zvyčajne farba tlačidla).</summary>
    public Color HoleColor { get; set; } = UiStyle.Purple;

    public GearIcon()
    {
        CustomMinimumSize = new Vector2(36, 36);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public override void _Draw()
    {
        var center = Size / 2;
        float outer = Mathf.Min(Size.X, Size.Y) / 2 - 2;
        float inner = outer * 0.74f;
        float hole = outer * 0.32f;

        // Obrys kolieska: zuby striedajú vonkajší a vnútorný polomer.
        const int stepsPerTooth = 4;
        var points = new Vector2[Teeth * stepsPerTooth];
        for (int i = 0; i < points.Length; i++)
        {
            float a = Mathf.Tau * i / points.Length - Mathf.Pi / 2;
            int phase = i % stepsPerTooth;
            float r = phase is 1 or 2 ? outer : inner;
            points[i] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        var outline = new Vector2[points.Length + 1];
        points.CopyTo(outline, 0);
        outline[^1] = points[0];
        DrawColoredPolygon(points, FillColor);
        DrawPolyline(outline, OutlineColor, 2, true);
        DrawCircle(center, hole, HoleColor);
        DrawArc(center, hole, 0, Mathf.Tau, 24, OutlineColor, 2, true);
    }
}
