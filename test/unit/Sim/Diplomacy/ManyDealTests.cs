using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Deals;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// The neighbors of the player also make deals with each other.
public sealed class ManyDealTests
{
    private const int Day = Calendar.TicksPerDay;

    private readonly DealTown _deals = new();
    private readonly int _caere;

    public ManyDealTests()
    {
        var town = _deals.Town;
        _caere = town.City(55, 15, "Caere");
        town.Building(BuildingType.Store, 53, 10, 0, DealTown.Rich).For(town, _caere);
        for (var i = 0; i < 3; i++)
        {
            town.Settler(53 + i, 18).For(town, _caere);
        }
        foreach (var (a, b) in ((int, int)[])[(Veii, _caere), (_caere, Veii), (_caere, 0), (0, _caere)])
        {
            Relations.Change(World, a, b, relation => relation with { LastMessage = 0, NextOffer = 90 * Day, NextAsk = 90 * Day, NextPresent = 90 * Day });
        }
    }

    private World World => _deals.World;

    private int Veii => _deals.City;

    private Entity Agree(int from, int to, DealPart gives, DealPart gets)
    {
        var entity = World.Create();
        World.Set(entity, new Deal(from, to, new([gives]), new([gets]), DealState.Offered, World.Now));
        DealRules.Agree(World, entity, World.Get<Deal>(entity));
        return entity;
    }

    [Fact]
    public void Two_neighbors_agree_and_carry_the_goods_and_the_player_hears_nothing()
    {
        Assert.Equal(Refusal.None, DealTalks.Propose(World, Veii, _caere, new([DealPart.Goods(Good.Bread, 2)]), new([DealPart.Goods(Good.Wood, 1)])));
        _deals.Until(() => DealRules.Between(World, Veii, _caere) is [{ Deal.State: DealState.Agreed }], 2 * Day);
        _deals.Until(() => DealRules.Between(World, Veii, _caere).Count == 0, 6 * Day);
        Assert.Equal((true, true), (Feels(Veii, _caere) > 0, Feels(_caere, Veii) > 0));
        Assert.DoesNotContain(World.All<Notice>(), item => $"{item.Component.Kind}".Contains("Deal", StringComparison.Ordinal));
    }

    private int Feels(int city, int other) => Relations.Of(World, city, other).Points(RelationCause.KeptDeal);

    [Fact]
    public void News_of_a_deal_are_about_the_neighbor_of_this_deal()
    {
        Agree(0, Veii, DealPart.Peace, DealPart.Goods(Good.Wood, 1));
        Agree(_caere, 0, DealPart.Peace, DealPart.Goods(Good.Wood, 1));
        Assert.Equal([Veii, _caere], World.All<Notice>().Where(item => item.Component.Kind == NoticeKind.DealAgreed).Select(item => item.Component.Place).Order());
    }

    [Fact]
    public void A_neighbor_answers_for_a_deal_that_it_broke_with_another_one()
    {
        DealRules.Break(World, Agree(Veii, _caere, DealPart.Goods(Good.Bread, 2), DealPart.Goods(Good.Wood, 2)), Veii);
        Assert.True(Relations.Of(World, 0, Veii).Reasons.Items.All(reason => reason.Cause != RelationCause.BrokenDeal));
        var (wrong, _) = Assert.Single(World.All<Grievance>());
        var messenger = Ownership.All<Citizen>(World, _caere)[0].Entity;
        World.Set(messenger, new Journey(Veii, Purpose.ComplainOfDeal, wrong.Id, Stage.Wait, 0, Load.None, new(Good.Wood, 8)));
        Replies.Give(World, Veii);
        Assert.Equal(Choice.Pay, World.Get<Journey>(messenger).Answer);
    }

    [Fact]
    public void A_city_that_trades_with_two_others_promises_no_third_trade()
    {
        var gabii = _deals.Town.City(20, 15, "Gabii");
        var ardea = _deals.Town.City(30, 15, "Ardea");
        foreach (var other in (int[])[gabii, ardea])
        {
            World.Set(World.Create(), new Agreement(other, Veii, new(Good.Bread, 6), new(Good.Wood, 2), 1, true, 0, 0, 0));
        }
        Assert.False(DealRules.CanGive(World, Veii, _caere, DealPart.Trade(new(Good.Wood, 4))));
        Assert.True(DealRules.CanGive(World, Veii, 0, DealPart.Trade(new(Good.Wood, 4))));
    }
}
