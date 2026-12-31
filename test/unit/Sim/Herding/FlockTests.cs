using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Herding;

public sealed class FlockTests
{
    private const int Day = Calendar.TicksPerDay;

    private static (SmallTown Town, Entity Fold, Entity Shepherd) Pasture(Func<int, int, Ground>? ground = null)
    {
        var town = new SmallTown(ground: ground);
        var fold = town.Building(BuildingType.Sheepfold, 28, 28);
        var shepherd = town.Person(30, 38);
        town.World.Set(shepherd, new Job(fold.Id, true));
        return (town, fold, shepherd);
    }

    private static Ground River(int column, int row) => column is 44 or 45 ? Ground.River : Ground.Grass;

    private static Flock FlockOf(SmallTown town, Entity fold) => town.World.Get<Flock>(fold);

    // After the wool of the spring: the sheep go out.
    private static void Shorn(SmallTown town, Entity fold)
    {
        town.Until(() => town.World.Has<Flock>(fold), 100);
        town.World.Set(fold, FlockOf(town, fold) with { ShornIn = 0, Shorn = Flocks.Sheep });
    }

    [Fact]
    public void A_ready_sheepfold_has_its_sheep_at_home_and_a_site_has_none()
    {
        var town = new SmallTown();
        var (fold, site) = (town.Building(BuildingType.Sheepfold, 20, 20), town.Site(BuildingType.Sheepfold, 40, 40));
        town.Run(100);
        Assert.Equal(Flocks.Sheep, FlockOf(town, fold).Count);
        Assert.True(Flocks.IsHome(town.World, fold));
        Assert.False(town.World.Has<Flock>(site));
    }

    [Fact]
    public void The_shepherd_leads_the_sheep_out_to_grass_and_home_before_the_night()
    {
        var (town, fold, shepherd) = Pasture();
        Shorn(town, fold);
        var home = town.World.Get<Building>(fold);
        town.Until(() => !Flocks.IsHome(town.World, fold), 500);
        town.Until(() => town.World.TryGet<Doing>(shepherd, out var doing) && doing.Act.Deed == Deed.Herd, 1_000);
        town.Run(100);
        var flock = FlockOf(town, fold);
        Assert.False(home.Covers(Cell.Of(flock.At)));
        Assert.True(Reach.Near(flock.At, town.World.Get<Position>(shepherd), Flocks.Call));
        town.WaitUntil(Clock.NightStart);
        Assert.True(Flocks.IsHome(town.World, fold));
        town.WaitUntil(Calendar.TicksPerSeason);
        Assert.True(Flocks.IsHome(town.World, fold));
    }

    [Fact]
    public void The_sheep_stay_in_the_fold_in_winter()
    {
        var (town, fold, _) = Pasture();
        town.WaitUntil(3 * Calendar.TicksPerSeason);
        for (var i = 0; i < 30; i++)
        {
            town.Run(100);
            Assert.True(Flocks.IsHome(town.World, fold));
        }
    }

    [Fact]
    public void The_sheep_eat_no_field_and_never_stand_in_water_or_in_a_wall()
    {
        var (town, fold, _) = Pasture(River);
        town.Farm(14, 14, 60);
        town.Building(BuildingType.Hut, 34, 36);
        Shorn(town, fold);
        var fields = town.World.All<Plot>().Select(item => Cell.Of(town.World.Get<Position>(item.Entity))).ToHashSet();
        var walls = town.World.All<Building>().Where(item => item.Entity != fold).SelectMany(item => item.Component.Cells()).ToHashSet();
        var ate = 0;
        for (var i = 0; i < Day; i++)
        {
            var before = FlockOf(town, fold);
            town.Run(1);
            var flock = FlockOf(town, fold);
            var cell = Cell.Of(flock.At);
            Assert.DoesNotContain(cell, walls);
            Assert.NotEqual(Ground.River, town.World.All<Land>()[0].Component.GroundAt(flock.At.X, flock.At.Z));
            if (flock.Fleece > before.Fleece)
            {
                ate++;
                Assert.DoesNotContain(cell, fields);
            }
        }
        Assert.True(ate > 100, $"The flock ate {ate} times.");
    }

    [Fact]
    public void The_flock_drinks_each_day_when_there_is_water()
    {
        var (town, fold, _) = Pasture(River);
        Shorn(town, fold);
        // A new flock is not thirsty on its first day.
        for (var day = 2; day < 4; day++)
        {
            town.WaitUntil(day * Day);
            Assert.InRange(FlockOf(town, fold).DrankAt, ((day - 1) * Day) + 1, day * Day);
        }
    }

    [Fact]
    public void A_flock_with_no_water_grows_less_wool()
    {
        var wet = Pasture(River);
        var dry = Pasture();
        foreach (var (town, fold, _) in new[] { wet, dry })
        {
            Shorn(town, fold);
            town.World.Set(fold, FlockOf(town, fold) with { Fleece = 0, DrankAt = -2 * Day });
            town.WaitUntil(Calendar.TicksPerSeason);
        }
        Assert.InRange(FlockOf(dry.Town, dry.Fold).Fleece, 1, FlockOf(wet.Town, wet.Fold).Fleece * 4 / 5);
    }

    [Fact]
    public void Each_sheep_gives_wool_once_in_a_spring()
    {
        var (town, fold, _) = Pasture(River);
        town.Until(() => town.World.Has<Flock>(fold), 100);
        town.World.Set(fold, FlockOf(town, fold) with { Fleece = Flocks.FullFleece });
        town.WaitUntil(Calendar.TicksPerSeason);
        Assert.Equal(36, town.Total(Good.Wool));
        town.WaitUntil(Calendar.TicksPerYear);
        Assert.Equal(36, town.Total(Good.Wool));
        // The next spring. A carrier must empty the fold before.
        town.World.Set(fold, Stock.Empty);
        town.WaitUntil(Calendar.TicksPerYear + Day);
        Assert.Equal(36, town.Total(Good.Wool));
    }

    [Fact]
    public void A_flock_with_no_shepherd_goes_home_alone()
    {
        var (town, fold, shepherd) = Pasture();
        Shorn(town, fold);
        town.Until(() => !Flocks.IsHome(town.World, fold), 500);
        town.Run(400);
        town.World.Destroy(shepherd);
        town.WaitUntil(Clock.NightStart);
        Assert.True(Flocks.IsHome(town.World, fold));
        town.WaitUntil(Calendar.TicksPerSeason + 2_000);
        Assert.True(Flocks.IsHome(town.World, fold));
    }

    [Fact]
    public void The_sheep_follow_a_shepherd_whom_the_player_leads()
    {
        var (town, fold, shepherd) = Pasture();
        Shorn(town, fold);
        town.World.Set(shepherd, new Controlled());
        town.World.Remove<Doing>(shepherd);
        town.World.Remove<Errand>(shepherd);
        town.Do(shepherd, Act.WalkTo(fold));
        town.Do(shepherd, Act.WalkTo(SmallTown.At(31, 50)));
        town.Run(60);
        Assert.False(Flocks.IsHome(town.World, fold));
        Assert.True(Reach.Near(FlockOf(town, fold).At, SmallTown.At(31, 50), Flocks.Call));
    }

    [Fact]
    public void A_flock_never_grazes_on_the_land_of_another_city()
    {
        var (town, fold, _) = Pasture();
        var other = town.World.Create();
        town.World.Set(other, new Terra.Sim.Cities.City("Other", SmallTown.At(10, 10)));
        var store = town.Building(BuildingType.Store, 28, 44);
        town.World.Set(store, new Terra.Sim.Cities.Owner(other.Id));
        Shorn(town, fold);
        var land = new Terra.Sim.Borders.Territory();
        Assert.Equal(other.Id, land.At(town.World, new(30, 52)));
        var stops = 0;
        for (var i = 0; i < Clock.NightStart / 10; i++)
        {
            town.Run(10);
            var flock = FlockOf(town, fold);
            stops += flock.Stop is null ? 0 : 1;
            Assert.NotEqual(other.Id, flock.Stop is { } stop ? land.At(town.World, Cell.Of(stop)) : null);
        }
        Assert.True(stops > 0);
    }

    [Fact]
    public void The_weaver_makes_clothes_from_the_wool_of_the_fold()
    {
        var (town, fold, _) = Pasture();
        town.World.Set(fold, new Stock(Amounts.Of((Good.Wool, 4))));
        var weaver = town.Building(BuildingType.Weaver, 40, 28);
        town.World.Set(town.Person(42, 38), new Job(weaver.Id, true));
        town.WaitUntil(Calendar.TicksPerSeason);
        Assert.True(town.Total(Good.Clothes) + town.World.All<Terra.Sim.Living.Garment>().Count >= 4);
    }

    [Fact]
    public void A_fold_with_no_free_grass_near_it_says_so()
    {
        var (bare, fold, _) = Pasture((_, _) => Ground.Sand);
        Shorn(bare, fold);
        bare.Run(300);
        Assert.True(Flocks.HasNoGrass(bare.World, fold));
        var (green, other, _) = Pasture();
        Shorn(green, other);
        green.Run(300);
        Assert.False(Flocks.HasNoGrass(green.World, other));
    }

    [Fact]
    public void A_led_shepherd_who_comes_home_can_shear()
    {
        var (town, fold, shepherd) = Pasture();
        town.World.Set(shepherd, new Controlled());
        town.Run(60);
        town.World.Set(shepherd, SmallTown.At(30, 55));
        town.Do(shepherd, Act.WalkTo(fold));
        town.Do(shepherd, new Act(Deed.Enter, fold.Id));
        Assert.Equal(Refusal.None, ActionRules.Check(town.World, shepherd, new Act(Deed.Shear, fold.Id)));
    }

    [Fact]
    public void Grass_behind_a_long_way_around_the_river_is_not_near()
    {
        // The only ford is far in the south.
        var town = new SmallTown(200, (c, r) => c is 39 or 40 && (r is < 180 or > 190) ? Ground.River : Ground.Grass);
        var fold = town.Building(BuildingType.Sheepfold, 30, 28);
        town.World.Set(town.Person(32, 38), new Job(fold.Id, true));
        Shorn(town, fold);
        for (var day = 0; day < 2; day++)
        {
            town.Until(() =>
            {
                Assert.True(FlockOf(town, fold).Stop is not { } stop || Cell.Of(stop).C < 40);
                return town.World.Now >= (day * Day) + Clock.NightStart;
            }, Day);
            Assert.True(Flocks.IsHome(town.World, fold));
        }
    }

    [Fact]
    public void In_the_morning_the_sheep_wait_for_the_shepherd_at_home()
    {
        var (town, fold, shepherd) = Pasture();
        Shorn(town, fold);
        town.WaitUntil(Clock.NightStart);
        Assert.Null(FlockOf(town, fold).Stop);

        // The shepherd is beside the fold in the morning, but has not come for them yet.
        town.World.Remove<Job>(shepherd);
        town.WaitUntil(Calendar.TicksPerSeason + 300);
        Assert.True(Flocks.IsHome(town.World, fold));
    }

    [Fact]
    public void Nobody_leads_the_sheep_of_a_fold_that_is_taken_down()
    {
        var (town, fold, shepherd) = Pasture();
        Shorn(town, fold);
        town.Until(() => town.World.TryGet<Doing>(shepherd, out var doing) && doing.Act.Deed == Deed.Herd, 1_500);
        town.World.Set(fold, new Demolition(town.World.Now, null));
        town.Run(Flocks.WatchTicks + 50);
        Assert.False(town.World.TryGet<Errand>(shepherd, out var errand) && errand.Kind == ErrandKind.Herd);
        Assert.Equal(Refusal.NotReady, ActionRules.Check(town.World, shepherd, new Act(Deed.Herd, fold.Id)));
    }

    [Fact]
    public void A_shepherd_on_a_road_does_not_lose_the_flock_and_leads_it_into_the_fold()
    {
        var town = new SmallTown(200);
        var fold = town.Building(BuildingType.Sheepfold, 28, 28);
        var shepherd = town.Person(30, 38);
        town.World.Set(shepherd, new Job(fold.Id, true));
        Shorn(town, fold);
        for (var r = 38; r < 170; r++)
        {
            town.Building(BuildingType.Road, 31, r);
        }
        town.World.Set(shepherd, new Controlled());
        town.World.Remove<Doing>(shepherd);
        town.World.Remove<Errand>(shepherd);
        town.Do(shepherd, Act.WalkTo(fold));
        town.Do(shepherd, Act.WalkTo(SmallTown.At(31, 168)), 3_000);
        Assert.True(Reach.Near(FlockOf(town, fold).At, town.World.Get<Position>(shepherd), Flocks.Call));
        town.Do(shepherd, Act.WalkTo(fold), 3_000);
        town.Run(200);
        Assert.True(Flocks.IsTimeToGraze(town.World.Now));
        Assert.True(Flocks.IsHome(town.World, fold));
    }
}
