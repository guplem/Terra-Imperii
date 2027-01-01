using Terra.Net.Messages;
using Terra.Net.Sharing;
using Terra.Net.Wire;
using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Net.Tests;

public sealed class DamageTests
{
    private static readonly Order[] Orders =
    [
        new PlaceBuilding(BuildingType.Hut, -3, 70_000, 2),
        new PlaceFarm(4, 5, 1, new([new(7, 7), new(8, 7), new(6, 9)])),
        new PlaceRoad(new([new(int.MaxValue, int.MinValue), new(0, 0)])),
        new PlaceBridge(BuildingType.Footbridge, new(30, 31), 3), new PlaceBridge(BuildingType.StoneBridge, new(30, 31), 3, Civilization.Rome),
        new PlaceBuilding(BuildingType.BrickHouse, 4, 5, 1, Civilization.Egypt), new Replace(8, BuildingType.Temple, Civilization.Rome),
        new PlaceCanal(new([new(3, 4), new(3, 5)])),
        new CancelSite(5), new Demolish(int.MaxValue), new Replace(9, BuildingType.Bakery),
        new AssignJob(1, 2), new AssignJob(1, 2, true), new FixJob(3, true), new FixJob(3, false), new ChooseKeeper(4, 5),
        new Send(3, new(ErrandKind.Haul, 4, 5, Good.Wood, 6, 7)),
        new Perform(3, Act.StrideTo(new(12_345, -6))), new Perform(3, Act.Drop(Good.Wood, 2)),
        new TakeControl(8), new ReleaseControl(8),
        new AnswerMessenger(6, Choice.Accept), new ProposeDeal(2, new([DealPart.Goods(Good.Bread, 7)]), new([DealPart.PeaceFor(Peaces.ThreeYears)])), new EndAgreement(4), new Study(Statistic.TreesCut), new Study(null),
        new StartDuty(4, DutyKind.Patrol, 0, new([new(1, 2), new(3, 4)])), new EndDuty(4), new GiveIn(7), new GoOut(4, 5),
        new ChooseImportance(BuildingType.Quarry, Importance.High), new Cheat(Terra.Sim.Cheats.CheatKind.Map), new Cheat(Terra.Sim.Cheats.CheatKind.Wood, "Livia Ñ"),
        new ProposeDeal(2, new([DealPart.Goods(Good.Wood, 3), DealPart.Land(70)]), new([DealPart.Peace, DealPart.Teach(Piece.Bricks)])), new EndDeal(9), new CloseDeal(9), new MoveHome(4, 5),
        new Remember(4, true), new AddStep(new Send(4, new(ErrandKind.Chop, 9, 0, Good.Wood))), new AddStep(new Perform(4, Act.WalkTo(new Position(5, 6)))), new DropStep(4, 2), new Remember(4, false),
        new GoFirst(5, true), new GoFirst(5, false), new SellHere(5, true), new SellHere(5, false), new ChooseTax(3), new ChoosePrice(Good.Bread, 7), new FixPrice(5, Good.Bread, 0), new FreePrice(5, Good.Bread), new ChoosePay(PaidWork.Place, BuildingType.Quarry, new(PayWay.Thing, 9, 0)), new ChooseOwnPay(5, new(PayWay.Day, 60, 0)), new ChooseOwnPay(5, null), new HoldFeast(),
        new FixShelf(5, Good.Stone, 40, 80, true), new AskFor(5, Good.Stone, AskForm.Bring, 10), new StopAsking(5, Good.Stone, true), new StopAsking(5, Good.Spear, false), new FreeShelf(5, Good.Stone), new FreeShelf(5, Good.Wood, true),
    ];

    private static readonly Message[] Messages =
    [
        new Hello(1, "1.0.0", "Livia"), new Closed(Reason.Full, "1.0.0"), new Welcome(2), new PlayerList([new(0, "Livia"), new(3, "Gaius")]),
        new CityStart(1, 77, 5_000, true, [new(5, 1)]), new CityPart([1, 2, 3]), new Turn(80, [.. Orders.Select(order => new Given(2, order))]),
        new Wish(Orders[1]), new Reached(1, 99), new HashOf(1, 90, ulong.MaxValue), new WaitFor([2, 3]), new Ping(),
    ];

    [Fact]
    public void Every_order_of_the_rules_comes_back_as_it_was()
    {
        var kinds = typeof(Order).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(Order)));
        Assert.Empty(kinds.Except(Orders.Select(order => order.GetType())));
        foreach (var order in Orders)
        {
            Assert.Equal(order, ((Wish)MessageFormat.Read(MessageFormat.Write(new Wish(order)))).Order);
        }
    }

    [Fact]
    public void Every_message_comes_back_as_it_was()
    {
        var kinds = typeof(Message).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(Message)));
        Assert.Empty(kinds.Except(Messages.Select(message => message.GetType())));
        foreach (var message in Messages)
        {
            var bytes = MessageFormat.Write(message);
            var back = MessageFormat.Read(bytes);
            Assert.Equal(message.GetType(), back.GetType());
            Assert.Equal(bytes, MessageFormat.Write(back));
        }
    }

    // An old game must understand these for ever. Never change these bytes.
    [Fact]
    public void The_first_and_the_last_words_never_change()
    {
        Assert.Equal("01-54-45-52-52-41-4E-45-54-02-02-31-02-4C", BitConverter.ToString(MessageFormat.Write(new Hello(1, "1", "L"))));
        Assert.Equal("02-01-02-31", BitConverter.ToString(MessageFormat.Write(new Closed(Reason.OtherVersion, "1"))));
        Assert.Equal(new Closed(Reason.Left, "9"), MessageFormat.Read(new byte[] { 2, 200, 2, (byte)'9' }));
    }

    [Fact]
    public void Damaged_bytes_give_only_one_kind_of_error()
    {
        var random = new Random(3);
        for (var i = 0; i < 60_000; i++)
        {
            var bytes = i % 3 == 0 ? new byte[random.Next(1, 60)] : MessageFormat.Write(Messages[random.Next(Messages.Length)]);
            if (i % 3 == 0)
            {
                random.NextBytes(bytes);
                bytes[0] = (byte)random.Next(14);
            }
            else
            {
                bytes = i % 3 == 1 ? bytes[..random.Next(bytes.Length)] : bytes;
                for (var j = 0; j < 2 && bytes.Length > 0; j++)
                {
                    bytes[random.Next(bytes.Length)] = (byte)random.Next(256);
                }
            }
            try
            {
                MessageFormat.Read(bytes);
            }
            catch (DamagedException)
            {
                // This is the only right one.
            }
        }
    }

    [Fact]
    public void A_host_goes_on_while_strangers_send_nonsense()
    {
        var random = new Random(5);
        using var table = new Table();
        var guest = table.Sit();
        List<MemoryWire> strangers = [];
        for (var i = 0; i < 300; i++)
        {
            var wire = table.Door.Knock();
            strangers.Add(wire);
            var line = new Line(wire, table.Time);
            if (i % 2 == 0)
            {
                // It knows the first words, and then it lies.
                line.Send(new Hello(MessageFormat.Version, Table.Version, "Nero"));
            }
            var bytes = new byte[random.Next(1, 300)];
            random.NextBytes(bytes);
            if (i % 3 == 0)
            {
                line.SendWritten(MessageFormat.Write(Messages[random.Next(Messages.Length)]));
            }
            else
            {
                wire.Send(bytes);
            }
            table.Move();
        }
        table.Run(Peer.SecondsForHello + Party.MostSilence + 1);
        Assert.Equal(["Livia", "Marcus"], table.Host.Players.Select(player => player.Name));
        Assert.All(strangers, wire =>
        {
            while (wire.Read(new byte[100_000]) > 0)
            {
            }
            Assert.False(wire.IsOpen);
        });
        Assert.Null(guest.Party.Ended);
        Assert.True(Table.CountEqual(table.HostComputer, guest) > 5);
    }

    // The form of these orders is good, and their numbers are not. The rules must refuse them, equally on both computers.
    [Fact]
    public void Senseless_orders_never_stop_the_rules()
    {
        var random = new Random(11);
        using var table = new Table();
        var guest = table.Sit();
        int Number() => random.Next(5) switch { 0 => random.Next(300), 1 => random.Next(), 2 => int.MaxValue - random.Next(3), 3 => int.MinValue + random.Next(3), _ => random.Next(-5, 2_000) };
        T Kind<T>()
            where T : struct, Enum => random.GetItems(Enum.GetValues<T>(), 1)[0];
        CellList Cells() => new(Enumerable.Range(0, random.Next(6)).Select(_ => new Cell(Number(), Number())));
        DealParts Parts() => new(Enumerable.Range(0, random.Next(4)).Select(_ => random.Next(2) == 0
            ? DealPart.Goods(random.Next(2) == 0 ? Good.Wood : Good.Water, random.Next(4))
            : new DealPart(Kind<DealKind>(), Load.None, 0, random.Next(3_000), Kind<Piece>())));
        for (var i = 0; i < 3_000; i++)
        {
            guest.Clock!.Give(random.Next(24) switch
            {
                0 => new PlaceBuilding(Kind<BuildingType>(), Number(), Number(), random.Next(5)),
                1 => new PlaceFarm(Number(), Number(), random.Next(5), Cells()),
                2 => new PlaceRoad(Cells()),
                3 => new Replace(Number(), Kind<BuildingType>()),
                4 => new AssignJob(random.Next(3_000), random.Next(3_000), random.Next(2) == 0),
                5 => new Send(random.Next(3_000), new(Kind<ErrandKind>(), Number(), Number(), Kind<Good>(), Number(), Number())),
                6 => new TakeControl(random.Next(3_000)),
                7 => new AnswerMessenger(random.Next(3_000), Kind<Choice>()),
                8 => new ProposeDeal(random.Next(4), Parts(), DealParts.None),
                9 => new EndAgreement(random.Next(3_000)),
                10 => new StartDuty(random.Next(3_000), Kind<DutyKind>(), random.Next(3_000), Cells()),
                11 => new EndDuty(random.Next(3_000)),
                12 => new ChooseImportance(Kind<BuildingType>(), Kind<Importance>()),
                13 => new GiveIn(random.Next(3_000)),
                14 => new ProposeDeal(random.Next(4), Parts(), Parts()),
                15 => new FixShelf(random.Next(3_000), Kind<Good>(), random.Next(100), random.Next(1_100), random.Next(2) == 0),
                16 => new FreeShelf(random.Next(3_000), Kind<Good>(), random.Next(2) == 0),
                17 => new FixJob(random.Next(3_000), random.Next(2) == 0),
                18 => new AskFor(random.Next(3_000), Kind<Good>(), Kind<AskForm>(), random.Next(1_100)),
                19 => new StopAsking(random.Next(3_000), Kind<Good>(), random.Next(2) == 0),
                20 => Number() % 2 == 0 ? new ChooseTax(Number()) : new ChoosePrice(Kind<Good>(), Number()),
                21 => new ChoosePay(Kind<PaidWork>(), Kind<BuildingType>(), new(Kind<PayWay>(), Number(), Number())),
                22 => new ChooseOwnPay(random.Next(3_000), new(Kind<PayWay>(), Number(), random.Next(30))),
                _ => new Perform(random.Next(3_000), new(Kind<Deed>(), Number(), Kind<Good>(), Number(), random.Next(2) == 0 ? null : new Position(Number(), Number()))),
            });
            if (i % 20 == 0)
            {
                table.Move();
            }
        }
        table.Run(20);
        Assert.Null(guest.Party.Ended);
        Assert.True(Table.CountEqual(table.HostComputer, guest) > 3);
    }

    // A save has the refused orders with the names of their kinds. A kind with no name would stop each save of the host.
    [Fact]
    public void An_order_of_an_unknown_kind_is_damaged()
    {
        Order[] orders =
        [
            new PlaceBuilding((BuildingType)250, 1, 1, 0), new Replace(1, (BuildingType)250), new Replace(1, BuildingType.Hut, (Civilization)250), new Perform(1, new((Deed)250)),
            new Send(1, new((ErrandKind)250, 1)), new Perform(1, new(Deed.Take, 1, (Good)250, 1)),
            new AddStep(new AddStep(new GoOut(1, 2))), new AnswerMessenger(1, (Choice)250), new ProposeDeal(1, new([new(DealKind.Goods, new((Good)250, 1), 1)]), DealParts.None),
        ];
        Assert.All(orders, order => Assert.Throws<DamagedException>(() => MessageFormat.Read(MessageFormat.Write(new Wish(order)))));
    }

    [Fact]
    public void Many_large_orders_of_one_player_do_not_block_the_others()
    {
        using var table = new Table();
        var guest = table.Sit();
        var road = new PlaceRoad(new(Enumerable.Range(0, 1_000).Select(i => new Cell(i * 70 % 5_000, i * 90 % 5_000))));
        for (var i = 0; i < 120; i++)
        {
            guest.Clock!.Give(road);
        }
        table.Run(0.3);
        var hut = LockstepTests.FreePlace(table.HostComputer.World);
        table.HostComputer.Clock!.Give(hut);
        var asked = table.Time.Seconds;
        table.Until(() => table.HostComputer.Clock.Waiting.Count == 0);
        Assert.InRange(table.Time.Seconds - asked, 0, 0.8);
    }

    // The copies of the world for a guest who never came must not stay in the memory.
    [Fact]
    public void A_visitor_who_never_says_hello_leaves_nothing_behind()
    {
        using var table = new Table();
        table.Door.Knock();
        table.Run(40);
        Assert.InRange(table.Host.KeptTurns, 0, Party.Delay + 1);
    }

    [Fact]
    public void Very_many_visitors_come_in_a_few_at_a_time()
    {
        using var table = new Table();
        for (var i = 0; i < 50; i++)
        {
            table.Door.Knock();
        }
        table.Move();
        Assert.NotNull(table.Door.Accept());
        table.Run(7);
        Assert.Null(table.Door.Accept());
        Assert.Null(table.Sit().Party.Ended);
    }

    [Fact]
    public void A_player_leads_only_one_person()
    {
        using var table = new Table();
        var guest = table.Sit();
        for (var person = 1; person < 500; person++)
        {
            guest.Clock!.Give(new TakeControl(person));
        }
        table.Run(2);
        Assert.True(table.HostComputer.World.All<Controlled>().Count <= 1);
        Assert.Null(table.Sit("Gaius").Party.Ended);
    }

    // Bytes of a poor radio come in groups. The limit counts the time, not the visits of the thread.
    [Fact]
    public void Groups_of_normal_messages_never_reach_the_limit()
    {
        var peer = new Peer(null!, 0);
        for (var i = 0; i < 40_000; i++)
        {
            Assert.True(peer.Allows(i / 22 * 0.9));
        }
    }

    [Fact]
    public void Too_many_messages_end_a_connection()
    {
        using var table = new Table();
        table.Sit();
        for (var i = 0; i < 8_000; i++)
        {
            new Line(table.Wires.Guest, table.Time).Send(new Ping());
        }
        table.Run(0.5);
        Assert.Single(table.Host.Players);
        Assert.Equal(Reason.Damaged, table.Guests[0].Party.Ended);
    }

    [Fact]
    public void A_guest_leaves_a_host_that_sends_nonsense()
    {
        var time = new HandTime();
        foreach (var message in Messages.Where(message => message is not Welcome and not PlayerList and not Closed and not Ping and not WaitFor))
        {
            var (inside, outside) = MemoryWire.Pair(() => 0);
            using var guest = new Guest(outside, "Marcus", "1", time);
            new Line(inside, time).Send(message);
            guest.Pump();
            Assert.Equal(Reason.Damaged, guest.Ended);
        }
    }
}
