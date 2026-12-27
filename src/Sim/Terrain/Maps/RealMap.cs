using System.Buffers.Binary;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Terrain.Generation;

namespace Terra.Sim.Terrain.Maps;

/// <summary>What the forest of a place is like, in thousandths.</summary>
/// <param name="Forest">How much of the good ground has forest.</param>
/// <param name="Pines">How many of the trees are pines.</param>
internal readonly record struct Plants(int Forest, int Pines);

/// <summary>
/// A map of a real part of the Earth, as `art/maps/build.py` writes it. It has one point for some cells, and one more
/// line of points outside each edge. All its numbers are whole, so each computer makes the same land from it.
/// </summary>
internal sealed class RealMap
{
    private const int Format = 3;
    private const string Ending = ".map";

    // Bytes from 0 to 255 name the kinds of plants.
    private const int MostKinds = 256;

    private const int MostRivers = 16;

    private readonly short[] _height;
    private readonly byte[] _kind;
    private readonly Plants[] _plants;
    private readonly int _wide;
    private readonly int _high;

    private RealMap(byte[] bytes)
    {
        var next = 0;
        ReadOnlySpan<byte> Take(int count)
        {
            next += count;
            return next <= bytes.Length ? bytes.AsSpan(next - count, count) : throw new InvalidDataException("The map ends too soon.");
        }
        int Whole() => BinaryPrimitives.ReadInt32LittleEndian(Take(4));
        // The rest of the file has at least this many bytes for each thing, so a wrong count ends here.
        int Count(int size, int most) => Whole() is var count && count >= 1 && count <= most && count <= (bytes.Length - next) / size
            ? count
            : throw new InvalidDataException("The map has a wrong count.");

        if (!Take(4).SequenceEqual("TMAP"u8) || Whole() != Format)
        {
            throw new InvalidDataException("This is not a map of this game.");
        }
        (Columns, Rows, Step) = (Whole(), Whole(), Whole());
        if (Step < 1 || Columns < Step || Rows < Step || Columns % Step != 0 || Rows % Step != 0)
        {
            throw new InvalidDataException("The map has a wrong size.");
        }
        Seed = BinaryPrimitives.ReadUInt64LittleEndian(Take(8));
        City = new(Whole(), Whole());
        var famous = new (MaterialKind, Position)[Count(12, MostKinds)];
        for (var i = 0; i < famous.Length; i++)
        {
            famous[i] = (MaterialKinds.All[Whole()], new(Whole(), Whole()));
        }
        Famous = famous;
        _plants = new Plants[Count(8, MostKinds)];
        for (var i = 0; i < _plants.Length; i++)
        {
            _plants[i] = new(Whole(), Whole());
        }
        (_wide, _high) = ((Columns / Step) + 3, (Rows / Step) + 3);
        _height = new short[_wide * _high];
        for (var i = 0; i < _height.Length; i++)
        {
            _height[i] = BinaryPrimitives.ReadInt16LittleEndian(Take(2));
        }
        _kind = Take(_wide * _high).ToArray();
        var rivers = new RiverCourse[Count(8, MostRivers)];
        for (var i = 0; i < rivers.Length; i++)
        {
            var (fords, places) = (Whole(), Count(8, int.MaxValue));
            if (fords is < 0 or > MostKinds)
            {
                throw new InvalidDataException("The map has a wrong count.");
            }
            rivers[i] = new([.. Enumerable.Range(0, places).Select(_ => (Whole(), Whole()))], fords);
        }
        Rivers = rivers;
        if (next != bytes.Length)
        {
            throw new InvalidDataException("The map is longer than it should be.");
        }
    }

    /// <summary>The names of all maps, from A to Z.</summary>
    public static IReadOnlyList<string> Names { get; } =
        [.. typeof(RealMap).Assembly.GetManifestResourceNames()
            .Where(name => name.EndsWith(Ending, StringComparison.Ordinal))
            .Select(name => name[..^Ending.Length])
            .Order(StringComparer.Ordinal)];

    public int Columns { get; }

    public int Rows { get; }

    /// <summary>The number of cells from one point to the next.</summary>
    public int Step { get; }

    /// <summary>The seed of the small shapes and of the first people.</summary>
    public ulong Seed { get; }

    /// <summary>The settlers look for their place around here.</summary>
    public Position City { get; }

    /// <summary>The famous quarries and mines of the place, each with its richest point.</summary>
    internal IReadOnlyList<(MaterialKind Kind, Position At)> Famous { get; }

    public IReadOnlyList<RiverCourse> Rivers { get; }

    public static RealMap Load(string name)
    {
        using var file = typeof(RealMap).Assembly.GetManifestResourceStream(name + Ending)
            ?? throw new ArgumentException($"There is no map \"{name}\". There are: {string.Join(", ", Names)}.", nameof(name));
        var bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        return new(bytes);
    }

    public static RealMap Read(byte[] bytes) => new(bytes);

    /// <summary>
    /// The map that a land came from, or null. The rivers, the fields and the small shapes change some of the heights, so
    /// most places must agree, and not all. Then a change of the generator does not make an old city forget its place.
    /// </summary>
    public static string? NameOf(Land land) => Names.FirstOrDefault(name => Load(name).IsLike(land));

    private bool IsLike(Land land)
    {
        const int places = 24;
        if (land.Columns != Columns || land.Rows != Rows)
        {
            return false;
        }
        var same = 0;
        for (var i = 0; i < places * places; i++)
        {
            var (c, r) = (i % places * Columns / (places - 1), i / places * Rows / (places - 1));
            var (here, there) = (HeightAt(c, r), land.CornerHeight(c, r));
            same += here < 0 ? (there < 0 ? 1 : 0) : there >= 0 && Math.Abs(here - there) <= 2_000 + (here / 5) ? 1 : 0;
        }
        return same * 100 >= places * places * 85;
    }

    /// <summary>The height of a corner in millimetres, on a soft curve between the points. The sea is below 0.</summary>
    public int HeightAt(int c, int r)
    {
        var (column, row) = (c / Step, r / Step);
        var (across, down) = (c % Step, r % Step);
        // The corner at the last edge belongs to the last piece.
        var height = 0L;
        for (var z = 0; z < 4; z++)
        {
            var line = 0L;
            for (var x = 0; x < 4; x++)
            {
                line += Share(x, across) * _height[(Math.Min(row + z, _high - 1) * _wide) + Math.Min(column + x, _wide - 1)];
            }
            height += Share(z, down) * line;
        }
        long whole = 6L * Step * Step * Step;
        return (int)(height * 10 / (whole * whole));
    }

    public Plants PlantsAt(int c, int r) =>
        _plants[_kind[((((r + (Step / 2)) / Step) + 1) * _wide) + ((c + (Step / 2)) / Step) + 1]];

    // The weight of one of four points in a row, for a place between the two in the middle (cubic B-spline). It never
    // goes above or below its points, so it makes no false pools and no false islands.
    private long Share(int point, long at)
    {
        long step = Step;
        var rest = step - at;
        return point switch
        {
            0 => rest * rest * rest,
            1 => (3 * at * at * at) - (6 * step * at * at) + (4 * step * step * step),
            2 => (3 * rest * rest * rest) - (6 * step * rest * rest) + (4 * step * step * step),
            _ => at * at * at,
        };
    }
}
