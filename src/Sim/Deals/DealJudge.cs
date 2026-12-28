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
    /// <summary>In tenths of a point.</summary>
    private const int LoadPrice = 80;
    private const int FullLoad = 12;
    private const int BadWinter = 300;
    private const int SmallCity = 14;

    /// <summary>A trade of each day goes on for long, so a bad one costs the difference on each of these days.</summary>
    private const int TradeDays = 12;

    /// <param name="world">The world.</param>
    /// <param name="judge">The neighbor.</param>
    /// <param name="other">The city that asks.</param>
    /// <param name="gives">What the neighbor would give.</param>
    /// <param name="gets">What it would get.</param>
    /// <param name="isAtHome">No messenger is here to say what the other city has, so the neighbor counts with its own news.</param>
    public static Verdict Of(World world, int judge, int other, DealParts gives, DealParts gets, bool isAtHome = false)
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
            if (Doubt(world, judge, other, part, gives) is not Objection.None and var why)
            {
                return new(why, About: part);
            }
        }
        var relation = Relations.Of(world, judge, other);
        // The own offer has the right price already.
        if (gives.Find(DealKind.Trade) is { } daily && DealRules.FairTrade(world, judge, other) is { } fair && fair.Brings == daily.Load && gets.Find(DealKind.Trade)?.Load == fair.Takes)
        {
            (gives, gets) = (new(gives.Items.Where(part => part != daily)), new(gets.Items.Where(part => part.Kind != DealKind.Trade)));
        }
        // A friend pays less, and somebody who broke a word pays more.
        int Priced(int points) => points * (100 - (Math.Clamp(relation.Trust, -60, 40) / 2)) / 100;
        var worth = gets.Items.Sum(part => Worth(world, judge, other, part));
        var cost = Priced(gives.Items.Sum(part => Cost(world, judge, other, part)));
        if (gives.Find(DealKind.Trade) is { } ours && gets.Find(DealKind.Trade) is { } theirs)
        {
            // They can end a good trade tomorrow, so it pays for no other part.
            var balance = Load(world, judge, theirs.Load) - Priced(Load(world, judge, ours.Load));
            cost += Math.Max(0, -balance) * TradeDays;
        }
        var wrongs = 0;
        if (gives.Find(DealKind.Peace) != null || gets.Find(DealKind.Peace) != null)
        {
            // It binds both cities and it settles the old wrongs, whoever gives it. So it has one price on both sides.
            wrongs = Priced(Wrongs(world, judge, other, gets));
            worth += wrongs == 0 ? Calm(world, judge, other) : 0;
        }
        var missing = cost + wrongs - worth;
        return missing <= 0 && (gets.Items.Count > 0 || gives.Items.All(part => part.Kind == DealKind.Peace)) ? new(Objection.None)
            : new(Objection.TooLittle, Price(world, judge, other, gets, Math.Max(1, missing), isAtHome));
    }

    /// <summary>The other city can give this, as far as the neighbor knows.</summary>
    internal static bool Seems(World world, int judge, int other, DealPart part, DealParts all, bool isAtHome) => isAtHome && part.Kind is (DealKind.Goods or DealKind.Tribute)
        ? Outlook.Stores(world, judge, other) is { } news && news.Held[part.Load.Good] >= DealRules.Owed(world, other, part.Load.Good, all, false)
        : DealRules.CanGive(world, other, judge, part, all);

    /// <summary>The same offer with so many goods more that the city agrees, or null when the other city has not enough.</summary>
    private static DealParts? Price(World world, int judge, int other, DealParts gets, int missing, bool isAtHome)
    {
        foreach (var good in GoodKinds.Traded.OrderBy(good => Market.Share(world, judge, good)).ThenBy(good => good))
        {
            // One row of the page is one good, so nothing comes once and also in each season.
            if (gets.Items.Any(part => part.Kind == DealKind.Tribute && part.Load.Good == good))
            {
                continue;
            }
            var before = gets.Items.FirstOrDefault(part => part.Kind == DealKind.Goods && part.Load.Good == good);
            var one = Load(world, judge, DealPart.Goods(good, 1).Load);
            var next = DealPart.Goods(good, (before?.Loads ?? 0) + ((missing + one - 1) / one));
            var all = new DealParts(gets.Items.Where(part => part != before).Append(next));
            if (next.Loads <= DealPart.MostLoads && Seems(world, judge, other, next, all, isAtHome) && (before != null || gets.Items.Count < DealParts.Most))
            {
                return all;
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
    private static Objection Doubt(World world, int judge, int other, DealPart part, DealParts gives)
    {
        var trust = Relations.Of(world, judge, other).Trust;
        var (can, least) = part.Kind switch
        {
            // Not from what the own people need, and not from what another part or another deal needs.
            DealKind.Goods or DealKind.Tribute => (Market.Spare(world, judge, part.Load.Good, 100) >= DealRules.Owed(world, judge, part.Load.Good, gives, true), -100),
            DealKind.Trade => (DealRules.CanGive(world, judge, other, part) && Market.Spare(world, judge, part.Load.Good, 100) >= part.Load.Amount + DealRules.Owed(world, judge, part.Load.Good, gives, true), Character.Of(world, judge).LeastTrust),
            DealKind.People => (Ownership.All<Needs>(world, judge).Count >= SmallCity && DealRules.CanGive(world, judge, other, part), 10),
            DealKind.Knowledge => (DealRules.CanGive(world, judge, other, part), 0),
            DealKind.View => (DealRules.CanGive(world, judge, other, part), 10),
            _ => (DealRules.CanGive(world, judge, other, part), -100),
        };
        return !can ? Objection.WeCannot : trust < least ? Objection.Distrust : Objection.None;
    }

    // The old wrongs are the price of peace. Land that comes back pays for its own wrong. In tenths of a point.
    private static int Wrongs(World world, int judge, int other, DealParts gets) => 10 * Grievances.Of(world, judge, other)
        .Where(item => Grievances.IsOpen(world, item.Grievance) && !gets.Items.Any(back => back.Kind == DealKind.Land && back.Place == item.Grievance.Place && item.Grievance.Place != 0))
        .Sum(item => item.Grievance.Points);

    // A calm neighbor is worth something, and more to a city that is afraid.
    private static int Calm(World world, int judge, int other) => DealRules.HavePeace(world, judge, other) ? 0
        : 20 + (Relations.Of(world, judge, other).Fear * 4) + (Wars.IsOn(world, judge, other) ? 300 : 0);

    // In tenths of a point. The trade and the peace have their own count above.
    private static int Worth(World world, int judge, int other, DealPart part) => part.Kind switch
    {
        DealKind.Goods => Load(world, judge, part.Load) * part.Loads,
        DealKind.Tribute => Load(world, judge, part.Load) * part.Loads * DealKinds.Payments,
        DealKind.Trade or DealKind.Peace => 0,
        // Somebody can begin a new site there on each day, for nothing.
        DealKind.Land when world.Has<Site>(new(part.Place)) => 0,
        DealKind.Land => LandPoints(world, judge, other, part.Place) * 10,
        DealKind.Knowledge => 60 + (Books.Row(Culture.Of(world, judge), part.Piece).Lessons * 10),
        DealKind.People => 200,
        _ => 60,
    };

    private static int Cost(World world, int judge, int other, DealPart part) => part.Kind switch
    {
        DealKind.Goods => Load(world, judge, part.Load) * part.Loads,
        DealKind.Tribute => Load(world, judge, part.Load) * part.Loads * DealKinds.Payments,
        DealKind.Trade or DealKind.Peace => 0,
        DealKind.Land => 100 + (LandPoints(world, judge, other, part.Place) * 20),
        DealKind.Knowledge => 60 + (Books.Row(Culture.Of(world, other), part.Piece).Lessons * 10),
        DealKind.People => 300,
        _ => 60,
    };

    private static int LandPoints(World world, int judge, int other, int building) =>
        Grievances.Of(world, judge, other).Where(item => item.Grievance.Place == building).Select(item => item.Grievance.Points / 2).FirstOrDefault()
        + (world.TryGet<Building>(new(building), out var place) ? Grievances.Weight(place.Role) / 2 : 0);

    // A city that lacks a good counts it higher, and a greedy one wants more of it.
    private static int Load(World world, int judge, Load load)
    {
        var share = Market.Share(world, judge, load.Good);
        var need = share < 60 ? 150 : share > 200 ? 70 : 100;
        return Math.Max(1, load.Amount * Market.Value(load.Good) * LoadPrice * need / (FullLoad * (50 + Character.Of(world, judge).Greed)));
    }
}
