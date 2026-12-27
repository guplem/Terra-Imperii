using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Terrain;

namespace Terra.Play.Maps;

/// <summary>How the ground of each zone looks: rich or poor, whole or dug out. One pixel is one corner of the land.</summary>
public sealed class DugPicture
{
    /// <summary>One place goes from whole to open while people take this part of the zone, in percent.</summary>
    private const int OpensIn = 12;

    private readonly Land _land;
    private readonly byte[] _pixels;

    // For each corner, the used part of its zone when people begin there. They dig the rich heart first and the poor border
    // at the end, so the open part of the picture is as large as the part that they took.
    private readonly byte[] _begins;
    private readonly Dictionary<int, int> _used = [];

    public DugPicture(World world)
    {
        _land = world.All<Land>()[0].Component;
        _pixels = new byte[Width * Height * 2];
        for (var i = 0; i < Width * Height; i++)
        {
            _pixels[(i * 2) + 1] = (byte)(_land.RichnessAt(i % Width * Land.CellSize, i / Width * Land.CellSize) * 255 / 100);
        }
        _begins = new byte[Width * Height];
        foreach (var zone in Enumerable.Range(0, _begins.Length).GroupBy(ZoneOf).Where(zone => zone.Key > 0))
        {
            var corners = zone.OrderByDescending(i => _pixels[(i * 2) + 1]).ToArray();
            for (var rank = 0; rank < corners.Length; rank++)
            {
                _begins[corners[rank]] = (byte)(rank * (100 - OpensIn) / corners.Length);
            }
        }
        Refresh(world);
    }

    public int Width => _land.Columns + 1;

    public int Height => _land.Rows + 1;

    /// <summary>Two bytes for each corner: how much of the ground is dug out, and how rich it was.</summary>
    public byte[] Pixels => _pixels;

    /// <summary>The part of the zone that people took, in percent.</summary>
    public int Used(int zone) => _used.GetValueOrDefault(zone);

    /// <summary>Paints the zones that changed by one percent or more. It is false when the picture stays the same.</summary>
    public bool Refresh(World world)
    {
        var isNew = false;
        foreach (var (_, deposit) in world.All<Deposit>())
        {
            var used = 100 - deposit.Share;
            isNew |= used != Used(deposit.Zone);
            _used[deposit.Zone] = used;
        }
        for (var i = 0; isNew && i < Width * Height; i++)
        {
            var used = Used(ZoneOf(i));
            _pixels[i * 2] = (byte)(Math.Clamp((used - _begins[i]) * 100 / OpensIn, 0, 100) * 255 / 100);
        }
        return isNew;
    }

    private int ZoneOf(int corner) => _land.ZoneAt(corner % Width * Land.CellSize, corner / Width * Land.CellSize);
}
