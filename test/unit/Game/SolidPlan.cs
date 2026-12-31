using Godot;
using Terra.Game.Buildings;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Tests;

/// <summary>
/// The parts of a model that stop a body, on squares of 20 centimetres. A body walks in from the edge of the site, steps
/// up a stair and goes under a roof. Where it can not come, the model is solid.
/// </summary>
internal sealed class SolidPlan
{
    public const int Square = 200;

    // Metres. A bank or a stair that is lower stops nobody.
    private const float StepUp = 0.6f;
    private const float Height = 1.5f;
    private const float Piece = Square * 0.9f / 1000;

    private readonly List<(float Low, float High)>[] _columns;
    private readonly float[] _floors;
    private readonly bool[] _solid;

    public SolidPlan(BuildingType type, Civilization builders)
    {
        var kind = BuildingKinds.Of(type, builders);
        (Wide, Deep) = (kind.Width * SimLand.CellSize / Square, kind.Depth * SimLand.CellSize / Square);
        _columns = [.. Enumerable.Range(0, Wide * Deep).Select(_ => new List<(float, float)>())];
        _floors = [.. Enumerable.Repeat(float.NaN, Wide * Deep)];
        var model = new Glb(ModelNames.Of(type, builders));
        var fit = BuildingModel.Fitted(type, builders, model.Whole, model.Box("Roof"), model.Markers);
        foreach (var corners in model.Triangles("Body"))
        {
            Add(fit * corners[0], fit * corners[1], fit * corners[2]);
        }
        Flood();
        var isHigh = Enumerable.Range(0, Wide * Deep).Select(at => float.IsNaN(_floors[at]) || Beside(at).SelectMany(Beside).Any(near => _floors[at] - _floors[near] > StepUp)).ToArray();

        // Nobody comes over the edge of a dome or into a closed room, so all of it is solid.
        _solid = [.. Enumerable.Repeat(true, Wide * Deep)];
        var open = new Queue<int>(Rim().Where(at => !isHigh[at]));
        while (open.TryDequeue(out var at))
        {
            if (_solid[at])
            {
                _solid[at] = false;
                foreach (var next in Beside(at).Where(next => !isHigh[next]))
                {
                    open.Enqueue(next);
                }
            }
        }
        ClosePockets();
    }

    public int Wide { get; }

    public int Deep { get; }

    public bool IsSolid(int x, int z) => _solid[(z * Wide) + x];

    /// <summary>The solid squares as few large boxes: left, back, right and front, in squares from the back left corner.</summary>
    public IEnumerable<(int Left, int Back, int Right, int Front)> Boxes()
    {
        var rest = (bool[])_solid.Clone();
        bool IsFull(int left, int back, int right, int front) =>
            right <= Wide && front <= Deep && Enumerable.Range(back, front - back).All(z => Enumerable.Range(left, right - left).All(x => rest[(z * Wide) + x]));
        for (var at = 0; at < rest.Length; at++)
        {
            if (!rest[at])
            {
                continue;
            }
            var (left, back) = (at % Wide, at / Wide);
            var (right, front) = (left + 1, back + 1);
            while (IsFull(left, back, right + 1, front))
            {
                right++;
            }
            while (IsFull(left, back, right, front + 1))
            {
                front++;
            }
            for (var i = back * Wide; i < front * Wide; i++)
            {
                rest[i] &= i % Wide < left || i % Wide >= right;
            }
            yield return (left, back, right, front);
        }
    }

    public override string ToString() => string.Join('\n', Enumerable.Range(0, Deep).Select(z => string.Concat(Enumerable.Range(0, Wide).Select(x => IsSolid(x, z) ? '#' : '.'))));

    // A body is wider than a square, so it does not come through each gap. What is behind such a gap is solid too: else somebody
    // who works there could never come out. The middle of the body is on points with half of a square between them.
    private void ClosePockets()
    {
        const int half = Square / 2;
        const int air = 200;
        var (wide, deep) = (Wide * 2, Deep * 2);
        bool Touches(int point, int x, int z)
        {
            var (px, pz) = (((point % wide) * half) + (half / 2), ((point / wide) * half) + (half / 2));
            var (dx, dz) = (Math.Max(0, Math.Max((x * Square) - px, px - ((x + 1) * Square))), Math.Max(0, Math.Max((z * Square) - pz, pz - ((z + 1) * Square))));
            return (dx * dx) + (dz * dz) < air * air;
        }
        IEnumerable<int> Touched(int point) =>
            from z in Enumerable.Range((point / wide / 2) - 1, 3)
            from x in Enumerable.Range((point % wide / 2) - 1, 3)
            where x >= 0 && z >= 0 && x < Wide && z < Deep && Touches(point, x, z)
            select (z * Wide) + x;
        var isSeen = new bool[wide * deep];
        var isUsed = new bool[_solid.Length];
        var open = new Queue<int>(Enumerable.Range(0, isSeen.Length).Where(at => at % wide == 0 || at % wide == wide - 1 || at < wide || at >= isSeen.Length - wide));
        while (open.TryDequeue(out var at))
        {
            if (isSeen[at])
            {
                continue;
            }
            isSeen[at] = true;
            var touched = Touched(at).ToArray();
            if (touched.Any(square => _solid[square]))
            {
                continue;
            }
            foreach (var square in touched)
            {
                isUsed[square] = true;
            }
            foreach (var next in (int[])[at % wide > 0 ? at - 1 : at, at % wide < wide - 1 ? at + 1 : at, at - wide, at + wide])
            {
                if (next >= 0 && next < isSeen.Length)
                {
                    open.Enqueue(next);
                }
            }
        }
        for (var i = 0; i < _solid.Length; i++)
        {
            _solid[i] |= !isUsed[i];
        }
    }

    private IEnumerable<int> Beside(int at)
    {
        var (x, z) = (at % Wide, at / Wide);
        foreach (var (nx, nz) in ((int, int)[])[(x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1)])
        {
            if (nx >= 0 && nz >= 0 && nx < Wide && nz < Deep)
            {
                yield return (nz * Wide) + nx;
            }
        }
    }

    private IEnumerable<int> Rim() => Enumerable.Range(0, Wide * Deep).Where(at => at % Wide == 0 || at % Wide == Wide - 1 || at < Wide || at >= (Deep - 1) * Wide);

    // From the ground around the site over all that a person can step on.
    private void Flood()
    {
        var open = new Queue<int>();
        void Come(int at, float from)
        {
            var floor = _columns[at].Where(item => item.High <= from + StepUp).Select(item => item.High).Append(0).Max();
            if (float.IsNaN(_floors[at]) && !_columns[at].Any(item => item.High > from + StepUp && item.Low < floor + Height))
            {
                _floors[at] = floor;
                open.Enqueue(at);
            }
        }
        foreach (var at in Rim())
        {
            Come(at, 0);
        }
        while (open.TryDequeue(out var at))
        {
            foreach (var next in Beside(at))
            {
                Come(next, _floors[at]);
            }
        }
    }

    // Small pieces of the triangle, each one in the squares below it.
    private void Add(Vector3 a, Vector3 b, Vector3 c)
    {
        static float Flat(Vector3 side) => new Vector2(side.X, side.Z).Length();
        var longest = Mathf.Max(Flat(b - a), Mathf.Max(Flat(c - b), Flat(a - c)));
        if (longest > Piece)
        {
            var (p, q, r) = longest == Flat(b - a) ? (a, b, c) : longest == Flat(c - b) ? (b, c, a) : (c, a, b);
            var middle = (p + q) / 2;
            Add(p, middle, r);
            Add(middle, q, r);
            return;
        }
        var (low, high) = (Mathf.Min(a.Y, Mathf.Min(b.Y, c.Y)), Mathf.Max(a.Y, Mathf.Max(b.Y, c.Y)));
        foreach (var corner in (ReadOnlySpan<Vector3>)[a, b, c, (a + b + c) / 3])
        {
            var (x, z) = (Mathf.FloorToInt(corner.X * 1000 / Square) + (Wide / 2), Mathf.FloorToInt(corner.Z * 1000 / Square) + (Deep / 2));
            if (x >= 0 && z >= 0 && x < Wide && z < Deep)
            {
                _columns[(z * Wide) + x].Add((low, high));
            }
        }
    }
}
