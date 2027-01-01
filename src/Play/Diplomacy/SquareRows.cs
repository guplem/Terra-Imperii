using Terra.Play.Cities;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Play.Diplomacy;

/// <summary>A neighbor in the panel of a square.</summary>
/// <param name="City">The city.</param>
/// <param name="Name">Its name.</param>
/// <param name="Level">The face.</param>
/// <param name="Mood">How they see us, such as "They trust us".</param>
/// <param name="Obstacle">Why no new order for them is possible now, or null.</param>
public sealed record SquareNeighbor(int City, string Name, Level Level, string Mood, string? Obstacle);

/// <summary>How far an order is. The panel has a sign for each.</summary>
public enum OrderStep : byte
{
    /// <summary>Its goods come together. The row has a bar.</summary>
    Gathers,

    /// <summary>Something is missing in the city, so it waits.</summary>
    Lacks,

    /// <summary>It waits for its turn, for a person or for the morning.</summary>
    Waits,

    /// <summary>A messenger is on the way.</summary>
    Walks,

    /// <summary>They said yes.</summary>
    Yes,

    /// <summary>There is no deal.</summary>
    No,
}

/// <summary>One order in the list of the squares.</summary>
/// <param name="Id">The number of the deal.</param>
/// <param name="City">The neighbor.</param>
/// <param name="Name">Its name.</param>
/// <param name="Text">What it is about, such as "4 logs for 2 stones".</param>
/// <param name="Step">How far it is.</param>
/// <param name="State">The same in some words.</param>
/// <param name="Good">The good that comes together or is missing.</param>
/// <param name="Bar">How much of this good is here.</param>
/// <param name="Agreed">Both sides, after a yes.</param>
/// <param name="Close">What the cross does, or null when there is none.</param>
public sealed record SquareOrder(int Id, int City, string Name, string Text, OrderStep Step, string State, Good Good = Good.None, MeterState? Bar = null, AgreedDeal? Agreed = null, string? Close = null)
{
    /// <summary>The cross ends the order. Else it only takes a line off the list.</summary>
    public bool IsOpen => Step is not (OrderStep.Yes or OrderStep.No);
}

/// <summary>What the panel of a square says: the neighbors, who came to talk, and the orders with their steps.</summary>
public static class SquareRows
{
    private const int Us = Ownership.FirstCity;

    /// <summary>The neighbors that we know, also one that we only heard of. Its row says what is missing.</summary>
    public static IReadOnlyList<SquareNeighbor> Neighbors(World world, Texts texts) =>
    [
        .. NeighborNews.Known(world).Where(city => IsKnown(world, city)).Select(city =>
        {
            var (level, mood) = RelationWords.Mood(world, texts, city);
            return new SquareNeighbor(city, NeighborNews.Name(world, texts, city), level, mood, DealGuess.NoOrder(world, texts, city));
        }),
    ];

    /// <summary>The button "Deal" of at least one neighbor works.</summary>
    public static bool CanDeal(World world) => NeighborNews.Known(world).Any(city => IsKnown(world, city) && DealGuess.CanOrder(world, city));

    /// <summary>The neighbors whose messenger waits here with an offer.</summary>
    public static IReadOnlyList<(int City, int Person)> Visitors(World world) =>
        [.. NeighborNews.Known(world).Select(city => (City: city, Person: DealRows.Waiting(world, city) ?? 0)).Where(item => item.Person != 0)];

    /// <summary>How many of the ten orders wait for an answer, such as "3 of 10".</summary>
    public static string Count(World world, Texts texts) => texts["goods.of", Squares.Open(world, Us), Squares.MostOrders];

    /// <summary>The orders with news first, and then the others in their turn. An offer of theirs that we accepted is here too, because our people walk for it.</summary>
    public static IReadOnlyList<SquareOrder> Orders(World world, Texts texts)
    {
        var bundles = Squares.Bundles(world, Us);
        int[] next = [.. Squares.Next(world, Us).Select(item => item.Entity.Id)];
        var own = Squares.Orders(world, Us).Select(item => Row(world, texts, item.Entity, item.Deal, bundles, next));
        var theirs = world.All<Deal>().Where(item => item.Component.To == Us && item.Component.State == DealState.Agreed && !IsOver(world, item.Entity)).Select(item => Row(world, texts, item.Entity, item.Component, bundles, next));
        return [.. own.Concat(theirs).OrderBy(row => row.IsOpen)];
    }

    /// <summary>The line below the name of the square.</summary>
    public static PageNow Now(World world, Texts texts)
    {
        var walks = world.Ours<Journey>().Count(item => item.Component.Purpose == Purpose.Propose);
        return Visitors(world).Count > 0 ? new(texts["square.now.visit"], Level.Low)
            : Squares.Orders(world, Us).Any(item => item.Deal.State == DealState.Refused || (item.Deal.State == DealState.Agreed && !item.Deal.IsPresentOf(Us))) ? new(texts["square.now.answers"])
            : walks > 0 ? new(texts["square.now.walks", walks])
            : new(texts["square.now"]);
    }

    /// <summary>Why nothing can begin while the city has no open square. One that people build now needs only time, and not a second one.</summary>
    public static string NoSquare(World world, Texts texts, int city = Us) =>
        texts[IsBuilt(world, city) ? "deal.not.SquareSoon" : "deal.not.NeedsSquare"];

    /// <summary>The city has no square and builds none, so the way to the first deal is to build one.</summary>
    public static bool CanBuild(World world) => !Squares.Has(world, Us) && !IsBuilt(world, Us);

    private static bool IsBuilt(World world, int city) => Ownership.All<Building>(world, city).Any(item => item.Component.Role == Role.Square && world.Has<Site>(item.Entity));

    private static bool IsKnown(World world, int city) => !NeighborNews.IsEmpty(world, city) && (NeighborNews.IsMet(world, city) || MessengerWords.Waiting(world, city) is not null);

    // Only a promise with an end needs our people. A peace or a shared view goes on alone.
    private static bool IsOver(World world, Entity deal) => DealRules.PromisesOf(world, deal).All(item => item.Promise.IsLasting);

    private static SquareOrder Row(World world, Texts texts, Entity entity, Deal deal, IReadOnlyList<Bundle> bundles, int[] next)
    {
        var city = deal.OtherOf(Us);
        var isPresent = deal.IsPresentOf(Us);
        var text = isPresent ? DealWords.List(world, texts, deal.Gives, Us) : DealWords.Both(world, texts, deal.GivenBy(Us), deal.GivenBy(city), city, Us);
        SquareOrder Of(OrderStep step, string state, Good good = Good.None, MeterState? bar = null) =>
            new(entity.Id, city, NeighborNews.Name(world, texts, city), text, step, state, good, bar, Close: texts[step is OrderStep.Yes or OrderStep.No ? "deal.row.forget" : "square.row.end"]);
        switch (deal.State)
        {
            case DealState.Refused:
                return Of(OrderStep.No, DealRows.No(texts, deal));
            case DealState.Agreed:
                return Of(OrderStep.Yes, texts[deal.From != Us ? "square.row.we-agreed" : isPresent ? "deal.agreed.present" : "square.row.yes"]) with
                {
                    Agreed = DealRows.Agreed(world, texts, city).FirstOrDefault(agreed => agreed.Id == entity.Id),
                    Close = deal.From == Us ? texts["deal.row.forget"] : null,
                };
            case DealState.Offered:
                return Of(OrderStep.Walks, DealRows.Walks(world, texts, entity));
        }
        if (!Squares.Has(world, Us))
        {
            return Of(OrderStep.Lacks, NoSquare(world, texts));
        }
        if (Squares.LacksFood(world, Us, deal))
        {
            return Of(OrderStep.Lacks, texts["square.row.hungry"]);
        }
        if (!next.Contains(entity.Id))
        {
            return Of(OrderStep.Waits, texts["square.row.turn"]);
        }
        var mine = bundles.Where(bundle => bundle.Deal == entity.Id).ToArray();
        if (mine.FirstOrDefault(bundle => bundle.Held < bundle.Need) is { } first)
        {
            // What nobody can bring matters more than what comes now.
            var lacking = mine.FirstOrDefault(bundle => bundle.Held + Stored(world, bundle.Good) < bundle.Need);
            var shown = lacking ?? first;
            var (good, count) = (texts[$"good.{shown.Good}"], texts["goods.of", shown.Held, shown.Need]);
            var bar = new MeterState(shown.Held, shown.Need, Words: count);
            return lacking is not null ? Of(OrderStep.Lacks, texts["square.row.lacks", good, count], shown.Good, bar)
                : shown.IsCalled ? Of(OrderStep.Gathers, texts["square.row.gathers", good, count], shown.Good, bar)
                : Of(OrderStep.Waits, texts["square.row.turn"]);
        }
        return Of(OrderStep.Waits, DealRows.Leaves(world, texts, city, isPresent) ?? texts[HasWorker(world) ? "square.row.ready" : "square.row.nobody"]);
    }

    private static int Stored(World world, Good good) => DealRules.Stock(world, Us, good).Stored - Squares.Held(world, Us, good);

    private static bool HasWorker(World world) => Squares.Of(world, Us).Any(square => PlaceParts.Workers(world, square).Any(person => !world.Has<Journey>(person)));
}
