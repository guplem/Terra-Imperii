using System.Numerics;
using Terra.Play.Setup;

namespace Terra.Play.Maps.Drawing;

/// <summary>
/// What a mark on a large map may cover. It must leave the rivers and the zones of a material clear, and it does not belong in
/// the sea. Places go from 0 to 1 on the whole sheet.
/// </summary>
public sealed class MapRoom
{
    private const int Side = 128;

    // What is on a place of the sheet. A mark keeps away from a river and from each sign.
    private const byte Sea = 1;
    private const byte Kept = 2;

    // The half of the width of a drawn river with its banks, and a little room, on a map with 1000 units.
    private const float River = 12;

    // The half of the size of the sign of a zone, in the same units.
    private static readonly Vector2 _zone = new(34, 22);

    private readonly byte[] _places = new byte[Side * Side];

    // The room of each drawn sign of a material, from 0 to 1. A number stands closer to it than the mark of a city.
    private readonly List<Box> _materials = [];

    // What lies on the map and is no secret of the land, such as the small map of the region.
    private readonly List<Box> _kept = [];

    private MapRoom(byte[] places) => _places = places;

    /// <param name="chart">The land.</param>
    /// <param name="signs">The room of the ship and of the rose.</param>
    internal MapRoom(LandChart chart, IEnumerable<Box> signs)
    {
        var frame = new MapFrame(1000, false);
        bool IsKept(Vector2 place) => Fields.At(chart.FromRiver, place) * frame.Cell < River
            || chart.Zones.Any(zone => Vector2.Abs(frame.On(zone.Middle) - frame.On(place)) is var away && away.X < _zone.X && away.Y < _zone.Y);
        for (var at = 0; at < _places.Length; at++)
        {
            var place = frame.Under(new Vector2((at % Side) + 0.5f, (at / Side) + 0.5f) * 1000 / Side);
            if (place == Vector2.Clamp(place, Vector2.Zero, Vector2.One))
            {
                _places[at] = IsKept(place) ? Kept : Fields.At(chart.Dry, place) < 0.5f ? Sea : (byte)0;
            }
        }
        foreach (var sign in signs)
        {
            Cover(sign);
        }
        _materials.AddRange(chart.Zones.Select(zone => (At: frame.On(zone.Middle), Size: PlantForms.SizeOf(zone.Material)))
            .Select(sign => new Box((sign.At.X + sign.Size.Left) / 1000, (sign.At.Y + sign.Size.Top) / 1000, (sign.At.X + sign.Size.Right) / 1000, (sign.At.Y + sign.Size.Bottom) / 1000)));
    }

    /// <summary>
    /// The same room for a player who sees only a part of the land. A mark that made room for the rest would tell what is
    /// there.
    /// </summary>
    public MapRoom For(KnownPaper known)
    {
        if (known.Radius < 0)
        {
            return this;
        }
        var places = new byte[_places.Length];
        for (var at = 0; at < places.Length; at++)
        {
            var (x, y) = ((((at % Side) + 0.5) / Side) - known.Middle.East, (((at / Side) + 0.5) / Side) - known.Middle.South);
            places[at] = Math.Sqrt((x * x) + (y * y)) <= known.Radius ? _places[at] : (byte)0;
        }
        var room = new MapRoom(places);
        _kept.ForEach(room.Keep);
        room._materials.AddRange(_materials.Where(sign => Math.Sqrt(Math.Pow(((sign.Left + sign.Right) / 2) - known.Middle.East, 2) + Math.Pow(((sign.Top + sign.Bottom) / 2) - known.Middle.South, 2)) <= known.Radius));
        return room;
    }

    /// <summary>No mark may cover this box from now on.</summary>
    internal void Keep(Box box)
    {
        _kept.Add(box);
        Cover(box);
    }

    private void Cover(Box box)
    {
        for (var at = 0; at < _places.Length; at++)
        {
            var (x, y) = ((at % Side) / (double)Side, (at / Side) / (double)Side);
            if (box.Meets(new(x, y, x + (1.0 / Side), y + (1.0 / Side))))
            {
                _places[at] = Kept;
            }
        }
    }

    /// <summary>How much of a box must stay clear, and how much is sea, from 0 to 1.</summary>
    public (double Kept, double Sea) In(double left, double top, double right, double bottom)
    {
        int CellOf(double along) => Math.Clamp((int)(along * Side), 0, Side - 1);
        var (kept, seas, all) = (0, 0, 0);
        for (var row = CellOf(top); row <= CellOf(bottom); row++)
        {
            for (var column = CellOf(left); column <= CellOf(right); column++)
            {
                var kind = _places[(row * Side) + column];
                (kept, seas, all) = (kept + (kind == Kept ? 1 : 0), seas + (kind == Sea ? 1 : 0), all + 1);
            }
        }
        return ((double)kept / all, (double)seas / all);
    }

    /// <summary>How much of a box lies on a sign of stone or clay, from 0 to 1.</summary>
    /// <param name="box">A box on the page.</param>
    /// <param name="side">The side of the map on the page.</param>
    public double OnMaterial(Box box, double side) => _materials.Sum(sign =>
        Math.Max(0, Math.Min(box.Right, sign.Right * side) - Math.Max(box.Left, sign.Left * side)) * Math.Max(0, Math.Min(box.Bottom, sign.Bottom * side) - Math.Max(box.Top, sign.Top * side)))
        / ((box.Right - box.Left) * (box.Bottom - box.Top));
}
