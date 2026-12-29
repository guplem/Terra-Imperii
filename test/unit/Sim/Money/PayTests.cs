using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Goods;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Money;

public sealed class PayTests
{
    private readonly PayTown _town = new();

    private World World => _town.World;

    [Fact]
    public void Each_place_with_work_says_how_it_pays()
    {
        foreach (var type in Enum.GetValues<BuildingType>().Where(type => BuildingKinds.Of(type, default).Jobs > 0))
        {
            // A teacher and a soldier make nothing that somebody can count.
            var (kind, role) = (PayRules.KindOf(PaidWork.Place, type), BuildingKinds.RoleOf(type));
            Assert.Equal(role is Role.School or Role.Training, kind == PayKind.ForTime);
            Assert.True(role != Role.Store || kind is { IsOnlyToBring: true, Bring: > 0 });
        }
    }

    [Fact]
    public void Two_quarries_can_pay_different_numbers_and_one_click_gives_the_base_back()
    {
        var (near, far) = (_town.Town.Building(BuildingType.Quarry, 20, 20), _town.Town.Building(BuildingType.Quarry, 60, 60));
        Order(new ChooseOwnPay(far.Id, new(PayWay.Thing, 12, 0)));
        Assert.Equal((7, 12), (Coins(near), Coins(far)));
        Assert.True(PayRules.IsOwn(World, far) && !PayRules.IsOwn(World, near));

        Order(new ChoosePay(PaidWork.Place, BuildingType.Quarry, new(PayWay.Thing, 9, 0)));
        Assert.Equal((9, 12), (Coins(near), Coins(far)));

        Order(new ChooseOwnPay(far.Id, null));
        Assert.Equal((9, 9), (Coins(near), Coins(far)));
        Order(new ChoosePay(PaidWork.Place, BuildingType.Quarry, new(PayWay.Thing, 7, 0)));
        Assert.Empty(World.All<PayBase>());
    }

    [Fact]
    public void A_senseless_pay_is_refused()
    {
        var school = _town.Town.Building(BuildingType.School, 20, 20);
        var home = _town.Town.Building(BuildingType.Hut, 40, 20);
        foreach (var order in (Order[])[new ChooseOwnPay(home.Id, new(PayWay.Day, 40, 0)), new ChooseOwnPay(school.Id, new(PayWay.Thing, 4, 0)), new ChooseOwnPay(school.Id, new(PayWay.Day, 40, 3))])
        {
            Order(order);
            Assert.Contains(World.All<RefusedOrder>(), item => item.Component.Order == order);
        }
        Assert.Empty(World.All<OwnPay>());
    }

    // Two people bake one batch. Each one gets the own part, also who leaves in the middle.
    [Fact]
    public void Who_leaves_in_the_middle_of_a_batch_keeps_the_coins_of_the_own_part()
    {
        var oven = _town.Town.Building(BuildingType.Oven, 30, 30, goods: [(Good.Flour, 1), (Good.Water, 1), (Good.Wood, 4)]);
        var (one, two) = (_town.Town.Puppet(31, 36), _town.Town.Puppet(32, 36));
        Enter(one, oven);
        Assert.Equal(Refusal.None, ActionRules.Start(World, one, Act.Work(Deed.Bake, oven)));
        _town.Town.Run(90);
        World.Remove<Doing>(one);
        var part = _town.Earned(one);
        Enter(two, oven);
        _town.Town.Do(two, Act.Work(Deed.Bake, oven));
        var rest = _town.Earned(two);
        Assert.Equal(8, _town.Town.Stored(oven, Good.Bread));

        // Twelve loaves pay five coins, so eight pay a third less.
        Assert.InRange(part, 90, 110);
        Assert.InRange(part + rest, 328, 338);
    }

    [Fact]
    public void Two_builders_share_the_price_that_the_city_promised()
    {
        var site = _town.Town.Site(BuildingType.Hut, 30, 30);
        var promised = SitePrices.Left(World, site, CostEstimate.Nothing);
        var (one, two) = (_town.Town.Puppet(31, 40), _town.Town.Puppet(33, 40));
        var logs = _town.Logs(32, 42, 8);
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(600, _town.Carry(one, logs, site, Good.Wood, 2));
        }
        var straw = Piles.Drop(World, SmallTown.At(32, 43), Good.Straw, 6);
        while (Storage.Room(World, site, Good.Straw) > 0)
        {
            Assert.InRange(_town.Carry(one, straw, site, Good.Straw, 9), 1, 600);
        }
        Enter(one, site);
        Enter(two, site);
        ActionRules.Start(World, one, Act.Work(Deed.Build, site));
        ActionRules.Start(World, two, Act.Work(Deed.Build, site));
        _town.Town.Until(() => !World.Has<Site>(site), 2_000);
        var (first, second) = (_town.Earned(one), _town.Earned(two));
        Assert.InRange(first + second, promised - 10, promised);
        Assert.True(second > 100 && first > second);
        Assert.Equal(first + second, World.Get<SitePay>(site).Paid);
    }

    [Fact]
    public void A_number_for_a_site_does_not_stay_for_the_people_who_work_there_later()
    {
        var site = _town.Town.Site(BuildingType.Oven, 30, 30);
        Order(new ChooseOwnPay(site.Id, new(PayWay.Day, 90, 0)));
        Assert.Equal(90, Coins(site));
        World.Set(site, new Stock(BuildingKinds.Of(BuildingType.Oven, default).Cost));
        Construction.Build(World, site, int.MaxValue / 2);
        Assert.Equal((PayWay.Thing, 5), (PayRules.Of(World, site, 0).Way, Coins(site)));
    }

    [Fact]
    public void A_soldier_and_a_teacher_get_pay_for_their_time()
    {
        var soldier = _town.Town.Person(30, 30);
        World.Set(soldier, new Duty(DutyKind.Defend, 0, new([new(30, 30)]), 0, 0, 0));
        _town.Town.Run(WageSystem.Longest);
        Assert.InRange(_town.Earned(soldier), 440, 470);

        var school = _town.Town.Building(BuildingType.School, 40, 40);
        var teacher = _town.Town.Person(41, 46);
        World.Set(teacher, new Job(school.Id, true));
        World.Set(teacher, new Errand(ErrandKind.Craft, school.Id));
        _town.Town.Run(1);
        Assert.Equal(PayWay.Day, PayRules.Of(World, Wages.PlaceOf(World, teacher, ErrandKind.Craft, school.Id), 0).Way);
    }

    // The way changes at the end of a task, so nobody gets both for one load.
    [Fact]
    public void A_woodcutter_can_get_pay_for_the_day_and_back()
    {
        var camp = _town.Town.Building(BuildingType.WoodCamp, 30, 30);
        var kind = PayRules.KindOf(World, camp);
        var day = PayRules.Turn(kind, PayRules.Of(World, camp, 0));
        Assert.Equal(new PayRate(PayWay.Day, 40, 0), day);
        Assert.Equal(new PayRate(PayWay.Thing, 7, 0), PayRules.Turn(kind, day));
        Assert.Equal(new PayRate(PayWay.Day, 80, 0), PayRules.Turn(kind, new(PayWay.Thing, 14, 0)));

        var cutter = _town.Town.Person(31, 40);
        World.Set(cutter, new Job(camp.Id, true));
        World.Set(cutter, new Errand(ErrandKind.Haul, camp.Id, 0, Good.Wood, 2));
        World.Set(cutter, new Hands(Good.Wood, 2, Good.None));
        World.Set(cutter, new Stint(ErrandKind.Haul, camp.Id, camp.Id, World.Now, day));
        Assert.Equal(PayWay.Thing, PayRules.Of(World, camp, 0).Way);
        _town.Town.Until(() => _town.Town.Stored(camp, Good.Wood) == 2, 1_000);

        // The task began with pay for the day, so its two logs give nothing more.
        Assert.InRange(_town.Earned(cutter), 1, 300);
    }

    [Fact]
    public void A_far_quarry_comes_last_and_a_higher_pay_calls_people_there()
    {
        var (near, far) = (_town.Town.Building(BuildingType.Quarry, 46, 46), _town.Town.Building(BuildingType.Quarry, 4, 4));
        Assert.True(PayRules.Rank(World, near, 0) > PayRules.Rank(World, far, 0));
        Order(new ChooseOwnPay(far.Id, new(PayWay.Thing, 21, 0)));
        Assert.True(PayRules.Rank(World, near, 0) < PayRules.Rank(World, far, 0));
    }

    [Fact]
    public void An_empty_chest_lowers_each_pay_by_the_same_part()
    {
        _town.Town.Run(2 * MoneySystem.Beat);
        CoinRules.Change(World, 0, chest => chest with { Percent = 50 });
        var camp = _town.Town.Building(BuildingType.WoodCamp, 20, 20);
        Assert.Equal(350, _town.Carry(_town.Town.Puppet(30, 30), _town.Logs(30, 28, 2), camp, Good.Wood, 2));
    }

    private int Coins(Entity place) => PayRules.Of(World, place, 0).Coins;

    private void Order(Order order)
    {
        _town.Town.Order(order);
        _town.Town.Run(1);
    }

    private void Enter(Entity person, Entity building)
    {
        _town.Town.Do(person, Act.WalkTo(building));
        _town.Town.Do(person, Act.Enter(building));
    }
}
