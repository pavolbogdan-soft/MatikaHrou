using Godot;

namespace MatikaHrou.UI;

/// <summary>Malá ikonka trojuholníka, štvorca a kruhu pre tlačidlo Geometria.</summary>
public partial class GeometryIcon : Control
{
    public GeometryIcon()
    {
        CustomMinimumSize = new Vector2(200, 64);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        float h = Size.Y - 8;
        float cx = Size.X / 2;
        float y0 = 4;
        var outline = new Color(0, 0, 0, 0.25f);

        var tri = new[] { new Vector2(cx - 95, y0 + h), new Vector2(cx - 35, y0 + h), new Vector2(cx - 65, y0) };
        DrawColoredPolygon(tri, Colors.White);
        DrawPolyline(new[] { tri[0], tri[1], tri[2], tri[0] }, outline, 3, true);

        var sq = new Rect2(cx - 25, y0 + 2, h - 4, h - 4);
        DrawRect(sq, Colors.White);
        DrawRect(sq, outline, false, 3);

        var c = new Vector2(cx + 70, y0 + h / 2);
        DrawCircle(c, h / 2, Colors.White);
        DrawArc(c, h / 2, 0, Mathf.Tau, 48, outline, 3, true);
    }
}
