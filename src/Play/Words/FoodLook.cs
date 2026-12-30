using System.Runtime.CompilerServices;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Wilds;

namespace Terra.Play.Words;

/// <summary>
/// What grows and lives around the stores of one world. A map of the ways of a very large land takes half a second, so the look
/// happens beside the picture, on a copy of the world.
/// </summary>
internal sealed class FoodLook
{
    // A plant does not run away.
    private const int Stays = 2 * World.TicksPerSecond;

    private static readonly ConditionalWeakTable<World, FoodLook> Looks = [];

    // Only the look touches these, and only one look runs at a time. The map of the ways stays, because it belongs to this world:
    // each look brings the new state into it.
    private readonly World _own = new(0, []);
    private readonly FoodAround _around = new(new Ways());

    private Task<Found>? _look;
    private Found? _found;
    private long _at = -1;

    /// <summary>What the last look found.</summary>
    /// <param name="Plants">Ripe plants near a store, or null.</param>
    /// <param name="HasGame">Hunters find animals from their camp, or from a store when the city has no camp.</param>
    internal sealed record Found(Entity? Plants, bool HasGame);

    /// <summary>What the land gives, or null before the end of the first look. While a new look runs, the last answer stays, or the words would blink.</summary>
    public static Found? Of(World world) => Looks.GetOrCreateValue(world).Now(world);

    /// <summary>Waits for the look that runs. A test and a measurement need the same answer each time.</summary>
    public static void Wait(World world)
    {
        if (Looks.TryGetValue(world, out var look))
        {
            look._look?.Wait();
        }
    }

    private Found? Now(World world)
    {
        if (_look is { IsCompleted: true } done)
        {
            (_look, _found) = (null, done.IsCompletedSuccessfully ? done.Result : _found);
        }

        // Somebody can take the last berry between two looks.
        var isEaten = _found?.Plants is { } plants && (!world.TryGet<Wild>(plants, out var wild) || WildRules.Left(wild, world.Now) == 0);
        if (isEaten)
        {
            _found = _found! with { Plants = null };
        }
        if (_look is null && (isEaten || _at != world.Now / Stays))
        {
            _at = world.Now / Stays;
            var copy = world.Copy([]);
            _look = Task.Run(() => Find(copy));
        }
        return _found;
    }

    private Found Find(World copy)
    {
        _own.Become(copy);
        var people = Culture.PeopleOf(_own);
        var camp = people.All(Role.Hunt).Count == 0 ? null : WeakPlace.Of(_own, people.First(Role.Hunt));
        return new(_around.Plants(_own, Ownership.FirstCity),
            camp is not null && _around.HasGame(_own, Ownership.FirstCity, camp.Place != 0 && Storage.IsReady(_own, new(camp.Place)) ? new Entity(camp.Place) : null));
    }
}
