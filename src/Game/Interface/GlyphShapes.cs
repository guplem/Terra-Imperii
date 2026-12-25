using Godot;

namespace Terra.Game.Interface;

/// <summary>The shapes that several signs share.</summary>
internal sealed partial class Glyph
{
    private void Fill(params Vector2[] points)
    {
        DrawColoredPolygon(points, _color);
        DrawPolyline([.. points, points[0]], _color, 0.8f, true);
    }

    private void Line(float width, params Vector2[] points) => DrawPolyline(points, _color, width, true);

    private void Arrow(float x) => Fill(new(x, 6), new(x + 8, 12), new(x, 18));

    private void Head(float x, float y) => DrawCircle(new(x, y), 3.7f, _color, true, -1, true);

    private void Body(float x, float down = 0) =>
        Fill(new(x - 5.6f, 20.5f), new(x - 4.8f, 14 + down), new(x - 2.2f, 12 + down), new(x + 2.2f, 12 + down), new(x + 4.8f, 14 + down), new(x + 5.6f, 20.5f));

    private void Drop(float x, float top, float middle, float half)
    {
        DrawCircle(new(x, middle), half, _color, true, -1, true);
        Fill(new(x, top), new(x + (half * 0.92f), middle - (half * 0.4f)), new(x - (half * 0.92f), middle - (half * 0.4f)));
    }

    // The print of a shoe: the front, and the heel below it.
    private void Foot(float x, float y)
    {
        Fill([.. Enumerable.Range(0, 14).Select(i => new Vector2(x, y) + (Vector2.FromAngle(Mathf.Tau * i / 14) * new Vector2(3.3f, 5.2f)))]);
        DrawCircle(new(x, y + 8), 2.6f, _color, true, -1, true);
    }

    private void Moon()
    {
        List<Vector2> edge = [];
        for (var i = 0; i <= 14; i++)
        {
            edge.Add(new Vector2(11.5f, 12.5f) + (Vector2.FromAngle(Mathf.Lerp(-1.2f, 2.77f, i / 14f)) * 9));
        }
        for (var i = 14; i >= 0; i--)
        {
            edge.Add(new Vector2(8.2f, 8.8f) + (Vector2.FromAngle(Mathf.Lerp(-0.62f, 2.19f, i / 14f)) * 7.3f));
        }
        Fill([.. edge]);
    }

    private void Face()
    {
        DrawCircle(new(12, 12), 10, _color, true, -1, true);
        DrawCircle(new(8.4f, 9.6f), 1.5f, Style.Marble, true, -1, true);
        DrawCircle(new(15.6f, 9.6f), 1.5f, Style.Marble, true, -1, true);
        if (_sign == Sign.Calm)
        {
            DrawLine(new(8, 15.6f), new(16, 15.6f), Style.Marble, 2, true);
        }
        else if (_sign == Sign.Happy)
        {
            DrawArc(new(12, 12.4f), 5, 0.45f, Mathf.Pi - 0.45f, 16, Style.Marble, 2, true);
        }
        else
        {
            DrawArc(new(12, 19), 4.6f, Mathf.Pi + 0.5f, Mathf.Tau - 0.5f, 16, Style.Marble, 2, true);
        }
    }

    private void Hammer()
    {
        Line(2.6f, new(5, 20), new(13.5f, 9.5f));
        Fill(new(9, 6.4f), new(12.4f, 3), new(20.4f, 9.6f), new(17, 13.2f));
    }

    private void House(float x, float y)
    {
        Fill(new(x - 7, y), new(x, y - 6), new(x + 7, y));
        Fill(new(x - 5, y + 1.6f), new(x + 5, y + 1.6f), new(x + 5, y + 9), new(x - 5, y + 9));
    }
}
