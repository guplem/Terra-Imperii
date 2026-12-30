using System.Runtime.CompilerServices;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>
/// What grows and lives around the stores and the camps of one world: food and trees. A map of the ways of a very large land takes half a second, so the look
/// happens beside the picture, on a copy of the world.
/// </summary>
internal sealed class LandLook
{
    // A plant does not run away.
    private const int Stays = 2 * World.TicksPerSecond;

    private static readonly ConditionalWeakTable<World, LandLook> Looks = [];

    // An answer from another season says nothing about now.
    private const int Old = 60 * World.TicksPerSecond / Stays;

    // One is on the button, and the others wait for the moment when it is empty.
    private const int MostPlants = 4;

    // Only the look touches these, and only one look runs at a time. The map of the ways stays, because it belongs to this world:
    // each look brings the new state into it.
    private readonly World _own = new(0, []);
    private readonly FoodAround _around;
    private readonly WoodNear _trees;

    private Task<Found>? _look;
    private Found? _found;
    private long _at = -1;

    public LandLook()
    {
        var ways = new Ways();
        (_around, _trees) = (new(ways), new(ways));
    }

    /// <summary>What the last look found.</summary>
    /// <param name="Plants">Ripe plants near a store, the nearest first.</param>
    /// <param name="HasGame">Hunters find animals from their camp, or from a store when the city has no camp.</param>
    /// <param name="Logs">The logs of the trees that stand around each camp of the woodcutters, and around each site of one.</param>
    /// <param name="IsOver">Somebody took all the plants, and nobody knows yet if others are ripe.</param>
    internal sealed record Found(IReadOnlyList<Entity> Plants, bool HasGame, IReadOnlyDictionary<int, int> Logs, bool IsOver = false)
    {
        /// <summary>The food of the plants, in the unit of <see cref="Needs.FoodPerDay"/>.</summary>
        public long FoodOf(World world) => Plants.Sum(plants => world.TryGet<Wild>(plants, out var wild) ? (long)WildRules.Left(wild, world.Now) * Needs.FoodIn(wild.Kind.Good) : 0);
    }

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

        if (world.Now / Stays - _at > Old)
        {
            _found = null;
        }

        // Somebody can take the last berry between two looks. Then the next bush is on the button.
        if (_found is { Plants.Count: > 0 } found && !IsRipe(world, found.Plants[0]))
        {
            Entity[] ripe = [.. found.Plants.Where(plants => IsRipe(world, plants))];
            _found = found with { Plants = ripe, IsOver = ripe.Length == 0 };
        }
        if (_look is null && (_found is { IsOver: true } || _at != world.Now / Stays))
        {
            _at = world.Now / Stays;
            var copy = world.Copy([]);
            _look = Task.Run(() => Find(copy));
        }
        return _found;
    }

    private static bool IsRipe(World world, Entity plants) => world.TryGet<Wild>(plants, out var wild) && WildRules.Left(wild, world.Now) > 0;

    private Found Find(World copy)
    {
        _own.Become(copy);
        var people = Culture.PeopleOf(_own);
        var camp = people.All(Role.Hunt).Count == 0 ? null : WeakPlace.Of(_own, people.First(Role.Hunt));
        List<Entity> ripe = [];
        while (ripe.Count < MostPlants && _around.Plants(_own, Ownership.FirstCity, ripe) is { } plants)
        {
            ripe.Add(plants);
        }
        return new(ripe,
            camp is not null && _around.HasGame(_own, Ownership.FirstCity, camp.Place != 0 && Storage.IsReady(_own, new(camp.Place)) ? new Entity(camp.Place) : null),
            _own.Ours<Building>().Where(item => item.Component.Role == Role.Wood && (_own.Has<Site>(item.Entity) || Storage.IsReady(_own, item.Entity)))
                .ToDictionary(item => item.Entity.Id, item => _trees.Of(_own, item.Component, Ownership.FirstCity, item.Entity).Logs));
    }
}
