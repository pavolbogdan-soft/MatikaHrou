using System.Collections.Generic;

namespace MatikaHrou.Logic;

public enum VisualKind
{
    /// <summary>Uzavretý vyplnený mnohouholník (body v Points).</summary>
    Polygon,

    /// <summary>Otvorená lomená čiara (body v Points).</summary>
    Polyline,

    /// <summary>Kruh so stredom Points[0] a polomerom Radius.</summary>
    Circle,

    /// <summary>Uhol: Points[0] a Points[2] sú konce ramien, Points[1] je vrchol.</summary>
    Angle,

    /// <summary>Štvorčeková sieť GridWidth x GridHeight, vyplnené políčka v Cells.</summary>
    Grid,

    /// <summary>Ciferník so stredom Points[0], polomerom Radius a časom ClockHour:ClockMinute.</summary>
    Clock,
}

/// <summary>Text v obrázku (súradnice v tých istých jednotkách ako body).</summary>
public readonly record struct VisualLabel(double X, double Y, string Text);

/// <summary>Popis obrázka nezávislý od Godotu. Súradnice sú ľubovoľné jednotky, y rastie nadol;
/// zobrazenie si ich samo prispôsobí veľkosti plochy.</summary>
public sealed class ShapeVisual
{
    public ShapeVisual(VisualKind kind)
    {
        Kind = kind;
    }

    public VisualKind Kind { get; }

    public List<(double X, double Y)> Points { get; } = new();

    public List<VisualLabel> Labels { get; } = new();

    public double Radius { get; set; }

    /// <summary>Veľkosť uhla v stupňoch (pre VisualKind.Angle).</summary>
    public double AngleDegrees { get; set; }

    public int GridWidth { get; set; }

    public int GridHeight { get; set; }

    public List<(int X, int Y)> Cells { get; } = new();

    /// <summary>Pri sieti nakresliť aj prázdne políčka.</summary>
    public bool ShowEmptyCells { get; set; }

    /// <summary>Index farby z palety.</summary>
    public int ColorIndex { get; set; }

    /// <summary>Hodina na ciferníku (1 až 12).</summary>
    public int ClockHour { get; set; }

    /// <summary>Minúty na ciferníku (0 až 59).</summary>
    public int ClockMinute { get; set; }
}
