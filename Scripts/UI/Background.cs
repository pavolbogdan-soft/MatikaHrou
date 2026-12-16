using System.Collections.Generic;
using Godot;

namespace MatikaHrou.UI;

/// <summary>Farebné pozadie s pomaly stúpajúcimi bublinami.</summary>
public partial class Background : Control
{
    private static readonly Color Top = new("#A5D8FF");
    private static readonly Color Bottom = new("#FFF3BF");

    private readonly List<Bubble> _bubbles = new();
    private readonly RandomNumberGenerator _rng = new();

    private struct Bubble
    {
        public Vector2 Position;
        public float Radius;
        public float Speed;
        public float Phase;
        public Color Color;
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _rng.Randomize();
        for (int i = 0; i < 18; i++)
        {
            _bubbles.Add(NewBubble(randomY: true));
        }
    }

    private Bubble NewBubble(bool randomY)
    {
        var size = Size == Vector2.Zero ? new Vector2(1280, 800) : Size;
        var color = UiStyle.Palette[_rng.RandiRange(0, UiStyle.Palette.Length - 1)];
        color.A = 0.22f;
        return new Bubble
        {
            Position = new Vector2(_rng.RandfRange(0, size.X), randomY ? _rng.RandfRange(0, size.Y) : size.Y + 80),
            Radius = _rng.RandfRange(18, 70),
            Speed = _rng.RandfRange(12, 40),
            Phase = _rng.RandfRange(0, Mathf.Tau),
            Color = color,
        };
    }

    public override void _Process(double delta)
    {
        for (int i = 0; i < _bubbles.Count; i++)
        {
            var b = _bubbles[i];
            b.Position.Y -= b.Speed * (float)delta;
            b.Phase += (float)delta;
            _bubbles[i] = b.Position.Y < -b.Radius - 10 ? NewBubble(randomY: false) : b;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        var s = Size;
        DrawPolygon(
            new[] { Vector2.Zero, new Vector2(s.X, 0), s, new Vector2(0, s.Y) },
            new[] { Top, Top, Bottom, Bottom });

        foreach (var b in _bubbles)
        {
            var pos = b.Position + new Vector2(Mathf.Sin(b.Phase * 0.8f) * 14, 0);
            DrawCircle(pos, b.Radius, b.Color);
        }
    }
}
