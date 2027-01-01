using Godot;
using Terra.Game.Interface;
using Terra.Play.Opening;
using Flat = System.Numerics.Vector2;

namespace Terra.Game.Curtains;

/// <summary>Draws the logo of the studio at one moment of its opening.</summary>
internal sealed partial class StudioPicture(StudioLogo logo, StudioMotion motion) : Node2D
{
    // The letters of the name rise from behind this line, in the units of the logo.
    private const float Line = 92;

    private readonly Flat[][] _pieces = [.. StudioMotion.Pieces.Select(name => Triangles([logo.Symbol[name]]))];
    private readonly Flat[][] _name = [.. logo.Name.Select(Triangles)];
    private readonly Flat[][] _studios = [.. logo.Studios.Select(Triangles)];
    private readonly Vector2 _eye = MiddleOf(StudioLogo.Points(logo.Symbol["eye"]));
    private Vector2 _middle;
    private float _unit = 1;
    private double _time;

    public StudioPicture()
        : this(StudioLogo.Load(), new(StudioLogo.Load()))
    {
    }

    /// <param name="size">The pixels of the picture.</param>
    /// <param name="unit">The pixels of one unit of the logo.</param>
    public void Fit(Vector2 size, float unit)
    {
        (_middle, _unit) = (size / 2, unit);
        QueueRedraw();
    }

    public void Show(double time)
    {
        _time = time;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var (x, y, zoom) = motion.Camera(_time);
        var whole = new Vector2((float)(logo.Box[0] + logo.Box[2]) / 2, (float)(logo.Box[1] + logo.Box[3]) / 2);
        var all = Transform2D.Identity.Translated(new((float)-x, (float)-y)).Scaled(Vector2.One * (float)zoom * _unit).Translated(_middle) * Around(whole, motion.Beat(_time));
        for (var i = 0; i < _pieces.Length; i++)
        {
            var (scale, alpha) = motion.Piece(i, _time);
            Fill(all * Around(_eye, scale), _pieces[i], alpha);
        }
        Fill(all, Eye(), 1);
        for (var i = 0; i < _name.Length; i++)
        {
            var drop = (float)motion.Drop(i, _time);
            Fill(all.TranslatedLocal(new(0, drop)), StudioMotion.Above(_name[i], Line - drop), 1);
        }
        for (var i = 0; i < _studios.Length; i++)
        {
            var (scale, alpha) = motion.Small(i, _time);
            Fill(all * Around(MiddleOf(_studios[i]), scale), _studios[i], alpha);
        }
    }

    private void Fill(Transform2D place, Flat[] triangles, double alpha)
    {
        if (alpha <= 0 || triangles.Length == 0)
        {
            return;
        }
        Vector2[] points = [.. triangles.Select(point => place * new Vector2(point.X, point.Y))];
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), [.. Enumerable.Range(0, points.Length)], points, [new Color(Style.Marble, (float)alpha)]);
    }

    // The lids open across the long axis of the eye, so its shape is another one in each picture.
    private Flat[] Eye()
    {
        var (open, wide) = motion.Lid(_time);
        if (open <= 0)
        {
            return [];
        }
        var (rows, from, along) = (logo.Lid.Rows, new Flat(logo.Lid.From[0], logo.Lid.From[1]), new Flat(logo.Lid.Along[0], logo.Lid.Along[1]));
        var (across, middle) = (new Flat(-along.Y, along.X), (rows[0][0] + rows[^1][0]) / 2);
        (Flat Up, Flat Low) At(float[] row)
        {
            var place = from + (along * (middle + ((row[0] - middle) * (float)wide)));
            var (centre, half) = ((row[1] + row[2]) / 2, (row[2] - row[1]) / 2 * (float)open);
            return (place + (across * (centre - half)), place + (across * (centre + half)));
        }
        List<Flat> triangles = [];
        for (var i = 1; i < rows.Length; i++)
        {
            var ((a, b), (c, d)) = (At(rows[i - 1]), At(rows[i]));
            triangles.AddRange([a, b, c, c, b, d]);
        }
        return [.. triangles];
    }

    private static Transform2D Around(Vector2 middle, double scale) => Transform2D.Identity.Translated(-middle).Scaled(Vector2.One * (float)scale).Translated(middle);

    private static Flat[] Triangles(float[][][] lines) =>
        [.. lines.Select(StudioLogo.Points).SelectMany(line => Geometry2D.TriangulatePolygon([.. line.Select(point => new Vector2(point.X, point.Y))]).Select(i => line[i]))];

    private static Vector2 MiddleOf(Flat[] points) =>
        new((points.Min(point => point.X) + points.Max(point => point.X)) / 2, (points.Min(point => point.Y) + points.Max(point => point.Y)) / 2);
}
