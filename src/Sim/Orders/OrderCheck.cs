using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cheats;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Sim.Orders;

/// <summary>
/// The door for orders. An order can come from another computer, so nothing in it is certain. After this check, the
/// rules can trust its form. They still ask if the world allows it.
/// </summary>
internal static class OrderCheck
{
    private const int MostUnits = 1_000;
    private const int FarthestCell = 100_000;

    /// <summary>The form of the order: no missing part, no unknown value and no senseless number.</summary>
    public static Refusal Form(Order? order) => order switch
    {
        PlaceBuilding place => Known(place.Type) && IsPeople(place.Builders) && IsTurn(place.Turn) && IsSlant(place.Slant, place.Column, place.Row) ? Refusal.None : Refusal.Malformed,
        PlaceFarm farm => Known(farm.Type) && farm.Field != null && IsTurn(farm.Turn) && IsSlant(farm.Slant, farm.Column, farm.Row) ? Refusal.None : Refusal.Malformed,
        PlaceRoad { Cells.Count: > 0 } road => road.Cells.Count > PlaceRoad.MostCells ? Refusal.TooLarge : Refusal.None,
        PlaceCanal { Cells.Count: > 0 } canal => canal.Cells.Count > PlaceCanal.MostCells ? Refusal.TooLarge : Refusal.None,
        PlaceBridge bridge => Known(bridge.Type) && IsPeople(bridge.Builders) && IsTurn(bridge.Turn) ? Refusal.None : Refusal.Malformed,
        Send { Errand: { } errand } => IsErrand(errand) ? Refusal.None : Refusal.Malformed,
        Perform { Act: { } act } => IsAct(act) ? Refusal.None : Refusal.Malformed,
        // A step is never a chain again, so this goes only one level down.
        AddStep { Order: { } step } => Chains.IsStep(step) ? Form(step) : Refusal.Malformed,
        Replace replace => Known(replace.Type) && IsPeople(replace.Builders) ? Refusal.None : Refusal.Malformed,
        Cheat cheat => Known(cheat.Kind) && cheat.By is { Length: <= Cheat.LongestName } ? Refusal.None : Refusal.Malformed,
        AnswerMessenger answer => Known(answer.Choice) && answer.Choice != Choice.None ? Refusal.None : Refusal.Malformed,
        Study study => study.Statistic is not { } statistic || Known(statistic) ? Refusal.None : Refusal.Malformed,
        FixShelf fix => IsGood(fix.Good) && fix.Least >= 0 && fix.Least <= fix.Most && fix.Most <= ShelfRules.AsMuchAsFits ? Refusal.None : Refusal.Malformed,
        AskFor ask => IsGood(ask.Good) && Known(ask.Form) && ask.Amount >= (ask.Form == AskForm.Always ? 0 : 1) && ask.Amount <= AskRules.MostUnits ? Refusal.None : Refusal.Malformed,
        StopAsking stop => IsGood(stop.Good) ? Refusal.None : Refusal.Malformed,
        FreeShelf free => IsGood(free.Good) ? Refusal.None : Refusal.Malformed,
        ChooseImportance choose => Known(choose.Type) && Known(choose.Importance) ? Refusal.None : Refusal.Malformed,
        ChooseTax tax => Money.Budget.HasTax(tax.Step) ? Refusal.None : Refusal.Malformed,
        ChoosePrice price => Money.PriceRules.IsWell(price.Good, price.Coins) ? Refusal.None : Refusal.Malformed,
        FixPrice fix => Money.PriceRules.IsWell(fix.Good, fix.Coins) ? Refusal.None : Refusal.Malformed,
        FreePrice free => Money.PriceRules.IsWell(free.Good, 0) ? Refusal.None : Refusal.Malformed,
        ChoosePay { Rate: { } rate } choose => Known(choose.Work) && Known(choose.Type) && (choose.Work == Money.PaidWork.Place || choose.Type == default) && Money.PayRules.IsWell(choose.Work, choose.Type, rate) ? Refusal.None : Refusal.Malformed,
        ChooseOwnPay own => own.Rate is null || (Known(own.Rate.Way) && own.Rate.Coins is >= 0 and <= Money.PayRules.MostForDay && own.Rate.Bring is >= 0 and <= Money.PayRules.MostForDay) ? Refusal.None : Refusal.Malformed,
        StartDuty duty => Duties.IsWell(duty) ? Refusal.None : Refusal.Malformed,
        ProposeDeal { Gives: { } gives, Gets: { } gets } => IsDeal(gives, gets) ? Refusal.None : Refusal.Malformed,
        DropStep or MoveHome or EndDeal or CloseDeal or EndDuty or GiveIn or GoOut or CancelSite or GoFirst or SellHere or HoldFeast or EndAgreement or Demolish or AssignJob or FixJob or ChooseKeeper or TakeControl or ReleaseControl or Remember => Refusal.None,
        _ => Refusal.Malformed,
    };

    /// <summary>The choices of the game allow the order. A cheat from any computer waits for a game with cheats.</summary>
    public static Refusal Allowed(World world, Order order) => order is Cheat && !CheatRules.IsOn(world) ? Refusal.NoCheats : Refusal.None;

    /// <summary>The errand fits its target now. An errand that can never end would hold the person for ever.</summary>
    public static Refusal Errand(World world, Entity person, Errand errand)
    {
        var to = new Entity(errand.To);
        if (!world.Has<Position>(to))
        {
            return Refusal.Gone;
        }
        var city = Ownership.Of(world, person);
        if (Sights.IsHidden(world, city, errand.To) || Sights.IsHidden(world, city, errand.From))
        {
            return Refusal.NotSeen;
        }
        if (errand.By != 0 && !FitsCart(world, person, errand))
        {
            return Refusal.WrongPlace;
        }
        var fits = errand.Kind switch
        {
            ErrandKind.Haul => world.Has<Stock>(to) && errand.From != errand.To,
            ErrandKind.Park => errand.By != 0,

            // To build and to take down are work at a place: AssignJob sends people there.
            ErrandKind.Build or ErrandKind.Demolish => false,
            ErrandKind.Chop => world.Has<Tree>(to),
            ErrandKind.Gather => world.TryGet<Wilds.Wild>(to, out var wild) && Wilds.WildRules.Left(wild, world.Now) > 0,
            ErrandKind.Hunt => Hunting.HuntRules.CanSend(world, person, errand),
            ErrandKind.Craft => Storage.IsReady(world, to) && world.TryGet<Building>(to, out var building) && building.Kind.Recipes.Count > 0,
            ErrandKind.Train => Drills.HasPlace(world, to, person),
            ErrandKind.Mourn => world.Has<Grave>(to),
            ErrandKind.Learn => Schools.HasSeat(world, to, person),
            ErrandKind.Herd => Storage.IsReady(world, to) && Herding.Flocks.NeedsShepherd(world, to),
            _ => world.Has<Plot>(to),
        };
        if (!fits)
        {
            return Refusal.WrongPlace;
        }
        return errand.Kind == ErrandKind.Haul ? Haul(world, person, errand, to) : Refusal.None;
    }

    private static Refusal Haul(World world, Entity person, Errand errand, Entity to)
    {
        if (Storage.Room(world, to, errand.Good) <= 0)
        {
            return Refusal.NoRoom;
        }
        if (errand.From == 0)
        {
            var held = errand.By != 0 ? Storage.Held(world, new(errand.By), errand.Good) : world.Get<Hands>(person).Holds(errand.Good);
            return held > 0 ? Refusal.None : Refusal.HandsEmpty;
        }
        var from = new Entity(errand.From);
        return !world.Has<Position>(from) ? Refusal.Gone : Storage.Held(world, from, errand.Good) > 0 ? Refusal.None : Refusal.NothingThere;
    }

    private static bool IsDeal(DealParts gives, DealParts gets) =>
        gives.Items.Concat(gets.Items).All(IsPart) && DealRules.IsWhole(gives, gets);

    // A part has only the values of its kind. Else two equal parts could look different.
    private static bool IsPart(DealPart? part) => part is { Load: { } load } && Known(part.Kind) && (part.Kind == DealKind.Peace ? Peaces.Lengths.Contains(part.Seasons) : part.Seasons == 0) && part.Kind switch
    {
        DealKind.Goods => IsLoad(load) && load.Amount == Market.Most(load.Good) && part is { Loads: > 0, Place: 0, Piece: Piece.None } && part.Loads <= DealPart.MostLoads,
        DealKind.Land => IsEmpty(load) && part is { Loads: 0, Place: > 0, Piece: Piece.None },
        DealKind.Knowledge => IsEmpty(load) && part is { Loads: 0, Place: 0 } && Known(part.Piece) && part.Piece != Piece.None,
        _ => IsEmpty(load) && part is { Loads: 0, Place: 0, Piece: Piece.None },
    };

    private static bool IsLoad(Load load) => load.Amount > 0 && IsGood(load.Good) && GoodKinds.Traded.Contains(load.Good);

    private static bool IsEmpty(Load load) => load == Load.None;

    // Our own cart, with nobody else at the poles and with room for this good.
    private static bool FitsCart(World world, Entity person, Errand errand) =>
        errand.Kind is ErrandKind.Haul or ErrandKind.Park && errand.From != errand.By
        && world.TryGet<Carrier>(new(errand.By), out var carrier)
        && (carrier.Leader == 0 || carrier.Leader == person.Id)
        && Ownership.Of(world, new(errand.By)) == Ownership.Of(world, person)
        && (errand.Kind == ErrandKind.Park ? carrier.Load == Good.None && carrier.Home == errand.To
            : carrier.Load == Good.None || carrier.Load == errand.Good);

    private static bool IsErrand(Errand errand) =>
        // Nobody sends a person to eat, to sleep or to fetch for the home: people decide that alone.
        Known(errand.Kind) && errand.Kind is < ErrandKind.Fetch and not ErrandKind.Sell && (errand.Kind != ErrandKind.Haul || (IsGood(errand.Good) && IsAmount(errand.Amount)))
        && (errand.Kind != ErrandKind.Hunt || errand.From == 0 || IsGood(errand.Good));

    private static bool IsAct(Act act) => Known(act.Deed) && act.Deed switch
    {
        Deed.Wait => act.Amount is > 0 and <= Calendar.TicksPerDay,
        Deed.Walk => act.Place == null || act.Target == 0,
        Deed.Strike => act.Place != null && act.Amount is >= 0 and <= byte.MaxValue && Known((Attack)act.Amount),
        Deed.Guard => act.Place != null && act.Target == 0 && act.Amount is > 0 and <= Calendar.TicksPerDay,
        Deed.Dodge => act.Place != null && act.Target == 0,
        Deed.Stride => act.Place != null && act.Target == 0,
        Deed.Take or Deed.Put or Deed.Eat => IsGood(act.Good) && IsAmount(act.Amount),
        Deed.Talk or Deed.Play or Deed.Celebrate => act.Place != null && act.Target == 0 && act.Amount is > 0 and <= Calendar.TicksPerDay,
        Deed.Browse or Deed.Pray or Deed.Rest => act.Amount is > 0 and <= Calendar.TicksPerDay,
        _ => true,
    };

    private static bool Known<T>(T value)
        where T : struct, Enum => Enum.IsDefined(value);

    private static bool IsPeople(Civilization? people) => people is not { } known || Known(known);

    private static bool IsTurn(int turn) => turn is >= 0 and <= 3;

    // The outline of a slanted building needs places that fit in a number, also when they are outside of the land.
    private static bool IsSlant(Slant? slant, int column, int row) =>
        slant == null || (slant.IsWell && Math.Abs((long)column) < FarthestCell && Math.Abs((long)row) < FarthestCell);

    private static bool IsAmount(int amount) => amount is > 0 and <= MostUnits;

    private static bool IsGood(Good good) => good != Good.None && Known(good);
}
