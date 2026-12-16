using Godot;

namespace MatikaHrou.UI;

/// <summary>Kreslená hviezdička (nezávislá od fontu).</summary>
public partial class StarIcon : Control
{
    private bool _filled = true;

    public bool Filled
    {
        get => _filled;
        set
        {
            _filled = value;
            QueueRedraw();
        }
    }

    public Color FillColor { get; set; } = UiStyle.Yellow;

    public StarIcon()
    {
        CustomMinimumSize = new Vector2(44, 44);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var center = Size / 2;
        float outer = Mathf.Min(Size.X, Size.Y) / 2 - 3;
        float inner = outer * 0.48f;
        var points = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float r = i % 2 == 0 ? outer : inner;
            float a = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
            points[i] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        var fill = _filled ? FillColor : new Color(1, 1, 1, 0.6f);
        DrawColoredPolygon(points, fill);
        var outline = new Vector2[11];
        points.CopyTo(outline, 0);
        outline[10] = points[0];
        DrawPolyline(outline, _filled ? FillColor.Darkened(0.3f) : UiStyle.Grey, Mathf.Max(2, outer / 10), true);
    }
}
