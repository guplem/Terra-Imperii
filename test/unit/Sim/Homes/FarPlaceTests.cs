using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Homes;

public sealed class FarPlaceTests
{
    private static Refusal? Answer(World world) => world.All<RefusedOrder>().Select(item => (Refusal?)item.Component.Reason).LastOrDefault();

    private static Notice? Find(FarPlace far, NoticeKind kind) => far.World.All<Notice>().Select(item => item.Component).FirstOrDefault(notice => notice.Kind == kind);

    [Fact]
    public void A_family_goes_only_to_a_ready_home_with_beds_for_all_and_stays_there()
    {
        var far = new FarPlace(120, (Good.Bread, 100));
        var couple = far.Town.Couple(far.Column, far.Column);
        far.Give(new MoveHome(couple.Man.Id, far.Store.Id));
        Assert.Equal(Refusal.WrongPlace, Answer(far.World));
        var site = far.Town.Site(BuildingType.Hut, far.Column, far.Column + 20);
        far.Give(new MoveHome(couple.Man.Id, site.Id));
        Assert.Equal(Refusal.NotReady, Answer(far.World));
        far.Give(new MoveHome(couple.Man.Id, far.SecondHut.Id));
        far.Town.Run(1_000);
        Assert.Equal((far.SecondHut.Id, far.SecondHut.Id), (far.Town.HomeOf(couple.Man), far.Town.HomeOf(couple.Woman)));
    }

    [Fact]
    public void Each_home_knows_its_nearest_store()
    {
        var far = new FarPlace(120, (Good.Bread, 100));
        far.Settle(1);
        Assert.Equal(far.FarStore.Id, far.World.Get<NearStore>(far.FarHut).Store);
        Assert.InRange(far.World.Get<NearStore>(far.FarHut).Metres, 5, 80);
    }

    [Fact]
    public void Nobody_chooses_alone_a_far_work_beside_which_others_live_and_whom_the_player_sent_stays()
    {
        var far = new FarPlace(130, (Good.Bread, 200), (Good.StonePick, 3));
        var near = far.Town.Building(BuildingType.Quarry, far.Column - 20, far.Column - 6);
        var quarry = far.Town.Building(BuildingType.Quarry, far.FarColumn + 14, far.Column - 6);
        var (old, pioneers) = far.Settle(3);
        far.Give(new AssignJob(old[0].Man.Id, quarry.Id));
        far.Town.Run(3_000);
        Assert.Equal(quarry.Id, far.World.Get<Job>(old[0].Man).Workplace);
        Assert.DoesNotContain(HireSystem.Workers(far.World, near), person => person == pioneers.Man || person == pioneers.Woman);
        Assert.DoesNotContain(HireSystem.Workers(far.World, quarry), person => person != old[0].Man && person != pioneers.Man && person != pioneers.Woman);
    }

    [Fact]
    public void People_walk_to_a_far_work_as_long_as_nobody_lives_there()
    {
        var far = new FarPlace(130, (Good.Bread, 200), (Good.StonePick, 3));
        var quarry = far.Town.Building(BuildingType.Quarry, far.FarColumn + 14, far.Column - 6);
        for (var i = 0; i < 3; i++)
        {
            far.Town.Couple(far.Column - 4 + (i * 2), far.Column);
        }
        far.Town.Until(() => HireSystem.Workers(far.World, quarry).Count > 0, 3_000);
    }

    // The yard has no homes of its own, because nobody eats there. It works for the homes of the store beside it.
    [Fact]
    public void Wood_and_stone_go_from_a_yard_to_the_far_homes()
    {
        var far = new FarPlace(120, (Good.Bread, 100));
        var yard = far.Town.Building(BuildingType.Yard, far.Column + 16, far.Column - 20, 0, (Good.Wood, 80), (Good.Stone, 60));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Bread, 60))));
        var (_, pioneers) = far.Settle(4);
        far.World.Set(pioneers.Man, new Job(far.FarStore.Id, false));
        far.Town.Until(() => far.Town.Stored(far.FarStore, Good.Wood) >= 6 && far.Town.Stored(far.FarStore, Good.Stone) >= 6, Calendar.TicksPerDay * 3);

        // The yard keeps a part for its own homes.
        Assert.True(far.Town.Stored(yard, Good.Wood) > 10 && far.Town.Stored(yard, Good.Stone) > 10);
    }

    [Fact]
    public void Bread_goes_to_the_store_of_the_far_homes_and_stone_comes_back()
    {
        var far = new FarPlace(120, (Good.Bread, 120), (Good.Wood, 60));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Stone, 40))));
        far.Settle(4);
        far.Town.Until(() => far.Town.Stored(far.FarStore, Good.Bread) > 0, Calendar.TicksPerDay * 2);
        far.Town.Until(() => far.Town.Stored(far.Store, Good.Stone) >= 6, Calendar.TicksPerDay * 3);
        // The other homes keep their part.
        Assert.True(NearStore.FoodDays(far.World, far.Store) > 200);
    }

    [Fact]
    public void A_family_whose_store_runs_out_reads_a_warning_before_anybody_starves()
    {
        var far = new FarPlace(140, (Good.Bread, 120));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Bread, 12))));
        var (old, _) = far.Settle(2);
        foreach (var (woman, man) in old)
        {
            // Nobody can carry.
            far.Give(new TakeControl(woman.Id));
            far.Give(new TakeControl(man.Id));
        }
        var bench = far.Town.Building(BuildingType.Quarry, far.FarColumn + 14, far.Column - 6);
        foreach (var person in far.World.All<Resident>().Where(item => item.Component.Home == far.FarHut.Id).Select(item => item.Entity).ToArray())
        {
            far.Give(new AssignJob(person.Id, bench.Id));
        }
        far.Town.Until(() => Find(far, NoticeKind.StoreRunsOut) is not null, Calendar.TicksPerDay * 4);
        Assert.Equal(far.FarStore.Id, Find(far, NoticeKind.StoreRunsOut)!.Place);
        Assert.All(far.World.All<Resident>().Where(item => item.Component.Home == far.FarHut.Id), item => Assert.Equal(1_000, far.World.Get<Needs>(item.Entity).Health));
    }

    [Fact]
    public void An_empty_store_beside_a_full_one_is_no_warning_because_the_family_eats_there()
    {
        var far = new FarPlace(120, (Good.Bread, 120));
        far.World.Set(far.FarStore, new Stock(Amounts.Empty));
        far.Town.Building(BuildingType.Store, far.FarColumn + 14, far.Column - 6, 0, (Good.Bread, 60));
        far.Settle(2);
        for (var i = 0; i < 20; i++)
        {
            far.Town.Run(100);
            Assert.Null(Find(far, NoticeKind.StoreRunsOut));
        }
    }

    [Fact]
    public void A_home_far_from_each_store_has_a_notice()
    {
        var far = new FarPlace(130, (Good.Bread, 120));
        far.Settle(1);
        far.Town.Run(200);
        Assert.Null(Find(far, NoticeKind.StoreFar));
        far.Give(new Demolish(far.FarStore.Id));
        far.Town.Until(() => Find(far, NoticeKind.StoreFar) is not null, 2_000);
        Assert.Equal(far.FarHut.Id, Find(far, NoticeKind.StoreFar)!.Place);
    }

    [Fact]
    public void A_new_family_comes_to_a_home_only_when_the_store_near_it_has_food()
    {
        var far = new FarPlace(140, (Good.Bread, 300), (Good.Wood, 60));
        var (old, _) = far.Settle(8);
        var near = far.World.All<Building>().Where(item => item.Component.Role == Role.Home && item.Entity != far.FarHut && item.Entity != far.SecondHut).ToArray();
        for (var i = 0; i < old.Length; i++)
        {
            far.Give(new MoveHome(old[i].Man.Id, near[i / 2].Entity.Id));
        }
        far.Town.Run(200);
        Assert.Equal(GrowthPart.Food, Assert.Single(Growth.Families(far.World), need => !need.IsMet).Part);
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Bread, 60), (Good.Wood, 40))));
        Assert.All(Growth.Families(far.World), need => Assert.True(need.IsMet));
    }
}
