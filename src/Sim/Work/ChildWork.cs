using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Actions;

namespace Terra.Sim.Work;

/// <summary>How the children help. Most of the time they play.</summary>
internal static class ChildWork
{
    private const int ChildRange = 80_000;
    private const int HelperAge = 8;

    /// <summary>A child of this age helps now and then. The others play.</summary>
    public static bool Helps(World world, Citizen citizen) => Body.IsAdult(citizen, world.Now)
        || (Body.Age(citizen, world.Now) >= HelperAge && world.Random.Next(3) == 0);

    /// <summary>A child walks slowly, so it helps only near home.</summary>
    public static bool IsAllowed(World world, Entity person, Citizen citizen, Errand errand)
    {
        if (Body.IsAdult(citizen, world.Now) || errand.To == 0)
        {
            return true;
        }

        // The logs of a bridge are as long as three children. A child can bring a board, but not build there.
        if (errand.Kind is ErrandKind.Build or ErrandKind.Demolish && world.TryGet<Building>(new(errand.To), out var building) && building.Kind.Deck is not null)
        {
            return false;
        }
        var at = world.Get<Position>(world.TryGet<Resident>(person, out var home) ? new(home.Home) : person);
        return Reach.Near(at, world.Get<Position>(new(errand.To)), ChildRange)
            && (errand.From == 0 || Reach.Near(at, world.Get<Position>(new(errand.From)), ChildRange));
    }
}
