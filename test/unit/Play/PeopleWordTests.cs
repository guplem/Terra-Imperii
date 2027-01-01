using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

public sealed class PeopleWordTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Needs Fine = new(1000, 1000, 1000, 1000, 1000, Good.Bread);

    [Fact]
    public void A_bar_is_bad_exactly_when_the_mood_has_the_same_reason()
    {
        var town = new SmallTown();
        var person = town.Settler(20, 20, needs: Fine with { Food = 199, Water = 200, Sleep = 249, Warmth = 299 });
        Assert.Equal([Level.Bad, Level.Low, Level.Bad, Level.Bad], NeedWords.Bars(town.World, person.Id).Select(bar => bar.Level));
        Assert.Equal("Is hungry. Without food, the person gets ill.", English[NeedWords.Bars(town.World, person.Id)[0].Help]);
        town.World.Set(person, Fine with { Food = 400 });
        Assert.All(NeedWords.Bars(town.World, person.Id), bar => Assert.Equal(Level.Good, bar.Level));
        Assert.Equal("", NeedWords.Health(town.World, English, person.Id));
        town.World.Set(person, Fine with { Health = 420 });
        Assert.Equal("The health is bad: 42 %", NeedWords.Health(town.World, English, person.Id));
        Assert.Empty(NeedWords.Bars(town.World, town.Person(22, 20).Id));
    }

    [Fact]
    public void The_strongest_reason_of_the_mood_comes_first()
    {
        var town = new SmallTown();
        var person = town.Settler(20, 20);
        town.World.Set(person, new Mood(-15, new([new(MoodCause.Bread, 10), new(MoodCause.WithFamily, 5), new(MoodCause.Homeless, -15), new(MoodCause.Cold, -15), new(MoodCause.Grief, -10)]), 5));
        Assert.Equal(
            [MoodCause.Homeless, MoodCause.Cold, MoodCause.Grief, MoodCause.Bread, MoodCause.WithFamily],
            MoodWords.Reasons(town.World, person.Id).Select(reason => reason.Cause));
        Assert.True(MoodWords.ThinksOfLeaving(town.World, person.Id));
        town.World.Set(person, new Leaving(new(0, 0), 0));
        Assert.False(MoodWords.ThinksOfLeaving(town.World, person.Id));
    }

    [Theory]
    [InlineData(35, "very good", Level.Good)]
    [InlineData(10, "good", Level.Good)]
    [InlineData(-10, "normal", Level.Low)]
    [InlineData(-15, "bad", Level.Bad)]
    [InlineData(-16, "very bad", Level.Bad)]
    public void A_mood_has_a_name_and_a_color(int mood, string name, Level level) =>
        Assert.Equal((name, level), (MoodWords.Name(English, mood), MoodWords.LevelOf(mood)));

    [Fact]
    public void The_family_has_its_living_people_in_a_fixed_order_and_one_name()
    {
        var town = new SmallTown();
        var parents = town.Couple(20, 20);
        var child = town.Child(22, 20, 6, parents);
        var other = town.Child(23, 20, 9, parents);
        Assert.Equal([new("Husband", parents.Man.Id), new("Daughter", child.Id), new("Daughter", other.Id)], FamilyWords.Of(town.World, parents.Woman.Id));
        Assert.Equal([new("Mother", parents.Woman.Id), new("Father", parents.Man.Id), new("Sister", other.Id)], FamilyWords.Of(town.World, child.Id));
        Assert.Equal(LastName(parents.Man)[..^2], LastName(child)[..^1]);

        // The name of the child stays when the father is gone.
        var name = PersonWords.Name(town.World, English, child.Id);
        town.World.Destroy(parents.Man);
        Assert.Equal(["Mother", "Sister"], FamilyWords.Of(town.World, child.Id).Select(relative => relative.Kin));
        Assert.Equal(name, PersonWords.Name(town.World, English, child.Id));

        string LastName(Entity person) => PersonWords.Name(town.World, English, person.Id).Split(' ')[1];
    }

    [Fact]
    public void A_home_says_who_lives_there_and_for_how_long_the_food_lasts()
    {
        var town = new SmallTown();
        var home = town.Building(BuildingType.Hut, 20, 20, 0, (Good.Bread, 6));
        Assert.Equal("Empty: it waits for a family", BuildingWords.State(town.World, English, home.Id));
        var (woman, man) = town.Couple(24, 20);
        town.Run(1);
        Assert.Equal(home.Id, FamilyWords.HomeOf(town.World, woman.Id));
        Assert.Equal([woman.Id, man.Id], HomeWords.People(town.World, home.Id));
        Assert.Equal((true, 5), (HomeWords.IsHome(town.World, home.Id), HomeWords.Beds(town.World, home.Id)));
        // Six loaves of 150 for two people who eat 600 in a day.
        Assert.Equal("Food for 0.7 days", HomeWords.Food(town.World, English, home.Id));
        town.World.Set(home, Stock.Empty);
        Assert.Equal("The pantry is empty", HomeWords.Food(town.World, English, home.Id));
        Assert.NotEqual("Empty: it waits for a family", BuildingWords.State(town.World, English, home.Id));
    }

    [Fact]
    public void The_warmth_of_a_person_tells_about_the_clothes()
    {
        var town = new SmallTown();
        var person = town.Settler(20, 20);
        string Clothes() => NeedWords.Clothes(town.World, English, person.Id);
        Assert.Equal("", Clothes());
        town.Building(BuildingType.Weaver, 30, 20);
        Assert.Equal("Has no warm clothes for the winter.", Clothes());
        Assert.Equal("", NeedWords.Clothes(town.World, English, town.Settler(22, 20, 2).Id));
        town.World.Set(person, new Garment(Garment.Lasts));
        Assert.Equal("Has warm clothes and feels little cold outside. The home still needs wood.", Clothes());
        town.World.Set(person, new Garment(Calendar.TicksPerYear - 1));
        Assert.Equal("The warm clothes wear out in less than a year.", Clothes());
    }

    [Fact]
    public void A_sheepfold_says_where_its_sheep_are()
    {
        var town = new SmallTown();
        var fold = town.Building(BuildingType.Sheepfold, 20, 20);
        town.World.Set(town.Person(22, 30), new Job(fold.Id, true));
        town.Run(1);
        string State() => BuildingWords.State(town.World, English, fold.Id);
        var flock = town.World.Get<Flock>(fold)! with { ShornIn = 0, Shorn = Flocks.Sheep };
        town.World.Set(fold, flock);
        Assert.StartsWith("The sheep rest at home.", State(), StringComparison.Ordinal);
        Assert.Equal("The sheep rest at home", BuildingWords.StateBesideGoods(town.World, English, fold.Id));
        town.World.Set(fold, flock with { At = SmallTown.At(50, 50) });
        Assert.StartsWith("The sheep are on the grass.", State(), StringComparison.Ordinal);
        town.World.Set(fold, flock with { Fleece = 0, DrankAt = -2 * Calendar.TicksPerDay });
        Assert.StartsWith("The sheep find no water", State(), StringComparison.Ordinal);

        // A sheep gives three bundles, so two free places are not enough.
        town.World.Set(fold, new Stock(Amounts.Of((Good.Wool, 38))));
        Assert.Equal(English["state.output-full", English["good.Wool"]], State());
    }

    [Fact]
    public void A_sheepfold_on_sand_says_that_it_needs_grass()
    {
        var town = new SmallTown(ground: (_, _) => Ground.Sand);
        var fold = town.Building(BuildingType.Sheepfold, 20, 20);
        town.World.Set(town.Person(22, 30), new Job(fold.Id, true));
        town.Run(1);
        town.World.Set(fold, town.World.Get<Flock>(fold)! with { ShornIn = 0, Shorn = Flocks.Sheep });
        town.Run(300);
        Assert.Equal(English["state.sheep-no-grass"], BuildingWords.State(town.World, English, fold.Id));
    }

    [Theory]
    [InlineData(0, 0, "It comes in autumn", Level.Good)]
    [InlineData(2, 3, "It fills up for the winter", Level.Low)]
    [InlineData(2, 16, "Ready for the winter", Level.Good)]
    [InlineData(3, 0, "There is no wood: the home is cold", Level.Bad)]
    [InlineData(3, 2, "There is wood for the fire", Level.Good)]
    public void The_firewood_has_another_meaning_in_each_season(int season, int logs, string words, Level level)
    {
        var town = new SmallTown();
        town.WaitUntil((season * Calendar.TicksPerSeason) + 10);
        var home = town.Building(BuildingType.Hut, 20, 20, 0, (Good.Wood, logs));
        town.World.Set(town.Settler(24, 20), new Resident(home.Id));
        Assert.Equal((words, level), HomeWords.Firewood(town.World, English, home.Id));
    }
}
