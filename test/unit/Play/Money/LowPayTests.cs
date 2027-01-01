using Terra.Play.Build;
using Terra.Play.Money;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Money;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Money;

public sealed class LowPayTests
{
    private static readonly Texts English = Texts.Load("en");

    // The same town two times. In one, the good trees stand near the camp, and in the other one far from it.
    [Fact, Trait("Time", "Long")]
    public void With_a_far_forest_a_woodcutter_earns_less_and_reads_why_and_a_nearer_place_or_a_higher_pay_repairs_it()
    {
        var (near, far, paid) = (new Cutter(8), new Cutter(28), new Cutter(28));
        near.Work();
        far.Work();
        paid.Work(21);
        Assert.True(far.Earned * 10 < near.Earned * 7, $"near {near.Earned}, far {far.Earned}");
        Assert.Equal(LowPayCause.Forest, far.Why);
        Assert.Null(near.Why);
        Assert.Equal($"Paid yesterday: {CoinWords.Whole(Till.Yesterday(near.Town.World, near.Camp).Cost)}", CoinWords.Yesterday(near.Town.World, English, near.Camp)?.Words);
        Assert.NotEqual(0, Till.Yesterday(near.Town.World, near.Camp).Cost);
        Assert.True(paid.Why is null, $"near {near.Earned}, far {far.Earned}, paid {paid.Earned}");
        Assert.InRange(paid.Earned, far.Earned * 2, far.Earned * 4);

        var trouble = Assert.Single(PersonTroubles.Of(far.Town.World, English, far.Man.Id, far.Wood), item => item.Words == "Earns little");
        Assert.Contains("earns little: the good trees are far. A camp nearer to the trees or a higher pay helps.", trouble.More, StringComparison.Ordinal);
        Assert.Contains(LowPay.All(far.Town.World, far.Wood), item => item.Person == far.Man);
    }

    [Theory]
    [InlineData(100, 3, LowPayCause.Number)]
    [InlineData(40, 7, LowPayCause.Chest)]
    [InlineData(100, 7, null)]
    public void A_low_number_and_an_empty_chest_have_their_own_words(int percent, int coins, LowPayCause? cause)
    {
        var town = new Cutter(8);
        var world = town.Town.World;
        CoinRules.Change(world, 0, chest => chest with { Percent = percent, PaySince = 0 });
        PayRules.ChooseOwn(world, 0, town.Camp, new(PayWay.Thing, coins, 0));
        while (Days.Of(world.Now) < 3)
        {
            world.Tick();
        }
        CoinRules.Change(world, 0, chest => chest with { Percent = percent, PaySince = 0 });
        world.Set(town.Man, new Income(Days.Of(world.Now), 0, 1_000));
        world.Set(Terra.Sim.Families.FamilyUnits.HeadOf(world, town.Man), new Purse(10_000, Days.Of(world.Now), PurseDay.None, PurseDay.None));
        Assert.Equal(cause, town.Why);

        // Who earned enough hears nothing.
        world.Set(town.Man, new Income(Days.Of(world.Now), 0, 3_500));
        Assert.Null(town.Why);
    }

    // A quarry is far from the homes until somebody lives beside it. A farmer hears it only after a bad year, because the pay comes with the
    // harvest, and who earned nothing did not work there.
    [Fact]
    public void A_long_way_is_a_reason_only_when_it_is_true()
    {
        var town = new Cutter(8);
        var world = town.Town.World;
        while (Days.Of(world.Now) < 3)
        {
            world.Tick();
        }
        CoinRules.Change(world, 0, chest => chest with { Percent = 100, PaySince = 0 });
        world.Set(Terra.Sim.Families.FamilyUnits.HeadOf(world, town.Man), new Purse(10_000, Days.Of(world.Now), PurseDay.None, PurseDay.None));
        var quarry = town.Town.Town.Building(BuildingType.Quarry, 88, 88);
        var farm = town.Town.Town.Building(BuildingType.Farm, 80, 88);
        Earn(quarry, 1_000);
        Assert.Equal(LowPayCause.Way, town.Why);
        Earn(quarry, 0);
        Assert.Null(town.Why);
        Earn(farm, 1_000);
        Assert.Null(town.Why);
        var hut = town.Town.Town.Building(BuildingType.Hut, 84, 80);
        world.Set(town.Man, new Terra.Sim.Homes.Resident(hut.Id));
        Earn(quarry, 1_000);
        Assert.Null(town.Why);

        // With no other cause, only a poor year speaks.
        var poor = new PurseDay(100, 0, 0) { Food = 500 };
        world.Set(Terra.Sim.Families.FamilyUnits.HeadOf(world, town.Man), new Purse(10_000, Days.Of(world.Now), PurseDay.None, PurseDay.None) { Past = new([poor, poor, poor, poor]) });
        Assert.Equal(LowPayCause.Idle, town.Why);

        void Earn(Entity place, long coins)
        {
            world.Set(town.Man, new Job(place.Id, true));
            world.Set(town.Man, new Income(Days.Of(world.Now), 0, coins));
        }
    }

    [Fact]
    public void The_page_says_each_cause_once() => Assert.Equal(
        "2 people: home and work are far apart. A nearer place, a home near it or a higher pay helps.\n1 person: little work got done. Another place with work or a higher pay helps.",
        LowPay.Causes(English, [LowPayCause.Idle, LowPayCause.Way, LowPayCause.Way]));

    private sealed class Cutter
    {
        public Cutter(int away)
        {
            Town = new CoinTown(families: 2);
            Camp = Town.Town.Building(BuildingType.WoodCamp, 40, 46);
            for (var i = 0; i < 90; i++)
            {
                Town.Town.Tree(28 + (i % 30), 48 + away + (i / 30 * 2));
            }
            Man = Town.Couples[0].Man;
            Town.World.Set(Man, new Job(Camp.Id, true));
        }

        public CoinTown Town { get; }

        public Entity Camp { get; }

        public Entity Man { get; }

        public WoodAnswers Wood { get; } = new();

        public long Earned { get; private set; }

        public LowPayCause? Why => LowPay.Of(Town.World, Man, Wood);

        public void Work(int pay = 7)
        {
            Town.UntilSale();
            Town.Town.Order(new ChooseOwnPay(Camp.Id, new(PayWay.Thing, pay, 0)));
            // Four days. One log more or less changes a single day, and the test looks at the last one. Later, a man with a long way cuts few logs.
            for (var i = 0; i < 16; i++)
            {
                // The city always needs more logs, and the camp has room.
                Town.Bake();
                Town.World.Set(Town.Store, new Stock(Town.World.Get<Stock>(Town.Store).Held.With(Good.Wood, 10 - Town.Town.Stored(Town.Store, Good.Wood))));
                Town.World.Set(Camp, new Stock(Amounts.Empty));

                // In autumn, the man would cut for his own fire, and that is no pay.
                foreach (var home in Town.Homes)
                {
                    Town.World.Set(home, new Stock(Town.World.Get<Stock>(home).Held.With(Good.Wood, Pantry.WinterLogs - Town.Town.Stored(home, Good.Wood))));
                }

                // Two families work so little that their chest would soon pay more, or less in a season that sells no wood. This is about the way to the trees.
                CoinRules.Change(Town.World, 0, chest => chest with { Coins = 400_000, Past = CoinDays.None });
                Town.Town.Run(Calendar.TicksPerDay / 4);
            }
            Earned = Income.Yesterday(Town.World, Man);
        }
    }
}
