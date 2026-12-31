using Terra.Play.Money;
using Terra.Play.Panels;
using Terra.Play.Wishes;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Money;
using Terra.Sim.Tests.Living;
using Terra.Sim.Tests.Money;
using Xunit;

namespace Terra.Play.Tests.Money;

// What the screen says about the comforts: the dream of a person, the price of a better home and the wish of the families.
public sealed class ComfortScreenTests
{
    private static readonly Texts English = Texts.Load("en");

    private const int HalfHour = 30 * 60 * World.TicksPerSecond;

    [Theory]
    [InlineData("en", "warm clothes", "No store near home")]
    [InlineData("es", "ropa de abrigo", "Ningún almacén cercano")]
    public void A_person_with_a_dream_has_a_bar_with_the_saved_coins(string language, string what, string gone)
    {
        var (town, texts) = (Selling(), Texts.Load(language));
        var wife = town.Couples[0].Wife;
        Assert.Null(CoinWords.Dream(town.World, texts, wife));
        town.World.Set(wife, new Dream(Good.Clothes, town.World.Now));
        Save(town, 78);
        var (way, words, more) = CoinWords.Dream(town.World, texts, wife)!.Value;
        Assert.Equal(new MeterState(20, 40), way);
        Assert.Contains(what, words, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("20", more, StringComparison.Ordinal);
        Assert.Contains(gone, more, StringComparison.Ordinal);
    }

    // The first pottery must show on the page what it earned.
    [Theory]
    [InlineData("en", "Yesterday, families paid 32 coins for comforts")]
    [InlineData("es", "Ayer, las familias pagaron 32 monedas por comodidades")]
    public void The_page_of_the_chest_says_what_comforts_brought_in(string language, string words)
    {
        var (town, texts) = (Selling(), Texts.Load(language));
        Assert.DoesNotContain(Lines(), line => line.Contains(words[..words.IndexOf("32", StringComparison.Ordinal)], StringComparison.Ordinal));
        CoinRules.Change(town.World, Ownership.FirstCity, chest => chest with { Yesterday = chest.Yesterday with { Comfort = 32 * CoinRules.Hundred } });
        Assert.StartsWith(words, Lines()[0], StringComparison.Ordinal);

        IReadOnlyList<string> Lines() => CoinSheet.Of(town.World, texts, []).More;
    }

    [Fact]
    public void A_free_better_home_says_what_a_family_pays_for_it()
    {
        var town = Selling();
        var (house, hut) = (town.Town.Building(BuildingType.BrickHouse, 60, 60), town.Town.Building(BuildingType.Hut, 70, 60));
        Assert.Contains("80 coins", CoinWords.FreeHome(town.World, English, house), StringComparison.Ordinal);
        Assert.Null(CoinWords.FreeHome(town.World, English, hut));
        Assert.Null(CoinWords.FreeHome(town.World, English, town.Homes[0]));
    }

    [Theory]
    [InlineData("en", "6 families would buy pots")]
    [InlineData("es", "6 familias comprarían vasijas")]
    public void Families_with_savings_wish_for_the_first_thing_that_the_city_can_make(string language, string count)
    {
        var (town, texts) = (Selling(), Texts.Load(language));
        Save(town, 60);
        Assert.Null(ComfortWish.Find(town.World, null));
        Save(town, 300);
        var wish = Learned(town);
        Assert.Equal((Good.Pot, 6), (wish.Good, wish.Homes.Count));
        var words = WishWords.Words(town.World, texts, wish);
        Assert.Contains(count, words, StringComparison.Ordinal);
        Assert.Contains(texts[$"building.{wish.Needs}"], words, StringComparison.Ordinal);
        Assert.StartsWith(language == "en" ? PersonWords.Name(town.World, texts, wish.Speaker(town.World)) : "A ", WishWords.Line(town.World, texts, wish), StringComparison.Ordinal);
        Assert.DoesNotContain("step.", texts[$"step.{wish.Needs}"], StringComparison.Ordinal);

        // One family is enough to keep the wish in the list, but not to begin it.
        Save(town, 60);
        town.World.Set(town.Couples[0].Man, new Purse(300 * CoinRules.Hundred, 0, PurseDay.None, PurseDay.None));
        Assert.Null(ComfortWish.Find(town.World, null));
        Assert.Single(ComfortWish.Find(town.World, wish)!.Homes);
    }

    // Each building that the button can give has its words.
    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_comfort_has_a_row_and_each_step_to_it_has_a_button(string language)
    {
        var (town, texts) = (Selling(), Texts.Load(language));
        Assert.All(Comforts.Of(town.World), good =>
        {
            Assert.DoesNotContain("wish.", texts[$"wish.comfort.{good}", "Livia"] + texts[$"wish.good.{good}"], StringComparison.Ordinal);
            Assert.All(Culture.PeopleOf(town.World).Makers(good), maker => Assert.DoesNotContain("step.", texts[$"step.{maker}"], StringComparison.Ordinal));
        });
    }

    // A wish for pots waits when the first half hour ends, and nobody looked for the others yet.
    [Fact]
    public void A_wish_for_goods_does_not_stop_the_first_search()
    {
        var town = Selling();
        town.Town.Building(BuildingType.Store, 80, 80, 0, (Good.Wood, 900));
        Save(town, 300);
        Learned(town);
        Assert.True(town.World.Now < HalfHour);
        var list = new WishList("", _ => Task.FromResult<IReadOnlyList<PeopleWish>>([]));
        list.Update(town.World);
        town.Town.WaitUntil(HalfHour);
        Save(town, 300);
        for (var i = 0; i < 3; i++)
        {
            list.Update(town.World);
            town.Town.Run(10);
        }
        Assert.Equal("wish:comfort:Pot", Assert.Single(list.Notices(town.World, English)).Id);
    }

    private static ComfortWish Learned(CoinTown town)
    {
        var wish = ComfortWish.Find(town.World, null);
        Assert.NotNull(wish);
        return wish;
    }

    private static CoinTown Selling()
    {
        var town = new CoinTown();
        town.UntilSale();
        return town;
    }

    private static void Save(CoinTown town, int coins)
    {
        foreach (var (head, purse) in town.World.All<Purse>())
        {
            town.World.Set(head, purse with { Coins = coins * CoinRules.Hundred });
        }
    }
}
