using Terra.Play.Diplomacy;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Living;
using Terra.Sim.Sight;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests;

// One person of ours is the only eye, and their houses are around the column 60.
public sealed class NeighborNewsTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Texts Spanish = Texts.Load("es");

    private readonly SmallTown _town = new(110);
    private readonly int _city;
    private readonly Entity _person;
    private readonly Entity _hut;

    public NeighborNewsTests()
    {
        _city = _town.City(90, 55);
        _person = _town.Puppet(12, 55);
        _hut = _town.Building(BuildingType.Hut, 60, 55).For(_town, _city);
    }

    private World World => _town.World;

    private Position Hut => World.Get<Building>(_hut).Middle;

    private void Go(int c)
    {
        World.Set(_person, SmallTown.At(c, 55));
        _town.Run(2 * SightSystem.Round);
    }

    private string? Age(Texts texts) => NeighborNews.Age(World, texts, NeighborNews.Place(World, _city)!);

    [Fact]
    public void With_absolute_vision_the_city_is_known_from_the_start()
    {
        Assert.True(NeighborNews.IsMet(World, _city));
        Assert.Equal((SmallTown.At(90, 55), null), (NeighborNews.Place(World, _city), Age(English)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Before_we_find_them_no_word_tells_their_name_or_their_place(bool isMapKnown)
    {
        Sights.Begin(World, new(isMapKnown, true));
        Assert.False(NeighborNews.IsMet(World, _city));
        Assert.Null(NeighborNews.Place(World, _city));
        Assert.Equal("Neighbor", NeighborNews.Name(World, English, _city));
        Assert.StartsWith("Todavía no los conocemos", NeighborNews.Summary(World, Spanish, _city), StringComparison.Ordinal);
        Go(56);
        Assert.Equal("Veii", NeighborNews.Name(World, English, _city));
        Assert.DoesNotContain("found", NeighborNews.Summary(World, English, _city), StringComparison.Ordinal);
    }

    // A flag for each city would tell how many there are. A messenger at our door tells it himself.
    [Fact]
    public void On_a_map_to_explore_only_the_cities_that_we_met_have_a_flag()
    {
        var caere = _town.City(60, 95, "Caere");
        Assert.Equal([_city, caere], NeighborNews.Known(World));
        Sights.Begin(World, new(false, true));
        Assert.Equal([_city], NeighborNews.Known(World));
        var guest = _town.Settler(14, 55).For(_town, caere);
        World.Set(guest, new Journey(Ownership.FirstCity, Purpose.Greet, 0, Stage.Wait, 0, Load.None, Load.None));
        Assert.Equal([caere], NeighborNews.Known(World));
        World.Destroy(guest);
        Go(56);
        Assert.Equal([_city], NeighborNews.Known(World));
    }

    [Fact]
    public void The_news_of_their_city_get_older_when_we_go_away()
    {
        Sights.Begin(World, new(true, true));
        Go(56);

        // They started somewhere else, but we only know this house.
        Assert.Equal((Hut, null), (NeighborNews.Place(World, _city), Age(English)));
        Go(12);
        Assert.Equal(("Seen today", "Lo vimos hoy"), (Age(English), Age(Spanish)));
        World.Destroy(_hut);
        _town.Run(Calendar.TicksPerDay);
        Assert.Equal(("Seen yesterday", "Lo vimos ayer"), (Age(English), Age(Spanish)));
        _town.Run(Calendar.TicksPerDay);
        Assert.Equal(("Seen 2 days ago", "Lo vimos hace 2 días"), (Age(English), Age(Spanish)));
    }

    [Fact]
    public void A_stranger_has_no_city_with_a_name_before_we_know_one_of_their_houses()
    {
        var stranger = _town.Puppet(14, 55).For(_town, _city);
        Sights.Begin(World, new(true, true));
        Assert.Equal("Lives in a city that we do not know", PersonWords.Job(World, English, stranger.Id));
        Go(56);
        Assert.Equal("Lives in Veii", PersonWords.Job(World, English, stranger.Id));
    }

    [Fact]
    public void Who_talked_to_us_stays_known_when_the_only_house_that_we_saw_is_gone()
    {
        Sights.Begin(World, new(true, true));
        World.Set(World.Create(), new Relation(_city, Ownership.FirstCity, new([]), Talks: 1));
        Go(56);
        World.Destroy(_hut);
        _town.Run(2 * SightSystem.Round);
        Assert.Equal((true, null), (NeighborNews.IsMet(World, _city), NeighborNews.Place(World, _city)));

        // And no gift can go to a place that nobody knows.
        Assert.StartsWith("We do not know where", RelationWords.GiftObstacle(World, English, _city), StringComparison.Ordinal);
    }

    [Fact]
    public void A_messenger_on_the_way_is_a_secret()
    {
        Sights.Begin(World, new(true, true));
        _town.Meet(_city);
        Assert.False(NeighborNews.IsMet(World, _city));
    }

    [Fact]
    public void Without_fog_a_place_that_we_know_has_no_old_news()
    {
        Sights.Begin(World, new(false, false));
        Assert.Null(NeighborNews.Place(World, _city));
        Go(56);
        var place = NeighborNews.Place(World, _city);
        Go(12);
        Assert.Equal((Hut, Hut, null), (place, NeighborNews.Place(World, _city), Age(English)));
    }

    [Fact]
    public void Empty_houses_are_news_only_for_somebody_who_sees_them()
    {
        Sights.Begin(World, new(true, true));
        Go(56);
        Assert.Contains("Nobody lives", NeighborNews.Summary(World, English, _city), StringComparison.Ordinal);
        Go(12);
        Assert.DoesNotContain("Nobody lives", NeighborNews.Summary(World, English, _city), StringComparison.Ordinal);
        Assert.NotEqual(English["stance.empty"], RelationWords.StanceOf(World, English, _city).Text);
        Assert.False(Ownership.HasPeople(World, _city));
    }
}
