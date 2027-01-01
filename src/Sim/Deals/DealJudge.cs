using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;

namespace Terra.Sim.Deals;

/// <summary>What a neighbor thinks of a deal.</summary>
/// <param name="Why">Why it says no, or None.</param>
/// <param name="Wants">What it would want to get in place of the offer, or null when no other price helps.</param>
/// <param name="About">The one part that is the reason, or null when it is the whole price.</param>
public sealed record Verdict(Objection Why, DealParts? Wants = null, DealPart? About = null);

/// <summary>
/// How a neighbor counts. Each part has a value in points, as the grievances: a full load of goods pays for about 8 of them.
/// It says yes when it gets at least so much as it gives.
/// </summary>
public static class DealJudge
{
    /// <summary>A lesson is worth between so many lessons of a school.</summary>
    private const int LeastLessons = 6;
    private const int MostLessons = 24;

    /// <summary>In tenths of a point.</summary>
    private const int LoadPrice = 80;
    private const int FullLoad = 12;
    private const int BadWinter = 300;
    private const int SmallCity = 14;

    // In percent of what a city wants to have. The price of a good changes at the same places: see Market.Wish.
    private const int Plenty = 200;
    private const int Short = 60;

    /// <param name="world">The world.</param>
    /// <param name="judge">The neighbor.</param>
    /// <param name="other">The city that asks.</param>
    /// <param name="gives">What the neighbor would give.</param>
    /// <param name="gets">What it would get.</param>
    /// <param name="isAtHome">No messenger is here to say what the other city has, so the neighbor counts with its own news.</param>
    public static Verdict Of(World world, int judge, int other, DealParts gives, DealParts gets, bool isAtHome = false) =>
        Of(world, judge, other, gives, gets, new(StoreNews.Look(world, judge, judge), Character.Of(world, judge).Greed, null), isAtHome);

    /// <summary>
    /// What the listener can guess at home, or null when nobody knows. It counts with the stores that the own people saw last, and never
    /// with the true ones.
    /// </summary>
    public static Verdict? Guess(World world, int judge, int listener, DealParts gives, DealParts gets)
    {
        if (DealRules.IsOnlyGoods(gets, gives))
        {
            return new(Objection.None);
        }
        // Nobody sees from far who has a free home, or how many people the city can miss.
        var isHidden = !Outlook.KnowsLife(world, listener, judge) && (gives.Find(DealKind.People) != null || gets.Find(DealKind.People) != null);
        return isHidden || Outlook.Stores(world, listener, judge) is not { } news ? null
            : Of(world, judge, listener, gives, gets, new(news, Character.Known(world, judge).Any(trait => trait is Trait.Proud or Trait.Greedy) ? Character.Of(world, judge).Greed : Character.Usual.Greed, listener), false);
    }

    /// <summary>The stores of the neighbor, as the own people saw them last, or null.</summary>
    public static StoreNews? Known(World world, int judge, int listener) => Outlook.Stores(world, listener, judge);

    /// <summary>This city had much more of the good than it needs, or too little of it. Null is in between.</summary>
    public static bool? HasPlenty(StoreNews stores, Good good) => Market.Share(stores, good) switch { >= Plenty => true, < Short => false, _ => null };

    /// <summary>This city had so many loads of the good more than its own people want to keep.</summary>
    public static bool CanSpare(StoreNews stores, Good good, int loads) => Market.Spare(stores, good, 100) >= loads * Market.Most(good);

    private static Verdict Of(World world, int judge, int other, DealParts gives, DealParts gets, Eyes eyes, bool isAtHome)
    {
        foreach (var part in gets.Items)
        {
            if (Problem(world, judge, other, part, gets) is not Objection.None and var why)
            {
                return new(why, About: part);
            }
        }
        foreach (var part in gives.Items)
        {
            if (Doubt(world, judge, other, part, gives, eyes) is not Objection.None and var why)
            {
                return new(why, About: part);
            }
        }
        var relation = Relations.Of(world, judge, other);
        // A friend pays less, and somebody who broke a word pays more.
        int Priced(int points) => points * (100 - (Math.Clamp(relation.Trust, -60, 40) / 2)) / 100;
        var worth = gets.Items.Sum(part => Worth(world, judge, other, part, eyes));
        var cost = Priced(gives.Items.Sum(part => Cost(world, judge, other, part, eyes)));
        var wrongs = 0;
        if ((gives.Find(DealKind.Peace) ?? gets.Find(DealKind.Peace)) is { } peace)
        {
            // It binds both cities and it settles the old wrongs, whoever gives it. So it has one price on both sides.
            var old = Wrongs(world, judge, other, gets);
            wrongs = Priced(Peaces.Price(peace, old));
            worth += old == 0 ? Peaces.Worth(peace, Calm(world, judge, other)) : 0;
        }
        var missing = cost + wrongs - worth;
        return missing <= 0 && (gets.Items.Count > 0 || gives.Items.All(part => part.Kind == DealKind.Peace)) ? new(Objection.None)
            : new(Objection.TooLittle, Price(world, judge, other, gets, Math.Max(1, missing), isAtHome, eyes));
    }

    /// <summary>The other city can give this, as far as the neighbor knows.</summary>
    internal static bool Seems(World world, int judge, int other, DealPart part, DealParts all, bool isAtHome) => isAtHome && part.Kind == DealKind.Goods
        ? Outlook.Stores(world, judge, other) is { } news && news.Held[part.Load.Good] >= DealRules.ToBring(world, other, part.Load.Good, all)
        : DealRules.CanGive(world, other, judge, part, all);

    /// <summary>
    /// The same offer with so many goods more that the city agrees, or null when the other city has not enough. People carry only a few
    /// loads of one good, so a high price has more goods.
    /// </summary>
    private static DealParts? Price(World world, int judge, int other, DealParts gets, int missing, bool isAtHome, Eyes eyes)
    {
        var all = gets;
        // Who guesses from far knows only what these people can build at all.
        bool IsUseful(Good good) => eyes.Listener is null ? Market.CanUse(world, judge, good) : Culture.PeopleOf(world, judge).Uses(good);
        foreach (var good in GoodKinds.Traded.Where(IsUseful).OrderBy(good => Market.Share(eyes.Stores, good)).ThenBy(good => good))
        {
            var before = all.Items.FirstOrDefault(part => part.Kind == DealKind.Goods && part.Load.Good == good);
            var one = Load(eyes, DealPart.Goods(good, 1).Load);
            var had = before?.Loads ?? 0;
            for (var more = Math.Min((missing + one - 1) / one, DealPart.MostLoads - had); more > 0 && (before != null || all.Items.Count < DealParts.Most); more--)
            {
                var next = DealPart.Goods(good, had + more);
                var richer = new DealParts(all.Items.Where(part => part != before).Append(next));
                if (!Seems(world, judge, other, next, richer, isAtHome))
                {
                    continue;
                }
                (all, missing) = (richer, missing - (more * one));
                if (missing <= 0)
                {
                    return all;
                }
                break;
            }
        }
        return null;
    }

    // Something is wrong with what the city would get.
    private static Objection Problem(World world, int judge, int other, DealPart part, DealParts gets) => part.Kind switch
    {
        DealKind.People when new HomeList(world, judge).LargestRoom < 2 || Pantry.FoodDays(world, 4, judge) < BadWinter => Objection.NoHome,
        DealKind.Knowledge when KnowledgeRules.Of(world, judge) is not { } known || known.Knows(part.Piece) || !Books.Helps(Culture.Of(world, judge), part.Piece) || Sleepers.IsHidden(world, judge, part.Piece) => Objection.Useless,
        _ => DealRules.CanGive(world, other, judge, part, gets) ? Objection.None : Objection.YouCannot,
    };

    // The city cannot give it, or does not want to.
    private static Objection Doubt(World world, int judge, int other, DealPart part, DealParts gives, Eyes eyes)
    {
        var trust = Relations.Of(world, judge, other).Trust;
        var (can, least) = part.Kind switch
        {
            // Not from what the own people need, and not from what another part or another deal needs.
            DealKind.Goods => (Market.Spare(eyes.Stores, part.Load.Good, 100) >= DealRules.ToBring(world, judge, part.Load.Good, gives, eyes.Listener), -100),
            DealKind.People => (Ownership.All<Needs>(world, judge).Count >= SmallCity && DealRules.CanGive(world, judge, other, part), 10),
            DealKind.Knowledge => (DealRules.CanGive(world, judge, other, part), 0),
            DealKind.View => (DealRules.CanGive(world, judge, other, part), 10),
            _ => (DealRules.CanGive(world, judge, other, part), -100),
        };
        return !can ? Objection.WeCannot : trust < least ? Objection.Distrust : Objection.None;
    }

    // The old wrongs are the price of peace. Land that comes back pays for its own wrong. In tenths of a point.
    private static int Wrongs(World world, int judge, int other, DealParts gets) => 10 * Grievances.Of(world, judge, other).Select(item => item.Grievance)
        .Concat(OldWrongs.Asleep(world, judge, other))
        .Where(wrong => Grievances.IsOpen(world, wrong) && !gets.Items.Any(back => back.Kind == DealKind.Land && back.Place == wrong.Place && wrong.Place != 0))
        .Sum(wrong => wrong.Points);

    // A calm neighbor is worth something, and more to a city that is afraid.
    private static int Calm(World world, int judge, int other) => DealRules.HavePeace(world, judge, other) ? 0
        : 20 + (Relations.Of(world, judge, other).Fear * 4) + (Wars.IsOn(world, judge, other) ? 300 : 0);

    // In tenths of a point. The peace has its own count above.
    private static int Worth(World world, int judge, int other, DealPart part, Eyes eyes) => part.Kind switch
    {
        DealKind.Goods => Load(eyes, part.Load) * part.Loads,
        DealKind.Peace => 0,
        // Somebody can begin a new site there on each day, for nothing.
        DealKind.Land when world.Has<Site>(new(part.Place)) => 0,
        DealKind.Land => LandPoints(world, judge, other, part.Place) * 10,
        DealKind.Knowledge => LessonPrice(world, judge, part.Piece),
        DealKind.People => 200,
        _ => 60,
    };

    private static int Cost(World world, int judge, int other, DealPart part, Eyes eyes) => part.Kind switch
    {
        DealKind.Goods => Load(eyes, part.Load) * part.Loads,
        DealKind.Peace => 0,
        DealKind.Land => 100 + (LandPoints(world, judge, other, part.Place) * 20),
        DealKind.Knowledge => LessonPrice(world, other, part.Piece),
        DealKind.People => 300,
        _ => 60,
    };

    // The whole number of the piece makes the price, and not what the pupil still lacks. Nobody can see that from outside, and a guess
    // in the window would tell the secret. A piece with a large number comes late anyway, so its price has an end.
    private static int LessonPrice(World world, int pupil, Piece piece) =>
        Books.Row(Culture.Of(world, pupil), piece) is var row ? 60 + (10 * Math.Clamp(Practice.Lessons(row.Statistic, row.Number), LeastLessons, MostLessons)) : 0;

    private static int LandPoints(World world, int judge, int other, int building) =>
        Grievances.Of(world, judge, other).Where(item => item.Grievance.Place == building).Select(item => item.Grievance.Points / 2).FirstOrDefault()
        + (world.TryGet<Building>(new(building), out var place) ? Grievances.Weight(place.Role) / 2 : 0);

    // A city that lacks a good counts it higher, and a greedy one wants more of it.
    private static int Load(Eyes eyes, Load load)
    {
        var need = Market.Wish(eyes.Stores, load.Good);
        return Math.Max(1, load.Amount * Market.Value(load.Good) * LoadPrice * need / (FullLoad * (50 + eyes.Greed)));
    }

    // What somebody sees of the judge: its stores, and how much it always wants. A listener knows only what the judge promised to that city.
    private readonly record struct Eyes(StoreNews Stores, int Greed, int? Listener);
}
