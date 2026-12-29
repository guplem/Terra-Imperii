using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Sight;

namespace Terra.Play.Diplomacy;

/// <summary>The board behind "+ Add": all that can go on one side of a deal now.</summary>
public static class DealBoard
{
    private const int MostLessons = 6;
    private const int MostPlaces = 4;

    /// <summary>What the player can still put on one side. Goods come first, and what is in the deal already is not here.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="draft">The deal so far.</param>
    /// <param name="isOffer">The side of what we give.</param>
    public static IReadOnlyList<DealCard> Of(World world, Texts texts, DealDraft draft, bool isOffer)
    {
        const int us = Ownership.FirstCity;
        var (giver, taker) = isOffer ? (us, draft.City) : (draft.City, us);

        // What lies in their stores is a secret, unless we see all.
        IEnumerable<DealPart> all = GoodKinds.Traded.Select(good => DealPart.Goods(good, 1)).Where(part => (!isOffer && !Vision.Of(world).IsAbsolute) || DealRules.CanGive(world, giver, taker, part));
        if (Peaces.Lengths.Any(length => IsPossible(world, draft.City, length)))
        {
            all = all.Append(DealPart.PeaceFor(FirstLength(world, draft.City)));
        }

        all = all.Concat(DealRules.Lessons(world, giver, taker).OrderBy(piece => Sleepers.IsHidden(world, taker, piece)).ThenBy(piece => Books.Opens(Culture.Of(world, taker), PieceKinds.Of(piece)).Count == 0)
            .ThenBy(piece => piece).Take(MostLessons).Select(DealPart.Teach));

        // First our own houses on their land, because they are the reason of most quarrels.
        all = all.Concat(DealRules.Guests(world, us, draft.City).Concat(DealRules.Guests(world, draft.City, us).Where(house => Sights.Of(world, us, house) != View.Unknown))
            .Take(MostPlaces).Select(guest => DealPart.Land(guest.Id)));
        all = all.Concat(((DealPart[])[DealPart.Family, DealPart.View]).Where(part => DealRules.CanGive(world, giver, taker, part)));
        return [.. all.Where(part => !draft.IsIn(part, isOffer)).Select(part => DealWords.Card(world, texts, part, giver))];
    }

    /// <summary>The two cities can still agree on a peace of so many seasons. A longer one can take the place of a shorter one.</summary>
    public static bool IsPossible(World world, int city, int seasons) => DealRules.CanGive(world, Ownership.FirstCity, city, DealPart.PeaceFor(seasons));

    // One year is the usual one. It settles the old wrongs, and it costs less than the long one.
    private static int FirstLength(World world, int city) => IsPossible(world, city, Peaces.Year) ? Peaces.Year : Peaces.Lengths.First(length => IsPossible(world, city, length));
}
