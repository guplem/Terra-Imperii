using Terra.Play.Cities;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Play.Orders;

/// <summary>One of several actions of a place.</summary>
/// <param name="Key">The same action has the same key at each look, also when it is no longer possible.</param>
/// <param name="Response">What it does. It is null for "Take something", which first asks what.</param>
public sealed record Choice(string Key, Response? Response);

/// <summary>What the player wants to have brought from a place.</summary>
/// <param name="From">A store, a workplace or a pile.</param>
/// <param name="Good">The good.</param>
/// <param name="Each">The most units for each person.</param>
public sealed record Portion(int From, Good Good, int Each);

/// <summary>All actions of one place, for the list of a long right click.</summary>
public sealed partial class SmartClick
{
    public const int MostChoices = 6;
    public const string First = "first";
    public const string DayKey = "day";
    public const string KeepKey = "keep";
    public const string TakeKey = "take";
    public const string PutKey = "put";
    public const string WaitKey = "wait";

    // The steps between one unit and all that a person can carry.
    private static readonly int[] Steps = [1, 2, 5, 10];

    /// <summary>
    /// What the selected people can do there. The first one is always the answer of <see cref="At(IReadOnlyList{int}, int, Position)"/>.
    /// An action that is not possible is there only when its reason helps.
    /// </summary>
    public IReadOnlyList<Choice> All(IReadOnlyList<int> selected, int target, Position ground)
    {
        var who = Who(selected, target, ground);
        if (At(who) is not { } first)
        {
            return [];
        }
        List<Choice> choices = [new(First, first)];
        var (people, adults, thing, kind, place, at) = who!;
        if (people.Length == 0 || AreLeaving(people) || kind.IsPerson || kind.Thing is Thing.None or Thing.Stone || people.Any(id => world.Has<Sim.Combat.Duty>(new(id))))
        {
            return choices;
        }
        var entity = new Entity(thing);
        AssignJob[] jobs = [.. first.Orders.OfType<AssignJob>()];
        if (jobs.Length > 0)
        {
            choices.Add(new(DayKey, first with { Orders = [.. jobs.Select(job => job with { IsForADay = true })] }));
        }
        if (!kind.IsForeign && adults.Count > 0)
        {
            if (kind.Thing == Thing.Building && Storage.IsStore(world, entity) && first.Answer != Answer.Carry)
            {
                choices.Add(new(PutKey, Response.No(adults.Any(id => world.Get<Hands>(new(id)).Load != Good.None) ? Refusal.NoRoom : Refusal.HandsEmpty)));
            }
            if (kind.Thing == Thing.Pile && Home(adults) is { } home)
            {
                var pile = world.Get<Pile>(entity);
                choices.Add(new("home", Bring(selected, new(thing, pile.Good, pile.Amount), home.Id)));
            }
            if (HomeWords.IsHome(world, thing) && adults.Where(id => FamilyWords.HomeOf(world, id) == thing).ToArray() is [var keeper, ..] own
                && !own.Any(id => KeeperWords.Of(world, thing) == id && KeeperWords.IsChosen(world, thing)))
            {
                choices.Add(new(KeepKey, new(Answer.Work, "order.keep-home", [new ChooseKeeper(thing, keeper)])));
            }
            if (LiveIn(people, entity) is { Answer: Answer.No } full && full.Text != first.Text)
            {
                choices.Add(new(LiveKey, full));
            }
            if (Offers(thing).Count > 0)
            {
                choices.Add(new(TakeKey, null));
            }
            else if (world.Has<Household>(entity) && world.TryGet<Stock>(entity, out var shelf) && shelf.Held.Total > 0)
            {
                choices.Add(new(TakeKey, Response.No("order.family-shelf")));
            }
        }
        if (first.Text != "order.go")
        {
            choices.Add(new(WaitKey, Go(people, at, place)));
        }
        return [.. choices.Take(MostChoices)];
    }

    /// <summary>The goods that anybody can take there. The shelf of a family is not for others.</summary>
    public IReadOnlyList<(Good Good, int Amount)> Offers(int from)
    {
        var place = new Entity(from);
        if (world.IsForeign(from) || !world.Has<Position>(place))
        {
            return [];
        }
        return world.TryGet<Pile>(place, out var pile)
            ? [(pile.Good, pile.Amount)]
            : world.TryGet<Stock>(place, out var stock)
            ? [.. GoodKinds.All.Where(good => stock.Held[good] > 0 && Storage.Offers(world, place, good)).Select(good => (good, stock.Held[good] - Squares.Kept(world, place, good)))]
            : [];
    }

    /// <summary>The amounts to choose from, up to what the strongest of them can carry.</summary>
    public IReadOnlyList<int> Amounts(IReadOnlyList<int> selected, int from, Good good)
    {
        var most = Most(selected, from, good);
        return most <= 0 ? [] : [.. Steps.Where(step => step < most), most];
    }

    /// <summary>The most units that the strongest of them can take there.</summary>
    public int Most(IReadOnlyList<int> selected, int from, Good good) =>
        Math.Min(Offers(from).FirstOrDefault(item => item.Good == good).Amount, Adults(selected).Select(id => Load(id, good)).DefaultIfEmpty().Max());

    /// <summary>The first adult's own home, which the list offers as the first place, or null.</summary>
    public Entity? Home(IReadOnlyList<int> selected) =>
        Adults(selected).FirstOrDefault() is var first and not 0 && world.TryGet<Resident>(new(first), out var resident) && world.Has<Household>(new(resident.Home))
            ? new Entity(resident.Home)
            : null;

    /// <summary>The people share what the player wants, and each one brings a part of it to this place.</summary>
    public Response Bring(IReadOnlyList<int> selected, Portion portion, int into)
    {
        var (from, to) = (new Entity(portion.From), new Entity(into));
        if (AreLeaving(Own(selected)))
        {
            return Response.No(Refusal.LeavesTheCity);
        }
        if (Adults(selected) is not { Length: > 0 } adults)
        {
            return Response.No(Refusal.TooYoung);
        }
        if (Offers(portion.From).FirstOrDefault(item => item.Good == portion.Good).Amount <= 0)
        {
            return Response.No(Refusal.NothingThere);
        }
        if (into == portion.From || !world.Has<Stock>(to))
        {
            return Response.No("order.bring-where");
        }
        if (world.IsForeign(into))
        {
            return Response.No(Refusal.NotOurs);
        }
        int[] able = [.. adults.Where(id => _ways.CanReach(world, Cell.Of(PlaceOf(id)), Door(from)) && _ways.CanReach(world, Door(from), Door(to)))];
        if (able.Length == 0)
        {
            return Response.No("order.no-way");
        }

        // Who already brings some of it comes first, because the new order replaces that part.
        var coming = new Coming(world, to);
        List<Order> orders = [];
        foreach (var id in able.OrderByDescending(id => coming.Of(id)?.Good == portion.Good))
        {
            var own = coming.Take(id);
            var amount = Math.Min(Math.Min(portion.Each, Load(id, portion.Good)), Math.Min(coming.Left(from, portion.Good), coming.Missing(portion.Good)));
            if (amount > 0)
            {
                own = new(ErrandKind.Haul, into, portion.From, portion.Good, amount);
                orders.Add(new Send(id, own));
            }
            if (own is not null)
            {
                coming.Set(id, own);
            }
        }
        return orders.Count > 0 ? new(Answer.Carry, "order.carry", orders)
            : coming.Missing(portion.Good) > 0 ? Response.No(Refusal.NothingThere)
            : Response.No(!world.Has<Site>(to) && Storage.Limit(world, to, portion.Good) > 0 ? "refusal.NoRoom" : "order.no-need");
    }

    private int[] Adults(IReadOnlyList<int> selected) => [.. selected.Where(id => !IsLeaving(id) && Kind.Of(world, id) is { Thing: Thing.Adult, IsForeign: false })];

    private Cell Door(Entity place) => Reach.Goal(world, place);

    // Who takes goods puts another load down first.
    private int Load(int person, Good good) => Hands.Empty.Room(good, Body.MostWeight(world.Get<Citizen>(new(person)), world.Now));
}
