using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Work;

namespace Terra.Sim.Notices;

/// <summary>What people suffer from, now or soon.</summary>
internal static class PeopleProblems
{
    private const int City = Ownership.FirstCity;
    private const int VeryLittleFood = 140;
    private const int Relief = 40;

    /// <summary>In hundredths of a day. A store calls bread long before this, so the player hears of it only when too little comes.</summary>
    private const int LittleNear = 150;
    private const int VeryLittleNear = 100;

    /// <summary>One bad morning is not worth a message.</summary>
    internal const int BadDay = Calendar.TicksPerDay / 2;

    // One late meal is not a problem of the city. It is one when the health falls.
    private const int Ill = 950;

    public static void Look(World world, Findings findings)
    {
        // Nobody can help the people who go away.
        var people = Ownership.All<Needs>(world, City).Where(item => !world.Has<Leaving>(item.Entity)).ToArray();
        Food(world, people, findings);
        FarHomes(world, findings);
        Thirst(people, findings);
        Cold(world, people, findings);
        Fuel(world, findings);
        Clothes(world, people, findings);
        Homes(world, people, findings);
        Moods(world, findings);
    }

    internal static bool IsFreezing(Needs needs) => needs is { Warmth: 0, Health: < Ill };

    private static bool IsHungry(Needs needs) => needs is { Food: 0, Health: < Ill };

    private static bool IsThirsty(Needs needs) => needs is { Water: 0, Health: < Ill };

    // The wood of the city can be enough, and still be far from a home. With wood at home, the person is only outside.
    private static bool IsColdAtHome(World world, Entity person, Needs needs) =>
        IsFreezing(needs) && world.TryGet<Resident>(person, out var resident) && !Hearth.HasFuel(world, new(resident.Home));

    private static bool ThinksOfLeaving(World world, Mood mood) => mood.ThinksOfLeaving && world.Now - mood.LowSince >= BadDay;

    internal static bool Suffers(World world, NoticeKind kind, Entity person) =>
        !world.Has<Leaving>(person) && world.TryGet<Needs>(person, out var needs) && kind switch
        {
            NoticeKind.LittleFood => IsHungry(needs),
            NoticeKind.Thirsty => IsThirsty(needs),
            NoticeKind.Freezing => IsColdAtHome(world, person, needs),
            NoticeKind.Unhappy or NoticeKind.NoPay => world.TryGet<Mood>(person, out var mood) && ThinksOfLeaving(world, mood) && FeltPay.IsUnpaid(world, person) == (kind == NoticeKind.NoPay),
            _ => false,
        };

    // Who has the worst health suffers most.
    private static int[] Worst(IEnumerable<(Entity Entity, Needs Needs)> people) =>
        [.. people.OrderBy(item => item.Needs.Health).ThenBy(item => item.Entity.Id).Select(item => item.Entity.Id)];

    // A click on the notice leads to a store that keeps the good.
    private static int[] Stores(World world, Good good) =>
        [.. Ownership.All<Building>(world, City).Where(item => Storage.IsStore(world, item.Entity) && item.Component.Kind.Stores(good)).Select(item => item.Entity.Id)];

    private static void Food(World world, (Entity Entity, Needs Needs)[] people, Findings findings)
    {
        var days = Pantry.FoodDays(world);
        var hungry = Worst(people.Where(item => IsHungry(item.Needs)));
        if (days >= NoticeSystem.LittleFood + (findings.Last(NoticeKind.LittleFood) is null ? 0 : Relief) && hungry.Length == 0)
        {
            return;
        }
        var isDanger = days < VeryLittleFood || hungry.Length > 0;
        findings.Add(NoticeKind.LittleFood, isDanger ? Severity.Danger : Severity.Warning, hungry.Length, hungry.Length > 0 ? hungry : Stores(world, Good.Bread));
    }

    // All the bread of the land helps nobody who lives half a day away from it.
    private static void FarHomes(World world, Findings findings)
    {
        var stores = StoreWork.WithFood(world, City);
        if (stores.Count == 0)
        {
            return;
        }
        var near = Ownership.All<NearStore>(world, City).Where(item => world.Has<Household>(item.Entity)).ToArray();

        // A home with no way at all needs another help than a long walk, so the worse problem comes alone.
        var far = near.Where(item => item.Component.Store == 0).OrderBy(item => item.Entity.Id).ToArray();
        far = far.Length > 0 ? far : [.. near.Where(item => item.Component.Metres > NearStore.LongWalk).OrderByDescending(item => item.Component.Metres).ThenBy(item => item.Entity.Id)];
        if (far.Length > 0)
        {
            findings.Add(NoticeKind.StoreFar, far[0].Component.Store == 0 ? Severity.Warning : Severity.Info, far.Length, [.. far.Select(item => item.Entity.Id)]);
        }
        if (stores.Count < 2 || findings.Last(NoticeKind.LittleFood) is not null || Pantry.FoodDays(world) < NoticeSystem.LittleFood)
        {
            // All of them have little then, and that notice says it.
            return;
        }
        var limit = LittleNear + (findings.Last(NoticeKind.StoreRunsOut) is null ? 0 : Relief);
        // A family with a second store near it eats there, so its own one can be empty.
        var food = new FoodNear(world, City, withComing: true);
        var empty = near.Where(item => item.Component.Store != 0).GroupBy(item => item.Component.Store).Select(homes => (Store: new Entity(homes.Key), Days: homes.Min(home => food.Of(home.Entity))))
            .Where(item => item.Days < limit).OrderBy(item => item.Days).ThenBy(item => item.Store.Id).ToArray();
        if (empty.Length > 0)
        {
            var people = near.Where(item => item.Component.Store == empty[0].Store.Id).Sum(item => world.Get<Household>(item.Entity).People);
            findings.Add(NoticeKind.StoreRunsOut, empty[0].Days < VeryLittleNear ? Severity.Danger : Severity.Warning, people, [.. empty.Select(item => item.Store.Id)]);
        }
    }

    private static void Thirst((Entity Entity, Needs Needs)[] people, Findings findings)
    {
        var thirsty = Worst(people.Where(item => IsThirsty(item.Needs)));
        if (thirsty.Length > 0)
        {
            findings.Add(NoticeKind.Thirsty, Severity.Danger, thirsty.Length, thirsty);
        }
    }

    private static void Cold(World world, (Entity Entity, Needs Needs)[] people, Findings findings)
    {
        var frozen = Worst(people.Where(item => IsColdAtHome(world, item.Entity, item.Needs)));
        if (frozen.Length > 0)
        {
            findings.Add(NoticeKind.Freezing, Severity.Danger, frozen.Length, frozen);
            return;
        }
        // In time: nobody lost health yet, and somebody can still bring logs.
        var cold = Worst(people.Where(item => Clock.IsWinter(world.Now) && item.Needs.Warmth < Needs.Urgent
            && world.TryGet<Resident>(item.Entity, out var resident) && !Hearth.HasFuel(world, new(resident.Home))));
        if (cold.Length > 0)
        {
            findings.Add(NoticeKind.Freezing, Severity.Warning, cold.Length, cold);
        }
    }

    // From summer on, so the player has two seasons to cut wood.
    private static void Fuel(World world, Findings findings)
    {
        var season = Clock.SeasonOf(world.Now);
        var homes = Ownership.All<Household>(world, City);
        if (season == Season.Spring || homes.Count == 0 || Pantry.MissingWinterLogs(world) is not (> 0 and var missing))
        {
            return;
        }
        var severity = season switch
        {
            Season.Summer => Severity.Info,
            Season.Autumn => Severity.Warning,

            // The homes have their logs. Only a wall can still take them, so nobody suffers yet.
            _ => Pantry.MissingFuel(world) > 0 ? Severity.Danger : Severity.Warning,
        };
        findings.Add(NoticeKind.LittleFuel, severity, missing, [.. Stores(world, Good.Wood), .. homes.Select(item => item.Entity.Id)]);
    }

    // Advice, and in autumn a warning for a city that already began with sheep. Nobody must keep them. The first year has other cares, and in winter it is too late.
    private static void Clothes(World world, (Entity Entity, Needs Needs)[] people, Findings findings)
    {
        var makers = Ownership.All<Building>(world, City).Where(item => item.Component.Role is Role.Herd or Role.Weaver).ToArray();
        var season = Clock.SeasonOf(world.Now);
        if (world.Now < Calendar.TicksPerYear || season is Season.Spring or Season.Winter)
        {
            return;
        }
        // Before the stage of the wool, nobody can do anything about it.
        if (makers.Length == 0 && !StageRules.IsOpen(world, Culture.PeopleOf(world).First(Role.Herd)))
        {
            return;
        }
        // Wool with nobody to weave it keeps nobody warm.
        var hasWeaver = makers.Any(item => item.Component.Role == Role.Weaver && Storage.IsReady(world, item.Entity));
        var ready = GoodKinds.Worn.Sum(good => Pantry.Count(world, City, good)) + (hasWeaver ? Pantry.Count(world, City, Good.Wool) : 0);
        var missing = Garment.Missing(world, City) - ready;
        if (missing > 0)
        {
            var isWarning = season == Season.Autumn && makers.Length > 0;

            // With no sheep yet, somebody with nothing warm shows it best.
            int[] things = makers.Length > 0
                ? [.. makers.OrderByDescending(item => item.Component.Role == Role.Weaver).ThenBy(item => item.Entity.Id).Select(item => item.Entity.Id)]
                : [.. people.Where(item => Garment.IsMissing(world, item.Entity)).Select(item => item.Entity.Id)];
            findings.Add(NoticeKind.FewClothes, isWarning ? Severity.Warning : Severity.Info, missing, things);
        }
    }

    // No family travels in winter.
    private static void Homes(World world, (Entity Entity, Needs Needs)[] people, Findings findings)
    {
        var homeless = people.Where(item => !world.Has<Resident>(item.Entity)).ToArray();
        if (Relations.IsShunned(world, City))
        {
            findings.Add(NoticeKind.NoFamilies, Severity.Warning, people.Length, [], city: Relations.ClosedTo(world, City)[0]);
        }
        if (homeless.Length > 0)
        {
            var isDanger = homeless.Any(item => IsFreezing(item.Needs));
            findings.Add(NoticeKind.NoHome, isDanger ? Severity.Danger : Severity.Warning, homeless.Length, Worst(homeless));
        }
        else if (!Clock.IsWinter(world.Now) && HasFirstSteps(world) && new HomeList(world, City) is { LargestRoom: < 2 } homes
            && MigrationSystem.IsGoodPlace(world, City) && !Relations.IsShunned(world, City))
        {
            findings.Add(NoticeKind.HomesFull, Severity.Info, people.Length,
                [.. homes.All().Where(item => item.Building.Kind.Home!.Beds <= item.People).Concat(homes.All()).Select(item => item.Home.Id).Distinct()]);
        }
    }

    // Water and bread: before these, a new city has more important things to do than to grow. It starts with a farm.
    private static bool HasFirstSteps(World world) => Culture.PeopleOf(world).FoodChain
        .Where(role => role != Role.Farm).Prepend(Role.Water).All(role => IsReady(world, role));

    private static bool IsReady(World world, Role role) =>
        Ownership.All<Building>(world, City).Any(item => item.Component.Role == role && Storage.IsReady(world, item.Entity));

    private static void Moods(World world, Findings findings)
    {
        var unhappy = Ownership.All<Mood>(world, City).Where(item =>
                ThinksOfLeaving(world, item.Component) && !world.Has<Leaving>(item.Entity))
            .OrderBy(item => item.Component.LowSince).ThenBy(item => item.Entity.Id).ToArray();

        // Who earns nearly nothing can be happy with all else, so this notice has other words and another way out.
        foreach (var (kind, people) in unhappy.ToLookup(item => FeltPay.IsUnpaid(world, item.Entity) ? NoticeKind.NoPay : NoticeKind.Unhappy).Select(group => (group.Key, group.ToArray())))
        {
            var isUrgent = MigrationSystem.Waited(world.Now, people[0].Component.LowSince) >= MigrationSystem.Patience * 3 / 4;
            findings.Add(kind, isUrgent ? Severity.Danger : Severity.Warning, people.Length, [.. people.Select(item => item.Entity.Id)]);
        }
    }
}
