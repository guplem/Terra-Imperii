using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Knowledge;

namespace Terra.Sim.Notices;

/// <summary>The player heard that the wood or the ground of this building comes to its end.</summary>
/// <param name="Since">The tick of that notice.</param>
public sealed record HeardOf(long Since);

/// <summary>The problems of one look at the city, and what the last look said.</summary>
internal sealed class Findings(World world, IReadOnlyDictionary<(NoticeKind, int), (Entity Entity, Notice Notice)> known)
{
    private readonly List<Notice> _all = [];

    public IReadOnlyList<Notice> All => _all;

    /// <summary>The notice of the last look, or null.</summary>
    public Notice? Last(NoticeKind kind, int place = 0) => known.TryGetValue((kind, place), out var last) ? last.Notice : null;

    /// <summary>Says a problem of some people or places. The notice is about one of them, the worst, until the problem of that one is over.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="severity">How bad it is.</param>
    /// <param name="count">What the player reads.</param>
    /// <param name="things">All that have the problem now, the worst first. With none, there is nothing to select.</param>
    /// <param name="at">The place, or null for the one of the thing.</param>
    /// <param name="city">The neighbor, or 0.</param>
    /// <param name="piece">The piece of knowledge.</param>
    public void Add(NoticeKind kind, Severity severity, int count, IReadOnlyList<int> things, Position? at = null, int city = 0, Piece piece = Piece.None)
    {
        var place = things.Count == 0 ? 0 : things[0];
        var key = NoticeRules.KeyOf(new(kind, severity, new(0, 0), place, count, 0, 0));
        var last = known.TryGetValue(key, out var old) ? old.Notice : null;
        if (last is not null && last.City == city && things.Contains(last.Place))
        {
            place = last.Place;
        }
        _all.Add(new(kind, severity, at ?? PlaceOf(world, place), place, count, NoticeRules.IsForEach(kind) ? HeardAt(place) : last?.Since ?? world.Now, 0, city, piece));
    }

    // One young tree more or less ends the problem and begins it again, but the player hears of each place once.
    private long HeardAt(int place)
    {
        if (!world.TryGet<HeardOf>(new(place), out var heard))
        {
            world.Set(new Entity(place), heard = new(world.Now));
        }
        return heard.Since;
    }

    private static Position PlaceOf(World world, int thing) =>
        world.TryGet<Building>(new(thing), out var building) ? building.Middle
        : world.TryGet<Position>(new(thing), out var at) ? at
        : Placement.TheLand(world).Start;
}
