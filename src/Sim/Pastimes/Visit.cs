using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Sim.Pastimes;

/// <summary>
/// What a free person does now. It is not an errand: work ends it at any moment, so a visit never costs a loaf. While it
/// is there, nobody else gets the same place.
/// </summary>
/// <param name="Deed">What the body does there.</param>
/// <param name="At">The building, or 0 for a place in the open.</param>
/// <param name="Number">The place in the building or in the group. Each visitor has another one.</param>
/// <param name="Rounds">How many times the person still does it.</param>
/// <param name="Spot">The middle of the group, for a place in the open.</param>
/// <param name="ByOrder">The player asked for it, so work waits.</param>
public sealed record Visit(Deed Deed, int At, int Number, int Rounds, Position? Spot = null, bool ByOrder = false);

public static class Visits
{
    // More than a minute: the player who sends people out wants to see them there together.
    private const int OrderedRounds = 5;

    /// <summary>What visitors do in this building, when it is open and belongs to the city of the person. Else null.</summary>
    public static Pastime? Open(World world, Entity person, Entity building) =>
        world.TryGet<Building>(building, out var place) && Storage.IsReady(world, building)
        && Ownership.Of(world, building) == Ownership.Of(world, person)
            ? PastimeKinds.In(Culture.OfThing(world, person), place.Role)
            : null;

    /// <summary>The number of visitors who still fit in.</summary>
    public static int Free(World world, Entity building, Pastime pastime)
    {
        var free = pastime.Places;
        foreach (var (_, visit) in world.All<Visit>())
        {
            free -= visit.At == building.Id && visit.Deed == pastime.Deed ? 1 : 0;
        }
        return free;
    }

    /// <summary>The warmth of this person does not last for an ordered visit there and the way back.</summary>
    public static bool IsTooCold(World world, Ways ways, Entity person, Entity building) =>
        WinterWalk.IsTooFar(world, ways, person, world.Get<Building>(building).Entrance);

    /// <summary>Sends a person to a building, as an order of the player does.</summary>
    internal static Refusal Send(World world, Ways ways, Entity person, Entity building)
    {
        if (!world.TryGet<Citizen>(person, out var citizen) || !world.Has<Building>(building))
        {
            return Refusal.Gone;
        }
        if (Body.Age(citizen, world.Now) < NeedSystem.InfantAge)
        {
            return Refusal.TooYoung;
        }
        if (world.Has<Controlled>(person))
        {
            return Refusal.UnderControl;
        }
        if (Open(world, person, building) is not { } pastime)
        {
            return Refusal.WrongPlace;
        }
        if (Place(world, person, building, pastime) is not { } number)
        {
            return Refusal.NoRoom;
        }
        if (IsTooCold(world, ways, person, building))
        {
            return Refusal.TooCold;
        }
        Orders.OrderSystem.Stop(world, person);
        world.Set(person, new Visit(pastime.Deed, building.Id, number, OrderedRounds, ByOrder: true));
        return Refusal.None;
    }

    /// <summary>A free place for one more visitor, or null. The first one comes to look, and the next one shows something.</summary>
    internal static int? Place(World world, Entity person, Entity building, Pastime pastime, bool isHost = false)
    {
        Span<bool> taken = stackalloc bool[pastime.Places];
        var (hosts, guests) = (0, 0);
        foreach (var (other, visit) in world.All<Visit>())
        {
            if (other != person && visit.At == building.Id && visit.Deed == pastime.Deed)
            {
                taken[visit.Number] = true;
                _ = visit.Number < pastime.Hosts ? hosts++ : guests++;
            }
        }
        var first = isHost || hosts < guests ? 0 : pastime.Hosts;
        return Next(taken, first, pastime.Places) ?? Next(taken, 0, first);
    }

    /// <summary>A guest goes to another free place. It is the same one when there is no other. A host stays.</summary>
    internal static int Another(World world, Visit visit, Pastime pastime)
    {
        if (visit.Number < pastime.Hosts)
        {
            return visit.Number;
        }
        Span<bool> taken = stackalloc bool[pastime.Places];
        foreach (var (_, other) in world.All<Visit>())
        {
            if (other.At == visit.At && other.Deed == visit.Deed)
            {
                taken[other.Number] = true;
            }
        }
        var start = pastime.Hosts + world.Random.Next(pastime.Places - pastime.Hosts);
        return Next(taken, start, pastime.Places) ?? Next(taken, pastime.Hosts, start) ?? visit.Number;
    }

    /// <summary>Something else began, or somebody else decides about this person now.</summary>
    internal static bool IsOver(World world, Entity person) =>
        (world.TryGet<Errand>(person, out var errand) && !IsAtTable(world, person, errand)) || world.Has<Controlled>(person) || world.Has<Stay>(person) || world.Has<Journey>(person)
        || world.Has<Traveller>(person) || world.Has<Leaving>(person) || world.Has<Flight>(person);

    /// <summary>A seller behind the table has a place there as a visitor who shows something, but it is work.</summary>
    internal static bool IsAtTable(World world, Entity person, Errand errand) =>
        errand.Kind == ErrandKind.Sell && world.TryGet<Visit>(person, out var visit) && visit.At == errand.To;

    private static int? Next(ReadOnlySpan<bool> taken, int from, int to)
    {
        for (var i = from; i < to; i++)
        {
            if (!taken[i])
            {
                return i;
            }
        }
        return null;
    }
}
