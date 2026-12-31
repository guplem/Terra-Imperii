using Terra.Play.Tutorial;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Tutorial;

/// <summary>Each lesson begins at its moment, ends with its action, and never comes when the action was done before.</summary>
public sealed class TutorTests
{
    private const double Quiet = Tutor.QuietSeconds + 1;

    private readonly SmallTown _town = new();
    private readonly LessonMemory _memory = new();
    private readonly Entity _person;
    private readonly Entity _store;
    private Tutor _tutor;
    private LessonMoment _now;

    public TutorTests()
    {
        _store = _town.Building(BuildingType.Store, 10, 10);
        _person = _town.Person(20, 20);
        _tutor = new(_memory);
        _now = new(_town.World, _town.World, []);

        // The buildings of the start are no news, and nothing shows yet.
        _tutor.Look(_now with { HasRoom = false }, 0);
    }

    private string? Current => _tutor.Current?.Name;

    // All others are known, so only this one can come.
    private void Only(params string[] names)
    {
        foreach (var row in LessonRows.All.Where(row => !names.Contains(row.Name)))
        {
            _memory.Know(row.Name);
        }
    }

    private string? Look(double seconds = Quiet)
    {
        _tutor.Look(_now, seconds);
        return Current;
    }

    private void Select(params Entity[] things) => _now = _now with { Selected = [.. things.Select(thing => thing.Id)] };

    // The order ends the lesson. A player who gave it before the lesson never sees it.
    private void EndsWith(string name, Order wrong, Order right)
    {
        Assert.Equal(name, Look());
        _tutor.Gave(_town.World, [wrong]);
        Assert.Equal(name, Current);
        _tutor.Gave(_town.World, [right]);
        Assert.Null(Current);
        Assert.Null(Look());
        _memory.Forget();
        Only(name);
        _tutor.Gave(_town.World, [right]);
        Assert.Null(Look());
    }

    [Fact]
    public void A_new_game_begins_with_the_camera_then_a_person_then_the_first_goods()
    {
        Assert.Equal("Camera", Look(1));
        _now = _now with { HasMoved = true };
        Assert.Equal("Choose", Look(0));
        Select(_store);
        Assert.Equal("Choose", Look(0));
        Select(_person);
        _town.Tree(30, 30);
        Assert.Equal("Tree", Look(1));

        // Greens are ripe in spring, and the store takes them.
        _town.Wild(WildType.Greens, 24, 24);
        Assert.Equal("Food", Look(1));
        Assert.Contains("wild plants", _tutor.Words(Texts.Load("en")), StringComparison.Ordinal);
        _tutor.Gave(_town.World, [new Send(_person.Id, new(ErrandKind.Drink, 1))]);
        Assert.Equal("Food", Current);
        _tutor.Gave(_town.World, [new Send(_person.Id, new(ErrandKind.Gather, 1))]);
        Assert.Null(Look(1));
        Assert.True(_memory.Knows("Tree"));
    }

    [Fact]
    public void Food_that_no_store_takes_is_no_lesson()
    {
        Only("Food", "Tree");
        _town.World.Remove<Building>(_store);
        _town.Wild(WildType.Greens, 24, 24);
        _town.Tree(30, 30);
        Assert.Equal("Tree", Look());
        _tutor.Gave(_town.World, [new Send(_person.Id, new(ErrandKind.Chop, 1))]);
        Assert.Null(Look());
        Assert.True(_memory.Knows("Food"));
    }

    [Fact]
    public void With_the_goods_for_a_hut_the_player_learns_to_build_and_then_to_stop_the_time()
    {
        Only("Build", "Pause");
        Assert.Null(Look());
        _town.World.Set(_store, new Stock(BuildingKinds.Of(BuildingType.Hut, Civilization.Rome).Cost));
        Assert.Equal("Build", Look());
        _tutor.Gave(_town.World, [new PlaceBuilding(BuildingType.Hut, 30, 30, 0)]);
        Assert.Null(Look());
        _town.Site(BuildingType.Hut, 30, 30);

        // Nobody can stop the time of a shared city.
        _now = _now with { CanPause = false };
        Assert.Null(Look());
        _now = _now with { CanPause = true };
        Assert.Equal("Pause", Look());
        _now = _now with { IsPaused = true };
        Assert.Null(Look(0));
    }

    [Fact]
    public void A_new_workplace_teaches_to_give_work_and_an_old_one_only_when_it_is_selected()
    {
        Only("Work");
        var mill = _town.Building(BuildingType.Mill, 30, 30);
        _town.World.Set(_person, new Job(mill.Id));
        Assert.Equal("Work", Look());

        // The same town, loaded.
        _tutor = new(_memory);
        Assert.Null(Look());
        Select(mill);
        Assert.Equal("Work", Look());
        var site = _town.Site(BuildingType.Hut, 40, 40);
        EndsWith("Work", new AssignJob(_person.Id, site.Id), new AssignJob(_person.Id, mill.Id));
    }

    [Fact]
    public void Who_stays_because_of_the_player_can_go_again()
    {
        Only("Work", "Release");
        var mill = _town.Building(BuildingType.Mill, 30, 30);
        _tutor.Gave(_town.World, [new AssignJob(_person.Id, mill.Id)]);
        _town.World.Set(_person, new Job(mill.Id, true));
        Select(_person);
        Assert.Null(Look());
        Assert.Equal("Release", Look());
        Select();
        Assert.Null(Look());
        Select(_person);
        EndsWith("Release", new FixJob(_person.Id, true), new FixJob(_person.Id, false));
    }

    [Fact]
    public void A_workplace_with_nobody_teaches_the_priority()
    {
        Only("Priority");
        var camp = _town.Building(BuildingType.WoodCamp, 30, 30);
        _town.Tree(34, 34);
        Assert.True(ImportanceWords.LacksPeople(_town.World, camp));

        // Somebody comes to a new place by the next hiring, so an empty minute must pass first. The time stands still here.
        Assert.Null(Look());
        Assert.Null(Look());
        _town.WaitUntil(LessonRows.LongEmpty);
        EndsWith("Priority", new CancelSite(1), new ChooseImportance(BuildingType.WoodCamp, Importance.High));
    }

    [Fact]
    public void A_store_with_goods_teaches_its_numbers()
    {
        Only("Shelf");
        Select(_store);
        Assert.Null(Look());
        _town.World.Set(_store, new Stock(Amounts.Of((Good.Wood, 5))));
        Select();
        Assert.Null(Look());
        Select(_store);
        EndsWith("Shelf", new SellHere(_store.Id, true), new FixShelf(_store.Id, Good.Wood, 1, 9));
    }

    [Fact]
    public void A_soldier_is_made_then_moved_and_then_goes_home()
    {
        Only("Soldier", "March", "Civilian");
        _town.Building(BuildingType.TrainingClearing, 30, 30);
        Assert.Null(Look());
        _town.Building(BuildingType.TrainingClearing, 40, 30, 0, (Good.Spear, 2));
        var guard = new StartDuty(_person.Id, DutyKind.Defend, 0, new([new Cell(20, 20)]));
        Assert.Equal("Soldier", Look());
        _tutor.Gave(_town.World, [guard]);
        Assert.Null(Look());

        // The way to a spear is short, so the lesson waits for it.
        _town.World.Set(_person, new Duty(DutyKind.Defend, 0, guard.Route, 0, 0, 0));
        Assert.Null(Look());
        _town.World.Set(_person, _town.World.Get<Sim.Citizens.Hands>(_person) with { Load = Good.Spear, Amount = 1 });
        Assert.Equal("March", Look());
        _tutor.Gave(_town.World, [guard]);
        Assert.Equal("March", Current);
        _tutor.Gave(_town.World, [guard with { Kind = DutyKind.Advance }]);
        EndsWith("Civilian", guard, new EndDuty(_person.Id));
    }

    [Fact]
    public void Enemies_put_each_other_lesson_away_and_teach_to_fight()
    {
        Only("Pause", "Fight");
        _town.Site(BuildingType.Hut, 30, 30);
        Assert.Equal("Pause", Look());
        _town.World.Set(_town.World.Create(), new Raid(9, Ownership.FirstCity, 0, RaidStage.March, 0));
        Assert.Null(Look());
        _town.World.Set(_person, new Duty(DutyKind.Defend, 0, new([new Cell(20, 20)]), 0, 0, 0));
        // They are still far away, so nobody can click one.
        Assert.Null(Look());
        _now = _now with { SeesEnemy = true };
        Assert.Equal("Fight", Look());
        _tutor.Gave(_town.World, [new StartDuty(_person.Id, DutyKind.Attack, 7, new([]))]);
        Assert.Null(Look());
        _town.World.Remove<Raid>(_town.World.All<Raid>()[0].Entity);
        _now = _now with { SeesEnemy = false };
        Assert.Equal("Pause", Look());
    }

    [Fact]
    public void Nobody_teaches_while_somebody_starves_except_how_to_find_food()
    {
        Only("Food", "Pause");
        _town.Site(BuildingType.Hut, 30, 30);
        _town.World.Set(_person, Needs.Fresh with { Food = 0 });
        Assert.Null(Look());
        _town.Wild(WildType.Greens, 24, 24);
        Assert.Equal("Food", Look());
        _town.World.Set(_person, Needs.Fresh);
        _memory.Know("Food");
        Assert.Null(Look(0));
        Assert.Equal("Pause", Look());
    }

    [Fact]
    public void A_school_a_chest_and_a_square_each_teach_one_click()
    {
        var world = _town.World;
        Only("School");
        KnowledgeSystem.Begin(world);
        _town.Building(BuildingType.School, 30, 30);
        EndsWith("School", new Study(null), new Study(Statistic.TreesCut));

        _memory.Forget();
        Only("Chest");
        Assert.Null(Look());
        CoinRules.Allow(world);
        var (chest, coins) = world.All<Chest>()[0];
        world.Set(chest, coins with { PaySince = 0 });
        Assert.Equal("Chest", Look());
        _now = _now with { IsChestOpen = true };
        Assert.Null(Look(0));
    }

    [Fact]
    public void A_square_teaches_to_deal_only_with_a_known_neighbor()
    {
        var (town, _, _, _) = Neighbors.Two([], [], squares: false);
        Only("Deal");
        _tutor = new(_memory);
        _now = new(town.World, town.World, []);
        Assert.Null(Look());
        town.Building(BuildingType.Square, 20, 30);
        Assert.Equal("Deal", Look());
        _now = _now with { IsDealOpen = true };
        Assert.Null(Look(0));
        _memory.Forget();
        Only("Deal");

        // A neighbor that nobody met has no button in the panel of the square.
        var (unmet, _, _, _) = Neighbors.Two([], [], squares: false);
        Sights.Begin(unmet.World, new(false, true));
        _tutor = new(_memory);
        _now = new(unmet.World, unmet.World, []);
        Look();
        unmet.Building(BuildingType.Square, 20, 30);
        Assert.Null(Look());
        _tutor = new(_memory);
        _now = new(_town.World, _town.World, []);
        Look();
        _town.Building(BuildingType.Square, 30, 30);
        Assert.Null(Look());
    }

    [Fact]
    public void Inside_a_person_only_the_lesson_about_it_shows()
    {
        Only("Pause", "Lead");
        _town.Site(BuildingType.Hut, 30, 30);
        _now = _now with { IsLeading = true };
        Assert.Equal("Lead", Look());
        _now = _now with { HasWalked = true };
        Assert.Null(Look(0));
        Assert.Null(Look());
        _now = _now with { IsLeading = false };
        Assert.Equal("Pause", Look());
    }

    [Fact]
    public void Between_two_lessons_is_a_quiet_minute_and_the_open_panel_goes_first()
    {
        Only("Pause", "Shelf", "Work");
        _town.Site(BuildingType.Hut, 30, 30);
        _town.World.Set(_person, new Job(_town.Building(BuildingType.Mill, 40, 40).Id));
        _town.World.Set(_store, new Stock(Amounts.Of((Good.Wood, 5))));
        Assert.Equal("Pause", Look());
        _memory.Meet("Camera");
        _tutor.PutAway();
        Select(_store);
        Assert.Null(Look(Tutor.QuietSeconds / 2));
        Assert.Equal("Shelf", Look(Tutor.QuietSeconds));

        // A page of the city lies there, so nothing new begins, and the lesson waits.
        _now = _now with { HasRoom = false };
        _memory.Know("Shelf");
        Assert.Null(Look());
        Assert.Null(Look());
        _now = _now with { HasRoom = true };
        Assert.Equal("Work", Look());
    }

    [Fact]
    public void Who_can_play_puts_all_away_and_can_ask_for_them_again()
    {
        string[] written = [];
        var memory = new LessonMemory("", "", (known, met) => written = [known, met]);
        _tutor = new(memory);
        Assert.Equal("Camera", Look());
        Assert.True(_tutor.IsFirst);
        _tutor.PutAway();
        Assert.All(LessonRows.All, row => Assert.True(memory.Knows(row.Name)));
        Assert.Null(Look());

        // Only the lessons that the player met are in the list of the menu. A second game knows the same.
        Assert.Equal(["Camera"], memory.Met.Select(row => row.Name));
        var second = new LessonMemory(written[0], written[1]);
        Assert.Equal(["Camera"], second.Met.Select(row => row.Name));
        _tutor = new(second);
        Assert.Null(Look());
        second.Forget();
        Assert.Equal("Camera", Look());
        Assert.Equal(["Camera"], second.Met.Select(row => row.Name));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_lesson_has_a_name_and_words_for_each_moment(string language)
    {
        var texts = Texts.Load(language);
        foreach (var row in LessonRows.All)
        {
            Assert.DoesNotContain("tutorial.", LessonRows.Title(texts, row), StringComparison.Ordinal);
            Assert.DoesNotContain("tutorial.", LessonRows.Again(texts, row), StringComparison.Ordinal);
            Assert.DoesNotContain("{0}", LessonRows.Again(texts, row), StringComparison.Ordinal);
        }
    }
}
