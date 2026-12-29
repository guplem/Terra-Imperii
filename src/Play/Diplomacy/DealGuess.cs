using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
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
        const int us = Ownership.FirstCity;
        if (draft.Limit is { } limit)
        {
            return new(limit == "parts" ? texts["deal.limit.parts", DealParts.Most] : texts["deal.limit.loads", DealPart.MostLoads], "", null);
        }
        if (draft.IsEmpty)
        {
            return new(texts["deal.guess.empty"], "", null);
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

    /// <summary>Why no messenger can go with the deal now, in few words for the button, or null.</summary>
    public static string? Obstacle(World world, Texts texts, DealDraft draft) => ObstacleKey(world, draft) is { } key ? texts[$"deal.not.{key}"] : null;

    private static string? ObstacleKey(World world, DealDraft draft)
    {
        const int us = Ownership.FirstCity;
        return !Sights.Knows(world, us, draft.City) ? "NotMet"
            : draft.IsEmpty ? "empty"
            : DealRules.Running(world, us, draft.City) >= DealRules.Most ? "EnoughDeals"
            : DealTalks.Check(world, us, draft.City, draft.Gives) switch { Refusal.None => null, Refusal.NothingThere => "lacks", _ => "over" } is { } lack ? lack
            : draft.IsPresent ? Free(world)
            : DealTalks.Offered(world, us, draft.City) != null ? "MessengerOnTheWay"
            : DealTalks.IsWaiting(world, draft.City, us) ? "OfferWaits"
            : DealTalks.IsAnswered(world, us, draft.City, draft.Gives, draft.Gets) ? "AlreadyAnswered"
            : Free(world);
    }

    private static string? Free(World world) => Envoys.CanGo(world, Ownership.FirstCity) ? null : "nobody";

    // The good that makes this answer likely: they lack what we offer, or have enough of what we ask for. For "more", it is the other way round.
    private static string Seen(World world, Texts texts, DealDraft draft, bool isYes)
    {
        if (DealJudge.Known(world, draft.City, Ownership.FirstCity) is not { } news)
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
