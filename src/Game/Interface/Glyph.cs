using Godot;

namespace Terra.Game.Interface;

/// <summary>A small drawing for a button. It is made of lines, so it is sharp at each size.</summary>
internal sealed partial class Glyph : Control
{
    private Sign _sign;
    private Color _color = Style.Ink;

    public Glyph()
        : this(Sign.None)
    {
    }

    public Glyph(Sign sign, float size = 22, Color? color = null)
    {
        (_sign, _color) = (sign, color ?? Style.Ink);
        CustomMinimumSize = new(size, size);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public Sign Sign
    {
        get => _sign;
        set
        {
            _sign = value;
            QueueRedraw();
        }
    }

    public Color Color
    {
        get => _color;
        set
        {
            _color = value;
            QueueRedraw();
        }
    }

    // All drawings use a square from 0 to 24.
    public override void _Draw()
    {
        var unit = Mathf.Min(Size.X, Size.Y) / 24;
        DrawSetTransform((Size - (Vector2.One * 24 * unit)) / 2, 0, Vector2.One * unit);
        switch (_sign)
        {
            case Sign.Pause:
                Fill(new(6, 5), new(10, 5), new(10, 19), new(6, 19));
                Fill(new(14, 5), new(18, 5), new(18, 19), new(14, 19));
                break;
            case Sign.Slow:
                Arrow(8);
                break;
            case Sign.Middle:
                Arrow(4);
                Arrow(11);
                break;
            case Sign.Fast:
                Arrow(1);
                Arrow(8);
                Arrow(15);
                break;
            case Sign.Person:
                Head(12, 7.2f);
                Body(12);
                break;
            case Sign.Free:
                Head(9, 7.2f);
                Body(9);
                Line(2, new(18, 9), new(18, 17));
                Line(2, new(14.5f, 13), new(21.5f, 13));
                break;
            case Sign.Idle:
                Head(9.5f, 9);
                Body(9.5f, 2);
                Line(1.8f, new(15, 4), new(20, 4), new(15, 10), new(20, 10));
                break;
            case Sign.Build:
                Hammer();
                break;
            case Sign.Close or Sign.CancelSite:
                Line(2.8f, new(6, 6), new(18, 18));
                Line(2.8f, new(18, 6), new(6, 18));
                break;
            case Sign.Coin:
                DrawArc(new(12, 12), 8.6f, 0, Mathf.Tau, 32, _color, 2.4f, true);
                Fill(new(12, 6.6f), new(15.6f, 12), new(12, 17.4f), new(8.4f, 12));
                break;
            case Sign.First:
                // An arrow that passes over a line.
                Line(2.8f, new(5, 4), new(19, 4));
                Fill(new(12, 7.5f), new(20, 15), new(4, 15));
                Fill(new(9.5f, 14), new(14.5f, 14), new(14.5f, 21), new(9.5f, 21));
                break;
            case Sign.Replace:
                DrawArc(new(12, 12), 7.5f, Mathf.Pi * 1.1f, Mathf.Pi * 1.85f, 20, _color, 2.4f, true);
                DrawArc(new(12, 12), 7.5f, Mathf.Pi * 0.1f, Mathf.Pi * 0.85f, 20, _color, 2.4f, true);
                Fill(new(16.5f, 10.5f), new(22, 10.5f), new(20, 5));
                Fill(new(7.5f, 13.5f), new(2, 13.5f), new(4, 19));
                break;
            case Sign.Demolish:
                // A broken house.
                Fill(new(3, 21), new(3, 11), new(8, 6), new(10.5f, 10), new(8.5f, 13), new(11, 16), new(9, 21));
                Fill(new(14, 21), new(15.5f, 17), new(13.5f, 14), new(16, 10.5f), new(20, 12.5f), new(20, 21));
                break;
            case Sign.KeepBuilding:
                House(12, 11);
                break;
            case Sign.GiveWork:
                Hammer();
                Line(2, new(17, 14), new(17, 21));
                Line(2, new(13.5f, 17.5f), new(20.5f, 17.5f));
                break;
            case Sign.LeaveJob:
                Line(2, new(12, 4), new(5, 4), new(5, 20), new(12, 20));
                Line(2.4f, new(10, 12), new(20, 12));
                Line(2.4f, new(16, 7.5f), new(20.5f, 12), new(16, 16.5f));
                break;
            case Sign.Lock:
                Padlock(7);
                break;
            case Sign.Unlock:
                Padlock(3.5f);
                break;
            case Sign.PutDown:
                Line(2.4f, new(12, 3), new(12, 13));
                Line(2.4f, new(7.5f, 9), new(12, 13.5f), new(16.5f, 9));
                Line(2.4f, new(4, 19), new(20, 19));
                break;
            case Sign.ShowWorkers:
                Head(8, 8);
                Body(8, 1);
                Head(16.5f, 8);
                Body(16.5f, 1);
                break;
            case Sign.BuildAnother:
                House(9, 11);
                Line(2.2f, new(19, 4), new(19, 11));
                Line(2.2f, new(15.5f, 7.5f), new(22.5f, 7.5f));
                break;
            case Sign.Center:
                DrawArc(new(12, 12), 6, 0, Mathf.Tau, 32, _color, 2, true);
                DrawCircle(new(12, 12), 2.1f, _color, true, -1, true);
                foreach (var way in (Vector2[])[Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right])
                {
                    Line(2, new Vector2(12, 12) + (way * 6), new Vector2(12, 12) + (way * 10));
                }
                break;
            case Sign.TakeControl:
                // An eye.
                Line(2, new(2, 12), new(6, 7.6f), new(12, 5.8f), new(18, 7.6f), new(22, 12), new(18, 16.4f), new(12, 18.2f), new(6, 16.4f), new(2, 12));
                DrawCircle(new(12, 12), 3.6f, _color, true, -1, true);
                break;
            case Sign.Warning:
                DrawCircle(new(12, 12), 9, _color, true, -1, true);
                DrawLine(new(12, 6.5f), new(12, 13.5f), Style.Marble, 2.6f, true);
                DrawCircle(new(12, 17), 1.6f, Style.Marble, true, -1, true);
                break;
            case Sign.Danger:
                Fill(new(12, 2), new(23, 21.5f), new(1, 21.5f));
                DrawLine(new(12, 8.5f), new(12, 14.5f), new Color("5f1a0f"), 2.6f, true);
                DrawCircle(new(12, 18), 1.6f, new Color("5f1a0f"), true, -1, true);
                break;
            case Sign.News:
                DrawArc(new(12, 12), 8.5f, 0, Mathf.Tau, 32, _color, 2, true);
                DrawCircle(new(12, 7.5f), 1.5f, _color, true, -1, true);
                DrawLine(new(12, 11), new(12, 17), _color, 2.4f, true);
                break;
            case Sign.Food:
                // A bowl with steam.
                Fill(new(2.5f, 12), new(21.5f, 12), new(19.5f, 17), new(15.5f, 20.5f), new(8.5f, 20.5f), new(4.5f, 17));
                Line(1.8f, new(8.5f, 9), new(7.5f, 6.5f), new(9, 4));
                Line(1.8f, new(14, 9), new(13, 6.5f), new(14.5f, 4));
                break;
            case Sign.Water:
                Drop(12, 2, 13.8f, 6.6f);
                break;
            case Sign.Sleep:
                Moon();
                break;
            case Sign.Warmth:
                Fill(new(12.5f, 1.5f), new(16, 7), new(17.5f, 6), new(20, 12.5f), new(18.5f, 18.5f), new(14, 22), new(10, 22), new(5.5f, 18.5f), new(4, 13), new(6.5f, 8), new(8.5f, 10.5f));
                DrawCircle(new(12, 17), 3.1f, Style.Marble, true, -1, true);
                break;
            case Sign.Bed:
                Line(2.4f, new(2.5f, 5), new(2.5f, 20));
                Line(2.4f, new(21.5f, 13), new(21.5f, 20));
                Fill(new(2.5f, 12.5f), new(21.5f, 12.5f), new(21.5f, 17), new(2.5f, 17));
                DrawCircle(new(6.8f, 9.2f), 2.4f, _color, true, -1, true);
                break;
            case Sign.Happy or Sign.Calm or Sign.Sad:
                Face();
                break;
            case Sign.Pennant:
                Line(2.2f, new(5, 2), new(5, 22));
                DrawColoredPolygon([new(6, 3), new(21, 4), new(16.5f, 8.5f), new(21, 13), new(6, 14)], _color);
                DrawColoredPolygon([new(6, 7), new(18, 7.2f), new(16.5f, 8.5f), new(17.8f, 9.8f), new(6, 10)], Style.Marble);
                break;
            case Sign.Remember:
                // A heart.
                DrawCircle(new(7.6f, 8.8f), 4.9f, _color, true, -1, true);
                DrawCircle(new(16.4f, 8.8f), 4.9f, _color, true, -1, true);
                Fill(new(3.6f, 11.6f), new(7.6f, 8.8f), new(12, 7), new(16.4f, 8.8f), new(20.4f, 11.6f), new(12, 21));
                break;
            case Sign.Trust:
                DrawCircle(new(8, 8.5f), 5, _color, true, -1, true);
                DrawCircle(new(16, 8.5f), 5, _color, true, -1, true);
                Fill(new(3.7f, 11), new(12, 8), new(20.3f, 11), new(12, 21));
                break;
            case Sign.Fear or Sign.Hold:
                Fill(new(4, 4), new(12, 2), new(20, 4), new(19.5f, 13), new(12, 22), new(4.5f, 13));
                break;
            case Sign.Trade:
                Line(2.4f, new(3, 8), new(15, 8));
                Fill(new(14, 3), new(21, 8), new(14, 13));
                Line(2.4f, new(21, 17), new(9, 17));
                Fill(new(10, 12), new(3, 17), new(10, 22));
                break;
            case Sign.Grievances:
                Fill(new(2, 3), new(22, 3), new(22, 16), new(12, 16), new(7, 21.5f), new(7, 16), new(2, 16));
                DrawLine(new(12, 5.5f), new(12, 10.5f), Style.Marble, 2.4f, true);
                DrawCircle(new(12, 13.3f), 1.4f, Style.Marble, true, -1, true);
                break;
            case Sign.Attack:
                // Two crossed swords.
                Line(2.4f, new(4, 3), new(17, 16));
                Line(2.4f, new(20, 3), new(7, 16));
                Line(2, new(13.5f, 18.5f), new(19.5f, 12.5f));
                Line(2, new(10.5f, 18.5f), new(4.5f, 12.5f));
                Line(2.8f, new(17, 16), new(20.5f, 19.5f));
                Line(2.8f, new(7, 16), new(3.5f, 19.5f));
                break;
            case Sign.Feet:
                Foot(7, 13);
                Foot(16.5f, 7);
                break;
            case Sign.Breath:
                Line(2.2f, new(2, 8), new(15, 8), new(18.5f, 6.5f), new(18.5f, 3.5f), new(15.5f, 3));
                Line(2.2f, new(4, 13), new(22, 13));
                Line(2.2f, new(2, 18), new(13, 18), new(16.5f, 19.5f), new(16, 22));
                break;
            case Sign.Chart:
                Line(2, new(3, 3), new(3, 21), new(22, 21));
                Line(2.4f, new(6, 16), new(10.5f, 10), new(15, 13.5f), new(21, 5));
                break;
            case Sign.Knowledge:
                Fill(new(5, 5), new(19, 5), new(19, 19), new(5, 19));
                Line(4.2f, new(2.5f, 4.5f), new(21.5f, 4.5f));
                Line(4.2f, new(2.5f, 19.5f), new(21.5f, 19.5f));
                DrawMultiline([new(8, 9.5f), new(16, 9.5f), new(8, 12.5f), new(16, 12.5f), new(8, 15.5f), new(13, 15.5f)], Style.Marble, 1.7f, true);
                break;
            case Sign.Left:
                Line(2.4f, new(15, 5), new(8, 12), new(15, 19));
                break;
            case Sign.Right:
                Line(2.4f, new(9, 5), new(16, 12), new(9, 19));
                break;
            case Sign.Into:
                Line(2.2f, new(2, 12), new(19, 12));
                Line(2.2f, new(14, 7), new(19.5f, 12), new(14, 17));
                break;
            case Sign.More:
                Line(2.4f, new(5, 9), new(12, 16), new(19, 9));
                break;
            case Sign.Less:
                Line(2.4f, new(5, 15), new(12, 8), new(19, 15));
                break;
            case Sign.Fields:
                Line(1.8f, new(12, 22), new(12, 7));
                Fill(new(12, 1.5f), new(14.2f, 5), new(12, 8.5f), new(9.8f, 5));
                foreach (var y in (float[])[7.5f, 12, 16.5f])
                {
                    Fill(new(12.6f, y + 4.5f), new(13.4f, y + 1), new(18, y - 0.5f), new(16.6f, y + 3.3f));
                    Fill(new(11.4f, y + 4.5f), new(10.6f, y + 1), new(6, y - 0.5f), new(7.4f, y + 3.3f));
                }
                break;
            case Sign.Woods:
                Line(2.2f, new(12, 22), new(12, 13));
                DrawCircle(new(12, 7.2f), 5.4f, _color, true, -1, true);
                DrawCircle(new(7.6f, 10.8f), 4.2f, _color, true, -1, true);
                DrawCircle(new(16.4f, 10.8f), 4.2f, _color, true, -1, true);
                break;
            case Sign.Rock:
                Fill(new(2, 20), new(4, 12), new(9, 6), new(13, 9), new(12, 20));
                Fill(new(13.8f, 20), new(14.6f, 13), new(18, 11), new(21, 14), new(22, 20));
                break;
            case Sign.Wish:
                Fill([.. Enumerable.Range(0, 10).Select(i => new Vector2(12, 12.6f) + (Vector2.FromAngle((i * Mathf.Pi / 5) - (Mathf.Pi / 2)) * (i % 2 == 0 ? 10 : 4.4f)))]);
                break;
            case Sign.Pin:
                Fill(new(8, 2.5f), new(16, 2.5f), new(16, 5), new(14.6f, 5), new(15, 10.5f), new(18.5f, 14.5f), new(5.5f, 14.5f), new(9, 10.5f), new(9.4f, 5), new(8, 5));
                Line(1.8f, new(12, 14), new(12, 22));
                break;
            case Sign.ChangeEffort:
                Fill(new(7, 3), new(12.5f, 11), new(1.5f, 11));
                Fill(new(17, 21), new(11.5f, 13), new(22.5f, 13));
                break;
            case Sign.Up:
                Fill(new(12, 5), new(19, 17), new(5, 17));
                break;
            case Sign.Down:
                Fill(new(12, 19), new(5, 7), new(19, 7));
                break;
            case Sign.Done:
                Line(3, new(5, 12.5f), new(10, 17.5f), new(19.5f, 6.5f));
                break;
        }
    }
}
