using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Stories;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Stories;

public sealed class StoryTests
{
    private const int Year = Calendar.TicksPerYear;
    private static readonly Texts English = Texts.Load("en");
    private static readonly Texts Spanish = Texts.Load("es");
    private readonly SmallTown _town = new();

    private World World => _town.World;

    // The names of these numbers: 1 is Decimus, and 2 is Fabia.
    private static readonly Named Man = new(1, Sex.Male, 0);
    private static readonly Named Woman = new(2, Sex.Female, 0);

    private Entity Person(params LifeLine[] lines)
    {
        var person = _town.Settler(20, 20, 30);
        World.Set(person, new Sim.Lives.Life(new(lines)));
        return person;
    }

    [Fact]
    public void Each_line_is_a_sentence_in_both_languages()
    {
        LifeLine[] lines =
        [
            new(LifeEvent.Born, 3 * Settlers.Day, Man, Woman),
            new(LifeEvent.Worked, 9, null, null, Skill.Baking, 27, 30),
            new(LifeEvent.Worked, 9, Woman, null, Skill.Building, 3, 30),
            new(LifeEvent.Worked, 9, null, null, Skill.Farming, 1, 30),
            new(LifeEvent.Married, 9, Man),
            new(LifeEvent.HadChild, 9, Woman),
            new(LifeEvent.LostPartner, 9, Man),
            new(LifeEvent.LostParent, 9, Woman),
            new(LifeEvent.Came, 2 * Year),
            new(LifeEvent.Called, 9, Place: BuildingType.Farm),
            new(LifeEvent.Called, 9, Place: BuildingType.WoodCamp),
        ];
        var person = Person(lines);
        Assert.Equal(
        [
            "Born in the first winter, daughter of Decimus and Fabia",
            "Has baked bread for 6 years",
            "Has worked as a builder for 3 seasons, and learned it beside Fabia",
            "Has worked in the fields for 1 season",
            "Married Decimus",
            "Had a daughter, Fabia",
            "Lost her husband, Decimus",
            "Lost her mother, Fabia",
            "Came to the city in the spring of year 3",
            "Went to the farm, because food was short",
            "Went to the wood camp, because wood was short",
        ], StoryWords.All(World, English, person.Id));
        Assert.Equal("Nació en el primer invierno, hija de Decimus y Fabia", StoryWords.All(World, Spanish, person.Id)[0]);
        Assert.Equal("Ha trabajado en la construcción durante 3 estaciones, y aprendió junto a Fabia", StoryWords.All(World, Spanish, person.Id)[2]);
        Assert.Equal("Year 3: Came to the city in the spring of year 3", StoryWords.WithYears(World, English, person.Id)[^3]);
    }

    [Fact]
    public void Every_event_skill_and_cause_has_words()
    {
        foreach (var texts in (Texts[])[English, Spanish])
        {
            foreach (var sex in Enum.GetValues<Sex>())
            {
                var lines = Enum.GetValues<LifeEvent>().SelectMany(what => (LifeLine[])[new(what, 0, Man, Woman, Skill.Baking, 1, Place: BuildingType.Mill), new(what, 5, Woman, Man, Skill.Baking, 9, Place: BuildingType.Mill)])
                    .Concat(Enum.GetValues<Skill>().Where(skill => skill != Skill.None).Select(skill => new LifeLine(LifeEvent.Worked, 0, null, null, skill, 5)));
                var person = Person([.. lines]);
                World.Set(person, World.Get<Citizen>(person) with { Sex = sex });
                Assert.All(StoryWords.All(World, texts, person.Id), sentence => Assert.DoesNotContain("story.", sentence, StringComparison.Ordinal));
            }
            Assert.All(Enum.GetValues<DeathCause>(), cause => Assert.True(texts.Has($"story.death.{cause}") && texts.Has($"story.of.{cause}")));
            Assert.All(Enum.GetValues<Skill>().Where(skill => skill != Skill.None), skill => Assert.True(texts.Has($"story.starts.{skill}") && texts.Has($"story.{skill}")));
        }
    }

    [Fact]
    public void The_panel_shows_the_start_the_main_work_and_the_newest_lines()
    {
        var person = Person(
            new(LifeEvent.Came, 0), new(LifeEvent.Worked, 1, null, null, Skill.Building, 1, 0), new(LifeEvent.Worked, 2, null, null, Skill.Milling, 8, 9),
            new(LifeEvent.HadChild, 3, Man), new(LifeEvent.LostChild, 3, Man), new(LifeEvent.HadChild, 4, Woman), new(LifeEvent.LostPartner, 5, Man));
        Assert.Equal(
            ["One of the first people of the city", "Has ground grain for 2 years", "Lost her son, Decimus", "Had a daughter, Fabia", "Lost her husband, Decimus"],
            StoryWords.InBrief(World, English, person.Id));
    }

    [Fact]
    public void A_death_says_the_name_and_what_the_person_did()
    {
        var baker = Person(new LifeLine(LifeEvent.Worked, 0, Woman, null, Skill.Baking, 24, 23));
        var name = PersonWords.Name(World, English, baker.Id);
        Deaths.Die(World, baker, DeathCause.OldAge);
        Assert.Equal($"{name} died of old age after 30 years of life. Baked bread for 6 years", Assert.Single(Notices("notice.DiedOfAge")));
        Assert.Equal(name, StoryWords.NameOn(World, English, World.All<Grave>()[0].Entity.Id));
        Deaths.Die(World, Person(), DeathCause.OldAge);
        Assert.EndsWith("died of old age after 30 years of life. In the last day, 1 more died of the same", Assert.Single(Notices("notice.DiedOfAge")), StringComparison.Ordinal);
    }

    private string[] Notices(string key) => [.. CityWords.AllNotices(World, English).Where(notice => notice.Key == key).Select(notice => notice.Text)];

    [Fact]
    public void News_comes_only_of_a_marked_person_and_the_family_and_each_thing_once()
    {
        _town.WaitUntil(Settlers.Day * 5 / 6);
        var (mother, father) = _town.Couple(20, 20, 40);
        var son = _town.Child(22, 20, 20, (mother, father));
        World.Set(son, World.Get<Citizen>(son) with { Sex = Sex.Male });
        var bride = _town.Settler(24, 20, 20);
        var stranger = _town.Settler(26, 20, 20);
        LifeBook.Married(World, son, bride);
        World.Set(son, World.Get<Family>(son) with { Partner = bride.Id });
        World.Set(bride, new Family(son.Id, 0, 0));
        World.Set(stranger, new Sim.Lives.Life(new([new(LifeEvent.Worked, World.Now, null, null, Skill.Baking, 1)])));
        World.Set(father, World.Get<Sim.Lives.Life>(son) with { Lines = new([new(LifeEvent.Worked, World.Now, null, null, Skill.Baking, 1)]) });
        Assert.Empty(Notices(StoryNews.Key));
        World.Set(mother, new Remembered());
        World.Set(son, new Remembered());
        string Name(Entity person) => PersonWords.Name(World, English, person.Id);
        var wedding = Named.Of(World, bride.Id)!;
        Assert.Equal(
            [$"{Name(father)} bakes bread now", $"{Name(son)} married {StoryWords.Say(World, English, son.Id, new(LifeEvent.Married, 0, wedding))["Married ".Length..]}"],
            Notices(StoryNews.Key));
        _town.WaitUntil((Settlers.Day * 11 / 6) + 100);
        Assert.Empty(Notices(StoryNews.Key));
    }

    [Fact]
    public void News_says_when_a_marked_child_is_an_adult_and_when_a_marked_person_dies()
    {
        var child = _town.Settler(20, 20, 14);
        World.Set(child, new Remembered());
        Assert.Equal([$"{PersonWords.Name(World, English, child.Id)} is an adult now"], Notices(StoryNews.Key));
        Deaths.Die(World, child, DeathCause.Cold);
        Assert.Empty(Notices(StoryNews.Key));
        Assert.Single(Notices("notice.DiedOfCold"));

        // Another death is the news of the city, so the marked one gets a line of its own.
        Deaths.Die(World, _town.Settler(22, 20, 40), DeathCause.Cold);
        Assert.EndsWith("died of cold after 14 years of life", Assert.Single(Notices(StoryNews.Key)), StringComparison.Ordinal);
    }

    [Fact]
    public void News_of_a_marked_dead_person_goes_to_the_place_of_the_death()
    {
        var person = _town.Settler(22, 20, 40);
        World.Set(person, new Remembered());
        var at = World.Get<Position>(person);
        Deaths.Die(World, person, DeathCause.Cold);
        Deaths.Die(World, _town.Settler(30, 30, 40), DeathCause.Cold);
        Position? Place() => CityWords.AllNotices(World, English).Single(notice => notice.Key == StoryNews.Key).At;
        Assert.Equal(at, Place());
        _town.Run(10);
        Assert.True(World.Has<Position>(World.All<Grave>()[0].Entity));
        Assert.Equal(at, Place());
    }

    [Fact]
    public void A_person_on_the_way_to_a_grave_says_so()
    {
        var friend = _town.Settler(20, 20);
        Deaths.Die(World, _town.Settler(22, 20, 80), DeathCause.OldAge);
        List<string> said = [];
        for (var i = 0; i < 2_000 && !(World.All<Grave>()[0].Component.IsLaid && !World.Has<Farewell>(friend)); i++)
        {
            _town.Run(1);
            if (World.TryGet<Errand>(friend, out var errand) && errand.Kind == ErrandKind.Mourn && World.Has<Doing>(friend))
            {
                said.Add(PersonWords.Doing(World, English, friend.Id));
            }
        }
        Assert.Equal(["Goes to a grave", "Says goodbye at a grave"], said.Distinct());
    }

    private (Entity Bride, Entity Groom) Wedding(int c)
    {
        var (bride, groom) = _town.Couple(c, 20, 20);
        LifeBook.Married(World, bride, groom);
        News.Report(World, NoticeKind.Wedding, Severity.Info, World.Get<Position>(bride), bride.Id);
        return (bride, groom);
    }

    [Fact]
    public void A_wedding_names_the_couple_and_does_not_hide_another_one()
    {
        string Names((Entity Bride, Entity Groom) couple) =>
            $"{PersonWords.Name(World, English, couple.Bride.Id)} and {PersonWords.Name(World, English, couple.Groom.Id)} got married";
        var first = Wedding(20);
        Assert.Equal($"{Names(first)}", Assert.Single(Notices("notice.Wedding")));
        World.Set(first.Bride, new Remembered());
        Assert.Empty(Notices(StoryNews.Key));
        var second = Wedding(30);
        Assert.Equal($"{Names(second)}. In the last day, 1 more couple got married", Assert.Single(Notices("notice.Wedding")));
        Assert.Single(Notices(StoryNews.Key));
    }

    [Fact]
    public void Two_births_in_one_notice_do_not_hide_the_child_of_a_marked_person()
    {
        var (mother, father) = _town.Couple(20, 20, 30);
        World.Set(mother, new Remembered());
        for (var i = 0; i < 2; i++)
        {
            var child = _town.Child(20, 22, 0, (mother, father));
            LifeBook.Born(World, child, mother, father.Id);
            News.Report(World, NoticeKind.Birth, Severity.Info, World.Get<Position>(child), child.Id);
        }
        Assert.Equal(2, Notices(StoryNews.Key).Length);
    }

    [Fact]
    public void A_grave_is_nothing_to_select_before_its_stone_is_there()
    {
        Deaths.Die(World, _town.Settler(22, 20, 80), DeathCause.OldAge);
        _town.Run(10);
        var (grave, its) = World.All<Grave>()[0];
        Assert.Equal((false, true, Thing.None), (its.IsLaid, World.Has<Position>(grave), Kind.Of(World, grave.Id).Thing));
        World.Set(grave, its with { Laid = 1 });
        Assert.Equal(Thing.Grave, Kind.Of(World, grave.Id).Thing);
    }

    [Theory]
    [InlineData("en", " died of cold after less than a year of life", "Lived less than a year. Died of cold in the first spring")]
    [InlineData("es", " murió de frío con menos de un año", "Vivió menos de un año. Murió de frío en la primera primavera")]
    public void The_grave_of_a_baby_does_not_say_zero_years(string language, string death, string life)
    {
        Deaths.Die(World, _town.Settler(22, 20, 0), DeathCause.Cold);
        var (grave, its) = World.All<Grave>()[0];
        var texts = Texts.Load(language);
        Assert.EndsWith(death, StoryWords.Death(World, texts, grave.Id), StringComparison.Ordinal);
        Assert.Equal(life, StoryWords.Years(texts, its));
    }

    [Fact]
    public void The_button_marks_all_and_then_takes_all_marks_away()
    {
        var (one, other) = (_town.Settler(20, 20), _town.Settler(22, 20, 6));
        int[] both = [one.Id, other.Id];
        World.Set(one, new Remembered());
        Assert.Contains(Command.Remember, Commands.Shared(World, both));
        Assert.Equal([new Remember(one.Id, true), new Remember(other.Id, true)], CommandOrders.Of(World, Command.Remember, both));
        World.Set(other, new Remembered());
        Assert.Equal([new Remember(one.Id, false), new Remember(other.Id, false)], CommandOrders.Of(World, Command.Remember, both));
    }

    [Fact]
    public void A_right_click_on_a_grave_sends_people_there()
    {
        var friend = _town.Settler(20, 20);
        Deaths.Die(World, _town.Settler(22, 20, 80), DeathCause.OldAge);
        _town.Until(() => World.All<Grave>()[0].Component.IsLaid, 1_500);
        var grave = World.All<Grave>()[0].Entity;
        Assert.Equal(Thing.Grave, Kind.Of(World, grave.Id).Thing);
        var response = new SmartClick(World).At([friend.Id], grave.Id, World.Get<Position>(grave));
        Assert.Equal([new Send(friend.Id, new(ErrandKind.Mourn, grave.Id))], response!.Orders);
    }
}
