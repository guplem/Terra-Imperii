using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Living;

namespace Terra.Sim.Families;

/// <summary>The relatives of a person. Each value is the number of an entity, or 0. A dead relative keeps the number.</summary>
/// <param name="Partner">The husband or the wife.</param>
/// <param name="Mother">The mother.</param>
/// <param name="Father">The father.</param>
/// <param name="LastBirth">For a mother: the tick of the last birth.</param>
public sealed record Family(int Partner, int Mother, int Father, long LastBirth = long.MinValue)
{
    public static Family None { get; } = new(0, 0, 0);

    public static Family Of(World world, Entity person) => world.TryGet<Family>(person, out var family) ? family : None;

    /// <summary>One of them is a parent of the other, or both have the same mother or father.</summary>
    public static bool AreKin(World world, Entity a, Entity b)
    {
        var (first, second) = (Of(world, a), Of(world, b));
        return first.Mother == b.Id || first.Father == b.Id || second.Mother == a.Id || second.Father == a.Id
            || (first.Mother != 0 && first.Mother == second.Mother)
            || (first.Father != 0 && first.Father == second.Father);
    }
}

/// <summary>A relative died. The person is sad for two days.</summary>
public sealed record Grief(long Since)
{
    public const int Lasts = 2 * Calendar.TicksPerDay;
}

/// <summary>The person leaves the city for ever, on foot.</summary>
public sealed record Leaving(Position Exit, long Since);

/// <summary>
/// What happened to the people of a city since the start. It is a component of the city. The first city has no entity,
/// so its log has one of its own.
/// </summary>
public sealed record CityLog(int Born, int Arrived, int Left, int DiedOfAge, int DiedOfHunger, int DiedOfThirst, int DiedOfCold, int DiedInCombat = 0, int Married = 0)
{
    public static CityLog Of(World world, int city = Ownership.FirstCity) =>
        Find(world, city) is { } entity && world.TryGet<CityLog>(entity, out var log) ? log : new(0, 0, 0, 0, 0, 0, 0);

    internal static void Change(World world, int city, Func<CityLog, CityLog> change)
    {
        var next = change(Of(world, city));
        world.Set(Find(world, city) ?? world.Create(), next);
    }

    private static Entity? Find(World world, int city) => city != Ownership.FirstCity ? new Entity(city)
        : world.All<CityLog>().Where(item => !world.Has<City>(item.Entity)).Select(item => (Entity?)item.Entity).FirstOrDefault();
}

/// <summary>The people who live together: a couple with their children and sometimes an old parent, or a single person.</summary>
public static class FamilyUnits
{
    /// <summary>All families of a city, the oldest first. A grown child stays with the parents until the wedding.</summary>
    public static IReadOnlyList<IReadOnlyList<Entity>> All(World world, int city)
    {
        var heads = new Dictionary<int, int>();
        var units = new Dictionary<int, List<Entity>>();
        List<IReadOnlyList<Entity>> all = [];
        foreach (var (person, _) in Ownership.All<Needs>(world, city))
        {
            if (world.Has<Leaving>(person))
            {
                continue;
            }
            var head = Head(world, person.Id, heads);
            if (!units.TryGetValue(head, out var unit))
            {
                units[head] = unit = [];
                all.Add(unit);
            }
            unit.Add(person);
        }
        return all;
    }

    /// <summary>The person who stands for the family. It is always one of them, and it can change with a wedding or a death.</summary>
    public static Entity HeadOf(World world, Entity person) => new(Head(world, person.Id, null));

    // A parent is always older than the child, so this ends.
    private static int Head(World world, int person, Dictionary<int, int>? known)
    {
        if (known is not null && known.TryGetValue(person, out var head))
        {
            return head;
        }
        var family = Family.Of(world, new(person));
        head = Lives(family.Partner) ? Math.Min(person, family.Partner)
            : Child() is { } child ? child
            : Lives(family.Mother) ? Head(world, family.Mother, known)
            : Lives(family.Father) ? Head(world, family.Father, known)
            : person;
        if (known is not null)
        {
            known[person] = head;
        }
        return head;

        // When the partner of the child dies, the child comes back to the old person, so only a couple is the head here.
        int? Child() => world.TryGet<LivesWith>(new(person), out var with) && Lives(with.Child)
            && Family.Of(world, new(with.Child)).Partner is var partner && Lives(partner) ? Math.Min(with.Child, partner) : null;

        bool Lives(int id) => id != 0 && world.Has<Citizen>(new(id)) && !world.Has<Leaving>(new(id));
    }
}
