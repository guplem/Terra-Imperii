using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Sight;

namespace Terra.Play.Diplomacy;

/// <summary>The line above the button: what they will probably say, and what our people know about it.</summary>
/// <param name="Words">The answer in one short sentence.</param>
/// <param name="Reason">What our people saw, or nothing.</param>
/// <param name="IsYes">They will probably agree. Null when nobody can know it.</param>
public sealed record GuessLine(string Words, string Reason, bool? IsYes);

/// <summary>What a neighbor will probably say to the new deal. In the fog it knows only what our people saw last.</summary>
public static class DealGuess
{
    /// <summary>What they will probably say. It copies the world for a present, so do not ask in each picture.</summary>
    public static GuessLine Of(World world, Texts texts, DealDraft draft)
    {
        var us = draft.Us;
        if (draft.Limit is { } limit)
        {
            return new(limit == "parts" ? texts["deal.limit.parts", DealParts.Most] : texts["deal.limit.loads", DealPart.MostLoads], "", null);
        }
        if (draft.IsEmpty)
        {
            return new(texts["deal.guess.empty"], "", null);
        }
        if (Lacks(world, draft) is var (good, stored, promised))
        {
            // The order waits in the square until the city has more, so this is no obstacle.
            var free = Math.Max(0, stored - promised);
            return new(free == 0 ? texts["deal.guess.lacks.all", texts[$"good.{good}"]] : texts["deal.guess.lacks", MessengerWords.Units(texts, new(good, free))],
                string.Join(' ', ((string[])[promised > 0 ? texts["deal.guess.promised", MessengerWords.Units(texts, new(good, promised))] : "", texts["deal.guess.lacks.waits"]]).Where(text => text.Length > 0)), null);
        }
        if (draft.IsPresent)
        {
            var effects = MessengerWords.Effects(texts, Forecast.OfPresent(world, us, draft.City, draft.Gives));
            return new(texts["deal.guess.present"], effects.Count == 0 ? "" : $"{string.Join(". ", effects.Select(effect => effect.Text))}.", true);
        }
        if (DealTalks.IsAnswered(world, us, draft.City, draft.Gives, draft.Gets))
        {
            return new(texts["deal.guess.answered"], texts["deal.guess.answered.change"], false);
        }
        if (DealJudge.Guess(world, draft.City, us, draft.Gets, draft.Gives) is not { } verdict)
        {
            return new(texts["deal.guess.unknown"], texts[DealJudge.Known(world, draft.City, us) is null ? "deal.guess.unknown.stores" : "deal.guess.unknown.life"], null);
        }
        return verdict.Why switch
        {
            Objection.None => new(texts["deal.guess.None"], Seen(world, texts, draft, true), true),
            Objection.TooLittle => new(texts["deal.guess.TooLittle"], Seen(world, texts, draft, false), false),
            _ => new(texts["deal.guess.no", DealWords.Why(texts, verdict.Why, draft.Gets, verdict.About)], "", false),
        };
    }

    /// <summary>Why this order cannot go into the list, in few words for the button, or null. Missing goods are no reason: the order waits for them.</summary>
    public static string? Obstacle(World world, Texts texts, DealDraft draft) => NoOrder(world, texts, draft.City, draft.Us)
        ?? (draft.IsEmpty ? texts["deal.not.empty"]
            : draft.Gives.Items.Any(part => part.Kind != DealKind.Goods && !DealRules.CanGive(world, draft.Us, draft.City, part)) ? texts["deal.not.over"]
            : DealTalks.IsAnswered(world, draft.Us, draft.City, draft.Gives, draft.Gets) ? texts["deal.not.AlreadyAnswered"]
            : null);

    /// <summary>What stops each new order for this city, whatever is in it, or null.</summary>
    public static string? NoOrder(World world, Texts texts, int city, int us = Ownership.FirstCity) => !Sights.Knows(world, us, city) ? texts["deal.not.NotMet"]
        : !Squares.Has(world, us) ? SquareRows.NoSquare(world, texts, us)
        : Squares.Open(world, us) >= Squares.MostOrders ? texts["deal.not.ListFull", Squares.MostOrders]
        : null;

    /// <summary>The same question as <see cref="NoOrder"/>, with no words.</summary>
    internal static bool CanOrder(World world, int city, int us = Ownership.FirstCity) => Sights.Knows(world, us, city) && Squares.Has(world, us) && Squares.Open(world, us) < Squares.MostOrders;

    // The first good of which we offer more than we can still promise.
    private static (Good Good, int Stored, int Promised)? Lacks(World world, DealDraft draft)
    {
        foreach (var part in draft.Gives.Items.Where(part => part.Kind == DealKind.Goods))
        {
            var (stored, promised) = DealRules.Stock(world, draft.Us, part.Load.Good);
            if (stored - promised < part.Whole.Amount)
            {
                return (part.Load.Good, stored, promised);
            }
        }
        return null;
    }

    // The good that makes this answer likely: they lack what we offer, or have enough of what we ask for. For "more", it is the other way round.
    private static string Seen(World world, Texts texts, DealDraft draft, bool isYes)
    {
        if (DealJudge.Known(world, draft.City, draft.Us) is not { } news)
        {
            return "";
        }
        var goods = draft.Gives.Items.Select(part => (Part: part, Wanted: !isYes)).Concat(draft.Gets.Items.Select(part => (Part: part, Wanted: isYes))).Where(item => item.Part.Kind == DealKind.Goods);
        foreach (var (part, hasPlenty) in goods)
        {
            if (DealJudge.HasPlenty(news, part.Load.Good) == hasPlenty)
            {
                var (key, good) = (hasPlenty ? "plenty" : "short", texts[$"good.{part.Load.Good}"]);
                return news.Seen == world.Now ? texts[$"deal.seen.now.{key}", good] : texts[$"deal.seen.{key}", When(world, texts, news.Seen), good];
            }
        }
        return "";
    }

    // The name of a season is enough for the last four of them.
    private static string When(World world, Texts texts, long seen) =>
        texts[$"deal.when.{(world.Now - seen) switch { < Calendar.TicksPerDay / 2 => "now", < Calendar.TicksPerYear => $"{Clock.SeasonOf(seen)}", _ => "long" }}"];
}
