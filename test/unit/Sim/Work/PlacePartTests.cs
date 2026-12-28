using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Money;
using Terra.Sim.Pastimes;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// Two words for all that people do at a building: they work there, or they use it.
public sealed class PlacePartTests
{
    private readonly SmallTown _town = new();

    private World World => _town.World;

    [Fact]
    public void Each_errand_at_a_building_is_work_or_use()
    {
        var (mill, store, school, well) = (_town.Building(BuildingType.Mill, 10, 10), _town.Building(BuildingType.Store, 20, 10), _town.Building(BuildingType.School, 30, 10), _town.Building(BuildingType.Well, 40, 10));
        var (home, farm, site) = (_town.Building(BuildingType.Hut, 10, 30), _town.Farm(20, 40, 8), _town.Site(BuildingType.Hut, 40, 30));
        var plot = World.Get<Field>(farm)!.Plot(0);
        var (tree, marked, bush) = (_town.Tree(50, 50), _town.Tree(52, 50), _town.Wild(WildType.BerryBush, 54, 50));
        World.Set(marked, new Felling(site.Id));
        var person = _town.Settler(12, 20);
        World.Set(person, new Resident(home.Id));

        foreach (var kind in Enum.GetValues<ErrandKind>())
        {
            (Errand Errand, (PlacePart, int)? Wanted)[] cases = kind switch
            {
                ErrandKind.Haul => [(new(kind, store.Id, mill.Id, Good.Flour, 1), (PlacePart.Work, store.Id)), (new(kind, home.Id, store.Id, Good.Wood, 1) { ForHome = home.Id }, (PlacePart.Use, home.Id))],
                ErrandKind.Build => [(new(kind, site.Id), (PlacePart.Work, site.Id))],

                // A tree is no building. One that stands in the way of a site is a part of its work, and nobody pays for the own firewood.
                ErrandKind.Chop => [(new(kind, tree.Id), null), (new(kind, marked.Id), (PlacePart.Work, site.Id)), (new(kind, tree.Id, 0, Good.Wood, 4) { ForHome = home.Id }, null)],
                ErrandKind.Craft or ErrandKind.MakeTool => [(new(kind, mill.Id, 0, Good.StoneAxe), (PlacePart.Work, mill.Id))],
                ErrandKind.Sow or ErrandKind.Harvest => [(new(kind, plot.Id), (PlacePart.Work, farm.Id))],
                ErrandKind.Gather or ErrandKind.Hunt => [(new(kind, bush.Id), null), (new(kind, bush.Id) { ForHome = home.Id }, null)],
                ErrandKind.Demolish or ErrandKind.Train or ErrandKind.Herd or ErrandKind.Sell or ErrandKind.Park => [(new(kind, mill.Id), (PlacePart.Work, mill.Id))],
                ErrandKind.Learn => [(new(kind, school.Id), (PlacePart.Use, school.Id))],
                ErrandKind.Mourn => [(new(kind, tree.Id), null)],
                ErrandKind.Fetch => [(new(kind, home.Id, store.Id, Good.Bread, 1), (PlacePart.Use, store.Id)), (new(kind, home.Id), (PlacePart.Use, home.Id))],
                ErrandKind.Eat or ErrandKind.Dress => [(new(kind, 0, store.Id, Good.Bread, 1), (PlacePart.Use, store.Id)), (new(kind, 0, 0, Good.Bread, 1), null)],
                ErrandKind.Drink => [(new(kind, well.Id), (PlacePart.Use, well.Id)), (new(kind, 0), null)],
                ErrandKind.Sleep or ErrandKind.Warm => [(new(kind, home.Id), (PlacePart.Use, home.Id)), (new(kind, 0), null)],
                _ => throw new InvalidOperationException($"Is {kind} work or use? Write it here."),
            };
            foreach (var (errand, wanted) in cases)
            {
                World.Set(person, errand);
                Assert.Equal((errand, wanted), (errand, PlaceParts.At(World, person) is { } at ? (at.Part, at.Place) : null));

                // Work is exactly what a city with coins pays.
                Assert.True(wanted?.Item1 != PlacePart.Work || WageSystem.Of(World, person) is not null);
                Assert.True(wanted?.Item1 != PlacePart.Use || WageSystem.Of(World, person) is null);
            }
        }
    }

    [Fact]
    public void Each_action_with_no_errand_at_a_building_is_work_or_use()
    {
        var place = _town.Building(BuildingType.Mill, 10, 10);
        var me = _town.Puppet(20, 20);
        foreach (var deed in Enum.GetValues<Deed>())
        {
            PlacePart? wanted = deed switch
            {
                // On the way, in a fight or at the poles of a cart, nobody does something at a building.
                Deed.Wait or Deed.Walk or Deed.Enter or Deed.Stride or Deed.TakePoles or Deed.LetGo or Deed.Strike or Deed.Guard or Deed.Dodge or Deed.Mourn => null,
                Deed.Take or Deed.Put or Deed.Chop or Deed.Build or Deed.Sow or Deed.Harvest or Deed.Gather or Deed.Throw or Deed.MakeTool or Deed.Dig or Deed.Grind or Deed.Bake or Deed.DrawWater
                    or Deed.Demolish or Deed.Teach or Deed.Shear or Deed.Weave or Deed.Carve or Deed.Shape or Deed.Herd or Deed.Train => PlacePart.Work,
                Deed.Learn or Deed.Eat or Deed.Drink or Deed.Sleep or Deed.Kindle or Deed.Dress or Deed.Browse or Deed.Pray or Deed.Talk or Deed.Play or Deed.Rest or Deed.Celebrate => PlacePart.Use,
                _ => throw new InvalidOperationException($"Is {deed} work or use? Write it here."),
            };
            World.Set(me, new Doing(new(deed, place.Id), 0, 0));
            Assert.Equal((deed, wanted), (deed, PlaceParts.At(World, me)?.Part));
        }
    }

    [Fact]
    public void A_site_has_four_places_for_builders_and_who_carries_there_stands_apart()
    {
        var site = _town.Site(BuildingType.Hut, 30, 30);
        World.Set(site, new Stock(Amounts.Of((Good.Wood, 4))));
        var (store, mill) = (_town.Building(BuildingType.Store, 10, 10), _town.Building(BuildingType.Mill, 10, 20));
        var (builder, miller, carrier) = (_town.Person(29, 28), _town.Person(31, 28), _town.Person(12, 12));
        World.Set(miller, new Job(mill.Id, true));
        World.Set(builder, new Errand(ErrandKind.Build, site.Id));
        World.Set(miller, new Errand(ErrandKind.Build, site.Id));
        World.Set(carrier, new Errand(ErrandKind.Haul, site.Id, store.Id, Good.Wood, 2));

        Assert.Equal(Construction.MostBuilders, PlaceParts.WorkPlaces(World, site));
        Assert.Equal([builder, miller], PlaceParts.Workers(World, site));
        Assert.Equal([carrier], PlaceParts.Carriers(World, site));

        // The job of the mill stays, and the work of these hours is at the site.
        Assert.Equal([miller], PlaceParts.Workers(World, mill));
        Assert.Equal((site.Id, site.Id, 0), (PlaceParts.ForNow(World, builder), PlaceParts.ForNow(World, miller), PlaceParts.ForNow(World, carrier)));
    }

    [Fact]
    public void Who_cuts_the_trees_of_a_site_works_there_and_has_no_limit()
    {
        var site = _town.Site(BuildingType.Hut, 30, 30);
        var tree = _town.Tree(31, 31);
        World.Set(tree, new Felling(site.Id));
        var person = _town.Person(29, 28);
        World.Set(person, new Errand(ErrandKind.Chop, tree.Id));
        Assert.Equal(0, PlaceParts.WorkPlaces(World, site));
        Assert.Equal([person], PlaceParts.Workers(World, site));
        Assert.Equal(site.Id, PlaceParts.ForNow(World, person));
    }

    [Fact]
    public void A_market_has_only_visitors_until_the_city_has_coins()
    {
        var market = _town.Building(BuildingType.Market, 30, 30);
        var (host, guest, seller) = (_town.Settler(20, 20), _town.Settler(21, 20), _town.Settler(22, 20));
        World.Set(host, new Visit(Deed.Browse, market.Id, 0, 1));
        World.Set(guest, new Visit(Deed.Browse, market.Id, 5, 1));
        Assert.Equal((0, 12), (PlaceParts.WorkPlaces(World, market), PlaceParts.UsePlaces(World, market)));
        Assert.Equal([host, guest], PlaceParts.Users(World, market));

        World.Set(World.Create(), new Chest(Ownership.FirstCity, 50_000, 0));
        World.Set(seller, new Job(market.Id, false));
        World.Set(seller, new Errand(ErrandKind.Sell, market.Id));
        World.Set(seller, new Visit(Deed.Browse, market.Id, 1, 1));
        Assert.Equal((1, 11), (PlaceParts.WorkPlaces(World, market), PlaceParts.UsePlaces(World, market)));
        Assert.Equal([seller], PlaceParts.Workers(World, market));
        Assert.Equal([host, guest], PlaceParts.Users(World, market));

        // In the evening the seller can walk around there, and still stands only in one row.
        World.Remove<Errand>(seller);
        Assert.Equal([host, guest], PlaceParts.Users(World, market));
    }

    // The rules end the visit one moment after the building went away, and the screen asks in between.
    [Fact]
    public void A_visit_to_a_building_that_went_away_is_no_use()
    {
        var market = _town.Building(BuildingType.Market, 30, 30);
        var child = _town.Settler(20, 20, 8);
        World.Set(child, new Visit(Deed.Browse, market.Id, 0, 1));
        World.Destroy(market);
        Assert.Null(PlaceParts.At(World, child));
    }

    [Fact]
    public void A_school_has_one_teacher_and_eight_pupils()
    {
        var school = _town.Building(BuildingType.School, 30, 30);
        var (teacher, pupil) = (_town.Settler(20, 20), _town.Settler(21, 20, 8));
        World.Set(teacher, new Job(school.Id, false));
        World.Set(teacher, new Errand(ErrandKind.Craft, school.Id));
        World.Set(pupil, new Errand(ErrandKind.Learn, school.Id));
        Assert.Equal((1, Terra.Sim.Knowledge.Schools.Seats), (PlaceParts.WorkPlaces(World, school), PlaceParts.UsePlaces(World, school)));
        Assert.Equal([teacher], PlaceParts.Workers(World, school));
        Assert.Equal([pupil], PlaceParts.Users(World, school));
    }
}
