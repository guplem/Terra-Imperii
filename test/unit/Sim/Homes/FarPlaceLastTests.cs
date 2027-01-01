using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Homes;

public sealed class FarPlaceLastTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_family_comes_back_to_the_better_house_that_replaces_its_chosen_home(bool hasBedNear)
    {
        var far = new FarPlace(400, (Good.Bread, 300), (Good.Wood, 200), (Good.Stone, 100));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Bread, 60), (Good.Wood, 80), (Good.Stone, 40), (Good.Straw, 40), (Good.Clay, 40))));
        if (!hasBedNear)
        {
            far.Give(new Demolish(far.SecondHut.Id));
            far.Town.Run(1);
        }
        var (_, couple) = far.Settle(1);
        far.Give(new Replace(far.FarHut.Id, BuildingType.TimberHouse));
        var slept = new HashSet<int>();
        far.Town.Until(
            () =>
            {
                slept.Add(far.Town.HomeOf(couple.Man));
                return far.World.TryGet<Building>(new(far.Town.HomeOf(couple.Man)), out var home) && home.Type == BuildingType.TimberHouse;
            }, Calendar.TicksPerDay * 3);
        Assert.Equal(far.Town.HomeOf(couple.Man), far.Town.HomeOf(couple.Woman));
        Assert.NotEqual(0, Moves.ChosenFor(far.World, couple.Man));
        Assert.True(!hasBedNear || slept.Contains(far.SecondHut.Id));
        Assert.True(!hasBedNear || slept.All(home => home == 0 || !far.World.TryGet<Building>(new(home), out var place) || place.Column > far.FarColumn - 40));
    }

    [Fact]
    public void A_home_that_is_gone_for_good_keeps_no_choice()
    {
        var far = new FarPlace(140, (Good.Bread, 300));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Bread, 60))));
        var (_, couple) = far.Settle(1);
        far.Give(new Demolish(far.FarHut.Id));
        far.Town.Until(() => far.Town.HomeOf(couple.Man) == far.SecondHut.Id, Calendar.TicksPerDay);
        Assert.False(far.World.Has<ChosenHome>(couple.Man));
    }

    [Theory]
    [InlineData(130, 40)]
    [InlineData(130, 26)]
    [InlineData(400, 26)]
    public void Nobody_walks_a_long_way_between_stores_for_less_than_a_load(int cells, int bread)
    {
        var far = new FarPlace(cells, (Good.Bread, 400), (Good.Wood, 60));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Bread, bread), (Good.Wood, 30))));
        var (_, couple) = far.Settle(4);
        var second = far.Town.Couple(far.FarColumn + 4, far.Column);
        far.Give(new MoveHome(second.Man.Id, far.SecondHut.Id));
        far.Give(new AssignJob(couple.Man.Id, far.FarStore.Id));
        far.Give(new AssignJob(second.Man.Id, far.FarStore.Id));
        var hauls = 0;
        foreach (var (_, errand) in Hauls(far, Calendar.TicksPerDay * 3))
        {
            hauls++;
            Assert.True(errand.Amount >= 8 || StoreNeeds.IsHungry(far.World, new(errand.To)), $"{errand} at {far.World.Now}");
        }
        Assert.True(hauls > 0);
    }

    [Fact]
    public void The_store_of_a_camp_with_no_homes_calls_nothing_alone()
    {
        var far = new FarPlace(140, (Good.Bread, 300), (Good.Stone, 200), (Good.Wood, 100));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Wood, 40), (Good.Stone, 20))));
        foreach (var hut in (Entity[])[far.FarHut, far.SecondHut])
        {
            // A new family could move there.
            far.World.Destroy(hut);
        }
        var home = far.World.All<Building>().First(item => item.Component.Role == Role.Home).Entity;
        far.Give(new MoveHome(far.Town.Couple(far.Column, far.Column).Man.Id, home.Id));
        var worker = far.Town.Couple(far.FarColumn, far.Column);
        far.Give(new MoveHome(worker.Man.Id, home.Id));
        far.Give(new AssignJob(worker.Man.Id, far.FarStore.Id));
        far.Give(new AssignJob(worker.Woman.Id, far.Town.Site(BuildingType.WoodCamp, far.FarColumn + 16, far.Column).Id));
        Assert.DoesNotContain(Hauls(far, Calendar.TicksPerDay), haul => haul.Errand.To == far.FarStore.Id);
    }

    [Theory]
    [InlineData(0, 7_000, StoreHelp.Morning)]
    [InlineData(3, 3_000, StoreHelp.Spring)]
    public void A_store_says_what_its_people_wait_for(int season, int at, StoreHelp help)
    {
        var far = new FarPlace(at == 3_000 ? 400 : 200, (Good.Bread, 400), (Good.Wood, 100));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Bread, 60), (Good.Wood, 30))));
        far.Town.Run((int)((Calendar.TicksPerSeason * season) + at - far.World.Now - 600));
        var (_, couple) = far.Settle(3);
        far.Give(new AssignJob(couple.Man.Id, far.FarStore.Id));
        far.Town.Run(600);
        far.World.Set(far.Store, new Stock(Amounts.Of((Good.Bread, 400))));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Bread, season == 3 ? 40 : 6), (Good.Wood, 30))));
        far.Town.Run(100);
        Assert.Equal(help, LongHaul.Help(far.World, far.FarStore));
    }

    // Each new walk from store to store.
    private static IEnumerable<(Entity Person, Errand Errand)> Hauls(FarPlace far, int ticks)
    {
        Dictionary<int, Errand> seen = [];
        for (var tick = 0; tick < ticks; tick++)
        {
            far.Town.Run(1);
            foreach (var (person, errand) in far.World.All<Errand>())
            {
                if (errand.Kind == ErrandKind.Haul && errand is { From: var from, To: var to } && (from, to) is var way && (way == (far.Store.Id, far.FarStore.Id) || way == (far.FarStore.Id, far.Store.Id))
                    && (!seen.TryGetValue(person.Id, out var old) || old != errand))
                {
                    seen[person.Id] = errand;
                    yield return (person, errand);
                }
            }
        }
    }
}
