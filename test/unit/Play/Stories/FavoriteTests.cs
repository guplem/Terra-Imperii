using Terra.Play.Stories;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Play.Tests.Stories;

public sealed class FavoriteTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();

    private World World => _town.World;

    private string Name(Entity person) => PersonWords.Name(World, English, person.Id);

    private Notice[] Starred(Texts? texts = null) => [.. CityWords.AllNotices(World, texts ?? English).Where(notice => notice.IsFavorite)];

    private Entity Favorite(int c = 20, int age = 30)
    {
        var person = _town.Settler(c, 20, age);
        World.Set(person, new Remembered());
        return person;
    }

    [Fact]
    public void Each_event_of_a_favorite_is_one_row_with_the_star()
    {
        var person = Favorite();
        var other = _town.Settler(22, 20);
        World.Set(person, new Sim.Lives.Life(new(
        [
            new(LifeEvent.Born, World.Now),
            new(LifeEvent.Worked, World.Now, null, null, Skill.Baking, 1),
            new(LifeEvent.Worked, World.Now, null, null, Skill.Milling, 1),
            new(LifeEvent.Married, World.Now, Named.Of(World, other.Id)),
        ])));
        World.Set(person, new Wound(World.Now));
        var name = Name(person);
        Assert.Equal(
            [$"{name} was born", $"{name} bakes bread now", $"{name} grinds grain now", $"{name} married {StoryWords.Say(World, English, person.Id, new(LifeEvent.Married, 0, Named.Of(World, other.Id)))["Married ".Length..]}", $"{name} is hurt"],
            Starred().Select(notice => notice.Line));
        Assert.All(Starred(), notice => Assert.Equal((person.Id, Length.News), (notice.Target, notice.Length)));
    }

    [Fact]
    public void The_family_tells_a_death_and_says_who_it_is()
    {
        var mother = Favorite();
        var child = _town.Child(22, 20, 10, (mother, _town.Settler(24, 20)));
        var name = Name(child);
        Deaths.Die(World, _town.Settler(30, 30, 80), DeathCause.OldAge);
        Deaths.Die(World, child, DeathCause.OldAge);
        var row = Assert.Single(Starred());
        Assert.Contains($"{name}, ", row.Line, StringComparison.Ordinal);
        Assert.Contains($"of {Name(mother)}, died of old age", row.Line, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("en", "{0} and 1 other are freezing")]
    [InlineData("es", "{0} y otra persona pasan frío")]
    public void A_favorite_who_suffers_is_named_in_the_row_and_the_click_finds_that_person(string language, string words)
    {
        var (first, person) = (_town.Settler(20, 20), Favorite(22));
        foreach (var cold in (Entity[])[first, person])
        {
            World.Set(cold, World.Get<Needs>(cold) with { Warmth = 0, Health = 500 });
            World.Set(cold, new Sim.Homes.Resident(_town.Building(Sim.Buildings.BuildingType.Hut, cold.Id == first.Id ? 10 : 40, 10).Id));
        }
        News.Report(World, NoticeKind.Freezing, Severity.Danger, World.Get<Position>(first), first.Id, 2);
        var row = Assert.Single(Starred(Texts.Load(language)));
        Assert.Equal((person.Id, string.Format(words, Name(person))), (row.Target, row.Line));
    }

    [Fact]
    public void A_favorite_who_leaves_keeps_the_star_also_when_gone()
    {
        var person = Favorite();
        World.Set(person, new Leaving(World.Get<Position>(person), World.Now));
        News.Report(World, NoticeKind.FamilyLeft, Severity.Warning, World.Get<Position>(person), person.Id, 3);
        var list = new NoticeList();
        var words = $"{Name(person)} and 2 others left";
        Assert.Equal(words, Assert.Single(list.Update(World, English), notice => notice.IsFavorite).Line);
        World.Destroy(person);
        Assert.Equal(words, Assert.Single(list.Update(World, English, 1), notice => notice.IsFavorite).Line);
    }

    [Fact]
    public void The_first_child_is_named_and_has_the_star_of_a_parent()
    {
        var mother = Favorite();
        var child = _town.Child(22, 20, 0, (mother, _town.Settler(24, 20)));
        LifeBook.Born(World, child, mother, World.Get<Family>(child).Father);
        News.Report(World, NoticeKind.Birth, Severity.Info, World.Get<Position>(mother), child.Id);
        var row = Assert.Single(Starred());
        Assert.StartsWith("The first ", row.Line, StringComparison.Ordinal);
        Assert.Contains($"of {Name(mother)}", row.Line, StringComparison.Ordinal);
        Assert.DoesNotContain(CityWords.AllNotices(World, English), notice => notice.Key == StoryNews.Key);
    }

    [Fact]
    public void The_partner_of_a_favorite_is_not_called_so_in_their_own_wedding()
    {
        var bride = Favorite();
        var groom = _town.Settler(22, 20, sex: Sex.Male);
        World.Set(bride, new Family(groom.Id, 0, 0));
        World.Set(groom, new Family(bride.Id, 0, 0));
        News.Report(World, NoticeKind.Wedding, Severity.Info, World.Get<Position>(bride), bride.Id, then: groom.Id);
        Assert.Equal($"The first wedding: {Name(bride)} and {Name(groom)}", Assert.Single(Starred()).Line);
    }

    // Done when of #545. The real rules run a whole year, and needs stay full, so that only life goes on.
    [Fact, Trait("Time", "Long")]
    public void A_year_with_a_hundred_people_and_no_favorite_tells_only_the_first_ones()
    {
        var town = new SmallTown(128);
        for (var i = 0; i < 100; i++)
        {
            town.Settler(4 + (i % 20 * 3), 4 + (i / 20 * 3), i < 10 ? 80 : 20, sex: i % 2 == 0 ? Sex.Female : Sex.Male);
        }
        for (var i = 0; i < 40; i++)
        {
            town.Building(Sim.Buildings.BuildingType.Hut, 4 + (i % 20 * 5), 30 + (i / 20 * 6), goods: [(Sim.Goods.Good.Bread, 20), (Sim.Goods.Good.Wood, 20)]);
        }
        var kinds = new[] { NoticeKind.Birth, NoticeKind.Wedding, NoticeKind.DiedOfAge };
        HashSet<(NoticeKind, int)> told = [];
        HashSet<string> stories = [];
        for (var tick = 0; tick < Calendar.TicksPerYear; tick += 100)
        {
            foreach (var (person, needs) in town.World.All<Needs>().ToArray())
            {
                town.World.Set(person, needs with { Food = Needs.Full, Water = Needs.Full, Sleep = Needs.Full, Warmth = Needs.Full, Health = Needs.Full });
            }
            town.Run(100);
            told.UnionWith(town.World.All<Sim.Notices.Notice>().Where(item => kinds.Contains(item.Component.Kind)).Select(item => (item.Component.Kind, item.Entity.Id)));
            stories.UnionWith(CityWords.AllNotices(town.World, English).Where(notice => notice.Key == StoryNews.Key).Select(notice => notice.Line));
        }
        var log = Sim.Families.CityLog.Of(town.World);
        Assert.True(log is { Born: > 1, Married: > 1, DiedOfAge: > 1 }, $"{log}");
        Assert.Equal(kinds.Length, told.Count);
        Assert.Empty(stories);
    }
}
