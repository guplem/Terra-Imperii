using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>Who keeps a home: this person fetches what the family needs. It is a component of the building.</summary>
/// <param name="Person">The person who does it now.</param>
/// <param name="Chosen">The person whom the player chose, or 0. Another one takes the place only while this one cannot.</param>
public sealed record Keeper(int Person, int Chosen = 0);

/// <summary>
/// The keepers of the homes. A family chooses somebody without a job first, and then an old person.
/// </summary>
public static class Keepers
{
    /// <summary>From this age on, a person takes light work first. People begin to die at 54, so a later age helps nearly nobody.</summary>
    public const int OldAge = 48;

    /// <summary>The home that this person keeps, or null.</summary>
    public static Entity? HomeOf(World world, Entity person) =>
        world.TryGet<Resident>(person, out var resident) && world.TryGet<Keeper>(new(resident.Home), out var keeper) && keeper.Person == person.Id
            ? new Entity(resident.Home)
            : null;

    /// <summary>
    /// The keeper brings this good, so nobody else comes for it. When a home is hungry or cold soon, the people of a store
    /// come too, unless the keeper is on the way for food now, or cuts wood for it before the winter.
    /// </summary>
    internal static bool Brings(World world, Entity home, Good good) =>
        world.TryGet<Keeper>(home, out var keeper) && keeper.Person != 0 && new Entity(keeper.Person) is var person && !world.Has<Controlled>(person)
        && (Pantry.Hurry(world, home, good) < Pantry.Hungry
            || (world.TryGet<Errand>(person, out var errand) && (GoodKinds.Of(good).Home != HomeUse.Winter ? errand.Kind == ErrandKind.Fetch
                : errand.ForHome == home.Id && errand.Good == good && !Clock.IsWinter(world.Now))));

    /// <summary>A free person, or somebody of a store. All others go when their workplace has nothing to do.</summary>
    internal static bool HasTime(World world, Entity person) =>
        !world.Has<Controlled>(person) && (!world.TryGet<Job>(person, out var job) || (Storage.IsStore(world, new(job.Workplace)) && !SellWork.IsSeller(world, person, job)));

    /// <summary>Chooses the keepers of a city again. Who died, is ill, is a soldier or is led by the player is replaced here.</summary>
    internal static void Choose(World world, int city)
    {
        Dictionary<int, (int Person, int Rank)> best = [];
        foreach (var (person, resident) in Ownership.All<Resident>(world, city))
        {
            var home = new Entity(resident.Home);
            if (!CanKeep(world, person))
            {
                continue;
            }
            var rank = Rank(world, person, world.TryGet<Keeper>(home, out var now) ? now : null);
            if (!best.TryGetValue(home.Id, out var other) || rank < other.Rank)
            {
                best[home.Id] = (person.Id, rank);
            }
        }
        foreach (var (home, _) in Ownership.All<Household>(world, city))
        {
            var chosen = world.TryGet<Keeper>(home, out var old) && world.TryGet<Resident>(new(old.Chosen), out var its) && its.Home == home.Id ? old.Chosen : 0;
            var next = new Keeper(best.TryGetValue(home.Id, out var found) ? found.Person : 0, chosen);
            if (next == new Keeper(0))
            {
                world.Remove<Keeper>(home);
            }
            else if (next != old)
            {
                world.Set(home, next);
            }
        }
    }

    /// <summary>An adult who lives there. A child cannot carry for a family. With no person, the family chooses again.</summary>
    internal static Refusal Appoint(World world, Entity home, Entity person)
    {
        if (person.Id == 0 && world.TryGet<Keeper>(home, out var old))
        {
            world.Set(home, old with { Chosen = 0 });
            return Refusal.None;
        }
        if (!world.Has<Household>(home) || !world.TryGet<Citizen>(person, out var citizen))
        {
            return Refusal.Gone;
        }
        if (!Body.IsAdult(citizen, world.Now))
        {
            return Refusal.TooYoung;
        }
        if (!world.TryGet<Resident>(person, out var resident) || resident.Home != home.Id)
        {
            return Refusal.WrongPlace;
        }
        world.Set(home, new Keeper(CanKeep(world, person) || !world.TryGet<Keeper>(home, out var now) ? person.Id : now.Person, person.Id));
        return Refusal.None;
    }

    internal static bool CanKeep(World world, Entity person) =>
        world.TryGet<Needs>(person, out var needs) && Body.IsAdult(world.Get<Citizen>(person), world.Now)
        && !world.Has<Controlled>(person) && !world.Has<Duty>(person) && !world.Has<Journey>(person) && !world.Has<Leaving>(person)
        && !Wounds.NeedsBed(world, person, needs);

    // The lowest number wins. Who keeps the home already stays, unless this person has a job now and another one has none.
    private static int Rank(World world, Entity person, Keeper? now) =>
        now?.Chosen == person.Id ? -1
            : (HasTime(world, person) ? 0 : 4) + (now?.Person == person.Id ? 0 : 2) + (IsOld(world, person) ? 0 : 1);

    internal static bool IsOld(World world, Entity person) => Body.Age(world.Get<Citizen>(person), world.Now) >= OldAge;
}
