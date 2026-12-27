using System.Numerics;

namespace Terra.Play.Pets;

/// <summary>A building from above: the height of the highest thing in each small square, or 0 on the ground.</summary>
public sealed class HeightMap
{
    private readonly float _cell;
    private readonly float[] _tops;

    /// <param name="corner">The corner with the smallest X and Z.</param>
    /// <param name="far">The other corner.</param>
    /// <param name="cell">The length of a square, in metres.</param>
    /// <param name="corners">The three corners of each triangle.</param>
    public HeightMap(Vector2 corner, Vector2 far, float cell, IReadOnlyList<Vector3> corners)
    {
        (Corner, _cell) = (corner, cell);
        (Wide, Deep) = ((int)((far.X - corner.X) / cell) + 1, (int)((far.Y - corner.Y) / cell) + 1);
        _tops = new float[Wide * Deep];
        for (var i = 0; i < corners.Count; i += 3)
        {
            Add(corners[i], corners[i + 1], corners[i + 2]);
        }
    }

    public Vector2 Corner { get; }

    public int Wide { get; }

    public int Deep { get; }

    public int Count => _tops.Length;

    public float this[int cell] => _tops[cell];

    public int CellAt(Vector2 at) =>
        (Math.Clamp((int)((at.X - Corner.X) / _cell), 0, Wide - 1) * Deep) + Math.Clamp((int)((at.Y - Corner.Y) / _cell), 0, Deep - 1);

    public float At(Vector2 at) => _tops[CellAt(at)];

    public Vector2 Middle(int cell) => Corner + (new Vector2((cell / Deep) + 0.5f, (cell % Deep) + 0.5f) * _cell);

    // Small pieces of the triangle, each one in the square below it.
    private void Add(Vector3 a, Vector3 b, Vector3 c)
    {
        static float Far(Vector3 p, Vector3 q) => new Vector2(p.X - q.X, p.Z - q.Z).Length();
        var longest = Math.Max(Far(a, b), Math.Max(Far(b, c), Far(c, a)));
        if (longest > _cell * 0.9f)
        {
            var (p, q, r) = longest == Far(a, b) ? (a, b, c) : longest == Far(b, c) ? (b, c, a) : (c, a, b);
            var middle = (p + q) / 2;
            Add(p, middle, r);
            Add(middle, q, r);
            return;
        }
        foreach (var point in (ReadOnlySpan<Vector3>)[a, b, c, (a + b + c) / 3])
        {
            var cell = CellAt(new(point.X, point.Z));
            _tops[cell] = Math.Max(_tops[cell], point.Y);
        }
    }
}
