using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Notices;

namespace Terra.Sim.Families;

/// <summary>People marry, have children and die of old age.</summary>
public sealed class LifeSystem : ISystem
{
    private const int BirthInterval = 600;
    private const int WeddingInterval = 500;
    internal const int WeddingAge = 16;
    private const int LastWeddingAge = 45;
    private const int MostAgeApart = 12;

    // One chance in this many, at each turn. A year of a life has 40 turns.
    private const int BirthOdds = 60;

    internal const int OldAge = 54;
    private const int DeathOdds = 4_000;

    // The old people meet their luck four times in each year of their life.
    private const int LuckInterval = Calendar.TicksPerAge / 4;

    public void Tick(World world)
    {
        foreach (var city in Ownership.Cities(world))
        {
            Tick(world, city);
        }
    }

    private static void Tick(World world, int city)
    {
        if (world.Now % WeddingInterval == 0)
        {
            Marry(world, city);
        }
        Dictionary<int, int>? food = null;
        // The turn comes first: a list of the people of the city in each tick is a lot of memory for one or two of them.
        foreach (var (person, _) in world.All<Needs>())
        {
            var turn = world.Now + (person.Id * 37L);
            if (turn % BirthInterval != 0 || Ownership.Of(world, person) != city)
            {
                continue;
            }
            if (turn % LuckInterval == 0)
            {
                GrowOld(world, person);
            }
            else if (CanBear(world, person)
                && FoodFor(person) >= Growth.BirthFood && world.Random.Next(BirthOdds) == 0)
            {
                Bear(world, person, city);
            }
        }

        // Several mothers of one home or one store ask in the same tick.
        int FoodFor(Entity person)
        {
            food ??= [];
            var store = world.TryGet<Resident>(person, out var home) && world.TryGet<NearStore>(new(home.Home), out var near) ? near.Store : 0;
            return food.TryGetValue(store, out var known) ? known : food[store] = Growth.FoodFor(world, person, city);
        }
    }

    private static void GrowOld(World world, Entity person)
    {
        var over = Body.Age(world.Get<Citizen>(person), world.Now) - Gains.Of(world, person, Gain.LongLife, OldAge);
        if (over > 0 && world.Random.Next(DeathOdds) < over * over)
        {
            Deaths.Die(world, person, DeathCause.OldAge);
        }
    }

    private static bool CanBear(World world, Entity person) =>
        Growth.IsYoungWife(world, person)
        && Growth.HasRested(world, person)
        && Growth.HasBedForChild(world, person) && Growth.AreHappy(world, person);

    private static void Bear(World world, Entity mother, int city)
    {
        var family = Family.Of(world, mother);
        var home = world.Get<Resident>(mother);
        // At the age of 0, with a birthday of now.
        var child = Village.AddPerson(
            world, world.Random, world.Random.Next(2) == 0 ? Sex.Female : Sex.Male, 0, world.Get<Position>(mother), city);
        world.Set(child, world.Get<Citizen>(child) with { Born = world.Now });
        world.Set(child, new Family(0, mother.Id, family.Partner));
        LifeBook.Born(world, child, mother, family.Partner);
        world.Set(child, home);
        world.Set(mother, family with { LastBirth = world.Now });
        var household = world.Get<Household>(new(home.Home));
        world.Set(new(home.Home), household with { People = household.People + 1 });
        CityLog.Change(world, city, log => log with { Born = log.Born + 1 });
        if (CityLog.Of(world, city).Born == 1)
        {
            News.Report(world, NoticeKind.Birth, Severity.Info, world.Get<Position>(mother), child.Id, city: city);
        }
    }

    // At most one wedding at a time. The widows and widowers can marry again.
    private static void Marry(World world, int city)
    {
        List<(Entity Person, int Age)> women = [];
        List<(Entity Person, int Age)> men = [];
        foreach (var (person, _) in Ownership.All<Needs>(world, city))
        {
            var citizen = world.Get<Citizen>(person);
            var age = Body.Age(citizen, world.Now);
            var partner = Family.Of(world, person).Partner;
            if (age is >= WeddingAge and <= LastWeddingAge && !world.Has<Leaving>(person)
                && (partner == 0 || !world.Has<Citizen>(new(partner))))
            {
                (citizen.Sex == Sex.Female ? women : men).Add((person, age));
            }
        }
        foreach (var (woman, age) in women)
        {
            foreach (var (man, his) in men)
            {
                if (Math.Abs(his - age) <= MostAgeApart && !Family.AreKin(world, woman, man))
                {
                    Purses.Marry(world, woman, man, () =>
                    {
                        world.Set(woman, Family.Of(world, woman) with { Partner = man.Id });
                        world.Set(man, Family.Of(world, man) with { Partner = woman.Id });
                    });
                    LifeBook.Married(world, woman, man);
                    CityLog.Change(world, city, log => log with { Married = log.Married + 1 });
                    if (CityLog.Of(world, city).Married == 1)
                    {
                        News.Report(world, NoticeKind.Wedding, Severity.Info, world.Get<Position>(woman), woman.Id, city: city, then: man.Id);
                    }
                    return;
                }
            }
        }
    }
}
