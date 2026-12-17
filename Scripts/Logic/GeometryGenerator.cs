using System;
using System.Collections.Generic;
using System.Linq;

namespace MatikaHrou.Logic;

/// <summary>Generuje jednoduché geometrické úlohy s obrázkom.</summary>
public sealed class GeometryGenerator
{
    private static readonly string[] PolygonNames =
    {
        "", "", "", "trojuholník", "štvoruholník", "päťuholník", "šesťuholník", "sedemuholník", "osemuholník",
    };

    private readonly Random _rng;
    private readonly GameSettings _settings;
    private readonly Dictionary<GeometryKind, Func<MathTask>> _kinds;

    public GeometryGenerator(Random rng, GameSettings settings)
    {
        _rng = rng;
        _settings = settings;
        _kinds = new Dictionary<GeometryKind, Func<MathTask>>
        {
            [GeometryKind.ShapeName] = ShapeName,
            [GeometryKind.CountCorners] = CountCorners,
            [GeometryKind.CountSquares] = CountSquares,
            [GeometryKind.MissingSquares] = MissingSquares,
            [GeometryKind.AngleType] = AngleType,
            [GeometryKind.RectanglePerimeter] = RectanglePerimeter,
            [GeometryKind.TrianglePerimeter] = TrianglePerimeter,
            [GeometryKind.PolylineLength] = PolylineLength,
            [GeometryKind.TriangleMissingAngle] = TriangleMissingAngle,
            [GeometryKind.RectangleArea] = RectangleArea,
            [GeometryKind.SquareSideFromPerimeter] = SquareSideFromPerimeter,
            [GeometryKind.CompositePerimeter] = CompositePerimeter,
            [GeometryKind.CompositeArea] = CompositeArea,
            [GeometryKind.Clock] = ClockReading,
        };
    }

    /// <summary>Náhodná úloha z druhov, ktoré patria k zvolenej úrovni.</summary>
    public MathTask Next()
    {
        var kinds = _settings.Profile.GeometryKinds;
        return Create(kinds[_rng.Next(kinds.Count)]);
    }

    public MathTask Create(GeometryKind kind) => _kinds[kind]();

    private int Count => _settings.AnswerCount;

    // ---- Dĺžky ------------------------------------------------------------

    public MathTask RectanglePerimeter()
    {
        bool square = _rng.Next(3) == 0;
        int a, b;
        if (square)
        {
            a = b = _rng.Next(2, 21);
        }
        else
        {
            a = _rng.Next(3, 21);
            do
            {
                b = _rng.Next(2, 16);
            }
            while (b == a);
        }

        int perimeter = 2 * (a + b);
        double w = square ? 1.0 : Math.Max(a, b) == a ? 1.6 : 1.0;
        double h = square ? 1.0 : Math.Max(a, b) == a ? 1.0 : 1.6;

        var v = Visual(VisualKind.Polygon);
        v.Points.AddRange(new[] { (0.0, 0.0), (w, 0.0), (w, h), (0.0, h) });
        v.Labels.Add(new VisualLabel(w / 2, h + 0.18, $"{a} cm"));
        if (!square)
        {
            v.Labels.Add(new VisualLabel(w + 0.3, h / 2, $"{b} cm"));
        }

        string shape = square ? "štvorca" : "obdĺžnika";
        string prompt = square ? $"Aký je obvod {shape}? Všetky strany sú rovnako dlhé." : $"Aký je obvod {shape}?";
        var (answers, index) = Choices.Numeric(_rng, perimeter, new[] { a + b, perimeter + 2, perimeter - 2, a * 4, perimeter + 10 }, 1, 200, Count, " cm");
        string explanation = square
            ? $"{a} + {a} + {a} + {a} = {perimeter} cm"
            : $"{a} + {b} + {a} + {b} = {perimeter} cm";
        return new MathTask(TaskCategory.Geometry, prompt, "Obvod = ?", answers, index, explanation, v);
    }

    public MathTask TrianglePerimeter()
    {
        int a = _rng.Next(3, 31), b = _rng.Next(3, 31), c = _rng.Next(3, 31);
        int perimeter = a + b + c;

        var v = Visual(VisualKind.Polygon);
        var pts = new[] { (0.0, 1.0), (1.4, 1.0), (0.5, 0.0) };
        v.Points.AddRange(pts);
        AddSideLabels(v, pts, new[] { $"{a} cm", $"{b} cm", $"{c} cm" });

        var (answers, index) = Choices.Numeric(_rng, perimeter, new[] { perimeter + 1, perimeter - 1, perimeter + 10, perimeter - 10, a + b }, 1, 200, Count, " cm");
        return new MathTask(TaskCategory.Geometry, "Aký je obvod trojuholníka?", "Obvod = ?", answers, index, $"{a} + {b} + {c} = {perimeter} cm", v);
    }

    public MathTask PolylineLength()
    {
        int segments = _rng.Next(2, 5);
        var lengths = Enumerable.Range(0, segments).Select(_ => _rng.Next(2, 21)).ToArray();
        int total = lengths.Sum();

        var v = Visual(VisualKind.Polyline);
        bool up = _rng.Next(2) == 0;
        for (int i = 0; i <= segments; i++)
        {
            v.Points.Add((i * 1.0, up ? 0.0 : 0.7));
            up = !up;
        }

        for (int i = 0; i < segments; i++)
        {
            var (x1, y1) = v.Points[i];
            var (x2, y2) = v.Points[i + 1];
            v.Labels.Add(new VisualLabel((x1 + x2) / 2 + 0.22, (y1 + y2) / 2 - 0.12, $"{lengths[i]} cm"));
        }

        var (answers, index) = Choices.Numeric(_rng, total, new[] { total + 1, total - 1, total + 10, total - 10, total - lengths[0] }, 1, 200, Count, " cm");
        return new MathTask(TaskCategory.Geometry, "Aká dlhá je celá lomená čiara?", "Dĺžka = ?", answers, index, string.Join(" + ", lengths) + $" = {total} cm", v);
    }

    // ---- Tvary ------------------------------------------------------------

    public MathTask CountCorners()
    {
        int n = _rng.Next(3, 9);
        var v = Visual(VisualKind.Polygon);
        v.Points.AddRange(RegularPolygon(n));

        bool sides = _rng.Next(2) == 0;
        string prompt = sides ? "Koľko strán má tento útvar?" : "Koľko vrcholov (rohov) má tento útvar?";
        var (answers, index) = Choices.Numeric(_rng, n, new[] { n + 1, n - 1, n + 2 }, 3, 10, Count);
        return new MathTask(TaskCategory.Geometry, prompt, "Spočítaj!", answers, index, $"Je to {PolygonNames[n]}, má {n} {(sides ? "strán" : "vrcholov")}.", v);
    }

    public MathTask ShapeName()
    {
        var names = new[] { "trojuholník", "štvorec", "obdĺžnik", "kruh", "päťuholník", "šesťuholník" };
        int pick = _rng.Next(names.Length);
        string correct = names[pick];

        ShapeVisual v;
        switch (pick)
        {
            case 0:
                v = Visual(VisualKind.Polygon);
                v.Points.AddRange(new[] { (0.0, 1.0), (1.2, 1.0), (0.4, 0.0) });
                break;
            case 1:
                v = Visual(VisualKind.Polygon);
                v.Points.AddRange(new[] { (0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0) });
                break;
            case 2:
                v = Visual(VisualKind.Polygon);
                v.Points.AddRange(new[] { (0.0, 0.0), (1.8, 0.0), (1.8, 1.0), (0.0, 1.0) });
                break;
            case 3:
                v = Visual(VisualKind.Circle);
                v.Points.Add((0.0, 0.0));
                v.Radius = 1.0;
                break;
            default:
                v = Visual(VisualKind.Polygon);
                v.Points.AddRange(RegularPolygon(pick == 4 ? 5 : 6));
                break;
        }

        var (answers, index) = Choices.FromOptions(_rng, correct, names, Count);
        return new MathTask(TaskCategory.Geometry, "Ako sa volá tento útvar?", "Čo je to?", answers, index, $"Je to {correct}.", v);
    }

    // ---- Uhly -------------------------------------------------------------

    public MathTask AngleType()
    {
        var angles = new[] { 30, 45, 60, 90, 90, 120, 135, 150, 180 };
        int angle = angles[_rng.Next(angles.Length)];
        string correct = angle switch
        {
            < 90 => "ostrý",
            90 => "pravý",
            < 180 => "tupý",
            _ => "priamy",
        };

        var v = Visual(VisualKind.Angle);
        double rad = angle * Math.PI / 180.0;
        v.Points.Add((1.0, 0.0));
        v.Points.Add((0.0, 0.0));
        v.Points.Add((Math.Cos(rad), -Math.Sin(rad)));
        v.AngleDegrees = angle;

        var options = new[] { "ostrý", "pravý", "tupý", "priamy" };
        var (answers, index) = Choices.FromOptions(_rng, correct, options, Count);
        string explanation = correct switch
        {
            "ostrý" => "Ostrý uhol je menší ako pravý.",
            "pravý" => "Pravý uhol má 90° (ako roh zošita).",
            "tupý" => "Tupý uhol je väčší ako pravý, ale menší ako priamy.",
            _ => "Priamy uhol má 180°, ramená tvoria priamku.",
        };
        return new MathTask(TaskCategory.Geometry, "Aký je to uhol?", "Pozri sa na uhol", answers, index, explanation, v);
    }

    public MathTask TriangleMissingAngle()
    {
        int a, b, c;
        do
        {
            // Uhly 30° až 90°, aby bol trojuholník pekný a popisy sa neprekrývali.
            a = _rng.Next(3, 10) * 10;
            b = _rng.Next(3, 10) * 10;
            c = 180 - a - b;
        }
        while (c < 30 || c > 90);

        // Skutočný trojuholník s danými uhlami: A=(0,0), B=(1,0), C nad AB.
        double ra = a * Math.PI / 180, rb = b * Math.PI / 180, rc = c * Math.PI / 180;
        double ac = Math.Sin(rb) / Math.Sin(rc);
        var pa = (0.0, 0.0);
        var pb = (1.0, 0.0);
        var pc = (ac * Math.Cos(ra), -ac * Math.Sin(ra));

        var v = Visual(VisualKind.Polygon);
        v.Points.AddRange(new[] { pa, pb, pc });
        var centroid = ((pa.Item1 + pb.Item1 + pc.Item1) / 3, (pa.Item2 + pb.Item2 + pc.Item2) / 3);
        void Inside((double X, double Y) p, string text) =>
            v.Labels.Add(new VisualLabel(p.X + (centroid.Item1 - p.X) * 0.45, p.Y + (centroid.Item2 - p.Y) * 0.45, text));
        Inside(pa, $"{a}°");
        Inside(pb, $"{b}°");
        Inside(pc, "?");

        var (answers, index) = Choices.Numeric(_rng, c, new[] { c + 10, c - 10, c + 20, 180 - a, 90 }, 10, 170, Count, "°");
        return new MathTask(TaskCategory.Geometry, "Súčet uhlov v trojuholníku je 180°. Koľko stupňov má uhol s otáznikom?", "Chýbajúci uhol", answers, index, $"180° {"−"} {a}° {"−"} {b}° = {c}°", v);
    }

    // ---- Skladanie zo štvorčekov -------------------------------------------

    public MathTask CountSquares()
    {
        int w = 5, h = 4;
        int target = _rng.Next(3, 11);
        var cells = Polyomino(w, h, target);

        var v = Visual(VisualKind.Grid);
        v.GridWidth = w;
        v.GridHeight = h;
        v.Cells.AddRange(cells);

        var (answers, index) = Choices.Numeric(_rng, cells.Count, new[] { cells.Count + 1, cells.Count - 1, cells.Count + 2 }, 1, w * h, Count);
        return new MathTask(TaskCategory.Geometry, "Z koľkých štvorčekov je poskladaný tento obrazec?", "Spočítaj štvorčeky", answers, index, $"Obrazec má {cells.Count} {(cells.Count is >= 2 and <= 4 ? "štvorčeky" : "štvorčekov")}.", v);
    }

    public MathTask MissingSquares()
    {
        int w = _rng.Next(3, 6), h = _rng.Next(2, 5);
        int total = w * h;
        int missing = _rng.Next(1, Math.Min(7, total - 1) + 1);
        var all = new List<(int, int)>();
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                all.Add((x, y));
            }
        }

        Choices.Shuffle(_rng, all);
        var v = Visual(VisualKind.Grid);
        v.GridWidth = w;
        v.GridHeight = h;
        v.ShowEmptyCells = true;
        v.Cells.AddRange(all.Skip(missing));

        var (answers, index) = Choices.Numeric(_rng, missing, new[] { missing + 1, missing - 1, total - missing }, 1, total, Count);
        return new MathTask(TaskCategory.Geometry, "Koľko štvorčekov chýba, aby bol obdĺžnik celý?", "Doplň obdĺžnik", answers, index, $"Celý obdĺžnik má {w} {"×"} {h} = {total} štvorčekov, {total - missing} už je, chýba {missing}.", v);
    }

    // ---- Obsah a zložené útvary ------------------------------------------

    public MathTask RectangleArea()
    {
        int w = _rng.Next(3, 9), h = _rng.Next(2, 7);
        int area = w * h;

        var v = Visual(VisualKind.Grid);
        v.GridWidth = w;
        v.GridHeight = h;
        v.ShowEmptyCells = true;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                v.Cells.Add((x, y));
            }
        }

        var preferred = new[] { 2 * (w + h), area + 1, area - 1, area + w, area - h, w + h };
        var (answers, index) = Choices.Numeric(_rng, area, preferred, 1, 200, Count, " cm²");
        return new MathTask(TaskCategory.Geometry, "Aký obsah má obdĺžnik? Jeden štvorček má 1 cm².", "Obsah = ?", answers, index, $"Vynásob strany: {w} {"×"} {h} = {area} cm²", v);
    }

    public MathTask SquareSideFromPerimeter()
    {
        int side = _rng.Next(2, 26);
        int perimeter = 4 * side;

        var v = Visual(VisualKind.Polygon);
        v.Points.AddRange(new[] { (0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0) });
        v.Labels.Add(new VisualLabel(0.5, 1.18, "? cm"));

        var preferred = new[] { perimeter / 2, side + 1, side - 1, side + 2, perimeter - 4, side * 2 };
        var (answers, index) = Choices.Numeric(_rng, side, preferred, 1, 200, Count, " cm");
        return new MathTask(TaskCategory.Geometry, $"Obvod štvorca je {perimeter} cm. Aká dlhá je jedna strana?", "Strana = ?", answers, index, $"Štvorec má 4 rovnaké strany: {perimeter} : 4 = {side} cm", v);
    }

    public MathTask CompositePerimeter()
    {
        var (v, sides) = LShape();
        int perimeter = sides.Sum();
        int width = sides[4], height = sides[5];

        var preferred = new[] { perimeter - sides[2], perimeter - sides[1], perimeter + 2, perimeter - 2, width * height, perimeter + 10 };
        var (answers, index) = Choices.Numeric(_rng, perimeter, preferred, 1, 300, Count, " cm");
        string explanation = string.Join(" + ", sides) + $" = {perimeter} cm (rovnako ako obvod obdĺžnika {width} {"×"} {height})";
        return new MathTask(TaskCategory.Geometry, "Aký je obvod tohto útvaru? Sčítaj všetky strany.", "Obvod = ?", answers, index, explanation, v);
    }

    public MathTask CompositeArea()
    {
        var (v, sides) = LShape();
        int width = sides[4], height = sides[5], cutW = sides[2], cutH = sides[1];
        int whole = width * height, cut = cutW * cutH, area = whole - cut;

        var preferred = new[] { whole, sides.Sum(), area + cutW, area - cutH, area + 1, area + 10 };
        var (answers, index) = Choices.Numeric(_rng, area, preferred, 1, 300, Count, " cm²");
        string explanation = $"Celý obdĺžnik {width} {"×"} {height} = {whole} cm², chýbajúci roh {cutW} {"×"} {cutH} = {cut} cm², {whole} {"−"} {cut} = {area} cm²";
        return new MathTask(TaskCategory.Geometry, "Aký obsah má tento útvar? Je to obdĺžnik bez rohu.", "Obsah = ?", answers, index, explanation, v);
    }

    /// <summary>Útvar v tvare L: obdĺžnik W x H bez pravého horného rohu cutW x cutH.
    /// Vráti dĺžky strán v poradí: hore, zárez dole, zárez doprava, vpravo, dole, vľavo.</summary>
    private (ShapeVisual Visual, int[] Sides) LShape()
    {
        // Útvar je naležato, aby sa popisy strán zmestili vedľa seba.
        int width = _rng.Next(10, 16), height = _rng.Next(5, 8);
        int cutW = _rng.Next(4, width - 3), cutH = _rng.Next(2, height - 2);
        var sides = new[] { width - cutW, cutH, cutW, height - cutH, width, height };

        double W = width, H = height, cw = cutW, ch = cutH;
        var pts = new[] { (0.0, 0.0), (W - cw, 0.0), (W - cw, ch), (W, ch), (W, H), (0.0, H) };

        var v = Visual(VisualKind.Polygon);
        v.Points.AddRange(pts);

        // Popisy: vonkajšie strany zvonku, spodok zárezu dovnútra útvaru, aby sa neprekrývali.
        const double dx = 2.3, dy = 1.1;
        v.Labels.Add(new VisualLabel((W - cw) / 2, -dy, $"{sides[0]} cm"));
        v.Labels.Add(new VisualLabel(W - cw + dx, ch / 2, $"{sides[1]} cm"));
        v.Labels.Add(new VisualLabel(W - cw / 2, ch + dy, $"{sides[2]} cm"));
        v.Labels.Add(new VisualLabel(W + dx, (ch + H) / 2, $"{sides[3]} cm"));
        v.Labels.Add(new VisualLabel(W / 2, H + dy, $"{sides[4]} cm"));
        v.Labels.Add(new VisualLabel(-dx, H / 2, $"{sides[5]} cm"));
        return (v, sides);
    }

    // ---- Hodiny -----------------------------------------------------------

    /// <summary>Koľko je hodín na ciferníku: Ľahké celé hodiny, Stredné aj štvrťhodiny, vyššie po 5 minútach.</summary>
    public MathTask ClockReading()
    {
        var level = _settings.Profile.Level;
        int hour = _rng.Next(1, 13);
        int minute = level switch
        {
            Difficulty.Easy => 0,
            Difficulty.Medium => _rng.Next(4) * 15,
            _ => _rng.Next(12) * 5,
        };

        var v = Visual(VisualKind.Clock);
        v.Points.Add((0.0, 0.0));
        v.Radius = 1.0;
        v.ClockHour = hour;
        v.ClockMinute = minute;

        static string Time(int h, int m) => $"{(h + 11) % 12 + 1}:{m:00}";

        // Typické chyby: zamenené ručičky, o hodinu vedľa, zlé minúty.
        int swappedHour = minute == 0 ? 12 : minute / 5;
        var wrong = new[]
        {
            Time(swappedHour, hour % 12 * 5),
            Time(hour + 1, minute),
            Time(hour - 1, minute),
            Time(hour, (minute + 30) % 60),
            Time(hour, (minute + 15) % 60),
            Time(hour + 2, minute),
            Time(hour, (minute + 45) % 60),
        };
        string correct = Time(hour, minute);
        var (answers, index) = Choices.FromOptions(_rng, correct, wrong, Count);

        string explanation = minute == 0
            ? $"Malá ručička ukazuje na {hour}, veľká na 12: je presne {correct}"
            : $"Malá ručička je pri {hour}, veľká ukazuje {minute} minút: je {correct}";
        return new MathTask(TaskCategory.Geometry, "Koľko je hodín?", "Pozri sa na hodiny", answers, index, explanation, v);
    }

    // ---- Pomocné ----------------------------------------------------------

    private ShapeVisual Visual(VisualKind kind) => new(kind) { ColorIndex = _rng.Next(8) };

    private IEnumerable<(double, double)> RegularPolygon(int n)
    {
        for (int i = 0; i < n; i++)
        {
            double angle = -Math.PI / 2 + i * 2 * Math.PI / n;
            yield return (Math.Cos(angle), Math.Sin(angle));
        }
    }

    private static void AddSideLabels(ShapeVisual v, IReadOnlyList<(double X, double Y)> pts, IReadOnlyList<string> texts)
    {
        double cx = pts.Average(p => p.X), cy = pts.Average(p => p.Y);
        for (int i = 0; i < pts.Count; i++)
        {
            var p1 = pts[i];
            var p2 = pts[(i + 1) % pts.Count];
            double mx = (p1.X + p2.X) / 2, my = (p1.Y + p2.Y) / 2;
            double dx = mx - cx, dy = my - cy;
            double len = Math.Sqrt(dx * dx + dy * dy);
            v.Labels.Add(new VisualLabel(mx + dx / len * 0.25, my + dy / len * 0.2, texts[i]));
        }
    }

    /// <summary>Náhodný súvislý obrazec z <paramref name="target"/> štvorčekov v sieti w x h.</summary>
    private List<(int X, int Y)> Polyomino(int w, int h, int target)
    {
        var cells = new List<(int X, int Y)> { (_rng.Next(w), _rng.Next(h)) };
        int guard = 0;
        while (cells.Count < target && guard++ < 500)
        {
            var (x, y) = cells[_rng.Next(cells.Count)];
            var dir = _rng.Next(4) switch
            {
                0 => (1, 0),
                1 => (-1, 0),
                2 => (0, 1),
                _ => (0, -1),
            };
            var n = (X: x + dir.Item1, Y: y + dir.Item2);
            if (n.X >= 0 && n.X < w && n.Y >= 0 && n.Y < h && !cells.Contains(n))
            {
                cells.Add(n);
            }
        }

        return cells;
    }
}
