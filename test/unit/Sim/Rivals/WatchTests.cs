using Terra.Rivals;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Rivals;

// The watch reads the state of the world. So these worlds have no rules, and each test writes the state itself.
public sealed class WatchTests
{
    private readonly World _world;
    private readonly int _city;
    private readonly CityWatch _watch;
    private readonly CityWatch _ours;

    public WatchTests()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Wood, 30)], [(Good.Wood, 60)]);
        (_world, _city) = (town.World.Copy([]), city);
        (_watch, _ours) = (new(_world, city, 1), new(_world, Ownership.FirstCity, 0));
    }

    private Story After(int days)
    {
        while (_world.Now < days * Core.Calendar.TicksPerDay)
        {
            _world.Tick();
            if (_world.Now % 10 == 0)
            {
                _watch.Look();
                _ours.Look();
            }
        }
        return _watch.Tell("mayor-1", 1);
    }

    private Entity Site(BuildingType type, int c, int r) => Construction.Found(_world, new(type, c, r, 0), false, _city);

    [Fact]
    public void A_site_that_goes_away_or_waits_for_a_year_is_a_plan_that_nobody_follows()
    {
        var (ready, gone) = (Site(BuildingType.Hut, 60, 20), Site(BuildingType.Hut, 60, 40));
        Site(BuildingType.Hut, 60, 60);
        _watch.Look();
        _world.Remove<Site>(ready);
        _world.Destroy(gone);
        Assert.Equal(1, After(1).GivenUp);
        Assert.Equal(2, After(6).GivenUp);
    }

    [Fact]
    public void Each_messenger_counts_once_and_a_day_with_nobody_is_quiet()
    {
        var person = Ownership.All<Citizen>(_world, _city)[0].Entity;
        var journey = new Journey(Ownership.FirstCity, Purpose.Complain, 0, Stage.Go, 0, Load.None, Load.None);
        _world.Set(person, journey);
        _watch.Look();
        _world.Set(person, journey with { Stage = Stage.Wait });
        _watch.Look();
        _world.Remove<Journey>(person);
        var story = After(2);
        Assert.Equal((1, 1, 3), (story.Messages, story.Complaints, story.QuietHalfDays));
        Assert.Contains("messenger: Complain", story.Days[0].Events);
    }

    [Fact]
    public void Only_the_city_that_breaks_its_word_counts_a_broken_deal()
    {
        Entity Agree()
        {
            var entity = _world.Create();
            _world.Set(entity, new Deal(_city, 0, new([DealPart.Goods(Good.Wood, 1)]), new([DealPart.Goods(Good.Bread, 1)]), DealState.Offered, _world.Now));
            DealRules.Agree(_world, entity, _world.Get<Deal>(entity));
            return entity;
        }
        Entity[] deals = [Agree(), Agree(), Agree()];
        _watch.Look();
        _ours.Look();
        DealRules.Drop(_world, deals[0]);
        After(1);
        DealRules.Break(_world, deals[1], 0);
        var story = After(2);
        Assert.Equal((3, 3), (story.DealsMade, story.DealsKept));
        var ours = _ours.Tell("mayor-1", 1);
        Assert.Equal((3, 2), (ours.DealsMade, ours.DealsKept));
    }

    [Fact]
    public void Goods_that_lie_there_all_year_are_unused()
    {
        var store = Ownership.All<Stock>(_world, _city)[0].Entity;
        After(2);
        _world.Set(store, new Stock(Amounts.Of((Good.Wood, 12))));
        After(3);
        _world.Set(store, new Stock(Amounts.Of((Good.Wood, 80))));
        Assert.Equal(12, After(5).Unused);
        Assert.Equal(80, After(8).Unused);
    }

    [Fact]
    public void A_war_has_a_beginning_a_reason_and_an_end()
    {
        var wars = new WarWatch(_world, Ownership.Cities(_world));
        Incidents.Report(_world, _city, Ownership.FirstCity, new(0, 0), true);
        Wars.Begin(_world, _city, Ownership.FirstCity);
        wars.Look();
        After(2);
        Wars.End(_world, _city, Ownership.FirstCity);
        wars.Look();
        Assert.Equal(new WarNote(1, 1, "Violence (30 points)", 2, "peace"), Assert.Single(wars.Tell()));
    }

    [Fact]
    public void The_table_has_one_column_for_each_version_and_reads_the_messages_only_beside_the_player()
    {
        var story = After(4) with { Messages = 4 };
        Assert.Matches(@"Messages +\| +4\.0 \|", Table.Of([("mayor-1", [story, story with { Place = 0, Messages = 0 }])]));
        var table = Table.Of([("mayor-1", [story]), ("mayor-2", [story with { DealsMade = 3 }])]);
        Assert.Contains("mayor-2", table.Split('\n')[0], StringComparison.Ordinal);
        Assert.Contains(" 3.0 / 0 |", table, StringComparison.Ordinal);
    }

    [Fact]
    public void The_command_for_a_bad_land_plays_as_many_years_as_the_table()
    {
        var story = After(1);
        Assert.Contains("`bun run rivals watch 1 mayor-1 mayor-1 --years=2`", Table.WorstOf([new(1, [story, story], [])], 2), StringComparison.Ordinal);
    }

    [Fact]
    public void The_table_of_the_towns_says_what_stands_in_each_year_and_how_long_the_pay_was_low()
    {
        DayNote Day(int number, int pay, params BuildingType[] buildings) => new(number, 20, 0, 0, 0, 0, 0, 0, []) { Stage = 1, Buildings = buildings, Pay = pay };
        var timber = After(1) with { Days = [.. Enumerable.Range(1, 12).Select(number => Day(number, number is > 1 and < 11 ? 80 : 100, number < 8 ? [BuildingType.Hut] : [BuildingType.Hut, BuildingType.TimberHouse, BuildingType.TimberHouse]))] };
        var mud = timber with { Days = [.. Enumerable.Range(1, 12).Select(number => Day(number, 100, BuildingType.Hut))] };
        var table = TownTable.Of("mayor-1", [timber, mud]);
        Assert.Contains("| In percent: most homes are better than a hut | 0 | 50 | 50 |", table, StringComparison.Ordinal);
        Assert.Contains("| Home: TimberHouse | 0 (0%) | 1.0 (50%) | 1.0 (50%) |", table, StringComparison.Ordinal);
        Assert.Contains("2.3 years. Cities with more than two years of it: 1.", table, StringComparison.Ordinal);
    }
}
