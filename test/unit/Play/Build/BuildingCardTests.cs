using Terra.Play.Build;
using Terra.Play.Civilizations;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Money;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Build;

// Before the click, the player knows what a building is for, what it needs, how long it takes and what it gives.
public sealed class BuildingCardTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Texts Spanish = Texts.Load("es");
    private readonly SmallTown _town = new();

    private World World => _town.World;

    // The city has enough of everything, so no number has a warning.
    private void Fill() => _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 80), (Good.Stone, 80), (Good.Straw, 80), (Good.Clay, 80));

    private static string Read(CardRow row) => $"{row.Title}: {string.Join(" | ", row.Items.Select(item => $"{(item.IsMissing ? "!" : "")}{item.Text}"))}";

    internal static string UseOf(World world, Texts texts, BuildingType type) => Read(BuildingCards.Of(world, texts, new(type)).Rows.Single(row => row.Part == CardPart.Use));

    private string[] Rows(Texts texts, BuildingType type) => [.. BuildingCards.Of(World, texts, new(type)).Rows.Select(Read)];

    [Fact]
    public void The_card_of_a_well_says_all_of_it_with_simple_words()
    {
        Fill();
        Assert.Equal(
            ["Needs: 2 wood | 4 stone", "To build: 2 h with one person | up to 4 builders", "Makes: water", "Work: 1 job", "Where: only over ground water"],
            Rows(English, BuildingType.DugWell));
        Assert.Equal(
            ["Necesita: 2 madera | 4 piedra", "Obra: 2 h con una persona | hasta 4 constructores", "Produce: agua", "Trabajo: 1 puesto", "Dónde: solo sobre agua subterránea"],
            Rows(Spanish, BuildingType.DugWell));
    }

    [Theory]
    [InlineData(BuildingType.Farm, "To build: 2 h with one person | up to 4 builders")]
    [InlineData(BuildingType.School, "To build: 7 h with one person | up to 4 builders")]
    [InlineData(BuildingType.BrickHouse, "To build: 8 h with one person | up to 4 builders")]
    [InlineData(BuildingType.Road, "To build: 40 min for each 2 m | up to 4 builders")]
    [InlineData(BuildingType.Farm, "Makes: up to 120 sacks of grain each harvest")]
    [InlineData(BuildingType.Farm, "Advantage: 80 more sacks each harvest and 1 more job than the small\u00a0field")]
    [InlineData(BuildingType.WoodCamp, "Advantage: 1 more job than the chopping place")]
    [InlineData(BuildingType.BrickHouse, "Advantage: 1 more bed and 20 more mood than the hut")]
    [InlineData(BuildingType.BrickHouse, "Gives: 6 beds | +20 mood")]
    [InlineData(BuildingType.Bakery, "Makes: bread | with flour, water and wood")]
    [InlineData(BuildingType.Temple, "Advantage: 10 more mood and 7 more visitors than the shrine")]
    [InlineData(BuildingType.Temple, "Use: up to 16 visitors")]
    [InlineData(BuildingType.Temple, "Gives: up to +25 mood for each visitor")]
    [InlineData(BuildingType.Store, "Advantage: room for 50 more of each food and 2 more jobs than the shelter")]
    [InlineData(BuildingType.Well, "Work: 1 job")]
    [InlineData(BuildingType.Well, "Advantage: 100% more water than the dug well")]
    [InlineData(BuildingType.Bakery, "Advantage: burns 50% less wood than the clay oven")]
    [InlineData(BuildingType.School, "Makes: knowledge | with wood and bread")]
    [InlineData(BuildingType.School, "Work: 1 job")]
    [InlineData(BuildingType.School, "Use: up to 8 pupils")]
    [InlineData(BuildingType.Shrine, "Use: up to 9 visitors")]
    [InlineData(BuildingType.Shrine, "Gives: up to +15 mood for each visitor")]
    [InlineData(BuildingType.Market, "Use: up to 12 visitors")]
    [InlineData(BuildingType.Shelter, "Gives: room: 80 of each building good | 30 of each other good | 16 of each tool")]
    [InlineData(BuildingType.Store, "Gives: room: 80 of each good | 16 of each tool")]
    [InlineData(BuildingType.StoneBridge, "Needs: 1 wood | 4 stone | for each 2 m | wood comes back at the end")]
    [InlineData(BuildingType.StoneBridge, "Advantage: carts cross it too")]
    [InlineData(BuildingType.ToolBench, "Makes: tools | with wood and stone")]
    [InlineData(BuildingType.ToolBench, "Work: 1 free person at a time")]
    public void Each_number_comes_from_the_rules(BuildingType type, string row)
    {
        Fill();
        Assert.Contains(row, Rows(English, type));
    }

    // A row that promises something better would be false: the simplest building of a role and the only one have no better side.
    [Theory]
    [InlineData(Civilization.Rome, BuildingType.Hut)]
    [InlineData(Civilization.Rome, BuildingType.DugWell)]
    [InlineData(Civilization.Rome, BuildingType.Market)]
    [InlineData(Civilization.Egypt, BuildingType.Well)]
    [InlineData(Civilization.Egypt, BuildingType.Temple)]
    public void A_building_that_gives_nothing_more_does_not_say_that_it_is_better(Civilization people, BuildingType type)
    {
        Culture.Settle(World, people);
        Assert.DoesNotContain(BuildingCards.Of(World, English, new(type)).Rows, row => row.Part == CardPart.Better);
    }

    // The player reads it in one look, in each language.
    [Fact]
    public void Each_later_building_says_what_is_better_in_few_words()
    {
        var people = PeopleKinds.Of(Civilization.Rome);
        foreach (var type in people.Buildings.Where(type => people.Alike(type).First() != type))
        {
            foreach (var texts in (Texts[])[English, Spanish])
            {
                var better = BuildingCards.Of(World, texts, new(type)).Rows.Single(row => row.Part == CardPart.Better).Items[0].Text;
                var gain = better.Replace($" {(texts.Has($"than.{people.Alike(type).First()}") ? texts[$"than.{people.Alike(type).First()}"] : "")}", "", StringComparison.Ordinal);
                Assert.True(gain.Split(' ', '\u00a0').Length <= (type is BuildingType.Well or BuildingType.Temple ? 8 : 10), gain);
            }
        }
    }

    [Fact]
    public void A_good_that_the_city_lacks_shows_how_much_is_there()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 80), (Good.Stone, 1));
        var card = BuildingCards.Of(World, English, new(BuildingType.DugWell));
        Assert.Equal("Needs: 2 wood | !1/4 stone", Read(card.Rows[0]));
        Assert.Equal(("", "The site waits for the missing goods."), (card.Block, card.Note));
    }

    [Fact]
    public void The_reason_that_blocks_a_building_has_its_own_place()
    {
        Fill();
        Assert.Equal("", BuildingCards.Of(World, English, new(BuildingType.Hut)).Block);
        _town.Run(1);
        var card = BuildingCards.Of(World, English, new(BuildingType.BrickHouse));
        Assert.StartsWith("Not known yet: ", card.Block, StringComparison.Ordinal);
        Assert.Equal("Click: see all ways to learn it", card.Note);
        Assert.NotEmpty(card.Rows);
    }

    // The seller is the work of a market, and only a city with coins needs one.
    [Fact]
    public void With_coins_a_market_has_work_and_each_building_says_what_its_work_costs()
    {
        Fill();
        Assert.DoesNotContain(Rows(English, BuildingType.Market), row => row.StartsWith("Work", StringComparison.Ordinal));
        World.Set(World.Create(), new Chest(Ownership.FirstCity, 50_000, 0));
        Assert.Contains("Work: 1 job", Rows(English, BuildingType.Market));
        Assert.Matches(@"^To build: 2 h with one person \| up to 4 builders \| about \d+ coins$", Rows(English, BuildingType.DugWell)[1]);
    }

    [Fact]
    public void A_change_of_many_buildings_has_the_price_of_all_of_them()
    {
        Fill();
        int[] huts = [_town.Building(BuildingType.Hut, 20, 20).Id, _town.Building(BuildingType.Hut, 30, 20).Id];
        var design = new Design(BuildingType.DugWell);
        var change = Replacing.Of(World, huts, design);
        var card = BuildingCards.Of(World, English, design, change, new WorkAnswers().Of(World, change));
        Assert.Equal("Needs: 4 wood | 8 stone", Read(card.Rows[0]));
        Assert.EndsWith("| up to 8 builders", Read(card.Rows[1]), StringComparison.Ordinal);
        Assert.Equal("2 of 2 fit", card.Note);
        var bad = Replacing.Of(World, [_town.Building(BuildingType.DugWell, 40, 40).Id], design);
        Assert.NotEmpty(BuildingCards.Of(World, English, design, bad, null).Block);
    }

    // A new building of a people must bring all its words, in each language.
    [Fact]
    public void Each_building_of_each_people_has_a_whole_card_in_each_language()
    {
        foreach (var civilization in CivilizationKinds.Offered)
        {
            var town = new SmallTown(8);
            town.Deposit(1, 100, Good.Clay);
            Culture.Settle(town.World, civilization);
            var designs = PeopleKinds.Of(civilization).Buildings.Select(type => new Design(type))
                .Concat(PieceKinds.All.SelectMany(kind => kind.Opens).Where(design => design.People is { } people && people != civilization));
            foreach (var (texts, design) in Texts.Languages.Select(language => Texts.Load(language).In(civilization)).SelectMany(texts => designs.Select(design => (texts, design))))
            {
                var card = BuildingCards.Of(town.World, texts, design);
                var words = $"{card.Name}. {card.About} {string.Join(". ", card.Rows.Select(row => row.Name))}";
                Assert.DoesNotMatch(@"[a-z]\.[A-Za-z]|\{|@", words);
                Assert.DoesNotContain(card.Rows, row => row.Items.Count == 0);
                Assert.Contains(card.Rows, row => row.Part == CardPart.Build);

                // Only a road, a bridge and a canal have nothing to show but their purpose.
                Assert.True(BuildingKinds.IsOpen(design.Type) || BuildingKinds.RoleOf(design.Type) == Role.Stable
                    || card.Rows.Any(row => row.Part is CardPart.Makes or CardPart.Gives), $"{design}: {words}");
                Assert.DoesNotMatch(@"\b(from [0-9]|for two|desde [0-9]|para dos)", words);
                Assert.True(card.About.Split(' ').Length <= 10, card.About);
            }
        }
    }
}
