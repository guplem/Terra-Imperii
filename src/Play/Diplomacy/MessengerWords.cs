using Terra.Play.Cities;
using Terra.Play.Goods;
using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;

namespace Terra.Play.Diplomacy;

/// <summary>One thing that an answer changes, such as the trust.</summary>
/// <param name="Text">The words, such as "Trust +8".</param>
/// <param name="IsGood">Good or bad for the player, or null when it is neither.</param>
/// <param name="IsMore">The number goes up.</param>
public sealed record Effect(string Text, bool? IsGood, bool IsMore);

/// <summary>One possible answer to a messenger.</summary>
/// <param name="Choice">The answer.</param>
/// <param name="Title">What the player does.</param>
/// <param name="Result">What comes of it, in one sentence.</param>
/// <param name="Effects">The numbers behind it.</param>
/// <param name="Obstacle">Why it is not possible now, or null.</param>
public sealed record AnswerCard(Choice Choice, string Title, string Result, IReadOnlyList<Effect> Effects, string? Obstacle)
{
    /// <summary>What the player gives, as signs, or null when the answer costs nothing. The title is the same as a sentence.</summary>
    public GoodLine? Price { get; init; }
}

/// <summary>Who comes from another city, what they say, and what the player can answer.</summary>
public static class MessengerWords
{
    /// <summary>Two minutes on foot. An earlier notice would only make the player wait.</summary>
    private const int Near = 120_000;

    /// <summary>One minute at normal speed.</summary>
    private const int Soon = 60 * World.TicksPerSecond;

    /// <summary>The messenger who waits for the player, or null.</summary>
    /// <param name="world">The world.</param>
    /// <param name="city">Only a messenger of this city, or of each one with null.</param>
    public static int? Waiting(World world, int? city = null) =>
        world.All<Journey>().Where(item => IsWaiting(item.Component) && (city is null || Ownership.Of(world, item.Entity) == city))
            .Select(item => (int?)item.Entity.Id).FirstOrDefault();

    public static bool IsWaiting(World world, int person) => world.TryGet<Journey>(new(person), out var journey) && IsWaiting(journey);

    /// <summary>How long a guest still waits, as the end of a key: until the evening, only a short time, or nothing for who comes from very far.</summary>
    internal static string Until(World world, int person) =>
        !world.TryGet<Journey>(new(person), out var journey) || journey.Until == 0 ? ""
        : journey.Until - world.Now <= Soon ? ".soon"
        : Clock.IsNight(journey.Until) ? "" : ".day";

    /// <summary>What comes of no answer. It is true for each purpose, so the player can choose to go on.</summary>
    public static string Patience(World world, Texts texts, int person) =>
        texts[world.TryGet<Journey>(new(person), out var journey) && (Journey.IsWarning(journey.Purpose) || journey.Purpose is Purpose.Complain or Purpose.ComplainOfTrees or Purpose.ComplainOfViolence or Purpose.ComplainOfDeal)
            ? "messenger.patience.no" : "messenger.patience"];

    /// <summary>
    /// Somebody carries our answer home to this city. The city hears it only then, so the relation does not change before.
    /// </summary>
    public static bool IsAnswerOnTheWay(World world, int city) =>
        world.All<Journey>().Any(item => Ownership.Of(world, item.Entity) == city && item.Component is { Host: Ownership.FirstCity, Answer: not Choice.None } && item.Component.Choices.Contains(item.Component.Answer));

    /// <summary>
    /// How far the talk about this wrong is, or null when nobody speaks about it now. The city of the messenger hears the
    /// answer later, but the player was there.
    /// </summary>
    internal static string? Talk(World world, Entity wrong) => world.All<Journey>().Select(item => item.Component)
        .Where(journey => journey.Subject == wrong.Id && journey.Purpose is Purpose.Complain or Purpose.Warn or Purpose.Threaten)
        .Select(journey => journey switch
        {
            { Stage: Stage.Load or Stage.Go } => null,
            { Answer: not Choice.None } => "answered",
            { Stage: Stage.Wait } => "waits",
            _ => "unanswered",
        }).FirstOrDefault();

    /// <summary>The messengers who are near and did not speak yet.</summary>
    public static IEnumerable<int> Coming(World world)
    {
        var middle = Ownership.Middle(world, Ownership.FirstCity);
        return world.All<Journey>()
            .Where(item => item.Component is { Host: Ownership.FirstCity, Stage: Stage.Go, Choices.Count: > 0 } && IsNear(world.Get<Position>(item.Entity), middle))
            .Select(item => item.Entity.Id);
    }

    /// <summary>The words of the messenger. <see cref="Goods"/> shows what a deal of goods for goods brings and takes.</summary>
    public static string Says(World world, Texts texts, int person)
    {
        var journey = world.Get<Journey>(new(person));
        var name = world.CityName(person);
        return journey.Purpose switch
        {
            // The goods stand below the words as signs, so the words only say the need.
            Purpose.Propose when journey.Topic != Topic.None && world.TryGet<Deal>(new(journey.Subject), out var need) =>
                texts[journey.Key, name, need.Gets.Items is [var wanted, ..] ? texts[$"good.{wanted.Load.Good}"] : ""],
            Purpose.Propose when world.TryGet<Deal>(new(journey.Subject), out var deal) =>
                texts[journey.Key, name, DealWords.List(world, texts, deal.Gives, deal.From), DealWords.List(world, texts, deal.Gets, deal.To)]
                    + (Later(world, texts, journey) is { Length: > 0 } later ? $".{later.TrimEnd('.')}" : ""),
            _ when Grievances.IsSolved(world, journey) => texts["message.solved"],
            Purpose.Complain or Purpose.Warn or Purpose.Threaten when Building(world, journey) is { } building =>
                texts[journey.Key, name, BuildingWords.NameInside(world, texts, building), Units(texts, journey.Price)],
            _ => texts[journey.Key, name, Units(texts, journey.Gives), Units(texts, journey.Price), Dug(world, texts, journey)],
        };
    }

    // What the two cities dig in the same place.
    private static string Dug(World world, Texts texts, Journey journey) => texts[$"good.{Digging.GoodOf(world, new(journey.Subject))}"];

    /// <summary>What both cities give for a need, below the words of the messenger. It is empty for all other messages.</summary>
    public static IReadOnlyList<GoodLine> Goods(World world, Texts texts, int person) =>
        world.TryGet<Journey>(new(person), out var journey) && journey.Purpose == Purpose.Propose && journey.Topic != Topic.None
            && world.TryGet<Deal>(new(journey.Subject), out var deal) && deal is { Gives.Items: [var gives, ..], Gets.Items: [var gets, ..] }
            ? GoodLines.Trade(texts, gives.Whole, gets.Whole) : [];

    /// <summary>The words as speech. A question has its own sign at the end.</summary>
    public static string Quote(string words) => words.EndsWith('?') || words.EndsWith('!') ? $"“{words}”" : $"“{words}.”";

    /// <summary>What a person does for a journey, such as "Goes home with your answer".</summary>
    public static string Doing(Texts texts, Journey journey)
    {
        // The player also reads what the people of a neighbor do, and some of them come to the player.
        var us = journey.Host == Ownership.FirstCity ? ".us" : "";
        return texts[journey switch
        {
            { Stage: Stage.Wait, Answer: Choice.None } => "journey.waits",
            { Stage: Stage.Return, Purpose: Purpose.Trade or Purpose.BringGift or Purpose.Teach or Purpose.Look or Purpose.Fetch } => "journey.home",
            { Stage: Stage.Wait or Stage.Return or Stage.Collect, Choices.Count: > 0 } => "journey.answer",
            { Purpose: Purpose.Teach } => $"journey.teach{us}",
            { Purpose: Purpose.Settle } => $"journey.settle{us}",
            { Purpose: Purpose.Propose } => $"journey.deal{us}",
            { Purpose: Purpose.Trade } => "journey.trade",
            { Purpose: Purpose.BringGift } => $"journey.gift{us}",
            { Purpose: Purpose.Fetch } => "journey.fetch",
            { Purpose: Purpose.Look } => "journey.look",
            _ => $"journey.message{us}",
        }];
    }

    /// <summary>The answers with their results. It copies the world, so ask only one time for each messenger.</summary>
    public static IReadOnlyList<AnswerCard> Answers(World world, Texts texts, int person)
    {
        var journey = world.Get<Journey>(new(person));
        // The messenger sees it too, and leaves in some seconds.
        return Grievances.IsSolved(world, journey) ? [] :
        [
            .. journey.Choices.Select(choice => new AnswerCard(
                choice,
                texts[$"choice.{choice}", Units(texts, journey.Price)],
                texts[$"result.{journey.Purpose}.{choice}" + (journey.IsClosed ? ".Closed" : ""), Dug(world, texts, journey)] + (choice == Choice.Accept ? Risk(world, texts, journey) + Later(world, texts, journey) : ""),
                Effects(texts, Forecast.Of(world, new(person), choice)),
                Obstacle(world, texts, journey, choice))
            {
                Price = Price(world, texts, journey, choice),
            }),
        ];
    }

    // A lesson can sleep until a later stage. The player reads it before the yes.
    internal static IEnumerable<string> Sleeping(World world, Texts texts, Deal deal) =>
        deal.Gives.Items.Where(part => part.Kind == DealKind.Knowledge && Sleepers.IsHidden(world, Ownership.FirstCity, part.Piece))
            .Select(part => texts["deal.sleeps", KnowledgeWords.Name(texts, part.Piece), StageWords.Name(world, texts, Sleepers.StageOf(world, Ownership.FirstCity, part.Piece))]);

    private static string Later(World world, Texts texts, Journey journey) =>
        world.TryGet<Deal>(new(journey.Subject), out var deal) ? string.Concat(Sleeping(world, texts, deal).Select(text => $" {text}")) : "";

    // Who gives goods or a peace promises something, and the player knows it before the yes.
    internal static string Risk(World world, Texts texts, Journey journey) =>
        !world.TryGet<Deal>(new(journey.Subject), out var deal) || (!deal.Gets.Items.Any(part => part.Kind == DealKind.Goods) && !deal.Has(DealKind.Peace)) ? ""
        : $" {texts["deal.cost"]}{(deal.Has(DealKind.Peace) ? $" {texts["deal.cost.peace"]}" : "")}";

    /// <summary>The order for an answer.</summary>
    public static Order Answer(int person, Choice choice) => new AnswerMessenger(person, choice);

    internal static string Units(Texts texts, Load load) => load.Amount == 0 ? "" : texts[$"units.{load.Good}", load.Amount];

    internal static IReadOnlyList<Effect> Effects(Texts texts, Forecast forecast)
    {
        List<Effect> effects = [];
        void Add(string key, int change, bool? isGood)
        {
            if (change != 0)
            {
                effects.Add(new($"{texts[key]} {(change > 0 ? "+" : "−")}{Math.Abs(change)}", isGood, change > 0));
            }
        }
        Add("relation.Trust", forecast.Trust, forecast.Trust > 0);
        Add("relation.Grievances", forecast.Grievances, forecast.Grievances < 0);

        // Fear keeps them away from a warning, but it is no friendship.
        Add("relation.Fear", forecast.Fear, null);
        if (forecast.ClosesDoors || forecast.OpensDoors)
        {
            effects.Add(new(texts[forecast.OpensDoors ? "effect.opens" : "effect.closes"], forecast.OpensDoors, forecast.OpensDoors));
        }
        return effects;
    }

    private static Building? Building(World world, Journey journey) =>
        world.TryGet<Grievance>(new(journey.Subject), out var wrong) && Grievances.BuildingOf(world, wrong) is { } building ? world.Get<Building>(building) : null;

    private static bool IsWaiting(Journey journey) => journey is { Host: Ownership.FirstCity, Stage: Stage.Wait, Answer: Choice.None };

    private static string? Obstacle(World world, Texts texts, Journey journey, Choice choice) =>
        choice is Choice.GiveGift or Choice.Pay && CityGoods.Count(world)[(int)journey.Gets.Good].Stored < journey.Price.Amount
            || (choice == Choice.Accept && world.TryGet<Deal>(new(journey.Subject), out var deal) && DealTalks.Check(world, Ownership.FirstCity, deal.From, deal.Gets) != Refusal.None)
            ? texts["choice.not-enough"]
            : choice == Choice.Accept && world.TryGet<Deal>(new(journey.Subject), out var offer) && Squares.IsMissing(world, Ownership.FirstCity, offer) ? SquareRows.NoSquare(world, texts)
            : null;

    // The words of the answer without the goods, such as "Pay", and then their signs.
    private static GoodLine? Price(World world, Texts texts, Journey journey, Choice choice)
    {
        if (choice is not (Choice.GiveGift or Choice.Pay) || journey.Price is not { Amount: > 0 } price)
        {
            return null;
        }
        var cost = Amounts.Of((price.Good, price.Amount));
        var missing = Math.Max(0, price.Amount - CityGoods.Count(world)[(int)price.Good].Stored);
        return GoodLines.Costs(texts, cost, Amounts.Of((price.Good, missing))) with
        {
            Title = texts[$"choice.{choice}", ""].TrimEnd(),
            Name = texts[$"choice.{choice}", Units(texts, price)],
        };
    }

    private static bool IsNear(Position at, Position middle)
    {
        long east = at.X - middle.X;
        long south = at.Z - middle.Z;
        return (east * east) + (south * south) < (long)Near * Near;
    }
}
