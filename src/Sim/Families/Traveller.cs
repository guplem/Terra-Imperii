using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.History;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Sim.Families;

/// <summary>
/// A person who looks for a home, stops at the store, says why this city is not the one, and goes on. Such a person has
/// no needs and belongs to no city, so nobody counts, commands or hurts them.
/// </summary>
/// <param name="Reason">The first condition that is missing. The person looks again at the store.</param>
/// <param name="Exit">The place where the person goes away.</param>
/// <param name="Came">The tick of the first step.</param>
/// <param name="Stood">The tick when the person reached the store, or -1.</param>
public sealed record Traveller(GrowthPart Reason, Position Exit, long Came, long Stood = -1)
{
    /// <summary>Two minutes at the store, so the player has time to look and to click.</summary>
    public const int Stands = 120 * World.TicksPerSecond;

    /// <summary>The person stands at the store and speaks.</summary>
    public bool Speaks(World world) => Stood >= 0 && world.Now - Stood < Stands;
}

/// <summary>Since when beds are free and nobody comes.</summary>
/// <param name="Since">The tick when it began, or -1 while no family could come.</param>
/// <param name="Arrived">The people who had come to the city at that moment.</param>
/// <param name="Next">No traveller comes before this tick, so the same words do not come all the time. It stays when the beds fill for a moment.</param>
public sealed record EmptyBeds(long Since, int Arrived, long Next = 0);

/// <summary>Sends a traveller when beds stay free for a season. Only the first city has a player who listens.</summary>
public sealed class TravellerSystem(Ways ways) : ISystem
{
    private const int Interval = 600;
    private const int Rest = 50;

    // The walk to the store takes up to 2,000 ticks, and the words must be over before the night: nobody sees them in the dark.
    private const int LatestStart = Clock.NightStart - Traveller.Stands - 2_000;

    /// <summary>A traveller with a closed way does not stay for ever.</summary>
    private const int Longest = 3 * Calendar.TicksPerDay;

    public void Tick(World world)
    {
        foreach (var (person, traveller) in world.All<Traveller>())
        {
            var isAway = traveller.Stood >= 0 && Terrain.Cell.Of(world.Get<Position>(person)) == Terrain.Cell.Of(traveller.Exit);
            if (isAway || world.Now - traveller.Came > Longest)
            {
                world.Destroy(person);
            }
        }
        if (world.Now % Interval == Interval / 2)
        {
            Look(world);
        }
    }

    private void Look(World world)
    {
        const int city = Ownership.FirstCity;

        // On the land, as the other memory of the first city. An entity of its own would move the numbers of all later ones.
        var keeper = CityHistory.Keeper(world);
        var isKnown = world.TryGet<EmptyBeds>(keeper, out var empty);
        var needs = Growth.Families(world, city);
        if (!Ownership.HasPeople(world, city) || Relations.IsShunned(world, city) || !needs[0].IsMet)
        {
            if (isKnown && empty!.Since >= 0)
            {
                world.Set(keeper, empty with { Since = -1 });
            }
            return;
        }
        var arrived = CityLog.Of(world, city).Arrived;
        if (!isKnown || empty!.Since < 0 || empty.Arrived != arrived)
        {
            world.Set(keeper, new EmptyBeds(world.Now, arrived, isKnown ? empty!.Next : 0));
            return;
        }
        var missing = needs.FirstOrDefault(need => !need.IsMet);

        // Nobody travels in winter, and nobody begins a walk so late that it is dark at the store.
        if (world.Now - empty.Since < Calendar.TicksPerDay || world.Now < empty.Next || missing.IsMet || Clock.IsWinter(world.Now)
            || Clock.TimeOfDay(world.Now) > LatestStart || world.All<Traveller>().Count > 0
            || MigrationSystem.Gate(world, ways, city) is not { } gate)
        {
            return;
        }
        var person = Village.AddPerson(
            world, world.Random, world.Random.Next(2) == 0 ? Sex.Female : Sex.Male, 20 + world.Random.Next(25), gate.Center);
        world.Remove<Needs>(person);
        world.Remove<Lives.Life>(person);
        world.Set(person, new Owner(person.Id));

        // The person comes from the same land, so the name and the clothes are those of the city.
        world.Set(person, new Culture(Culture.Of(world, city)));
        world.Set(person, new Traveller(missing.Part, gate.Center, world.Now));
        world.Set(keeper, empty with { Next = world.Now + (2 * Calendar.TicksPerDay) });
    }

    /// <summary>The next action of a traveller.</summary>
    internal static Act Next(World world, Ways ways, Entity person, Traveller traveller)
    {
        if (traveller.Stood < 0)
        {
            if (JourneySteps.Center(world, Ownership.FirstCity) is { } store)
            {
                if (Beside(world, ways, store) is not { } spot)
                {
                    if (ErrandSteps.GoTo(world, ways, person, store) is { } walk)
                    {
                        return walk;
                    }
                }
                else if (Terrain.Cell.Of(world.Get<Position>(person)) != spot)
                {
                    return Act.WalkTo(spot.Center);
                }
            }

            // The city had some minutes to change. The words are about what is missing now, and without a reason nobody speaks.
            var missing = Growth.Families(world).FirstOrDefault(need => !need.IsMet && need.Part != GrowthPart.Beds);
            world.Set(person, traveller = missing.IsMet
                ? traveller with { Stood = world.Now - Traveller.Stands }
                : traveller with { Reason = missing.Part, Stood = world.Now });
        }
        return traveller.Speaks(world) ? Act.Wait(Rest) : Act.WalkTo(traveller.Exit);
    }

    // A free place some steps to the side of the door. On the door itself, the carriers and a messenger hide the traveller.
    private static Terrain.Cell? Beside(World world, Ways ways, Entity store)
    {
        var (land, building) = (Placement.TheLand(world), world.Get<Building>(store));
        var (door, middle) = (building.Entrance, Terrain.Cell.Of(building.Middle));
        var isFront = Math.Abs(door.R - middle.R) >= Math.Abs(door.C - middle.C);
        var (c, r) = isFront ? (0, Math.Sign(door.R - middle.R)) : (Math.Sign(door.C - middle.C), 0);
        foreach (var side in (ReadOnlySpan<int>)[2, -2])
        {
            var cell = new Terrain.Cell(door.C + c + (r * side), door.R + r + (c * side));
            if (land.Has(cell) && ways.Cost(world, cell) > 0)
            {
                return cell;
            }
        }
        return null;
    }
}
