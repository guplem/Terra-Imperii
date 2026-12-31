using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;

namespace Terra.Sim.Deals;

/// <summary>
/// What a neighbor proposes on its own. It comes in place of a visit, at most once in four days, so the player hears no more
/// messengers than without it. What a city really needs has its own offer: see <see cref="NeedOffers"/>.
/// </summary>
internal static class Proposals
{
    private const int Afraid = 40;
    private const int Kind = 10;

    /// <summary>The loads that a frightened city pays for a year of peace.</summary>
    private const int PriceOfPeace = 3;

    /// <summary>The messenger with a deal, or null when the city wants nothing.</summary>
    public static Journey? Choose(World world, int city, int other, Relation relation)
    {
        return (Last(world, city, other).Component is { } last && world.Now - last.At < Calendar.FourDays) || DealTalks.IsOffered(world, city, other) || DealRules.Running(world, city, other) > 0
            || Wish(world, city, other, relation) is not { } wish || !IsPossible(world, city, other, wish.Gives, wish.Gets)
                ? null
                : DealTalks.Offer(world, city, other, wish.Gives, wish.Gets);
    }

    /// <summary>The messenger is on the way, so the next one waits for four days.</summary>
    public static void Remember(World world, int city, int other)
    {
        var last = Last(world, city, other);
        world.Set(last.Component is null ? world.Create() : last.Entity, new LastProposal(city, other, world.Now));
    }

    private static (Entity Entity, LastProposal Component) Last(World world, int city, int other) =>
        world.All<LastProposal>().FirstOrDefault(item => item.Component.From == city && item.Component.To == other);

    private static (DealParts Gives, DealParts Gets)? Wish(World world, int city, int other, Relation relation)
    {
        if (relation.Fear >= Afraid && relation.Trust < 0 && !DealRules.HavePeace(world, city, other))
        {
            // It pays for its sleep with what it has most of.
            var good = GoodKinds.Traded.Where(item => Market.Spare(world, city, item, 100) >= Market.Most(item) * PriceOfPeace)
                .OrderByDescending(item => Market.Share(world, city, item)).ThenBy(item => item).FirstOrDefault();
            return good == Good.None ? null : (new([DealPart.Goods(good, PriceOfPeace)]), new([DealPart.Peace]));
        }
        if (relation.Trust < Kind || !Outlook.KnowsLife(world, city, other))
        {
            return null;
        }
        // What would only sleep here is worth no lesson of ours.
        var theirs = DealRules.Lessons(world, other, city).Where(piece => !Sleepers.IsHidden(world, city, piece)).Order().Cast<Piece?>().FirstOrDefault();
        // What helps today comes first. A player can want a lesson that sleeps, but a city of the computer has no use for it.
        var ours = DealRules.Lessons(world, city, other).Where(piece => other == Ownership.FirstCity || !Sleepers.IsHidden(world, other, piece))
            .OrderBy(piece => Sleepers.IsHidden(world, other, piece)).ThenBy(piece => piece).Cast<Piece?>().FirstOrDefault();
        if (ours is { } first)
        {
            // Two peoples learn from each other. Who has nothing to teach pays with goods.
            return Priced(world, city, other, DealPart.Teach(first), theirs is { } lesson ? new([DealPart.Teach(lesson)]) : DealParts.None);
        }
        // Many people and no bed: a family looks for a home beside a friend.
        return new HomeList(world, city).FreeBeds == 0 && DealRules.CanGive(world, city, other, DealPart.Family)
            ? Priced(world, city, other, DealPart.Family, DealParts.None)
            : null;
    }

    // What the city would say yes to, when the other one asked.
    private static (DealParts Gives, DealParts Gets)? Priced(World world, int city, int other, DealPart gives, DealParts gets)
    {
        var verdict = DealJudge.Of(world, city, other, new([gives]), gets, isAtHome: true);
        return verdict.Why == Objection.None ? (new([gives]), gets)
            : verdict is { Why: Objection.TooLittle, Wants: { } wants } ? (new([gives]), wants)
            : null;
    }

    // The own part must be there, and the city believes that the other one can say yes.
    private static bool IsPossible(World world, int city, int other, DealParts gives, DealParts gets) =>
        gives.Items.All(part => DealRules.CanGive(world, city, other, part, gives)) && gets.Items.All(part => DealJudge.Seems(world, city, other, part, gets, isAtHome: true));
}
