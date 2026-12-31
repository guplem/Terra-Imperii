using Terra.Play.Panels;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Moods;

namespace Terra.Play.Wishes;

/// <summary>Something that people of the city would like. It has no clock and no punishment.</summary>
public abstract record Wish
{
    /// <summary>The same key means the same wish, also when its numbers or its building change.</summary>
    public abstract string Key { get; }

    /// <summary>What the save keeps of it.</summary>
    public virtual string State => Key;

    /// <summary>The person who speaks for them, or 0 when nobody is left.</summary>
    public abstract int Speaker(World world);

    /// <summary>The building that would give it, or null when a store only has to sell.</summary>
    public abstract BuildingType? Needs { get; }
}

/// <summary>Some families lack a good reason for their mood, and one building gives it.</summary>
/// <param name="Build">The building that would give it.</param>
/// <param name="Asker">The person who speaks for them.</param>
/// <param name="Homes">The homes that lack it. A building at <paramref name="Place"/> helps each of them.</param>
/// <param name="Place">A place where it fits. The player can choose another one.</param>
public sealed record PeopleWish(BuildingType Build, int Asker, IReadOnlyList<int> Homes, Building Place) : Wish
{
    /// <summary>
    /// One building gives what the other one gives. A save can hold the wish for a house of brick, and a new search finds the
    /// one of timber.
    /// </summary>
    internal bool IsSameAs(PeopleWish other) => BuildingKinds.RoleOf(Build) == BuildingKinds.RoleOf(other.Build);

    // The homes look around once in a minute.
    private const int Patience = 700;

    private const string Start = "people:";

    private bool IsHome => PeopleWishes.IsHome(Build);

    // One building gives what the other one gives, such as a house of brick and one of timber.
    public override string Key => $"{Start}{BuildingKinds.RoleOf(Build)}";

    public override BuildingType? Needs => Build;

    /// <summary>The whole wish for the save, because its building can be ready while the families do not use it yet.</summary>
    public override string State => string.Join('|', $"{Start}{Build}", Asker, string.Join(',', Place.Column, Place.Row, Place.Turn), string.Join(',', Homes), string.Join(',', Old));

    /// <summary>The buildings of this kind that stood here before the wish. They are never the gift.</summary>
    public IReadOnlyList<int> Old { get; init; } = [];

    /// <summary>The sites and the ready buildings that will help enough of these homes.</summary>
    public IReadOnlyList<int> Good { get; init; } = [];

    /// <summary>The new buildings that help too few of these homes. Several of them together can still be the gift.</summary>
    public IReadOnlyList<int> Small { get; init; } = [];

    /// <summary>The building that is ready for them, while the families do not use it yet, or 0.</summary>
    public int New { get; init; }

    private long NewAt { get; init; }

    /// <summary>The wish of a save, or null when the text is not a wish of people.</summary>
    public static PeopleWish? Read(World world, string state)
    {
        var parts = state.Split('|');
        if (parts.Length != 5 || !parts[0].StartsWith(Start, StringComparison.Ordinal) || !Enum.TryParse<BuildingType>(parts[0][Start.Length..], out var build)
            || !PeopleWishes.Knows(build) || !int.TryParse(parts[1], out var asker) || Numbers(parts[2]) is not [var column, var row, >= 0 and <= 3 and var turn])
        {
            return null;
        }
        return new(build, asker, Numbers(parts[3]), Culture.Plan(world, build, column, row, turn)) { Old = Numbers(parts[4]) };
    }

    /// <summary>The text is the <see cref="Key"/> of a wish of people.</summary>
    internal static bool IsKey(string text) => text.StartsWith(Start, StringComparison.Ordinal) && Enum.TryParse<Role>(text[Start.Length..], out var role) && $"{role}" == text[Start.Length..];

    // A strange text gives fewer numbers, and never an error.
    private static int[] Numbers(string text) => [.. text.Split(',').Select(word => int.TryParse(word, out var number) ? number : -1).Where(number => number is >= 0 and < 1_000_000_000)];

    /// <summary>How many homes lack it now. The number goes up and down while the wish waits.</summary>
    public int Waiting(World world) => Math.Max(1, IsHome
        ? PeopleWishes.CountSimple(world)
        : Homes.Count(home => world.TryGet<Household>(new(home), out var household) && !PeopleWishes.Has(household, Build)));

    /// <summary>Some buildings of this kind are new, and nobody measured the way to them yet.</summary>
    public bool HasUnknown(World world) => Unknown(world).Any();

    /// <summary>The same wish, and it knows which new buildings help. The walk is slow to measure, so give it a copy of the world.</summary>
    public PeopleWish Judge(World world)
    {
        var unknown = Unknown(world).Select(item => (item.Entity.Id, IsGood: PeopleWishes.CountHelped(world, item.Component, Homes) >= Needed(world))).ToArray();
        return this with
        {
            Good = [.. Good, .. unknown.Where(item => item.IsGood).Select(item => item.Id)],
            Small = [.. Small, .. unknown.Where(item => !item.IsGood).Select(item => item.Id)],
        };
    }

    /// <summary>This wish with what the other one measured in the meantime.</summary>
    public PeopleWish With(PeopleWish judged) => this with
    {
        Good = [.. Good, .. judged.Good.Where(id => !Good.Contains(id) && !Small.Contains(id))],
        Small = [.. Small, .. judged.Small.Where(id => !Good.Contains(id) && !Small.Contains(id))],
    };

    private IEnumerable<(Entity Entity, Building Component)> Unknown(World world) => world.Ours<Building>().Where(item =>
        PeopleWishes.IsLike(item.Component, Build) && !Old.Contains(item.Entity.Id) && !Good.Contains(item.Entity.Id) && !Small.Contains(item.Entity.Id));

    /// <summary>The same wish after a look at the world. A new building gets time, because families need a moment to use it.</summary>
    public PeopleWish Look(World world)
    {
        var isDone = IsDone(world);
        var ready = PeopleWishes.Ready(world, Build).Where(item => Good.Contains(item.Entity.Id) || (isDone && Small.Contains(item.Entity.Id)))
            .OrderBy(item => IsHome && world.Has<Household>(item.Entity)).Select(item => item.Entity.Id).LastOrDefault();
        if (ready != New)
        {
            return this with { New = ready, NewAt = world.Now };
        }
        var isUsed = !IsHome || world.Has<Household>(new(ready));

        // Too few of these homes use it, so they still wish for one.
        return ready != 0 && isUsed && !isDone && world.Now - NewAt > Patience ? this with { Small = [.. Small, ready], Good = [.. Good.Where(id => id != ready)], New = 0 } : this;
    }

    /// <summary>Enough homes have it. A player who chooses another place helps other homes, so half of them is enough.</summary>
    public bool IsDone(World world) => Served(world) >= Needed(world);

    /// <summary>Nobody who asked for it lives here any more.</summary>
    /// <remarks>A better home can take the place of the old one, so there only the people count.</remarks>
    public bool IsGone(World world) => IsHome
        ? New == 0 && Site(world) is null && !PeopleWishes.HasSimpleLife(world)
        : !Homes.Any(home => world.Has<Household>(new(home)));

    /// <summary>Everybody who asked is hungry, cold or ill now. The warnings speak then, and the wish comes back later.</summary>
    public bool IsQuiet(World world) => PeopleWishes.AreAllInTrouble(world, Homes);

    /// <summary>The person who speaks. When the first one is gone, a neighbor speaks. It is 0 when nobody is left.</summary>
    public override int Speaker(World world) => Lives(world, Asker)
        ? Asker
        : world.Ours<Resident>().Where(item => Homes.Contains(item.Component.Home) && Lives(world, item.Entity.Id)).Select(item => item.Entity.Id).FirstOrDefault();

    /// <summary>The site of the player that will help these homes, or null.</summary>
    public Entity? Site(World world) => world.Ours<Building>()
        .Where(item => PeopleWishes.IsLike(item.Component, Build) && world.Has<Site>(item.Entity) && Good.Contains(item.Entity.Id))
        .Select(item => (Entity?)item.Entity).FirstOrDefault();

    /// <summary>The ready building that the people wished for, or null.</summary>
    public Building? Gift(World world) => world.TryGet<Building>(new(New), out var building) ? building : null;

    /// <summary>The building can stand there now, it already grows, or it is ready.</summary>
    public bool IsPossible(World world) => New != 0 || HasUnknown(world) || Site(world) is not null || Placement.Check(world, Place, Ownership.FirstCity) == Refusal.None;

    private int Needed(World world) =>
        IsHome ? 1 : Math.Max(1, (Homes.Count(home => world.Has<Household>(new(home))) + 1) / 2);

    private int Served(World world) => IsHome
        ? PeopleWishes.Ready(world, Build).Count(item => !Old.Contains(item.Entity.Id) && world.Has<Household>(item.Entity))
        : Homes.Count(home => world.TryGet<Household>(new(home), out var household) && PeopleWishes.Has(household, Build));

    private static bool Lives(World world, int person) => world.Has<Citizen>(new(person)) && !world.Has<Leaving>(new(person));
}
