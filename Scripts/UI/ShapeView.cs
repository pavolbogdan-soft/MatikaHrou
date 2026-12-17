using System.Linq;
using Godot;
using MatikaHrou.Logic;

namespace MatikaHrou.UI;

/// <summary>Kreslí obrázok geometrickej úlohy (ShapeVisual) a prispôsobí ho veľkosti plochy.</summary>
public partial class ShapeView : Control
{
    private const float Padding = 46;
    private const int LabelFontSize = 30;

    private ShapeVisual? _visual;

    public ShapeVisual? Visual
    {
        get => _visual;
        set
        {
            _visual = value;
            QueueRedraw();
        }
    }

    public ShapeView()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(480, 280);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        if (_visual is null)
        {
            return;
        }

        var color = UiStyle.Palette[_visual.ColorIndex % UiStyle.Palette.Length];
        var (min, max) = Bounds(_visual);
        var extent = max - min;
        var avail = Size - new Vector2(Padding * 2, Padding * 2);
        float scale = Mathf.Min(avail.X / Mathf.Max(extent.X, 0.01f), avail.Y / Mathf.Max(extent.Y, 0.01f));
        var offset = (Size - extent * scale) / 2 - min * scale;
        Vector2 Map(double x, double y) => new Vector2((float)x, (float)y) * scale + offset;

        switch (_visual.Kind)
        {
            case VisualKind.Polygon:
                DrawPolygonShape(_visual.Points.Select(p => Map(p.X, p.Y)).ToArray(), color);
                break;
            case VisualKind.Circle:
                var c = Map(_visual.Points[0].X, _visual.Points[0].Y);
                float r = (float)_visual.Radius * scale;
                DrawCircle(c, r, color.Lightened(0.55f));
                DrawArc(c, r, 0, Mathf.Tau, 96, color.Darkened(0.15f), 6, true);
                break;
            case VisualKind.Clock:
                DrawClock(Map(_visual.Points[0].X, _visual.Points[0].Y), (float)_visual.Radius * scale, color);
                break;
            case VisualKind.Polyline:
                var line = _visual.Points.Select(p => Map(p.X, p.Y)).ToArray();
                DrawPolyline(line, color.Darkened(0.1f), 8, true);
                foreach (var p in line)
                {
                    DrawCircle(p, 9, color.Darkened(0.35f));
                }

                break;
            case VisualKind.Angle:
                DrawAngle(_visual, Map, color, scale);
                break;
            case VisualKind.Grid:
                DrawGrid(_visual, Map, color, scale);
                break;
        }

        var font = GetThemeDefaultFont();
        foreach (var label in _visual.Labels)
        {
            DrawPill(font, Map(label.X, label.Y), label.Text, color.Darkened(0.35f));
        }
    }

    private void DrawPolygonShape(Vector2[] pts, Color color)
    {
        DrawColoredPolygon(pts, color.Lightened(0.55f));
        var outline = pts.Append(pts[0]).ToArray();
        DrawPolyline(outline, color.Darkened(0.15f), 6, true);
        foreach (var p in pts)
        {
            DrawCircle(p, 7, color.Darkened(0.35f));
        }
    }

    private void DrawAngle(ShapeVisual v, System.Func<double, double, Vector2> map, Color color, float scale)
    {
        var end1 = map(v.Points[0].X, v.Points[0].Y);
        var vertex = map(v.Points[1].X, v.Points[1].Y);
        var end2 = map(v.Points[2].X, v.Points[2].Y);
        var arcColor = color.Darkened(0.2f);
        float arcRadius = Mathf.Min(70, scale * 0.3f);

        if (Mathf.IsEqualApprox((float)v.AngleDegrees, 90))
        {
            // Pravý uhol sa značí štvorčekom.
            float s = arcRadius * 0.7f;
            var d1 = (end1 - vertex).Normalized() * s;
            var d2 = (end2 - vertex).Normalized() * s;
            var square = new[] { vertex, vertex + d1, vertex + d1 + d2, vertex + d2 };
            DrawColoredPolygon(square, color.Lightened(0.55f));
            DrawPolyline(new[] { vertex + d1, vertex + d1 + d2, vertex + d2 }, arcColor, 4, true);
        }
        else
        {
            float a1 = (end1 - vertex).Angle();
            float a2 = (end2 - vertex).Angle();
            if (a2 > a1)
            {
                a2 -= Mathf.Tau;
            }

            var fan = new System.Collections.Generic.List<Vector2> { vertex };
            for (int i = 0; i <= 32; i++)
            {
                float a = Mathf.Lerp(a1, a2, i / 32f);
                fan.Add(vertex + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * arcRadius);
            }

            DrawColoredPolygon(fan.ToArray(), color.Lightened(0.55f));
            DrawArc(vertex, arcRadius, a1, a2, 32, arcColor, 4, true);
        }

        DrawLine(vertex, end1, UiStyle.Text, 7, true);
        DrawLine(vertex, end2, UiStyle.Text, 7, true);
        DrawCircle(vertex, 9, UiStyle.Text);
    }

    private void DrawGrid(ShapeVisual v, System.Func<double, double, Vector2> map, Color color, float scale)
    {
        float inset = 3;
        if (v.ShowEmptyCells)
        {
            for (int y = 0; y < v.GridHeight; y++)
            {
                for (int x = 0; x < v.GridWidth; x++)
                {
                    var rect = new Rect2(map(x, y) + new Vector2(inset, inset), new Vector2(scale - inset * 2, scale - inset * 2));
                    DrawRect(rect, new Color(1, 1, 1, 0.8f));
                    DrawRect(rect, UiStyle.Grey, false, 3);
                }
            }
        }
        else
        {
            // Jemná mriežka na pozadí, aby sa štvorčeky dobre počítali.
            var faint = new Color(UiStyle.Grey, 0.35f);
            for (int x = 0; x <= v.GridWidth; x++)
            {
                DrawLine(map(x, 0), map(x, v.GridHeight), faint, 2);
            }

            for (int y = 0; y <= v.GridHeight; y++)
            {
                DrawLine(map(0, y), map(v.GridWidth, y), faint, 2);
            }
        }

        foreach (var (x, y) in v.Cells)
        {
            var rect = new Rect2(map(x, y) + new Vector2(inset, inset), new Vector2(scale - inset * 2, scale - inset * 2));
            DrawRect(rect, color.Lightened(0.2f));
            DrawRect(rect, color.Darkened(0.3f), false, 4);
        }
    }

    /// <summary>Ciferník s číslami 1 až 12, malou a veľkou ručičkou.</summary>
    private void DrawClock(Vector2 c, float r, Color color)
    {
        DrawCircle(c, r, Colors.White);
        DrawArc(c, r, 0, Mathf.Tau, 96, color.Darkened(0.15f), 10, true);
        var font = GetThemeDefaultFont();
        int fontSize = (int)Mathf.Clamp(r * 0.2f, 18, 40);
        for (int i = 0; i < 60; i++)
        {
            float a = i / 60f * Mathf.Tau - Mathf.Pi / 2;
            var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            bool hourMark = i % 5 == 0;
            DrawLine(c + dir * r * (hourMark ? 0.86f : 0.91f), c + dir * r * 0.95f, UiStyle.Text, hourMark ? 5 : 2, true);
            if (hourMark)
            {
                string text = (i == 0 ? 12 : i / 5).ToString();
                var size = font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize);
                var pos = c + dir * r * 0.7f;
                DrawString(font, new Vector2(pos.X - size.X / 2, pos.Y - size.Y / 2 + font.GetAscent(fontSize)), text, HorizontalAlignment.Left, -1, fontSize, UiStyle.Text);
            }
        }

        var v = _visual!;
        float minuteAngle = v.ClockMinute / 60f * Mathf.Tau - Mathf.Pi / 2;
        float hourAngle = (v.ClockHour % 12 + v.ClockMinute / 60f) / 12f * Mathf.Tau - Mathf.Pi / 2;
        DrawLine(c, c + new Vector2(Mathf.Cos(hourAngle), Mathf.Sin(hourAngle)) * r * 0.48f, color.Darkened(0.4f), 14, true);
        DrawLine(c, c + new Vector2(Mathf.Cos(minuteAngle), Mathf.Sin(minuteAngle)) * r * 0.8f, UiStyle.Text, 8, true);
        DrawCircle(c, 12, UiStyle.Text);
    }

    private void DrawPill(Font font, Vector2 center, string text, Color textColor)
    {
        var size = font.GetStringSize(text, HorizontalAlignment.Left, -1, LabelFontSize);
        var rect = new Rect2(center - size / 2 - new Vector2(12, 4), size + new Vector2(24, 8));
        var box = new StyleBoxFlat { BgColor = Colors.White, BorderColor = textColor, AntiAliasing = true };
        box.SetBorderWidthAll(3);
        box.SetCornerRadiusAll(16);
        DrawStyleBox(box, rect);
        float ascent = font.GetAscent(LabelFontSize);
        DrawString(font, new Vector2(center.X - size.X / 2, center.Y - size.Y / 2 + ascent), text, HorizontalAlignment.Left, -1, LabelFontSize, textColor);
    }

    private static (Vector2 Min, Vector2 Max) Bounds(ShapeVisual v)
    {
        if (v.Kind == VisualKind.Grid)
        {
            return (Vector2.Zero, new Vector2(v.GridWidth, v.GridHeight));
        }

        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);

        void Add(double x, double y, double r = 0)
        {
            min = min.Min(new Vector2((float)(x - r), (float)(y - r)));
            max = max.Max(new Vector2((float)(x + r), (float)(y + r)));
        }

        if (v.Kind is VisualKind.Circle or VisualKind.Clock)
        {
            Add(v.Points[0].X, v.Points[0].Y, v.Radius);
        }
        else
        {
            foreach (var p in v.Points)
            {
                Add(p.X, p.Y);
            }
        }

        foreach (var l in v.Labels)
        {
            Add(l.X, l.Y);
        }

        return (min, max);
    }
}
