using Godot;

namespace MatikaHrou.UI;

/// <summary>
/// Neviditeľné okraje okna bez systémového rámu: ťahaním za okraj alebo roh sa mení veľkosť okna.
/// Pri maximalizovanom okne sú vypnuté.
/// </summary>
public partial class WindowFrame : Control
{
    private const float Edge = 6;
    private const float Corner = 16;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;

        Add(DisplayServer.WindowResizeEdge.Top, CursorShape.Vsize, 0, 0, 1, 0, Corner, 0, -Corner, Edge);
        Add(DisplayServer.WindowResizeEdge.Bottom, CursorShape.Vsize, 0, 1, 1, 1, Corner, -Edge, -Corner, 0);
        Add(DisplayServer.WindowResizeEdge.Left, CursorShape.Hsize, 0, 0, 0, 1, 0, Corner, Edge, -Corner);
        Add(DisplayServer.WindowResizeEdge.Right, CursorShape.Hsize, 1, 0, 1, 1, -Edge, Corner, 0, -Corner);
        Add(DisplayServer.WindowResizeEdge.TopLeft, CursorShape.Fdiagsize, 0, 0, 0, 0, 0, 0, Corner, Edge);
        Add(DisplayServer.WindowResizeEdge.TopLeft, CursorShape.Fdiagsize, 0, 0, 0, 0, 0, 0, Edge, Corner);
        Add(DisplayServer.WindowResizeEdge.TopRight, CursorShape.Bdiagsize, 1, 0, 1, 0, -Corner, 0, 0, Edge);
        Add(DisplayServer.WindowResizeEdge.TopRight, CursorShape.Bdiagsize, 1, 0, 1, 0, -Edge, 0, 0, Corner);
        Add(DisplayServer.WindowResizeEdge.BottomLeft, CursorShape.Bdiagsize, 0, 1, 0, 1, 0, -Edge, Corner, 0);
        Add(DisplayServer.WindowResizeEdge.BottomLeft, CursorShape.Bdiagsize, 0, 1, 0, 1, 0, -Corner, Edge, 0);
        Add(DisplayServer.WindowResizeEdge.BottomRight, CursorShape.Fdiagsize, 1, 1, 1, 1, -Corner, -Edge, 0, 0);
        Add(DisplayServer.WindowResizeEdge.BottomRight, CursorShape.Fdiagsize, 1, 1, 1, 1, -Edge, -Corner, 0, 0);
    }

    public override void _Process(double delta)
    {
        Visible = !TitleBar.IsMaximized(DisplayServer.WindowGetMode());
    }

    private void Add(DisplayServer.WindowResizeEdge edge, CursorShape cursor,
        float left, float top, float right, float bottom,
        float offsetLeft, float offsetTop, float offsetRight, float offsetBottom)
    {
        var strip = new Control
        {
            MouseFilter = MouseFilterEnum.Stop,
            MouseDefaultCursorShape = cursor,
            AnchorLeft = left,
            AnchorTop = top,
            AnchorRight = right,
            AnchorBottom = bottom,
            OffsetLeft = offsetLeft,
            OffsetTop = offsetTop,
            OffsetRight = offsetRight,
            OffsetBottom = offsetBottom,
        };
        strip.GuiInput += @event =>
        {
            if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                DisplayServer.WindowStartResize(edge);
                strip.AcceptEvent();
            }
        };
        AddChild(strip);
    }
}
