using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Homes;

/// <summary>Who cooks, who waits and who does not.</summary>
public sealed class SupperRuleTests
{
    private const int Winter = 3 * Calendar.TicksPerSeason;
    private static readonly Garment Warm = new(long.MaxValue);

    // A hut with a couple, and a well so many cells away from it.
    private static (SmallTown Town, Entity Home, Entity Keeper, Entity Other) Couple(long from, int well = 8, params (Good, int)[] goods)
    {
        var town = new SmallTown(96);
        town.Building(BuildingType.Well, 20 + well, 40);
        var home = town.Building(BuildingType.Hut, 20, 40);
        town.WaitUntil(from);
        var (woman, man) = town.Couple(20, 44);
        foreach (var person in (Entity[])[woman, man])
        {
            town.World.Set(person, Needs.Fresh with { Food = 480 });
        }
        town.World.Set(home, new Stock(Amounts.Of(goods.Length > 0 ? goods : [(Good.Bread, 12), (Good.Wood, 10)])));
        town.Run(101 - (int)(town.World.Now % 100));
        var keeper = town.World.Get<Keeper>(home).Person;
        return (town, home, new(keeper), keeper == woman.Id ? man : woman);
    }

    [Theory]
    [InlineData(40, true)]
    [InlineData(60, false)]
    public void A_jar_comes_from_at_most_100_metres(int cells, bool comes)
    {
        var (town, home, _, _) = Couple(Clock.NightStart - 1_500, cells);
        town.WaitUntil(Clock.NightStart + 1_500);
        Assert.Equal(comes, town.World.Has<Supper>(home));
        Assert.Equal(comes ? SupperLack.None : SupperLack.Water, Suppers.Lack(town.World, home));
    }

    [Fact]
    public void Nobody_plans_a_pot_that_is_not_enough_for_each_person()
    {
        // Three loaves are whole bowls only for two of them: four bowls and a half.
        var (town, home, keeper, _) = Couple(Clock.NightStart - 400, 8, (Good.Bread, 1));
        Assert.Equal(0, Suppers.Ingredients(town.World, home).Total);
        Assert.False(Suppers.IsPlanned(town.World, home));
        Assert.False(Suppers.Begins(town.World, keeper, true));
        Assert.Equal(SupperLack.Food, Suppers.Lack(town.World, home));
    }

    [Fact]
    public void An_order_of_the_player_comes_before_the_supper()
    {
        var (town, home, keeper, other) = Couple(Clock.NightStart - 1_000);
        town.Until(() => Supper.IsHot(town.World, home), 2_500);
        Assert.Contains(other, town.World.All<Needs>().Select(item => item.Entity));
        var place = town.Building(BuildingType.Shrine, 40, 52);
        town.Order(new GoOut(keeper.Id, place.Id));
        town.Run(60);
        Assert.True(town.World.TryGet<Visit>(keeper, out var visit) && visit.ByOrder);
        Assert.False(town.World.TryGet<Errand>(keeper, out var errand) && errand.Kind is ErrandKind.Eat or ErrandKind.Cook);
    }

    [Fact]
    public void Who_comes_late_eats_what_is_left()
    {
        var (town, home, keeper, other) = Couple(Clock.NightStart - 1_000);
        town.Until(() => Supper.IsHot(town.World, home), 2_500);
        town.World.Remove<Doing>(other);
        town.World.Remove<Errand>(other);
        town.World.Set(other, new Cell(80, 80).Center);
        town.Until(() => town.World.Has<WarmMeal>(keeper), 1_500);
        Assert.False(town.World.Has<WarmMeal>(other));
        Assert.True(town.Stored(home, Good.Stew) >= 2);
        town.Until(() => town.World.Has<WarmMeal>(other), 2_500);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_keeper_who_works_longer_in_warm_clothes_costs_the_home_no_supper(bool both)
    {
        var (town, home, keeper, other) = Couple(Winter + (Clock.NightStart / 2));
        var world = town.World;
        var mill = town.Building(BuildingType.Mill, 30, 48, 0, (Good.Grain, 30));
        foreach (var person in (Entity[])[keeper, other])
        {
            world.Set(person, new Job(mill.Id, true));
            world.Set(person, town.NeedsOf(person) with { Food = 800, Water = 450 });
        }
        world.Set(keeper, Warm);
        if (both)
        {
            world.Set(other, Warm);
        }
        Assert.Equal(both ? keeper : other, Cooks.Of(world, home));
        town.Until(() => world.Has<Supper>(home), 6_000);
        Assert.InRange(Clock.TimeOfDay(world.Now), both ? Clock.NightStart + Garment.LongerDay : Clock.NightStart, both ? Clock.NightStart + 2_200 : Suppers.Latest + Suppers.CookTicks);
        town.Until(() => world.Has<WarmMeal>(keeper) && world.Has<WarmMeal>(other), 2_500);
    }

    [Fact]
    public void Nobody_carries_a_tool_to_the_supper_and_back_in_the_night()
    {
        var (town, home, keeper, _) = Couple(Clock.NightStart - 1_000);
        var world = town.World;
        var camp = town.Building(BuildingType.WoodCamp, 36, 44, 0, (Good.StoneAxe, 1));
        town.Until(() => Supper.IsHot(world, home), 2_500);
        town.Until(() => !world.Has<Errand>(keeper) || world.Get<Errand>(keeper).Kind == ErrandKind.Eat, 1_000);
        world.Remove<Doing>(keeper);
        world.Remove<Errand>(keeper);
        world.Set(keeper, town.NeedsOf(keeper) with { Food = 480 });
        world.Set(keeper, new Hands(Good.None, 0, Good.StoneAxe));
        world.Set(keeper, new Cell(34, 44).Center);
        town.Until(() => world.TryGet<Doing>(keeper, out var doing) && doing.Act.Deed == Deed.Eat, 1_500);
        Assert.Equal(Good.None, world.Get<Hands>(keeper).Tool);
        Assert.Equal(2, town.Stored(camp, Good.StoneAxe) + world.All<Pile>().Count(item => item.Component.Good == Good.StoneAxe));
    }
}
