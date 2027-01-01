using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Living;

public sealed class GarmentTests
{
    private static readonly Garment New = new(100 * Day);

    [Fact]
    public void A_person_takes_clothes_from_the_store_and_puts_them_on()
    {
        var (town, store) = Hamlet(1, 1, (Good.Clothes, 5), (Good.Bread, 40));
        town.Until(() => town.World.All<Garment>().Count == 2, 1_000);
        Assert.Equal(3, town.Total(Good.Clothes));
        Assert.All(town.World.All<Garment>(), item => Assert.InRange(item.Component.Until, Garment.Lasts, Garment.Lasts + 1_000));
        town.Run(500);
        Assert.Equal(3, town.Stored(store, Good.Clothes));
        Assert.Equal(2, GoodsLog.Of(town.World).Used[Good.Clothes]);
    }

    [Fact]
    public void Old_clothes_fall_apart_and_the_person_takes_new_ones()
    {
        var (town, _) = Hamlet(1, 0, (Good.Clothes, 1), (Good.Bread, 40));
        var person = town.Settler(30, 37);
        town.World.Set(person, new Garment(800));
        town.Run(700);
        Assert.Equal(1, town.Total(Good.Clothes));
        town.Until(() => town.World.TryGet<Garment>(person, out var next) && next.Until > 1_000, 1_500);
        Assert.Equal(0, town.Total(Good.Clothes));
    }

    [Fact]
    public void A_baby_needs_no_clothes_of_its_own()
    {
        var (town, _) = Hamlet(1, 0, (Good.Clothes, 1));
        var baby = town.Settler(30, 37, age: 2);
        town.Run(1_000);
        Assert.False(town.World.Has<Garment>(baby));
    }

    [Fact]
    public void Warm_clothes_keep_the_warmth_outside_but_not_in_a_cold_room()
    {
        var town = new SmallTown();
        town.WaitUntil(3 * Calendar.TicksPerSeason);
        var (warm, bare) = (town.Settler(10, 10), town.Settler(20, 20));
        town.World.Set(warm, New);
        foreach (var person in new[] { warm, bare })
        {
            town.World.Set(person, new Controlled());
        }
        town.Run(Day / 3);
        Assert.InRange(town.NeedsOf(warm).Warmth, 900, 999);
        Assert.InRange(town.NeedsOf(bare).Warmth, 0, 700);

        var home = town.Building(BuildingType.Hut, 30, 30);
        town.World.Set(warm, new Resident(home.Id));
        town.World.Set(warm, town.World.Get<Building>(home).Middle);
        var before = town.NeedsOf(warm).Warmth;
        town.Run(Day / 12);
        Assert.InRange(town.NeedsOf(warm).Warmth, 0, before - 200);
    }

    // The main promise of the feature: clothes give hours of work outside.
    [Fact, Trait("Time", "Long")]
    public void In_a_winter_people_with_clothes_work_more_hours_outside()
    {
        // One village has a lot of luck in it: the ways of its workers change the result by 3 percent, and eight villages can
        // still be 7 percent from the mean. So sixteen count,
        // with the wood camp and the wood at other places.
        const int villages = 16;
        int Hours(bool hasClothes, int village)
        {
            var (town, store) = Hamlet(2, 4, (Good.Bread, 600), (Good.Wood, 14), (Good.StoneAxe, 8), (Good.StonePick, 8), (Good.StoneFieldTools, 8));
            town.WaitUntil((3 * Calendar.TicksPerSeason) - 200);

            // The long autumn brought more wood than they need, and then nobody works.
            town.World.Set(store, new Stock(town.World.Get<Stock>(store).Held.With(Good.Wood, -town.Stored(store, Good.Wood))));
            var camp = town.Building(BuildingType.WoodCamp, 44 + (village % 4), 40, 0, (Good.StoneAxe, 3));
            void Plant()
            {
                foreach (var (tree, _) in town.World.All<Tree>())
                {
                    town.World.Destroy(tree);
                }
                for (var i = 0; i < 200; i++)
                {
                    town.Tree(44 + (i % 18), 46 + (village / 4) + (i / 18));
                }
            }
            var workers = town.World.All<Needs>().Take(3).Select(item => item.Entity).ToArray();
            foreach (var worker in workers)
            {
                town.World.Set(worker, new Job(camp.Id, true));
                if (hasClothes)
                {
                    town.World.Set(worker, New);
                }
            }
            var work = 0;
            for (var i = 0; i < Day; i++)
            {
                if (i % 300 == 0)
                {
                    // There is always work. Else all trees are down at noon, and the longer day of the clothes counts nothing.
                    foreach (var place in (Entity[])[store, camp])
                    {
                        town.World.Set(place, new Stock(town.World.Get<Stock>(place).Held.With(Good.Wood, -town.Stored(place, Good.Wood))));
                    }
                    Plant();
                }
                town.Run(1);
                work += workers.Count(worker => town.World.TryGet<Errand>(worker, out var errand) && errand.Kind < ErrandKind.Eat);
            }
            return work;
        }
        var (warm, bare) = (Enumerable.Range(0, villages).AsParallel().Sum(i => Hours(true, i)), Enumerable.Range(0, villages).AsParallel().Sum(i => Hours(false, i)));

        // The mean of 96 villages is 12 percent, and it was 9 before the families cooked.
        Assert.True(warm > bare * 108 / 100, $"{warm} ticks with clothes, {bare} without");
    }

    [Fact]
    public void A_led_body_can_put_on_the_clothes_in_its_hands()
    {
        var town = new SmallTown();
        var person = town.Settler(10, 10);
        town.World.Set(person, new Controlled());
        Assert.Equal(Refusal.HandsEmpty, ActionRules.Check(town.World, person, new Act(Deed.Dress)));
        town.World.Set(person, new Terra.Sim.Citizens.Hands(Good.Clothes, 2, Good.None));
        town.Do(person, new Act(Deed.Dress));
        Assert.Equal(1, town.Total(Good.Clothes));
        Assert.True(town.World.Has<Garment>(person));
        Assert.Equal(Refusal.NotReady, ActionRules.Check(town.World, person, new Act(Deed.Dress)));
    }
}
