using Terra.Play.Money;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Money;

public sealed class PaySheetTests
{
    private static readonly Texts English = Texts.Load("en");

    private readonly SmallTown _town = new(96);
    private readonly Entity _near;
    private readonly Entity _far;

    public PaySheetTests()
    {
        CoinRules.Allow(_town.World);
        _near = _town.Building(BuildingType.Quarry, 40, 40);
        _far = _town.Building(BuildingType.Quarry, 70, 70);
        CoinRules.Change(World, 0, chest => chest with { PaySince = 0, Coins = 1_000_000 });
    }

    private World World => _town.World;

    [Fact]
    public void Two_quarries_show_their_own_numbers_and_one_click_gives_the_base_back()
    {
        var row = Of(_far)!;
        Assert.Equal(("Pays 7 coins for 2 stones", false), (PayWords.Line(World, English, row), row.IsOwn));
        Give(PaySheet.OrderOf(row with { Rate = row.Rate with { Coins = 12 } }));
        Assert.Equal((7, false), (Of(_near)!.Rate.Coins, Of(_near)!.IsOwn));
        Assert.Equal((12, true), (Of(_far)!.Rate.Coins, Of(_far)!.IsOwn));
        Give(new ChooseOwnPay(_far.Id, null));
        Assert.Equal((7, false), (Of(_far)!.Rate.Coins, Of(_far)!.IsOwn));
    }

    // A click in a pause must show at once.
    [Fact]
    public void An_order_that_waits_counts_already()
    {
        Order[] waiting = [new ChoosePay(PaidWork.Place, BuildingType.Quarry, new(PayWay.Thing, 9, 0)), new ChooseOwnPay(_far.Id, new(PayWay.Day, 60, 0))];
        Assert.Equal(9, PaySheet.Of(World, waiting, _near)!.Rate.Coins);
        Assert.Equal(PayWay.Day, PaySheet.Of(World, waiting, _far)!.Rate.Way);
        Assert.Equal(9, PaySheet.City(World, waiting).Single(row => row.Type == BuildingType.Quarry && row.Work == PaidWork.Place).Rate.Coins);
        Assert.False(PaySheet.Of(World, [new ChooseOwnPay(_far.Id, new(PayWay.Day, 60, 0)), new ChooseOwnPay(_far.Id, null)], _far)!.IsOwn);
    }

    [Fact]
    public void The_page_has_only_the_work_of_this_city()
    {
        _town.Building(BuildingType.Hut, 20, 20);
        _town.Building(BuildingType.Store, 20, 40);
        var rows = PaySheet.City(World, []);
        Assert.Equal([BuildingType.Store, BuildingType.Quarry], rows.Where(row => row.Work == PaidWork.Place).Select(row => row.Type));
        Assert.Single(rows, row => row.Work == PaidWork.Site);

        // The number to bring stands there only for a store and a site.
        Assert.Equal([false, true, true], [.. rows.OrderBy(row => row.ShowsBring).Select(row => row.ShowsBring)]);
        Assert.False(rows.Single(row => row.Type == BuildingType.Store && row.Work == PaidWork.Place).HasCoins);
    }

    [Fact]
    public void A_place_with_no_work_and_a_city_with_no_coins_show_nothing()
    {
        Assert.Null(Of(_town.Building(BuildingType.Hut, 20, 20)));
        var quiet = new SmallTown(48);
        Assert.Null(PaySheet.Of(quiet.World, [], quiet.Building(BuildingType.Quarry, 20, 20)));
        Assert.Empty(PaySheet.City(quiet.World, []));
    }

    [Fact]
    public void The_tip_says_what_a_day_brings_and_which_work_comes_first()
    {
        var more = PayWords.More(World, English, Of(_near)!, true);
        Assert.Contains("earns about", more, StringComparison.Ordinal);
        Assert.Contains("most important work first", more, StringComparison.Ordinal);
        Assert.Contains(English["pay.right.fix"], more, StringComparison.Ordinal);
        Assert.Contains("longer on duty", PayWords.More(World, English, Of(_near)!.Turned, false), StringComparison.Ordinal);
    }

    [Fact]
    public void A_city_with_a_training_ground_can_choose_the_pay_of_its_soldiers()
    {
        Assert.DoesNotContain(PaySheet.City(World, []), row => row.Work == PaidWork.Service);
        _town.Building(BuildingType.TrainingGround, 20, 70);
        Assert.Equal(PayWay.Day, PaySheet.City(World, []).Single(row => row.Work == PaidWork.Service).Rate.Way);
    }

    [Fact]
    public void Each_work_has_words_in_both_languages()
    {
        foreach (var texts in (Texts[])[English, Texts.Load("es")])
        {
            foreach (var type in Enum.GetValues<BuildingType>().Where(type => BuildingKinds.Of(type, default).Jobs > 0))
            {
                foreach (var way in Enum.GetValues<PayWay>())
                {
                    var words = PayWords.Measure(texts, new(PaidWork.Place, type, 0, PayRules.KindOf(PaidWork.Place, type).UsualFor(way), false));
                    Assert.DoesNotContain(".", words, StringComparison.Ordinal);
                    Assert.NotEmpty(words);
                }
            }
        }
    }

    private PayRow? Of(Entity place) => PaySheet.Of(World, [], place);

    private void Give(Order order)
    {
        _town.Order(order);
        _town.Run(1);
    }
}
