using System.Collections.Generic;
using Godot;

namespace MatikaHrou.UI;

/// <summary>Farebné konfety pri správnej odpovedi.</summary>
public partial class Confetti : Control
{
    private readonly List<Piece> _pieces = new();
    private readonly RandomNumberGenerator _rng = new();

    private struct Piece
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Rotation;
        public float Spin;
        public float Life;
        public Vector2 Size;
        public Color Color;
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _rng.Randomize();
    }

    /// <summary>Vystrelí konfety z bodu v globálnych súradniciach.</summary>
    public void Burst(Vector2 globalPosition, int count = 40)
    {
        var origin = globalPosition - GlobalPosition;
        for (int i = 0; i < count; i++)
        {
            float angle = _rng.RandfRange(-Mathf.Pi * 0.95f, -Mathf.Pi * 0.05f);
            float speed = _rng.RandfRange(250, 650);
            _pieces.Add(new Piece
            {
                Position = origin,
                Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                Rotation = _rng.RandfRange(0, Mathf.Tau),
                Spin = _rng.RandfRange(-10, 10),
                Life = _rng.RandfRange(1.2f, 2.0f),
                Size = new Vector2(_rng.RandfRange(8, 16), _rng.RandfRange(5, 10)),
                Color = UiStyle.Palette[_rng.RandiRange(0, UiStyle.Palette.Length - 1)],
            });
        }
    }

    public override void _Process(double delta)
    {
        if (_pieces.Count == 0)
        {
            return;
        }

        float dt = (float)delta;
        for (int i = _pieces.Count - 1; i >= 0; i--)
        {
            var p = _pieces[i];
            p.Velocity += new Vector2(0, 900) * dt;
            p.Velocity *= 1 - 0.8f * dt;
            p.Position += p.Velocity * dt;
            p.Rotation += p.Spin * dt;
            p.Life -= dt;
            if (p.Life <= 0)
            {
                _pieces.RemoveAt(i);
            }
            else
            {
                _pieces[i] = p;
            }
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var p in _pieces)
        {
            var color = p.Color;
            color.A = Mathf.Clamp(p.Life * 2, 0, 1);
            DrawSetTransform(p.Position, p.Rotation, Vector2.One);
            DrawRect(new Rect2(-p.Size / 2, p.Size), color);
        }

        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
