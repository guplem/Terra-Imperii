using System.Runtime.CompilerServices;
using Terra.Sim.Achievements;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Moods;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Achievements;

public sealed class AchievementTests
{
    private static World Empty() => new(1, [new AchievementSystem()]);

    private static Entity Person(World world, Mood? mood = null)
    {
        var person = world.Create();
        world.Set(person, new Citizen(Sex.Female, 0, 50, 50, 50));
        world.Set(person, Needs());
        world.Set(person, mood ?? Mood.Neutral);
        return person;
    }

    private static Terra.Sim.Living.Needs Needs() => Terra.Sim.Living.Needs.Fresh;

    private static Entity Building(World world, BuildingType type)
    {
        var building = world.Create();
        world.Set(building, new Building(type, 0, 0, 0));
        world.Set(building, Stock.Empty);
        return building;
    }

    private static void Work(World world, BuildingType type) => world.Set(Person(world), new Job(Building(world, type).Id, false));

    private static void Look(World world)
    {
        for (var i = 0; i < AchievementSystem.Interval; i++)
        {
            world.Tick();
        }
    }

    private static Progress Of(World world, Achievement achievement) => AchievementKinds.Of(achievement).Look(world);

    [Fact]
    public void The_table_has_one_row_for_each_achievement_and_six_to_eight_in_each_branch()
    {
        Assert.Equal(Enum.GetValues<Achievement>(), AchievementKinds.All.Select(kind => kind.Achievement));
        Assert.All(Enum.GetValues<Branch>(), branch => Assert.InRange(AchievementKinds.Of(branch).Count(), 6, 8));
    }

    [Fact]
    public void An_achievement_stays_when_the_city_loses_what_it_was_for()
    {
        var world = Empty();
        Person(world);
        Look(world);
        Assert.Empty(world.All<Earned>());
        Work(world, BuildingType.WoodCamp);
        Look(world);
        var earned = Assert.Single(world.All<Earned>()).Component;
        Assert.Equal(Achievement.FirstCamp, earned.Achievement);
        world.Destroy(world.All<Building>()[0].Entity);
        Look(world);
        Assert.Equal(earned, Assert.Single(world.All<Earned>()).Component);
        Assert.Equal(new Progress(0, 1), Of(world, Achievement.FirstCamp));
    }

    [Fact]
    public void A_city_with_nobody_gets_nothing()
    {
        var world = Empty();
        world.Set(world.Create(), new CityLog(1, 0, 0, 0, 0, 0, 0));
        Look(world);
        Assert.Empty(world.All<Earned>());
    }

    [Fact]
    public void The_last_achievement_of_a_branch_is_the_win_and_the_city_goes_on()
    {
        var world = Empty();
        Person(world);
        foreach (var kind in AchievementKinds.Of(Branch.Crafts).Where(kind => kind.Achievement != Achievement.FirstCamp))
        {
            world.Set(world.Create(), new Earned(kind.Achievement, 5));
        }
        Look(world);
        Assert.Empty(world.All<Won>());
        Work(world, BuildingType.WoodCamp);
        Look(world);
        var won = Assert.Single(world.All<Won>()).Component;
        Assert.Equal(Branch.Crafts, won.Branch);
        Look(world);
        Assert.Equal(won, Assert.Single(world.All<Won>()).Component);
    }

    [Fact]
    public void The_safe_year_begins_again_after_a_death_that_good_care_prevents()
    {
        var world = Empty();
        Person(world);
        void Wait(int days)
        {
            for (var i = 0; i < days * Day; i++)
            {
                world.Tick();
            }
        }
        Wait(3);
        CityLog.Change(world, Ownership.FirstCity, log => log with { DiedOfAge = 1 });
        Look(world);
        Assert.Equal(3, Of(world, Achievement.SafeYear).Has);
        CityLog.Change(world, Ownership.FirstCity, log => log with { DiedOfCold = 1 });
        Look(world);
        Assert.Equal(new Progress(0, 4), Of(world, Achievement.SafeYear));
        Wait(3);
        Assert.False(Earned.Has(world, Achievement.SafeYear));
        Wait(1);
        Look(world);
        Assert.True(Earned.Has(world, Achievement.SafeYear));
    }

    [Fact]
    public void People_who_leave_do_not_count()
    {
        var world = Empty();
        var people = Enumerable.Range(0, 30).Select(_ => Person(world, new(30, MoodReasons.None))).ToArray();
        Assert.Equal((new Progress(30, 30), new Progress(30, 30)), (Of(world, Achievement.Village), Of(world, Achievement.HappyPeople)));
        world.Set(people[0], new Leaving(new(0, 0), 0));
        world.Set(people[1], new Mood(29, MoodReasons.None));
        Assert.Equal((new Progress(29, 30), new Progress(28, 30)), (Of(world, Achievement.Village), Of(world, Achievement.HappyPeople)));
    }

    [Fact]
    public void Three_generations_must_live_in_the_city()
    {
        var world = Empty();
        var (old, parent, child) = (Person(world), Person(world), Person(world));
        world.Set(child, new Family(0, parent.Id, 0));
        Assert.Equal(0, Of(world, Achievement.Grandparent).Has);
        world.Set(parent, new Family(0, 0, old.Id));
        Assert.Equal(1, Of(world, Achievement.Grandparent).Has);
        world.Destroy(old);
        Assert.Equal(0, Of(world, Achievement.Grandparent).Has);
    }

    [Fact]
    public void A_workplace_counts_only_when_it_is_ready_and_somebody_works_there()
    {
        var world = Empty();
        Building(world, BuildingType.Farm);
        Work(world, BuildingType.Mill);
        Work(world, BuildingType.Mill);
        Work(world, BuildingType.Bakery);
        Assert.Equal(new Progress(2, 3), Of(world, Achievement.OwnBread));
        Assert.Equal(new Progress(2, 14), Of(world, Achievement.AllCrafts));
        foreach (var (entity, _) in world.All<Building>())
        {
            world.Set(entity, new Site(0));
        }
        Assert.Equal(0, Of(world, Achievement.OwnBread).Has);
    }

    [Fact]
    public void A_master_needs_much_practice_in_one_work()
    {
        var world = Empty();
        var person = Person(world);
        world.Set(person, Skills.None.After(Skill.Woodcutting, 6_000).After(Skill.Quarrying, 6_000));
        Assert.Equal(new Progress(50, 80), Of(world, Achievement.Master));
        world.Set(person, Skills.None.After(Skill.Baking, 24_000));
        Assert.True(Of(world, Achievement.Master).IsDone);
    }

    [Fact]
    public void A_city_of_brick_has_no_hut()
    {
        var world = Empty();
        for (var i = 0; i < 10; i++)
        {
            Building(world, BuildingType.BrickHouse);
        }
        Assert.True(Of(world, Achievement.CityOfBrick).IsDone);
        var hut = Building(world, BuildingType.Hut);
        Assert.Equal(new Progress(10, 11), Of(world, Achievement.CityOfBrick));

        // The player can take back the order to demolish it.
        world.Set(hut, new Demolition(0, null));
        Assert.Equal(new Progress(10, 11), Of(world, Achievement.CityOfBrick));
        world.Destroy(hut);
        Assert.True(Of(world, Achievement.CityOfBrick).IsDone);
    }

    [Fact]
    public void Only_a_home_beside_the_water_counts_for_fresh_water()
    {
        var world = Empty();
        foreach (var metres in (int[])[10, 60, 61, int.MaxValue])
        {
            world.Set(world.Create(), new Household(3, false, metres, false, false));
        }
        Assert.Equal(new Progress(2, 4), Of(world, Achievement.FreshWater));
    }

    [Fact]
    public void Homes_with_a_good_life_and_full_stores_count()
    {
        var (town, _) = Hamlet(1, 1, (Good.Grain, 80));
        town.Run(AchievementSystem.Interval);
        Assert.True(Earned.Has(town.World, Achievement.FullStores));
        foreach (var isWhole in (bool[])[true, false])
        {
            town.World.Set(town.World.Create(), new Household(3, false, 10, true, isWhole));
        }
        Assert.Equal(new Progress(1, 5), Of(town.World, Achievement.GoodLife));
    }

    // Two homes and a store with this wood, and nobody who burns it.
    private static (World World, Entity Store) Homes(int logs)
    {
        var world = Empty();
        Person(world);
        for (var i = 0; i < 2; i++)
        {
            world.Set(Building(world, BuildingType.Hut), new Household(3, false, 1000, false, false));
        }
        var store = Building(world, BuildingType.Store);
        world.Set(store, new Stock(Amounts.Of((Good.Wood, logs))));
        return (world, store);
    }

    private static void WaitUntil(World world, long tick)
    {
        while (world.Now < tick)
        {
            world.Tick();
        }
    }

    // The third autumn counts as well as the first one, so a hard year never closes the branch.
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void The_wood_for_the_winter_counts_in_each_autumn_and_never_the_logs_that_a_site_still_takes(int year)
    {
        var (world, store) = Homes(0);
        var autumn = ((year - 1) * Calendar.TicksPerYear) + ((long)Season.Autumn * Calendar.TicksPerYear / 4);
        WaitUntil(world, autumn - 1);
        world.Set(store, new Stock(Amounts.Of((Good.Wood, 30))));
        var need = Pantry.MissingWinterLogs(world) + Pantry.SafeLogs(world);

        // All of it is there, but only the autumn prepares the winter.
        Assert.Equal(new Progress(30, need, false), Of(world, Achievement.WinterWood));
        Assert.False(Earned.Has(world, Achievement.WinterWood));
        var site = Building(world, BuildingType.WoodCamp);
        world.Set(site, new Site(0));
        world.Set(store, new Stock(Amounts.Of((Good.Wood, 10))));
        WaitUntil(world, autumn);
        Look(world);
        Assert.False(Earned.Has(world, Achievement.WinterWood));

        // The number is the one of the notice.
        var (has, needs, isTime) = Of(world, Achievement.WinterWood);
        Assert.Equal((Pantry.MissingWinterLogs(world), true), (needs - has, isTime));
        world.Destroy(site);
        Look(world);
        Assert.True(Earned.Has(world, Achievement.WinterWood));
        world.Set(store, Stock.Empty);
        Look(world);
        Assert.True(Earned.Has(world, Achievement.WinterWood));
    }

    // In winter the homes need less each hour, so on its last evening each city would have enough.
    [Fact]
    public void The_wood_that_is_left_in_winter_brings_nothing()
    {
        var (world, _) = Homes(5);
        WaitUntil(world, Calendar.TicksPerYear - 1);
        Assert.True(Pantry.MissingWinterLogs(world) <= 0);
        Assert.Equal(new Progress(5, Pantry.WholeWinter(2), false), Of(world, Achievement.WinterWood));
        Assert.False(Earned.Has(world, Achievement.WinterWood));
    }

    [Fact]
    public void A_city_with_no_home_has_no_winter_to_prepare_for()
    {
        var (town, _) = Hamlet(0, 1, (Good.Wood, 40));
        town.WaitUntil((long)Season.Autumn * Calendar.TicksPerYear / 4);
        var wood = Of(town.World, Achievement.WinterWood);
        Assert.False(wood.IsDone);
        Assert.True(wood.Needs > 0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void The_first_school_needs_a_teacher_and_can_come_in_each_year(int year)
    {
        var world = Empty();
        Person(world);
        while (world.Now < year * Calendar.TicksPerYear)
        {
            world.Tick();
        }
        var school = Building(world, BuildingType.School);
        Look(world);
        Assert.False(Earned.Has(world, Achievement.FirstSchool));
        var teacher = Person(world);
        world.Set(teacher, new Job(school.Id, false));
        world.Set(school, new Site(0));
        Look(world);
        Assert.False(Earned.Has(world, Achievement.FirstSchool));
        world.Remove<Site>(school);
        Look(world);
        Assert.True(Earned.Has(world, Achievement.FirstSchool));
        world.Destroy(school);
        Look(world);
        Assert.True(Earned.Has(world, Achievement.FirstSchool));
    }

    // A game from before an achievement keeps its win, and the branch with no win waits for the new one too.
    [Fact]
    public void An_old_win_stays_and_a_branch_with_no_win_needs_the_new_achievements()
    {
        var world = Empty();
        Person(world);
        foreach (var kind in AchievementKinds.All.Where(kind => kind.Achievement is not (Achievement.WinterWood or Achievement.FirstSchool)))
        {
            world.Set(world.Create(), new Earned(kind.Achievement, 5));
        }
        var old = new Won(Branch.Welfare, 5);
        world.Set(world.Create(), old);
        Look(world);
        Assert.Equal([old, new Won(Branch.Families, world.All<Won>()[1].Component.At)], world.All<Won>().Select(item => item.Component));
    }

    // The file has format 1, which the game wrote before there were achievements.
    [Fact]
    public void An_old_city_gets_all_that_it_deserves_at_one_look()
    {
        var file = File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(Here())!, "../Saves/format-1-town.terra"));
        var world = SaveFile.Read(file, GameRules.Systems());
        Assert.Empty(world.All<Earned>());
        CityLog.Change(world, Ownership.FirstCity, log => log with { Born = 3, Arrived = 9 });
        Look(world);
        var earned = world.All<Earned>().Select(item => item.Component).ToArray();
        Assert.Equal([Achievement.FirstChild, Achievement.Newcomers], earned.Select(item => item.Achievement).Order());
        Assert.Single(earned.Select(item => item.At).Distinct());
    }

    // The neighbor has the same rules, and it can be the larger city.
    [Fact]
    public void The_city_of_a_neighbor_earns_nothing_for_the_player()
    {
        var world = NewGame.Create(GameChoices.Land(12), []);
        var before = AchievementKinds.All.Select(kind => kind.Look(world)).ToArray();
        var city = world.Create();
        world.Set(city, new City("Gabii", new(0, 0)));
        Entity Their(Entity thing)
        {
            world.Set(thing, new Owner(city.Id));
            return thing;
        }
        foreach (var type in Enum.GetValues<BuildingType>())
        {
            for (var i = 0; i < 60; i++)
            {
                var place = Their(Building(world, type));
                var person = Their(Person(world, new Mood(100, MoodReasons.None)));
                world.Set(person, new Job(place.Id, false));
                world.Set(person, new Resident(place.Id));
                world.Set(person, Skills.None.After(Skill.Woodcutting, 24_000));
                world.Set(place, new Household(3, false, 10, true, true));
            }
        }
        var (mother, child, grandchild) = (Their(Person(world)), Their(Person(world)), Their(Person(world)));
        world.Set(child, new Family(0, mother.Id, 0));
        world.Set(grandchild, new Family(0, child.Id, 0));
        Assert.Equal(before, AchievementKinds.All.Select(kind => kind.Look(world)));
    }

    // Normal play: a player who only builds what the first goals ask for.
    [Fact]
    public void A_new_village_reaches_its_first_three_achievements_with_normal_play()
    {
        var world = NewGame.Create(GameChoices.Land(12), GameRules.Systems());
        var start = Cell.Of(world.All<Land>()[0].Component.Start);
        foreach (var type in (BuildingType[])[BuildingType.ChoppingPlace, BuildingType.DugWell, BuildingType.Hut, BuildingType.Mill, BuildingType.ClayPit, BuildingType.Oven])
        {
            OrderSystem.Give(world, type == BuildingType.ClayPit ? OnClay(world) : Near(world, start, type));
            world.Tick();
        }
        Achievement[] first = [Achievement.FirstCamp, Achievement.FreshWater, Achievement.OwnBread];
        for (var i = 0; i < 2 * Day && !first.All(achievement => Earned.Has(world, achievement)); i++)
        {
            world.Tick();
        }
        Assert.All(first, achievement => Assert.True(Earned.Has(world, achievement), $"{achievement}"));
    }

    // The nearest place in growing squares around the middle of the village.
    private static PlaceBuilding Near(World world, Cell start, BuildingType type) =>
        Enumerable.Range(6, 60).SelectMany(ring => Enumerable.Range(-ring, (2 * ring) + 1)
                .SelectMany(along => (Cell[])[new(start.C + along, start.R + ring), new(start.C + ring, start.R + along), new(start.C - ring, start.R + along)]))
            .Where(cell => Placement.Check(world, new(type, cell.C, cell.R, 0), Ownership.FirstCity) == Refusal.None)
            .Select(cell => new PlaceBuilding(type, cell.C, cell.R, 0)).First();

    // The place on red ground with the shortest walk.
    private static PlaceBuilding OnClay(World world)
    {
        var steps = Lands.Steps(world.All<Land>()[0].Component);
        var pit = world.All<Deposit>().Where(zone => zone.Component.Good == Good.Clay)
            .SelectMany(zone => Lands.Fits(world, BuildingType.ClayPit, zone.Component.Zone, steps)).MinBy(place => steps[place.Entrance.C, place.Entrance.R])!;
        return new(BuildingType.ClayPit, pit.Column, pit.Row, pit.Turn);
    }

    private static string Here([CallerFilePath] string here = "") => here;
}
