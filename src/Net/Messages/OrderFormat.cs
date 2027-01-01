using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cheats;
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

namespace Terra.Net.Messages;

/// <summary>
/// Orders as bytes. It accepts any number, because <c>OrderCheck</c> refuses the senseless ones in the rules, at the same
/// tick on each computer. But a kind must have a name: a save writes the names, and it also has the refused orders.
/// </summary>
internal static class OrderFormat
{
    /// <summary>More cells than a road across the whole map.</summary>
    public const int MostCells = 1_000;

    /// <summary>More parts than the rules accept.</summary>
    private const int MostParts = 20;

    public static void Write(ByteWriter to, Order order)
    {
        switch (order)
        {
            case PlaceBuilding { Slant: { } slant } place:
                Start(to, 32, (int)place.Type, place.Column, place.Row, place.Turn, Number(place.Builders), slant.Degrees, slant.East, slant.South);
                break;
            case PlaceBuilding place:
                Start(to, 1, (int)place.Type, place.Column, place.Row, place.Turn, Number(place.Builders));
                break;
            case PlaceFarm { Slant: { } slant } farm:
                Start(to, 33, (int)farm.Type, farm.Column, farm.Row, farm.Turn, slant.Degrees, slant.East, slant.South);
                Cells(to, farm.Field);
                break;
            case PlaceFarm farm:
                Start(to, 2, (int)farm.Type, farm.Column, farm.Row, farm.Turn);
                Cells(to, farm.Field);
                break;
            case PlaceRoad road:
                Start(to, 3);
                Cells(to, road.Cells);
                break;
            case CancelSite cancel:
                Start(to, 4, cancel.Site);
                break;
            case Demolish demolish:
                Start(to, 5, demolish.Building);
                break;
            case Replace replace:
                Start(to, 6, replace.Building, (int)replace.Type, Number(replace.Builders));
                break;
            case AssignJob assign:
                Start(to, 7, assign.Person, assign.Workplace, assign.IsForADay ? 1 : 0);
                break;
            case Send { Errand: var errand } send:
                Start(to, 9, send.Person, (int)errand.Kind, errand.To, errand.From, (int)errand.Good, errand.Amount, errand.By);
                break;
            case Perform { Act: var act } perform:
                Start(to, act.Place is null ? 10 : 11, perform.Person, (int)act.Deed, act.Target, (int)act.Good, act.Amount);
                if (act.Place is { } at)
                {
                    to.Number(at.X);
                    to.Number(at.Z);
                }
                break;
            case TakeControl take:
                Start(to, 12, take.Person);
                break;
            case ReleaseControl release:
                Start(to, 13, release.Person);
                break;
            case AnswerMessenger answer:
                Start(to, 14, answer.Messenger, (int)answer.Choice);
                break;
            case EndAgreement end:
                Start(to, 16, end.Agreement);
                break;
            case Study study:
                Start(to, 17, study.Statistic is { } statistic ? (int)statistic + 1 : 0);
                break;
            case StartDuty duty:
                Start(to, 18, duty.Person, (int)duty.Kind, duty.Target);
                Cells(to, duty.Route);
                break;
            case EndDuty duty:
                Start(to, 19, duty.Person);
                break;
            case ChooseImportance choose:
                Start(to, 20, (int)choose.Type, (int)choose.Importance);
                break;
            case PlaceCanal canal:
                Start(to, 21);
                Cells(to, canal.Cells);
                break;
            case PlaceBridge bridge:
                Start(to, 22, (int)bridge.Type, bridge.From.C, bridge.From.R, bridge.Turn, Number(bridge.Builders));
                break;
            case MoveHome move:
                Start(to, 43, move.Person, move.Home);
                break;
            case GoOut visit:
                Start(to, 23, visit.Person, visit.Building);
                break;
            case Remember remember:
                Start(to, 24, remember.Person, remember.IsOn ? 1 : 0);
                break;
            case GiveIn give:
                Start(to, 25, give.City);
                break;
            case ProposeDeal deal:
                Start(to, 26, deal.City);
                Parts(to, deal.Gives);
                Parts(to, deal.Gets);
                break;
            case EndDeal end:
                Start(to, 27, end.Deal);
                break;
            case CloseDeal close:
                Start(to, 42, close.Deal);
                break;
            case GoFirst first:
                Start(to, 28, first.Site, first.IsOn ? 1 : 0);
                break;
            case FixShelf fix:
                Start(to, 29, fix.Place, (int)fix.Good, fix.Least, fix.Most, fix.IsForAll ? 1 : 0);
                break;
            case FreeShelf free:
                Start(to, 30, free.Place, (int)free.Good, free.IsForAll ? 1 : 0);
                break;
            case FixJob fix:
                Start(to, 31, fix.Person, fix.IsFixed ? 1 : 0);
                break;
            case AskFor ask:
                Start(to, 34, ask.Place, (int)ask.Good, (int)ask.Form, ask.Amount);
                break;
            case StopAsking stop:
                Start(to, 35, stop.Place, (int)stop.Good, stop.IsBring ? 1 : 0);
                break;
            case ChooseKeeper keeper:
                Start(to, 36, keeper.Home, keeper.Person);
                break;
            case SellHere sell:
                Start(to, 37, sell.Store, sell.IsOn ? 1 : 0);
                break;
            case ChooseTax tax:
                Start(to, 38, tax.Step);
                break;
            case ChoosePrice price:
                Start(to, 47, (int)price.Good, price.Coins);
                break;
            case FixPrice fix:
                Start(to, 48, fix.Store, (int)fix.Good, fix.Coins);
                break;
            case FreePrice free:
                Start(to, 49, free.Store, (int)free.Good);
                break;
            case ChoosePay pay:
                Start(to, 40, (int)pay.Work, (int)pay.Type, (int)pay.Rate.Way, pay.Rate.Coins, pay.Rate.Bring);
                break;
            case ChooseOwnPay own:
                Start(to, 41, own.Place, own.Rate is null ? 0 : 1, (int)(own.Rate?.Way ?? default), own.Rate?.Coins ?? 0, own.Rate?.Bring ?? 0);
                break;
            case Cheat cheat:
                Start(to, 44, (int)cheat.Kind);
                to.Text(cheat.By);
                break;
            case HoldFeast:
                Start(to, 39);
                break;
            case AddStep add:
                Start(to, 45);
                Write(to, add.Order);
                break;
            case DropStep drop:
                Start(to, 46, drop.Person, drop.Number);
                break;
            default:
                throw new NotSupportedException($"The order {order.GetType().Name} has no format.");
        }
    }

    public static Order Read(ByteReader from)
    {
        // A chain in a chain could go down for ever.
        var kind = from.Byte();
        return kind == 45 ? new AddStep(Read(from, from.Byte())) : Read(from, kind);
    }

    private static Order Read(ByteReader from, int kind)
    {
        return kind switch
        {
            1 => new PlaceBuilding(Known<BuildingType>(from), from.Int(), from.Int(), from.Int(), People(from)),
            2 => new PlaceFarm(Type: Known<BuildingType>(from), Column: from.Int(), Row: from.Int(), Turn: from.Int(), Field: Cells(from)),
            3 => new PlaceRoad(Cells(from)),
            4 => new CancelSite(from.Int()),
            5 => new Demolish(from.Int()),
            6 => new Replace(from.Int(), Known<BuildingType>(from), People(from)),
            7 => new AssignJob(from.Int(), from.Int(), from.Count(1) == 1),
            9 => new Send(from.Int(), new(Known<ErrandKind>(from), from.Int(), from.Int(), Known<Good>(from), from.Int(), from.Int())),
            10 => new Perform(from.Int(), Act(from)),
            11 => new Perform(from.Int(), Act(from) with { Place = new Position(from.Int(), from.Int()) }),
            12 => new TakeControl(from.Int()),
            13 => new ReleaseControl(from.Int()),
            14 => new AnswerMessenger(from.Int(), Known<Choice>(from)),
            16 => new EndAgreement(from.Int()),
            17 => new Study(Practiced(from)),
            18 => new StartDuty(from.Int(), Known<DutyKind>(from), from.Int(), Cells(from)),
            19 => new EndDuty(from.Int()),
            20 => new ChooseImportance(Known<BuildingType>(from), Known<Importance>(from)),
            21 => new PlaceCanal(Cells(from)),
            22 => new PlaceBridge(Known<BuildingType>(from), new(from.Int(), from.Int()), from.Int(), People(from)),
            23 => new GoOut(from.Int(), from.Int()),
            24 => new Remember(from.Int(), from.Count(1) == 1),
            25 => new GiveIn(from.Int()),
            26 => Deal(from.Int(), from),
            27 => new EndDeal(from.Int()),
            28 => new GoFirst(from.Int(), from.Count(1) == 1),
            29 => new FixShelf(from.Int(), Known<Good>(from), from.Int(), from.Int(), from.Count(1) == 1),
            30 => new FreeShelf(from.Int(), Known<Good>(from), from.Count(1) == 1),
            31 => new FixJob(from.Int(), from.Count(1) == 1),
            32 => new PlaceBuilding(Known<BuildingType>(from), from.Int(), from.Int(), from.Int(), People(from), SlantOf(from)),
            33 => new PlaceFarm(Type: Known<BuildingType>(from), Column: from.Int(), Row: from.Int(), Turn: from.Int(), Slant: SlantOf(from), Field: Cells(from)),
            34 => new AskFor(from.Int(), Known<Good>(from), Known<AskForm>(from), from.Int()),
            35 => new StopAsking(from.Int(), Known<Good>(from), from.Count(1) == 1),
            36 => new ChooseKeeper(from.Int(), from.Int()),
            37 => new SellHere(from.Int(), from.Count(1) == 1),
            38 => new ChooseTax(from.Int()),
            39 => new HoldFeast(),
            40 => new ChoosePay(Known<PaidWork>(from), Known<BuildingType>(from), Rate(from)),
            41 => new ChooseOwnPay(from.Int(), from.Count(1) == 1 ? Rate(from) : NoRate(from)),
            42 => new CloseDeal(from.Int()),
            43 => new MoveHome(from.Int(), from.Int()),
            44 => new Cheat(Known<CheatKind>(from), from.Text(Cheat.LongestName * 4)),
            46 => new DropStep(from.Int(), from.Int()),
            47 => new ChoosePrice(Known<Good>(from), from.Int()),
            48 => new FixPrice(from.Int(), Known<Good>(from), from.Int()),
            49 => new FreePrice(from.Int(), Known<Good>(from)),
            _ => throw new DamagedException($"The order {kind} is not known."),
        };
    }

    private static PayRate Rate(ByteReader from) => new(Known<PayWay>(from), from.Int(), from.Int());

    // The bytes are there also when the place follows the city.
    private static PayRate? NoRate(ByteReader from) => Rate(from) is { Way: PayWay.Thing, Coins: 0, Bring: 0 } ? null : throw new DamagedException("This pay is not known.");

    private static Slant SlantOf(ByteReader from) => new(from.Int(), from.Int(), from.Int());

    private static Act Act(ByteReader from) => new(Known<Deed>(from), from.Int(), Known<Good>(from), from.Int());

    private static ProposeDeal Deal(int city, ByteReader from) => new(city, Parts(from), Parts(from));

    private static void Parts(ByteWriter to, DealParts parts) => to.List(parts.Items, part =>
    {
        foreach (var number in (int[])[(int)part.Kind, (int)part.Load.Good, part.Load.Amount, part.Loads, part.Place, (int)part.Piece, part.Seasons])
        {
            to.Number(number);
        }
    });

    private static DealParts Parts(ByteReader from) => new(from.List(MostParts, () =>
        new DealPart(Known<DealKind>(from), new(Known<Good>(from), from.Int()), from.Int(), from.Int(), Known<Piece>(from), from.Int())));

    // The number 0 is for the own way of the city.
    private static int Number(Civilization? people) => people is { } known ? (int)known + 1 : 0;

    private static Statistic? Practiced(ByteReader from) => from.Count(byte.MaxValue + 1) is var number && number == 0 ? null
        : Enum.IsDefined((Statistic)(number - 1)) ? (Statistic)(number - 1) : throw new DamagedException("This statistic is not known.");

    private static Civilization? People(ByteReader from) => from.Count(byte.MaxValue + 1) is var number && number == 0 ? null
        : Enum.IsDefined((Civilization)(number - 1)) ? (Civilization)(number - 1) : throw new DamagedException("This people is not known.");

    private static T Known<T>(ByteReader from)
        where T : struct, Enum =>
        (T)Enum.ToObject(typeof(T), from.Count(byte.MaxValue)) is var kind && Enum.IsDefined(kind) ? kind : throw new DamagedException($"This {typeof(T).Name} is not known.");

    private static void Start(ByteWriter to, int kind, params ReadOnlySpan<int> numbers)
    {
        to.Byte(kind);
        foreach (var number in numbers)
        {
            to.Number(number);
        }
    }

    // A cell is mostly beside the one before, so its distance needs only one byte.
    private static void Cells(ByteWriter to, CellList cells)
    {
        var last = default(Cell);
        to.List(cells, cell =>
        {
            to.Number((long)cell.C - last.C);
            to.Number((long)cell.R - last.R);
            last = cell;
        });
    }

    private static CellList Cells(ByteReader from)
    {
        var last = default(Cell);
        return new(from.List(MostCells, () => last = new(Next(last.C, from.Number()), Next(last.R, from.Number()))));
    }

    private static int Next(int last, long step)
    {
        // The step alone can be so large that the sum of two numbers of 64 bits turns around.
        var place = step is >= -uint.MaxValue and <= uint.MaxValue ? last + step : long.MaxValue;
        return place is >= int.MinValue and <= int.MaxValue ? (int)place : throw new DamagedException("A cell is too far.");
    }
}
