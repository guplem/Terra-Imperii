using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// Two quarries and two people. The player changes only the pay.
public sealed class BetterPayTests
{
    private readonly SmallTown _town = new(96, (c, r) => c > 20 && r > 40 ? Ground.Stone : Ground.Grass);
    private readonly Entity _one;
    private readonly Entity _other;
    private readonly Entity _worker;

    public BetterPayTests()
    {
        _town.Building(BuildingType.Store, 30, 20, 0, (Good.Bread, 800), (Good.Wood, 60));
        _one = _town.Building(BuildingType.Quarry, 30, 44, 0, (Good.StonePick, 3));
        _other = _town.Building(BuildingType.Quarry, 50, 44, 0, (Good.StonePick, 3));
        CoinRules.Allow(World);
        CoinRules.Change(World, 0, chest => chest with { PaySince = 0, Coins = 10_000_000, Struck = 10_000_000, Families = 1_000 });
        _worker = _town.Person(32, 42);
        World.Set(_worker, new Job(_one.Id));
    }

    private World World => _town.World;

    private int WorksAt => World.TryGet<Job>(_worker, out var job) ? job.Workplace : 0;

    private void Pay(Entity place, int coins) => Assert.Equal(Refusal.None, PayRules.ChooseOwn(World, 0, place, new(PayWay.Thing, coins, 0)));

    // The city uses all stones, so the work never ends.
    private void Run(int ticks)
    {
        for (var i = 0; i < ticks; i++)
        {
            if (World.Now % 100 == 0)
            {
                foreach (var quarry in (Entity[])[_one, _other])
                {
                    World.Set(quarry, new Stock(Amounts.Of((Good.StonePick, _town.Stored(quarry, Good.StonePick)))));
                }
            }
            _town.Run(1);
        }
    }

    private void Until(Func<bool> isSo, int most)
    {
        for (var i = 0; i < most && !isSo(); i++)
        {
            Run(1);
        }
        Assert.True(isSo());
    }

    [Fact]
    public void Who_earns_badly_goes_to_better_paid_free_work_after_two_days_and_not_back()
    {
        Pay(_one, 3);
        Run(BetterPay.Patience - HireSystem.LookAtWalks);
        Assert.Equal(_one.Id, WorksAt);
        Until(() => WorksAt == _other.Id, 3 * HireSystem.LookAtWalks);

        // The game can say why.
        Assert.Equal(_one.Id, World.Get<PayWish>(_worker).Place);
        Assert.True(World.Get<PayWish>(_worker).HasLeft);
        for (var i = 0; i < 20; i++)
        {
            Run(50);
            Assert.Equal(_other.Id, WorksAt);
        }
        Pay(_one, 7);
        Run(2 * HireSystem.LookAtWalks);
        Assert.False(World.Has<PayWish>(_worker));
    }

    // Else the badly paid place takes the next one at once, and people go to and fro for ever.
    [Fact]
    public void Nobody_from_better_paid_work_fills_the_place_that_was_left()
    {
        foreach (var c in (int[])[52, 53])
        {
            World.Set(_town.Person(c, 42), new Job(_other.Id));
        }
        _town.Building(BuildingType.Quarry, 70, 44, 0, (Good.StonePick, 3));
        Pay(_one, 3);
        Until(() => WorksAt != _one.Id, BetterPay.Patience + (3 * HireSystem.LookAtWalks));
        for (var i = 0; i < 40; i++)
        {
            Run(100);
            Assert.Empty(HireSystem.Workers(World, _one));
        }
    }

    // A town with no free hands: the place that nobody wants must not keep the turn of the others.
    [Fact]
    public void A_shunned_place_does_not_stop_the_moves_to_other_places()
    {
        World.Remove<Job>(_worker);
        foreach (var c in (int[])[51, 52, 53, 54])
        {
            World.Set(_town.Person(c, 42), new Job(_other.Id));
        }
        World.Set(_worker, new Job(_other.Id));
        Pay(_one, 1);
        var third = _town.Building(BuildingType.ClayPit, 70, 44);
        Until(() => HireSystem.Workers(World, third).Count > 0, 200);
        Assert.Empty(HireSystem.Workers(World, _one));
    }

    // A high pay at one place must not keep the others empty.
    [Fact]
    public void A_work_with_the_usual_pay_still_calls_its_first_person_from_a_well_paid_one()
    {
        foreach (var c in (int[])[52, 53, 54])
        {
            World.Set(_town.Person(c, 42), new Job(_other.Id));
        }
        World.Set(_worker, new Job(_other.Id));
        Pay(_other, 14);
        Until(() => HireSystem.Workers(World, _one).Count > 0, 200);
    }

    [Fact]
    public void A_market_with_a_low_pay_keeps_its_only_person()
    {
        var market = _town.Building(BuildingType.Market, 70, 24);
        World.Set(_worker, new Job(market.Id));
        Assert.Equal(Refusal.None, PayRules.ChooseOwn(World, 0, market, new(PayWay.Day, 10, 0)));
        Run(BetterPay.Patience + (3 * HireSystem.LookAtWalks));
        Assert.False(World.TryGet<PayWish>(_worker, out var wish) && wish.HasLeft);
    }

    // Who sells gets the pay of the day, whatever the number for a load is.
    [Fact]
    public void A_store_keeps_its_last_person()
    {
        var store = World.All<Building>().First(item => item.Component.Type == BuildingType.Store).Entity;
        World.Set(_worker, new Job(store.Id));
        World.Set(store, new Selling());
        Assert.Equal(Refusal.None, PayRules.ChooseOwn(World, 0, store, new(PayWay.Thing, 0, 1)));
        Run(BetterPay.Patience + (3 * HireSystem.LookAtWalks));
        Assert.False(World.TryGet<PayWish>(_worker, out var wish) && wish.HasLeft);
    }

    [Fact]
    public void A_high_pay_calls_people_from_other_work()
    {
        // The first person of a work with the usual pay stays there.
        var second = _town.Person(33, 42);
        World.Set(second, new Job(_one.Id));
        Pay(_other, 14);
        Until(() => HireSystem.Workers(World, _other).Count == 1, BetterPay.Patience + (3 * HireSystem.LookAtWalks));
        Assert.Single(HireSystem.Workers(World, _one));
    }

    [Fact]
    public void Whom_the_player_sent_stays()
    {
        World.Set(_worker, new Job(_one.Id, true));
        Pay(_one, 1);
        Run(BetterPay.Patience + (3 * HireSystem.LookAtWalks));
        Assert.Equal(_one.Id, WorksAt);
    }

    [Fact]
    public void A_good_pay_in_time_keeps_the_person_and_the_usual_pay_leaves_no_trace()
    {
        Pay(_one, 3);
        Run(BetterPay.Patience / 2);
        Assert.True(World.Has<PayWish>(_worker));
        Pay(_one, 7);
        Run(BetterPay.Patience);
        Assert.Equal(_one.Id, WorksAt);
        Assert.Empty(World.All<PayWish>());
    }
}
