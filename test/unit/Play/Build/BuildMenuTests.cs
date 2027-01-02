using Terra.Play.Build;
using Terra.Play.Civilizations;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Tests.Civilizations;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Build;

/// <summary>The types at the side, the stages at the top, and what stands on each page.</summary>
public sealed class BuildMenuTests
{
    private const int Village = 0;
    private const int Town = 1;
    private const int City = 2;

    private static World Of(Civilization people = Civilization.Rome, bool hasClay = true)
    {
        var town = new SmallTown();
        if (hasClay)
        {
            town.Deposit(1, 100, Good.Clay);
            town.Deposit(2, 100, Good.Ore);
        }
        Culture.Settle(town.World, people);
        town.Run(1);
        return town.World;
    }

    private static string Page(World world, MenuType type, int stage) =>
        string.Join(' ', BuildMenu.Shown(world, type, stage).Select(entry => $"{entry.Key}:{entry.Design.People}{entry.Design.Type}"));

    private static IEnumerable<(MenuType Type, int Stage)> Pages(World world) =>
        Enum.GetValues<MenuType>().SelectMany(type => Enumerable.Range(0, Culture.PeopleOf(world).Stages.Count).Select(stage => (type, stage)));

    [Theory]
    [InlineData(MenuType.Essentials, "Q:Hut W:Shelter E:DugWell R:Yard", "Q:TimberHouse W:Store E:Well R:Yard S:Granary A:BrickHouse", "Q:TimberHouse W:Warehouse E:Well R:Yard S:Granary A:BrickHouse")]
    [InlineData(MenuType.Food, "Q:FieldChest W:GatherersCamp E:HuntersCamp A:Mill S:Oven", "Q:Farm W:GatherersCamp E:HuntersCamp A:Mill S:Bakery", "Q:EstateFarm W:GatherersCamp E:HuntersCamp A:Mill S:Bakery")]
    [InlineData(MenuType.Materials, "Q:ChoppingPlace W:Quarry E:ClayPit", "Q:WoodCamp W:Quarry E:ClayPit R:Sheepfold S:BlockQuarry", "Q:WoodCamp W:Quarry E:ClayPit R:Sheepfold S:BlockQuarry D:Mine")]
    [InlineData(MenuType.Workshops, "Q:ToolBench W:Potter", "Q:ToolBench W:Potter E:Weaver R:Kiln", "Q:Smithy W:Potter E:Weaver R:Kiln S:CharcoalMound D:Smelter")]
    [InlineData(MenuType.Ways, "W:Canal E:Footbridge", "Q:Road W:Canal E:Footbridge R:Stable", "Q:Road W:Canal E:Footbridge R:Stable A:StoneBridge")]
    [InlineData(MenuType.Community, "Q:Shrine A:Square", "Q:TimberTemple W:School E:Market A:Square", "Q:Temple W:School E:Market A:Square")]
    [InlineData(MenuType.Military, "Q:TrainingClearing", "Q:TrainingGround W:Armory", "Q:TrainingGround W:Armory")]
    public void The_type_and_the_stage_are_two_filters(MenuType type, string village, string town, string city)
    {
        var world = Of();
        Assert.Equal([village, town, city], [Page(world, type, Village), Page(world, type, Town), Page(world, type, City)]);
    }

    // A building with no better version stays in the later stages, so nobody goes back all the time.
    [Theory]
    [InlineData(Civilization.Rome)]
    [InlineData(Civilization.Egypt)]
    public void Each_page_has_only_buildings_of_its_type_and_of_its_stage(Civilization people)
    {
        var world = Of(people);
        Assert.All(Pages(world), page => Assert.All(BuildMenu.Shown(world, page.Type, page.Stage), entry =>
        {
            Assert.Equal((page.Type, entry.Key), (BuildMenu.CellOf(entry.Design)!.Type, BuildMenu.CellOf(entry.Design)!.Key));
            Assert.InRange(StageRules.Of(world, entry.Design), 0, page.Stage);
        }));
        var all = Pages(world).SelectMany(page => BuildMenu.Shown(world, page.Type, page.Stage)).Select(entry => entry.Design.Type).Distinct().Order();
        Assert.Equal(PeopleKinds.Of(people).Buildings, all);
    }

    [Fact]
    public void Each_building_has_one_cell_and_a_sign()
    {
        string[] bad = [.. Enum.GetValues<BuildingType>().Where(type => BuildMenu.Cells.Count(cell => cell.Designs.Contains(type)) != 1).Select(type => $"{type} is not in one cell")];
        Assert.Empty(bad);
        foreach (var people in (Civilization[])[Civilization.Rome, Civilization.Egypt])
        {
            var world = Of(people);
            Assert.Empty(PeopleKinds.Of(people).Buildings.Where(type => MenuSigns.Of(world, type) is { Good: Good.None, Sign: CardSign.None }).Select(type => $"{type} has no sign"));
        }
        Assert.Equal(BuildMenu.Cells.Count, BuildMenu.Cells.Select(cell => (cell.Type, cell.Key)).Distinct().Count());
        Assert.All(BuildMenu.Cells, cell => Assert.Contains(cell.Key, BuildMenu.Keys));
    }

    [Fact]
    public void The_sign_says_what_the_building_gives()
    {
        var world = Of();
        CardItem Sign(BuildingType type) => MenuSigns.Of(world, type);
        Assert.Equal((Good.Wood, Good.Bread, Good.Water, Good.Grain), (Sign(BuildingType.WoodCamp).Good, Sign(BuildingType.Oven).Good, Sign(BuildingType.Well).Good, Sign(BuildingType.Farm).Good));
        Assert.Equal((CardSign.Bed, CardSign.Knowledge, CardSign.Mood, CardSign.Store), (Sign(BuildingType.Hut).Sign, Sign(BuildingType.School).Sign, Sign(BuildingType.Shrine).Sign, Sign(BuildingType.Store).Sign));

        // Nobody drinks from a canal.
        Assert.Equal((Good.None, CardSign.Canal), (Sign(BuildingType.Canal).Good, Sign(BuildingType.Canal).Sign));
    }

    [Fact]
    public void On_a_land_with_no_clay_the_bakery_belongs_to_the_village()
    {
        var world = Of(hasClay: false);
        Assert.Equal("Q:FieldChest W:GatherersCamp E:HuntersCamp A:Mill S:Bakery", Page(world, MenuType.Food, Village));
        Assert.Equal("Q:ToolBench", Page(world, MenuType.Workshops, Village));
    }

    [Fact]
    public void Egypt_has_the_simplest_building_of_each_first_need_in_its_village()
    {
        var world = Of(Civilization.Egypt);
        Assert.Equal("Q:Hut W:Store E:Well", Page(world, MenuType.Essentials, Village));
        Assert.Equal("Q:Farm A:Mill S:Bakery", Page(world, MenuType.Food, Village));
        Assert.Equal("Q:WoodCamp W:Quarry", Page(world, MenuType.Materials, Village));
        Assert.Equal("Q:ToolBench", Page(world, MenuType.Workshops, Village));
        Assert.Equal(("A:Square", "Q:Temple W:School E:Market A:Square"), (Page(world, MenuType.Community, Village), Page(world, MenuType.Community, City)));
    }

    [Fact]
    public void Each_building_of_a_people_comes_with_one_stage() => Assert.All((Civilization[])[Civilization.Rome, Civilization.Egypt], people =>
        Assert.Equal(PeopleKinds.Of(people).Buildings, PeopleKinds.Of(people).Stages.SelectMany(stage => stage.Buildings).Where(PeopleKinds.Of(people).Builds).Order()));

    [Fact]
    public void The_menu_opens_at_the_first_type_and_in_the_stage_that_the_player_left()
    {
        var menu = new OpenMenu(Of());
        menu.Open();
        Assert.Equal((MenuType.Essentials, Village), (menu.Type, menu.Stage));
        menu.NextStage(1);
        menu.NextType(1);
        Assert.Equal((MenuType.Food, Town), (menu.Type, menu.Stage));
        menu.Open();
        Assert.Equal((MenuType.Essentials, Town), (menu.Type, menu.Stage));
    }

    [Fact]
    public void Tab_goes_through_the_seven_types()
    {
        var menu = new OpenMenu(Of());
        List<MenuType> Round(int step)
        {
            menu.Open();
            List<MenuType> seen = [];
            do
            {
                seen.Add(menu.Type);
                menu.NextType(step);
            }
            while (menu.Type != MenuType.Essentials);
            return seen;
        }
        Assert.Equal(Enum.GetValues<MenuType>(), Round(1));
        Assert.Equal(MenuType.Military, Round(-1)[1]);
    }

    // Since the square, each type has a building from the first stage on. So no tab is pale, and a stage never closes the open type.
    [Theory]
    [InlineData(Civilization.Rome)]
    [InlineData(Civilization.Egypt)]
    public void Each_type_has_something_from_the_first_stage_on(Civilization people)
    {
        var world = Of(people);
        Assert.All(Enum.GetValues<MenuType>(), type => Assert.Equal((false, Village), (BuildMenu.IsEmpty(world, type, Village), BuildMenu.FirstStage(world, type))));
        var menu = new OpenMenu(world);
        menu.NextType(-1);
        Assert.Equal(MenuType.Military, menu.Type);
        menu.TakeStage(Town);
        menu.TakeType(MenuType.Community);
        menu.NextStage(-1);
        Assert.Equal((MenuType.Community, Village), (menu.Type, menu.Stage));
        menu.NextStage(-1);
        Assert.Equal(City, menu.Stage);
    }

    [Fact]
    public void The_replace_tool_opens_at_the_better_version()
    {
        var menu = new OpenMenu(Of());
        menu.Replace(BuildingType.Hut);
        Assert.Equal((MenuType.Essentials, Town), (menu.Type, menu.Stage));
        Assert.Equal(BuildingType.TimberHouse, menu.Shown[0].Design.Type);
        Assert.Equal(BuildingType.TimberHouse, menu.Better);

        // The best one has nothing better, so the player sees the stage of before.
        menu.Replace(BuildingType.Temple);
        Assert.Equal((MenuType.Community, Village, null), (menu.Type, menu.Stage, menu.Better));
        menu.Open();
        Assert.Equal((MenuType.Essentials, Village, null), (menu.Type, menu.Stage, menu.Better));
    }

    // The large farm takes over the field.
    [Fact]
    public void The_replace_tool_offers_the_farmhouse_for_the_field_with_a_chest()
    {
        var menu = new OpenMenu(Of());
        menu.Replace(BuildingType.FieldChest);
        Assert.Equal((MenuType.Food, Town, BuildingType.Farm), (menu.Type, menu.Stage, menu.Better));
    }

    // A goal can ask for a building of another stage. The next look into the menu is still at the stage of the player.
    [Fact]
    public void A_building_in_the_hand_shows_its_own_page_for_that_moment()
    {
        var menu = new OpenMenu(Of());
        menu.Hold(BuildingType.Farm);
        Assert.Equal((MenuType.Food, Town), (menu.Type, menu.Stage));
        menu.Open();
        Assert.Equal(Village, menu.Stage);
        menu.TakeStage(City);
        menu.Hold(BuildingType.Mill);
        Assert.Equal((MenuType.Food, City), (menu.Type, menu.Stage));
    }

    // A wish can open another stage. A click on a building of that page must not turn the page.
    [Fact]
    public void A_click_on_the_open_page_does_not_turn_it()
    {
        var menu = new OpenMenu(Of());
        menu.Hold(BuildingType.Farm);
        menu.Hold(BuildingType.Mill);
        Assert.Equal((MenuType.Food, Town), (menu.Type, menu.Stage));
    }

    // The player reads the way of a goal and does it. An empty type does not open, so the stage must come first.
    [Theory]
    [InlineData(Civilization.Rome, true)]
    [InlineData(Civilization.Rome, false)]
    [InlineData(Civilization.Egypt, true)]
    public void The_way_in_a_text_leads_to_the_building_from_each_stage(Civilization people, bool hasClay)
    {
        var world = Of(people, hasClay);
        foreach (var texts in Texts.Languages.Select(Texts.Load).Select(texts => texts.In(people)))
        {
            foreach (var type in BuildMenu.All(world).Where(design => design.People is null).Select(design => design.Type))
            {
                Assert.All(Enumerable.Range(0, Culture.PeopleOf(world).Stages.Count), start =>
                {
                    var menu = new OpenMenu(world) { Saved = start };
                    menu.Open();
                    foreach (var word in texts.PathTo(world, type).Split([", ", texts.Language == "es" ? " y luego " : "then "], StringSplitOptions.RemoveEmptyEntries)[1..^1])
                    {
                        var stage = menu.Stages.ToList().FindIndex(stage => texts[$"stage.{stage.Name}"] == word);
                        if (stage >= 0)
                        {
                            menu.TakeStage(stage);
                            continue;
                        }
                        var tab = Enum.GetValues<MenuType>().Single(tab => texts[$"menu.{tab}"] == word);
                        menu.TakeType(tab);
                        Assert.Equal(tab, menu.Type);
                    }
                    Assert.Contains((Design)type, menu.Shown.Select(entry => entry.Design));
                });
            }
        }
    }

    // A site can wait for its material, so the player can build it now. Only a missing knowledge makes the button gray.
    [Fact]
    public void Only_a_building_that_the_city_cannot_build_is_gray()
    {
        var menu = new OpenMenu(Of());
        Assert.Equal(new MenuMarks(false, Good.Clay, false), menu.MarksOf(BuildingType.Potter));
        Assert.Equal(new MenuMarks(true, null, false), menu.MarksOf(BuildingType.Market));
        Assert.Equal(new MenuMarks(false, null, false), menu.MarksOf(BuildingType.Hut));
    }

    [Fact]
    public void The_better_building_has_its_sign_also_with_a_lock()
    {
        var menu = new OpenMenu(Of());
        menu.Replace(BuildingType.Hut);
        Assert.Equal(new MenuMarks(true, null, true), menu.MarksOf(BuildingType.TimberHouse));
        Assert.False(menu.MarksOf(new Design(BuildingType.BrickHouse, Civilization.Egypt)).IsBetter);
    }

    [Fact]
    public void A_learned_building_stands_in_its_own_type()
    {
        var world = Of();
        var villa = new Design(BuildingType.BrickHouse, Civilization.Egypt);
        KnowledgeRules.Change(world, 0, known => known.With(new(Piece.WalledGarden, Way.Lesson, 0, null)));
        Assert.Equal(["Q:Hut W:Shelter E:DugWell R:Yard", "Q:TimberHouse W:Store E:Well R:Yard S:Granary A:BrickHouse Z:EgyptBrickHouse"], [Page(world, MenuType.Essentials, Village), Page(world, MenuType.Essentials, Town)]);
        Assert.Equal(CardSign.Bed, MenuSigns.Of(world, villa).Sign);
    }

    // Two learned buildings in one cell would hide each other.
    [Fact]
    public void Each_building_that_a_people_can_learn_has_a_cell_of_its_own()
    {
        Design[] all = [.. PieceKinds.All.SelectMany(kind => kind.Opens).Where(design => design.People is not null).Distinct()];
        Assert.All((Civilization[])[Civilization.Rome, Civilization.Egypt], people =>
        {
            var cells = all.Where(design => design.People != people).Select(BuildMenu.CellOf).ToArray();
            Assert.All(cells, Assert.NotNull);
            Assert.Equal(cells.Length, cells.Distinct().Count());
        });
    }

    [Fact]
    public void A_people_with_few_buildings_has_the_same_cells()
    {
        var world = Of(MaizePeople.Civilization);
        Assert.Equal("Q:Hut W:Store E:Well", Page(world, MenuType.Essentials, Village));
        Assert.Equal(("", "E:Market"), (Page(world, MenuType.Community, Village), Page(world, MenuType.Community, Town)));
        Assert.Equal(Good.Bread, MenuSigns.Of(world, BuildingType.Market).Good);
    }

    // The mouse on a button marks them in the city.
    [Fact]
    public void The_menu_finds_the_same_buildings_of_the_player()
    {
        var town = new SmallTown();
        var world = town.World;
        Culture.Settle(world, Civilization.Rome);
        Entity Found(Design design, int column, bool isReady = true, int city = Ownership.FirstCity) => Construction.Found(world, Culture.Plan(world, design, column, 10, 0), isReady, city);
        var villa = new Design(BuildingType.BrickHouse, Civilization.Egypt);
        var (ready, site, own, learned) = (Found(BuildingType.Hut, 5), Found(BuildingType.Hut, 15, false), Found(BuildingType.BrickHouse, 25), Found(villa, 35));
        Found(BuildingType.Hut, 45, city: world.Create().Id);
        Assert.Equal([ready.Id, site.Id], BuildMenu.Same(world, BuildingType.Hut).Order());
        Assert.Equal([own.Id], BuildMenu.Same(world, BuildingType.BrickHouse));
        Assert.Equal([learned.Id], BuildMenu.Same(world, villa));
        Assert.Empty(BuildMenu.Same(world, BuildingType.Mill));
    }
}
