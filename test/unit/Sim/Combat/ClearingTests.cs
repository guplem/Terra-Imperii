using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Diplomacy;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Combat;

// A hamlet with a clearing to train: one simple spear, and room for two people.
public sealed class ClearingTests
{
    private const int Day = Calendar.TicksPerDay;

    private static BuildingKind Kind => BuildingKinds.Of(BuildingType.TrainingClearing, Civilization.Rome);

    private static int Harm(Good weapon, Good tool)
    {
        var arena = new Arena();
        var me = arena.Puppet(60_000, 60_000, 0, weapon, tool);
        var foe = arena.Puppet(61_000, 60_000, arena.Them);
        return arena.Hit(me, foe, Weapons.Of(arena.World.Get<Hands>(me)).Attacks[0]);
    }

    [Fact]
    public void Each_simpler_weapon_does_less_harm()
    {
        int[] harm = [Harm(Good.Spear, Good.None), Harm(Good.HardenedSpear, Good.None), Harm(Good.None, Good.StoneSpear), Harm(Good.None, Good.StoneAxe), Harm(Good.None, Good.None)];
        Assert.Equal(harm.OrderDescending().Distinct(), harm);
        Assert.Equal(Harm(Good.None, Good.StoneSpear), Harm(Good.None, Good.WoodSpear));
    }

    // A spear appears from nothing nowhere: the builders cut the first two from the wood of the price.
    [Fact]
    public void The_builders_of_a_clearing_make_two_spears_from_the_wood_of_its_price()
    {
        var town = new SmallTown(stage: 0);
        Assert.Equal(Refusal.None, Placement.Check(town.World, new(BuildingType.TrainingClearing, 20, 20, 0), 0));
        var clearing = town.Site(BuildingType.TrainingClearing, 20, 20);
        town.World.Set(clearing, new Stock(Kind.Cost));
        Construction.Build(town.World, clearing, Kind.Work);
        Assert.Equal(Amounts.Of((Good.HardenedSpear, 2)), town.World.Get<Stock>(clearing).Held);
        Assert.True(Kind.Cost[Good.Wood] > 2 * Kind.RecipeFor(Good.HardenedSpear)!.In[Good.Wood]);
    }

    [Fact]
    public void The_people_of_a_clearing_make_the_spears_that_the_city_lost()
    {
        var town = new SmallTown(stage: 0);
        var clearing = town.Building(BuildingType.TrainingClearing, 20, 20, 0, (Good.HardenedSpear, 0));
        town.Building(BuildingType.Shelter, 30, 20, 0, (Good.Wood, 20));
        town.Person(26, 24);
        town.Person(27, 24);
        town.Until(() => town.Stored(clearing, Good.HardenedSpear) + Ownership.All<Hands>(town.World, 0).Count(item => item.Component.Weapon == Good.HardenedSpear) == 2, 2 * Day);
        Assert.Equal((2, 18), (town.Total(Good.HardenedSpear), town.Total(Good.Wood)));
        town.Order(new AskFor(clearing.Id, Good.HardenedSpear, AskForm.Once, 2));
        town.Until(() => town.Total(Good.HardenedSpear) == 4, 2 * Day);
        Assert.Equal(0, AskRules.RoomToMake(town.World, clearing, Good.HardenedSpear));
    }

    // The spear of the exercise is one of the rack, so nobody has a spear that is not there.
    [Fact]
    public void Two_people_practice_at_a_time_and_each_takes_a_spear_from_the_rack()
    {
        var town = new SmallTown(stage: 0);
        var clearing = town.Building(BuildingType.TrainingClearing, 20, 20, 0, (Good.HardenedSpear, 2));
        var people = Enumerable.Range(0, 3).Select(i => town.Person(26 + i, 24)).ToArray();
        town.Until(() => Training() == 2, 2_000);
        Assert.Equal(0, town.Stored(clearing, Good.HardenedSpear));
        Assert.All(town.World.All<Doing>().Where(item => item.Component.Act.Deed == Deed.Train), item => Assert.Equal(Good.HardenedSpear, town.World.Get<Hands>(item.Entity).Weapon));
        var before = people.Sum(person => Fighting.Level(town.World, person));
        for (var i = 0; i < 600; i++)
        {
            town.Run(1);
            Assert.InRange(Training(), 0, 2);
        }
        Assert.True(people.Sum(person => Fighting.Level(town.World, person)) > before);
        Assert.Equal(2, town.Total(Good.HardenedSpear));

        int Training() => town.World.All<Doing>().Count(item => item.Component.Act.Deed == Deed.Train);
    }

    [Fact]
    public void A_soldier_takes_the_best_weapon_that_is_free_and_not_the_nearest_one()
    {
        var arena = new Arena(isWar: false);
        arena.Town.Building(BuildingType.TrainingClearing, 30, 30, 0, (Good.HardenedSpear, 2));
        var ground = arena.Ground((Good.Spear, 1));
        var (first, second) = (arena.Person(58_000, 58_000), arena.Person(56_000, 58_000));
        arena.Duty(first, DutyKind.Defend, 0, Arena.Point(28, 28));
        arena.Town.Until(() => arena.World.Get<Hands>(first).Weapon != Good.None, 1_000);
        arena.Duty(second, DutyKind.Defend, 0, Arena.Point(28, 28));
        arena.Town.Until(() => arena.World.Get<Hands>(second).Weapon != Good.None, 1_000);
        Assert.Equal((Good.Spear, Good.HardenedSpear), (arena.World.Get<Hands>(first).Weapon, arena.World.Get<Hands>(second).Weapon));
        Assert.Equal(0, arena.Town.Stored(ground, Good.Spear));
    }

    [Fact]
    public void The_spears_of_a_clearing_go_to_the_training_ground_that_takes_its_place()
    {
        var town = new SmallTown();
        var clearing = town.Building(BuildingType.TrainingClearing, 20, 20, 0, (Good.HardenedSpear, 4));
        town.Building(BuildingType.Store, 34, 20, 0, (Good.Wood, 40), (Good.Stone, 20));
        for (var i = 0; i < 4; i++)
        {
            town.Person(28 + i, 26);
        }
        town.Order(new Replace(clearing.Id, BuildingType.TrainingGround));
        town.Until(() => Grounds().Any(ground => town.Stored(ground, Good.HardenedSpear) == 4), 4 * Day);
        Assert.Equal(4, town.Total(Good.HardenedSpear));
        // The builders make the better arms of the ground, and no simple spears.
        Assert.Equal(4, town.Total(Good.Sword));

        IEnumerable<Entity> Grounds() => town.World.All<Building>().Where(item => item.Component.Type == BuildingType.TrainingGround && Storage.IsReady(town.World, item.Entity)).Select(item => item.Entity);
    }

    // A second place to train is no reason to make more of what only the other one makes.
    [Fact]
    public void A_clearing_beside_a_training_ground_asks_for_no_more_arms_of_the_town()
    {
        var town = new SmallTown();
        town.Building(BuildingType.TrainingClearing, 40, 40, 0, (Good.HardenedSpear, 2));
        var ground = town.Site(BuildingType.TrainingGround, 20, 20);
        var kind = town.World.Get<Building>(ground).Kind;
        town.World.Set(ground, new Stock(kind.Cost));
        Construction.Build(town.World, ground, kind.Work);
        Assert.Equal(Amounts.Of((Good.Spear, 4), (Good.Sword, 4), (Good.Sling, 4), (Good.Shield, 4)), town.World.Get<Stock>(ground).Held);
        town.Building(BuildingType.Store, 30, 20, 0, (Good.Wood, 20), (Good.Wool, 20));
        town.Run(20);
        Assert.Equal(Good.None, town.World.TryGet<Making>(ground, out var making) ? making.Good : Good.None);
    }

    // One fight says little, so many of them show the rule. Two raiders with as much practice come with the spears of a town.
    private static int Wins(Good weapon)
    {
        var wins = 0;
        for (var i = 0; i < 24; i++)
        {
            var arena = new Arena();
            for (var skip = 0; skip < i; skip++)
            {
                arena.World.Random.Next(9);
            }
            Entity[] Pair(int city, int x, Good arm) => [.. Enumerable.Range(0, 2).Select(n =>
            {
                var person = arena.Person(x, 58_000 + (n * 3_000), city, arm, practice: 2_000);
                arena.Duty(person, DutyKind.Defend, 0, Arena.Point(31, 30), city);
                return person;
            })];
            var (ours, theirs) = (Pair(0, 60_000, weapon), Pair(arena.Them, 67_000, Good.Spear));
            arena.Town.Until(() => !ours.Any(arena.Stands) || !theirs.Any(arena.Stands), 1_200);
            wins += ours.Any(arena.Stands) ? 1 : 0;
        }
        return wins;
    }

    [Fact]
    public void Two_warriors_of_a_hamlet_sometimes_beat_two_raiders_and_with_bare_hands_less_often()
    {
        var (armed, bare) = (Wins(Good.HardenedSpear), Wins(Good.None));
        Assert.InRange(armed, 4, 14);
        Assert.True(bare < armed, $"{armed} {bare}");
    }
}

// The computer has the same clearing, and it is only for the defense.
public sealed class ClearingRaidTests : RaidTown
{
    [Fact]
    public void No_city_threatens_with_the_spears_of_a_clearing()
    {
        Close();
        _town.Building(BuildingType.TrainingClearing, 96, 60, 0, (Good.HardenedSpear, 4)).For(_town, _city);
        Assert.False(Raids.CanThreaten(World, _city, Ownership.FirstCity));
        Ground();
        Assert.True(Raids.CanThreaten(World, _city, Ownership.FirstCity));
    }
}
