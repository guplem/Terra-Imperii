using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Pastimes;

/// <summary>The rules of what people do for pleasure. The plan, an order and a led body all use them.</summary>
internal static class PastimeRules
{
    /// <summary>Says if the person can do it from this place.</summary>
    public static Refusal Check(World world, Entity person, Act act, Position at)
    {
        var target = new Entity(act.Target);
        switch (act.Deed)
        {
            case Deed.Talk or Deed.Celebrate:
                return Refusal.None;
            case Deed.Play:
                return Body.IsAdult(world.Get<Citizen>(person), world.Now) || act.Place is not { } middle ? Refusal.WrongPlace
                    : Game.IsOnField(at, middle) ? Refusal.None : Refusal.TooFar;
            case Deed.Rest:
                return world.TryGet<Resident>(person, out var resident) && resident.Home == act.Target && Reach.Inside(world, at, target)
                    ? Refusal.None
                    : Refusal.WrongPlace;
        }
        if (!world.Has<Building>(target))
        {
            return Refusal.Gone;
        }
        if (Visits.Open(world, person, target)?.Deed != act.Deed)
        {
            return Storage.IsReady(world, target) ? Refusal.WrongPlace : Refusal.NotReady;
        }
        return Reach.At(world, at, target) ? Refusal.None : Refusal.TooFar;
    }

    /// <summary>The person did it once.</summary>
    public static void Finish(World world, Ways ways, Entity person, Act act)
    {
        var target = new Entity(act.Target);
        var pastime = Visits.Open(world, person, target);
        if (pastime is { Cause: { } cause } && pastime.Deed == act.Deed && Visits.GuestsOf(world, target) is { } guests)
        {
            if (cause == Moods.MoodCause.Market && Money.CityFeast.Calls(world, person))
            {
                Joys.Remember(world, person, new(Moods.MoodCause.Feast, world.Now, 0, Money.CityFeast.Joy));
            }
            Joys.Remember(world, person, new(cause, world.Now, Metres(world, ways, person, target), guests.Joy));
        }
        if (!world.TryGet<Visit>(person, out var visit) || visit.Deed != act.Deed)
        {
            return;
        }
        if (visit.Rounds <= 1)
        {
            world.Remove<Visit>(person);
            if (visit.ByOrder)
            {
                Orders.Chains.Done(world, person);
            }
            return;
        }
        var number = Visits.Another(world, visit);
        world.Set(person, visit with { Rounds = visit.Rounds - 1, Number = number });
    }

    /// <summary>The walk from the home of a person to a building, in metres on flat grass. Without a home, it is 0.</summary>
    public static int Metres(World world, Ways ways, Entity person, Entity building) =>
        world.TryGet<Resident>(person, out var resident) && world.TryGet<Building>(new(resident.Home), out var home)
            && ways.Distance(world, home.Entrance, world.Get<Building>(building).Entrance) is var cost && cost < int.MaxValue
                ? cost * Land.CellSize / 1_000 / CostMap.Flat
                : 0;
}
