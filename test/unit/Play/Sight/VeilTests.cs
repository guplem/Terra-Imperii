using Terra.Play.Hearing;
using Terra.Play.Sight;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Trails;
using Terra.Sim.Transport;
using Terra.Sim.Water;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Sight;

// One person of ours is the only eye. Their things are around the column 14, where our person can stand or not.
public sealed class VeilTests
{
    private static readonly Vision Fog = new(IsMapKnown: true, HasFog: true);

    private readonly SmallTown _town = new(110);
    private readonly int _city;
    private readonly Entity _person;

    public VeilTests()
    {
        _city = _town.City(14, 55);
        _person = _town.Puppet(12, 55);
    }

    private World World => _town.World;

    private Veil Begin(Vision? vision = null)
    {
        Sights.Begin(World, vision ?? Fog);
        return Veil.Of(World)!;
    }

    // Each tick, as the clock does it.
    private World Run(Veil veil, int ticks)
    {
        var shown = veil.First;
        for (var i = 0; i < ticks; i++)
        {
            World.Tick();
            shown = veil.Cover(World.Copy([]));
        }
        return shown;
    }

    private World Go(Veil veil, int c, int r)
    {
        World.Set(_person, SmallTown.At(c, r));
        return Run(veil, Veil.Linger + (2 * SightSystem.Round));
    }

    private Entity Stranger(int c, int r)
    {
        var stranger = _town.Puppet(c, r).For(_town, _city);
        return stranger;
    }

    // The ground and the words come from this number, so a zone far away must not tell that somebody digs there.
    [Fact]
    public void A_zone_stays_as_it_was_at_the_last_look()
    {
        var zone = _town.Deposit(1, 100, heart: SmallTown.At(14, 55));
        var veil = Begin();
        void Dig(int left) => World.Set(zone, World.Get<Deposit>(zone) with { Left = left });
        Dig(90);
        Assert.Equal(90, Run(veil, SightSystem.Round).Get<Deposit>(zone).Left);
        Go(veil, 100, 100);
        Dig(40);
        Assert.Equal(90, Run(veil, SightSystem.Round).Get<Deposit>(zone).Left);
        Assert.Equal(40, Go(veil, 12, 55).Get<Deposit>(zone).Left);
    }

    // The people of our own quarry tell us, also when the middle of the zone is out of sight.
    [Fact]
    public void We_know_the_zone_where_we_dig()
    {
        var town = new SmallTown(110, (_, _) => Ground.Stone, zones: (_, _) => (1, 50));
        var zone = town.Deposit(1, 100, heart: SmallTown.At(100, 100));
        town.Building(BuildingType.Quarry, 10, 10);
        Sights.Begin(town.World, Fog);
        var veil = Veil.Of(town.World)!;
        town.World.Set(zone, town.World.Get<Deposit>(zone) with { Left = 70 });
        Assert.Equal(70, veil.Cover(town.World.Copy([])).Get<Deposit>(zone).Left);
    }

    [Fact]
    public void A_game_with_absolute_vision_has_no_veil()
    {
        Assert.Null(Veil.Of(World));
        Sights.Begin(World, Vision.Absolute);
        Assert.Null(Veil.Of(World));
    }

    [Fact]
    public void Nothing_of_a_stranger_is_there_when_nobody_looks()
    {
        var (near, far) = (Stranger(16, 55), Stranger(90, 55));
        var veil = Begin();
        Assert.True(veil.First.Has<Citizen>(near));
        foreach (var store in veil.First.Stores)
        {
            Assert.DoesNotContain(store.Items(), item => item.Id == far.Id);
        }
        Assert.True(veil.First.Has<Citizen>(_person));
        var shown = Go(veil, 100, 55);
        Assert.False(shown.Has<Citizen>(near));
        Assert.True(shown.Has<Citizen>(far));
        Assert.True(shown.Has<Position>(_person));
    }

    [Fact]
    public void A_cart_of_others_is_there_only_while_somebody_looks()
    {
        _town.Building(BuildingType.Store, 16, 50).For(_town, _city);
        _town.Run(1);
        var cart = Assert.Single(World.All<Carrier>()).Entity;
        var veil = Begin();
        Assert.True(veil.First.Has<Carrier>(cart));
        var shown = Go(veil, 100, 55);
        Assert.Equal((false, false), (shown.Has<Carrier>(cart), shown.Has<Position>(cart)));
        Assert.True(Go(veil, 12, 55).Has<Carrier>(cart));
    }

    [Fact]
    public void A_stranger_stays_until_the_picture_is_pale()
    {
        var stranger = Stranger(16, 55);
        var veil = Begin();
        var picture = new SightPicture(veil.First);
        World.Set(_person, SmallTown.At(100, 55));
        World shown;
        var at = ((55 / 4 * picture.Width) + (16 / 4)) * 4;
        Assert.True(picture.Pixels[at + 1] > 200);
        do
        {
            shown = Run(veil, 1);
            if (shown.Now % SightSystem.Round == 1)
            {
                picture.Follow(shown);
            }
        }
        while (shown.Has<Citizen>(stranger));
        Assert.Equal(0, picture.Pixels[at + 1]);
        Assert.InRange(shown.Now, Veil.Linger, Veil.Linger + (2 * SightSystem.Round));
    }

    [Fact]
    public void A_canal_of_others_stays_on_the_screen_when_nobody_looks()
    {
        var canal = _town.Building(BuildingType.Canal, 16, 50).For(_town, _city);
        _town.Run(1);
        var hidden = _town.Building(BuildingType.Canal, 90, 50).For(_town, _city);
        _town.Run(1);
        var veil = Begin();
        var bed = veil.First.Get<Channel>(canal);
        Assert.False(veil.First.Has<Channel>(hidden));
        Assert.Equal(bed, Go(veil, 60, 100).Get<Channel>(canal));

        // The other city fills it up, and we do not know it.
        World.Destroy(canal);
        Assert.Equal(bed, Go(veil, 60, 100).Get<Channel>(canal));
    }

    [Fact]
    public void A_building_of_others_stays_as_it_was_without_its_goods_and_its_change_waits_for_the_next_look()
    {
        var store = _town.Building(BuildingType.Store, 16, 50, 0, (Good.Wood, 5)).For(_town, _city);
        var site = _town.Site(BuildingType.Hut, 16, 60).For(_town, _city);
        var veil = Begin();
        Assert.True(veil.First.Has<Stock>(store));
        var shown = Go(veil, 100, 55);
        Assert.False(shown.Has<Stock>(store));
        World.Destroy(store);
        World.Remove<Site>(site);
        var later = _town.Building(BuildingType.Mill, 20, 50).For(_town, _city);
        var revision = shown.Revision<Building>();
        shown = Run(veil, 50);
        Assert.Equal(revision, shown.Revision<Building>());
        Assert.Equal((BuildingType.Store, _city), (shown.Get<Building>(store).Type, Ownership.Of(shown, store)));
        Assert.Equal((true, true, false), (shown.Has<Position>(store), shown.Has<Site>(site), shown.Has<Building>(later)));
        shown = Go(veil, 12, 55);
        Assert.Equal((false, false, true), (shown.Has<Building>(store), shown.Has<Site>(site), shown.Has<Building>(later)));
        Assert.True(shown.Revision<Building>() > revision);
    }

    // Else a stone that nobody can take away goes and comes with the fog.
    [Fact]
    public void A_grave_of_others_stays_when_somebody_saw_it()
    {
        var (seen, never) = (GraveAt(16, 55), GraveAt(60, 5));
        var veil = Begin();
        Assert.Equal((true, false), (veil.First.Has<Grave>(seen), veil.First.Has<Grave>(never)));
        var shown = Go(veil, 100, 55);
        shown = Run(veil, 50);
        Assert.Equal((true, true, true, _city), (shown.Has<Grave>(seen), shown.Has<Position>(seen), shown.Has<Sim.Lives.Life>(seen), Ownership.Of(shown, seen)));
        Assert.False(shown.Has<Grave>(never));
    }

    private Entity GraveAt(int c, int r)
    {
        var grave = World.Create();
        World.Set(grave, new Grave(new(1, Sex.Male, 0), 0, 0, DeathCause.OldAge, 0, 0, Civilization.Rome, false, 1));
        World.Set(grave, Sim.Lives.Life.None);
        World.Set(grave, SmallTown.At(c, r));
        return grave.For(_town, _city);
    }

    [Fact]
    public void A_stranger_in_sight_does_not_tell_of_a_house_out_of_sight()
    {
        // The number of the home decides which one keeps a light at night, so there are enough of them.
        var strangers = Enumerable.Range(0, 7).Select(i =>
        {
            var home = _town.Building(BuildingType.Hut, 80, 20 + (i * 8)).For(_town, _city);
            var stranger = Stranger(16, 50 + i);
            World.Set(stranger, new Resident(home.Id));
            World.Set(stranger, new Job(home.Id, false));
            World.Set(stranger, new Errand((i % 2) == 0 ? ErrandKind.Build : ErrandKind.Craft, home.Id));
            return stranger;
        }).ToList();
        World.Set(World.All<Land>()[0].Entity, new Vision(true, true));
        while (!Clock.IsNight(World.Now))
        {
            World.Tick();
        }
        strangers.ForEach(stranger => World.Set(stranger, SmallTown.At(13, 55)));
        World.Set(_person, SmallTown.At(12, 55));
        Sights.Begin(World, Fog);
        var shown = Veil.Of(World)!.First;
        Assert.All(strangers, stranger => Assert.True(shown.Has<Citizen>(stranger)));
        Assert.All(strangers, stranger => Assert.False(shown.Has<Resident>(stranger) || shown.Has<Job>(stranger)));
        Assert.Empty(HouseLights.Lit(shown));
        Assert.NotNull(TownEar.Listen(shown));
        var texts = Texts.Load("en");
        Assert.All(strangers, stranger => Assert.DoesNotContain(".", PersonWords.Doing(shown, texts, stranger.Id), StringComparison.Ordinal));
    }

    [Fact]
    public void A_remembered_house_has_no_light_and_no_people_when_we_see_the_owner_somewhere_else()
    {
        var home = _town.Building(BuildingType.Hut, 16, 50).For(_town, _city);
        var stranger = Stranger(16, 55);
        World.Set(stranger, new Resident(home.Id));
        var veil = Begin();
        Assert.True(veil.First.Has<Resident>(stranger));
        World.Set(stranger, SmallTown.At(98, 55));
        var shown = Go(veil, 100, 55);
        Assert.Equal((true, true, false), (shown.Has<Citizen>(stranger), shown.Has<Building>(home), shown.Has<Resident>(stranger)));

        // A new home out of sight, while nothing else changes.
        var other = _town.Building(BuildingType.Hut, 16, 70).For(_town, _city);
        World.Set(stranger, new Resident(other.Id));
        Assert.False(Run(veil, 1).Has<Resident>(stranger));
    }

    [Fact]
    public void A_site_does_not_change_any_more_from_the_moment_when_nobody_looks()
    {
        var site = _town.Site(BuildingType.Hut, 16, 50).For(_town, _city);
        var veil = Begin();
        World.Set(_person, SmallTown.At(100, 55));
        var shown = Run(veil, SightSystem.Round + 2);
        World.Remove<Site>(site);
        var before = shown.Get<Site>(site);
        Assert.Equal(before, Run(veil, 2).Get<Site>(site));
        Assert.Equal(before, Run(veil, 3 * Veil.Linger).Get<Site>(site));
    }

    [Fact]
    public void An_opened_game_still_has_the_remembered_buildings()
    {
        var hut = _town.Building(BuildingType.Hut, 16, 50).For(_town, _city);
        var site = _town.Site(BuildingType.Hut, 16, 60).For(_town, _city);
        Go(Begin(), 100, 55);
        World.Destroy(hut);
        World.Remove<Site>(site);
        var opened = Veil.Of(World)!.First;
        Assert.Equal((BuildingType.Hut, _city), (opened.Get<Building>(hut).Type, Ownership.Of(opened, hut)));
        Assert.Equal((true, true), (opened.Has<Position>(hut), opened.Has<Site>(site)));
    }

    [Fact]
    public void A_remembered_farm_keeps_its_field_as_it_was()
    {
        var farm = _town.Farm(14, 50, 12).For(_town, _city);
        var veil = Begin();
        var shown = Go(veil, 100, 55);
        var plot = World.Get<Field>(farm).Plot(0);
        var before = shown.Get<Plot>(plot);
        World.Set(plot, World.Get<Plot>(plot) with { SownAt = World.Now });
        Assert.Equal(before, Run(veil, 20).Get<Plot>(plot));
        World.Get<Field>(farm).Clear(World);
        World.Destroy(farm);
        shown = Run(veil, 20);
        Assert.True(shown.Has<Field>(farm) && shown.Has<Plot>(plot) && shown.Has<Position>(plot));
        shown = Go(veil, 12, 55);
        Assert.False(shown.Has<Field>(farm) || shown.Has<Plot>(plot) || shown.Has<Position>(plot));
    }

    [Fact]
    public void Trees_and_paths_change_only_when_somebody_looks()
    {
        var tree = _town.Tree(14, 50);
        var veil = Begin();
        Go(veil, 100, 55);
        World.Remove<Tree>(tree);
        var land = World.All<Land>()[0].Entity;
        int Wear(World world) => WornGround.Of(world).At(new(14, 52));
        World.Set(land, new WornGround([new(WornPatch.NumberOf(new(14, 52)), [.. Enumerable.Repeat(500, WornPatch.Side * WornPatch.Side)])]));
        var shown = Run(veil, 20);
        Assert.Equal((true, 0), (shown.Has<Tree>(tree), Wear(shown)));
        shown = Go(veil, 12, 55);
        Assert.False(shown.Has<Tree>(tree));
        Assert.True(Wear(shown) > 0);
    }

    [Fact]
    public void A_messenger_who_waits_for_us_and_our_own_goods_never_go_away()
    {
        var messenger = Stranger(16, 55);
        World.Set(messenger, new Journey(Ownership.FirstCity, Purpose.Greet, 0, Stage.Wait, 0, new(Good.None, 0), new(Good.None, 0)));
        var pile = World.Create();
        World.Set(pile, SmallTown.At(12, 52));
        World.Set(pile, new Pile(Good.Wood, 3, 0));
        World.Set(_person, SmallTown.At(100, 55));
        Sights.Begin(World, Fog);
        var shown = Veil.Of(World)!.First;
        Assert.True(shown.Has<Journey>(messenger) && shown.Has<Pile>(pile));
    }

    [Fact]
    public void The_clock_shows_the_veiled_world_and_keeps_the_whole_one_for_a_save()
    {
        var far = Stranger(90, 55);
        var veil = Begin();
        using var clock = new GameClock(veil.First, GameRules.Systems(), false, veil: veil);
        Assert.True(clock.Whole.Has<Citizen>(far));
        for (var i = 0; i < 30; i++)
        {
            clock.Update(0.1);
        }
        Assert.True(clock.Shown.Now > 10);
        Assert.Equal(clock.Shown.Moment, clock.Whole.Moment);
        Assert.False(clock.Shown.Has<Citizen>(far) || clock.Before.Has<Citizen>(far));
        Assert.True(clock.Whole.Has<Citizen>(far));
        // The rules never read the veil.
        var alone = World.Copy(GameRules.Systems());
        while (alone.Now < clock.Whole.Now)
        {
            alone.Tick();
        }
        Assert.Equal(alone.StateHash(), clock.Whole.StateHash());
    }
}
