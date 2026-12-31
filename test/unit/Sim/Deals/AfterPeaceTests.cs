using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Wilds;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// What goes on after a yes: the soldiers, the old wrongs and the houses of the neighbor.
public sealed class AfterPeaceTests
{
    private const int Day = DealTown.Day;

    // The payment is small, so the city still grows.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_small_promise_does_not_stop_the_builders(bool hasDeal)
    {
        var town = new DealTown(theirs: [(Good.Wood, 45), (Good.Bread, 90), (Good.Stone, 60)]);

        // A city that knows no grass begins no hut.
        town.Town.Wild(WildType.Reeds, 60, 90);
        var before = Ownership.All<Building>(town.World, town.City).Count;
        if (hasDeal)
        {
            town.Agree(town.City, [DealPart.Goods(Good.Wood, 3)]);
        }
        town.Run(2 * Day);
        Assert.InRange(Ownership.All<Building>(town.World, town.City).Count, before + 3, 20);
    }

    // No soldiers of theirs are on the way, but ours have an order to attack.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_peace_stops_the_soldiers_of_both_cities(bool isOurs)
    {
        var town = new DealTown();
        var (city, other) = isOurs ? (0, town.City) : (town.City, 0);
        var soldier = Ownership.All<Citizen>(town.World, city)[0].Entity;
        var foe = Ownership.All<Citizen>(town.World, other)[0].Entity;
        town.World.Set(soldier, new Duty(DutyKind.Attack, foe.Id, new([]), 0, town.World.Now, 0));
        town.World.Set(soldier, new Aggressor(other, town.World.Now));
        town.Agree(0, [DealPart.Peace]);
        Assert.NotEqual(DutyKind.Attack, town.World.TryGet<Duty>(soldier, out var duty) ? duty.Kind : DutyKind.Defend);
        Assert.Empty(town.World.All<Aggressor>());
    }

    [Theory]
    [InlineData(6, 40)]
    [InlineData(40, 60)]
    public void A_new_wrong_during_the_peace_does_not_get_lost(int after, int before)
    {
        var town = new DealTown();
        var wrong = Wrong(town, before);
        var deal = town.Agree(0, [DealPart.Goods(Good.Stone, 2)], DealPart.Peace);
        town.World.Set(wrong, town.World.Get<Grievance>(wrong) with { Talks = Talks.None, Points = after });
        DealRules.End(town.World, deal, 0);
        Assert.Equal(before, town.World.Get<Grievance>(wrong).Points);
        // More than before is a new matter, and it stays.
        deal = town.Agree(0, [DealPart.Goods(Good.Stone, 2)], DealPart.Peace);
        town.World.Set(wrong, town.World.Get<Grievance>(wrong) with { Talks = Talks.None, Points = before + 10 });
        DealRules.End(town.World, deal, 0);
        Assert.Equal((before + 10, Talks.None), (town.World.Get<Grievance>(wrong).Points, town.World.Get<Grievance>(wrong).Talks));
    }

    // Their carriers never came for the price. Nobody is guilty, but nobody paid.
    [Fact]
    public void A_price_that_lapses_pays_for_nothing()
    {
        var town = new DealTown();
        var wrong = Wrong(town, 60);
        town.Agree(0, [DealPart.Goods(Good.Stone, 2)], DealPart.Peace);
        DealRules.Forget(town.World, town.World.All<Promise>().First(item => item.Component.Part.Kind == DealKind.Goods).Entity);
        Assert.Equal((60, Talks.Refused), (town.World.Get<Grievance>(wrong).Points, town.World.Get<Grievance>(wrong).Talks));
        Assert.False(town.IsNews(NoticeKind.WeBrokeADeal));
        Assert.Equal(0, town.Feels.Points(RelationCause.BrokenDeal));
        Assert.Empty(town.World.All<OldWrong>());
    }

    private static Entity Wrong(DealTown town, int points)
    {
        var entity = town.World.Create();
        town.World.Set(entity, new Grievance(town.City, 0, GrievanceCause.Trees, Zone.West, 0, SmallTown.At(70, 58), points, Talks.Refused, 0, 2));
        return entity;
    }
}
